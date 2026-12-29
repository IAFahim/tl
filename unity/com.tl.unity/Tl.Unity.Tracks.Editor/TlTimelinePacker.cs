using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Tl.Gen.Tlb;
#if TL_ENTITIES || TL_STANDIN
using Unity.Entities;
#endif
using UnityEditor;
using UnityEngine;
using UnityEngine.Timeline;
#if TL_ENTITIES || TL_STANDIN
using TimelineHash = Unity.Entities.Hash128;
#else
using TimelineHash = UnityEngine.GUID;
#endif

namespace Tl.Unity.Editor
{
#if UNITY_7000_0_OR_NEWER
    [global::Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class TlTimelinePacker
    {
#if TL_ENTITIES || TL_STANDIN
        static BakeKinds s_Catalog;
        static Type[] s_PlayerEventBuffers;

        internal static IReadOnlyList<Type> PlayerEventBuffers => s_PlayerEventBuffers ??= CollectPlayerEventBuffers();

        static Type[] CollectPlayerEventBuffers()
        {
            var buffers = TimelineKindSets.Registry.EventBuffers;
            if (buffers.Count == 0)
                return Array.Empty<Type>();

            static string PayloadAssembly(Type buffer) =>
                (buffer.IsGenericType ? buffer.GetGenericArguments()[0] : buffer).Assembly.GetName().Name;

            var tests = TestAssemblyPaths(new HashSet<string>(buffers.Select(PayloadAssembly), StringComparer.Ordinal));
            return buffers.Where(buffer => !tests.ContainsKey(PayloadAssembly(buffer))).ToArray();
        }

        public static BakeKinds Catalog => s_Catalog ??= LibraryBake.Kinds(KindAssemblies());

        [InitializeOnLoadMethod]
        static void InstallResolvers()
        {
            TlClipData.AssetResolver = AssetResolver;
            TlBaking.TickRateResolver = () => TlProjectSettings.instance.TicksPerSecond;
            TlBaking.AddToLibrary = AddToLibrary;
        }

        static void AddToLibrary(IBaker baker, UnityEngine.Object asset)
        {
            if (!(asset is TimelineAsset started))
                return;
            var director = baker.GetComponent<UnityEngine.Playables.PlayableDirector>();
            if (director != null && TlDirectorTimelines.Closure(TlDirectorTimelines.Roots(director, baker.GetComponent<TlAlsoPlays>())).Contains(started))
                return;
            var timelines = TlDirectorTimelines.Closure(new[] { started }, baker).Where(TlDirectorTimelines.HasTl).ToList();
            if (timelines.Count == 0)
                return;
            BakeKinds catalog;
            try
            {
                catalog = Catalog;
            }
            catch (Exception error)
            {
                Debug.LogError("Tl could not prepare " + started.name + " for code to start: " + error.Message, started);
                return;
            }
            var rate = TlProjectSettings.instance.TicksPerSecond;
            var noClipBakers = default(TlBaker);
            var blobs = new List<BlobAssetReference<TlTimelineBlob>>();
            foreach (var timeline in timelines)
            {
                try
                {
                    var blob = Pack(timeline, rate, catalog, ref noClipBakers, timeline, out _);
                    baker.AddBlobAsset(ref blob, out _);
                    blobs.Add(blob);
                }
                catch (Exception error)
                {
                    Debug.LogError("Tl could not prepare " + timeline.name + " for code to start: " + error.Message, timeline);
                }
            }
            if (blobs.Count == 0)
                return;
            var holder = baker.CreateAdditionalEntity(TransformUsageFlags.None, false, started.name + " (Tl library)");
            var set = baker.AddBuffer<TlTimelineSet>(holder);
            foreach (var blob in blobs)
                set.Add(new TlTimelineSet { Blob = blob });
            baker.AddComponent<TlUnregistered>(holder);
        }

        public static BlobAssetReference<TlTimelineBlob> Pack(TimelineAsset timeline, uint tickRate, BakeKinds catalog, ref TlBaker baker, UnityEngine.Object context, out ulong kindMask)
        {
            return PackFor(timeline, tickRate, catalog, ref baker, context, out kindMask, default);
        }

        internal static BlobAssetReference<TlTimelineBlob> PackFor(TimelineAsset timeline, uint tickRate, BakeKinds catalog, ref TlBaker baker, UnityEngine.Object context, out ulong kindMask, TlTrackRoute route)
        {
            var name = route.Name(timeline);
            try
            {
                var typed = Typed(timeline, tickRate, ref baker, context, out var refs, out var channels, out var written, route: route);
                var names = new string[refs.Count];
                for (var i = 0; i < names.Length; i++)
                    names[i] = i == 0 && typed.Next != null ? typed.Next : "~" + i;
                var manifest = LibraryBake.Manifest(names, channels, tickRate);
                var timelineBytes = Bake(typed, manifest, written, refs, 0);
                uint[] sites = null;
                if (written.Any(w => TlDirectorTimelines.IdFields(w.data).Any()))
                    sites = Sites(timelineBytes, Bake(typed, manifest, written, refs, Marker), refs.Count);
                kindMask = LibraryBake.KindMask(name, timelineBytes, catalog);
                return TlTimelineBlobs.Create(route.Asset(timeline), tickRate, name, timelineBytes, LibraryBake.KindPayload(name, timelineBytes, catalog), refs.Select(route.Asset).ToArray(), sites, Params(typed, written, context));
            }
            finally
            {
                TlClipData.AssetResolver = AssetResolver;
            }
        }

        public static TlTimelineParam[] Params(TypedTimeline typed, List<(object item, TlClipData data)> written, UnityEngine.Object context)
        {
            var result = new List<TlTimelineParam>();
            var chains = new List<TlClipChain>();
            for (var track = 0; track < typed.Tracks.Count; track++)
                foreach (var clip in typed.Tracks[track].Clips)
                {
                    var data = written.FirstOrDefault(w => ReferenceEquals(w.item, clip)).data;
                    if (data == null)
                        continue;
                    chains.Clear();
                    data.Chains(chains);
                    foreach (var chain in chains)
                    {
                        var where = TlMenu.ShortName(data.MenuName) + "." + chain.Field + " on the clip at tick " + clip.Start + " in " + typed.Name + " (" + NameOf(context) + ")";
                        var problem = ChainProblem(data.ClipType, chain, track, out var param);
                        if (problem != null)
                        {
                            Debug.LogWarning(where + " " + problem + " It plays its baked value.", context);
                            continue;
                        }
                        param.ClipStart = clip.Start;
                        result.Add(param);
                    }
                }
            return result.ToArray();
        }

        public static string ChainProblem(Type clipType, TlClipChain chain, int track, out TlTimelineParam param)
        {
            param = default;
            if (!TlProjectSettings.instance.TryParamType(chain.Param, out var type))
                return "is chained to '" + chain.Param + "', which is not a param in Project Settings > Tl.";
            var field = clipType.GetField(chain.Field);
            if (field == null)
                return "is chained to '" + chain.Param + "' but the field is gone.";
            var fieldType = field.FieldType.IsEnum ? Enum.GetUnderlyingType(field.FieldType) : field.FieldType;
            var fits = type == global::Tl.ParamType.Float ? fieldType == typeof(float)
                : type == global::Tl.ParamType.Bool ? fieldType == typeof(bool)
                : fieldType == typeof(int) || fieldType == typeof(uint) || fieldType == typeof(short) || fieldType == typeof(ushort) || fieldType == typeof(sbyte) || fieldType == typeof(byte);
            if (!fits)
                return "is a " + field.FieldType.Name + " but '" + chain.Param + "' is a " + type + " param.";
            var offset = global::Unity.Collections.LowLevel.Unsafe.UnsafeUtility.GetFieldOffset(field);
            if (track > byte.MaxValue || offset > ushort.MaxValue)
                return "is too far into the timeline or the clip to chain.";
            param = new TlTimelineParam
            {
                Name = new global::Unity.Collections.FixedString64Bytes(chain.Param),
                Type = type,
                Track = (byte)track,
                Width = (byte)global::Unity.Collections.LowLevel.Unsafe.UnsafeUtility.SizeOf(fieldType),
                FieldOffset = (ushort)offset,
            };
            return null;
        }

#endif
        public static string Json(TimelineAsset timeline, uint tickRate, ref TlBaker baker, out int channelCount)
            => Json(timeline, tickRate, ref baker, out channelCount, null);

        public static string Json(TimelineAsset timeline, uint tickRate, ref TlBaker baker, out int channelCount, ICollection<string> chained)
        {
            return JsonFor(timeline, tickRate, ref baker, out channelCount, chained, default);
        }

        internal static string JsonFor(TimelineAsset timeline, uint tickRate, ref TlBaker baker, out int channelCount, ICollection<string> chained, TlTrackRoute route)
        {
            var previous = TlClipData.AssetResolver;
            try
            {
                var typed = Typed(timeline, tickRate, ref baker, timeline, out var refs, out var channels, out var written, exporting: true, route: route);
                channelCount = channels.Length;
                foreach (var target in refs)
                    if (!TlDirectorTimelines.HasTl(target))
                        throw new InvalidOperationException("Tl: " + timeline.name + " links to " + target.name + ", which has no Tl tracks or markers.");
                var manifest = LibraryBake.Manifest(refs.Select(route.Name).ToArray(), channels, tickRate);
                Fill(written, refs, 0, typed.Texts);
                return WithChains(TimelineJson.Export(typed, manifest), typed, written, chained);
            }
            finally
            {
                TlClipData.AssetResolver = previous;
            }
        }

        public static readonly System.Text.Json.JsonSerializerOptions JsonLayout = new System.Text.Json.JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        static string WithChains(string json, TypedTimeline typed, List<(object item, TlClipData data)> written, ICollection<string> chained)
        {
            System.Text.Json.Nodes.JsonObject root = null;
            var chains = new List<TlClipChain>();
            for (var track = 0; track < typed.Tracks.Count; track++)
                for (var clip = 0; clip < typed.Tracks[track].Clips.Count; clip++)
                {
                    var item = typed.Tracks[track].Clips[clip];
                    var data = written.FirstOrDefault(w => ReferenceEquals(w.item, item)).data;
                    if (data == null)
                        continue;
                    chains.Clear();
                    data.Chains(chains);
                    foreach (var chain in chains)
                    {
#if TL_ENTITIES || TL_STANDIN
                        var problem = ChainProblem(data.ClipType, chain, track, out _);
#else
                        var problem = "requires Entities to export chained values. Use a literal value or install Entities.";
#endif
                        if (problem != null)
                            throw new InvalidOperationException("Tl: " + typed.Name + " at tick " + item.Start + ", " + TlMenu.ShortName(data.MenuName) + "." + chain.Field + " " + problem);
                        root ??= (System.Text.Json.Nodes.JsonObject)System.Text.Json.Nodes.JsonNode.Parse(json);
                        var fields = (System.Text.Json.Nodes.JsonObject)root["tracks"][track]["clips"][clip]["data"];
                        var link = new System.Text.Json.Nodes.JsonObject { ["param"] = chain.Param };
                        if (fields[chain.Field] is System.Text.Json.Nodes.JsonNode value)
                            link["default"] = value.DeepClone();
                        fields[chain.Field] = link;
                        chained?.Add(chain.Param);
                    }
                }
            return root == null ? json : root.ToJsonString(JsonLayout);
        }

        static TypedTimeline Typed(TimelineAsset timeline, uint tickRate, ref TlBaker baker, UnityEngine.Object context, out List<TimelineAsset> refs, out string[] channels, out List<(object item, TlClipData data)> written, bool exporting = false, TlTrackRoute route = default)
        {
            var name = route.Name(timeline);
            var typed = new TypedTimeline { Name = name, Duration = Ticks(timeline.duration, tickRate) };
            var authoredDuration = Math.Max(1u, typed.Duration);
            refs = new List<TimelineAsset>();
            channels = Array.Empty<string>();
            var settings = TlDirectorTimelines.Settings(timeline);
            if (settings != null)
            {
                var problem = TlInspectorModel.EndProblem(settings);
                if (problem != null)
                {
                    if (exporting)
                        throw new InvalidOperationException("Tl: " + name + ": " + problem);
                    Debug.LogWarning(name + ": " + problem, timeline);
                }
                typed.Loops = settings.End == TlEnd.Loop;
                typed.Hold = settings.End == TlEnd.Hold;
                if (settings.End == TlEnd.Next && settings.Next != null)
                {
                    typed.Next = route.Name(settings.Next);
                    refs.Add(settings.Next);
                }
                if (settings.Channel > 0)
                {
                    channels = Enumerable.Range(1, settings.Channel).Select(c => TlProjectSettings.instance.ChannelName(c)).ToArray();
                    typed.Channel = channels[channels.Length - 1];
                }
            }
            written = new List<(object item, TlClipData data)>();
#if TL_ENTITIES || TL_STANDIN
            TlClipData.AssetResolver = asset => asset is TimelineAsset target ? route.Asset(target) : default;
#else
            TlClipData.AssetResolver = asset => asset is TimelineAsset target ? PortableAsset(route.Asset(target)) : default;
#endif
            foreach (var track in timeline.GetOutputTracks())
            {
                if (!(track is TlTrack tl) || tl.mutedInHierarchy)
                    continue;
                if (!route.Includes(tl))
                {
                    foreach (var skipped in tl.GetClips())
                        typed.Duration = Math.Max(typed.Duration, Math.Max(Ticks(skipped.start, tickRate) + 1, Ticks(skipped.end, tickRate)));
                    continue;
                }
                if (tl.Template == null)
                {
                    if (exporting && tl.GetClips().Any())
                        throw new InvalidOperationException("Tl: restore the missing clip template on " + name + " / " + tl.name + " before exporting.");
                    continue;
                }
                var clipType = tl.Template.ClipType;
                var typedTrack = new TypedTrack { Name = tl.name, Type = typeof(TlNoSettings<>).MakeGenericType(clipType) };
                foreach (var clip in tl.GetClips().OrderBy(c => c.start))
                {
                    var data = (clip.asset as TlClip)?.Data;
                    if (data == null || data.ClipType != clipType)
                    {
                        if (exporting)
                            throw new InvalidOperationException("Tl: restore the " + clipType.Name + " values at " + Seconds(clip.start) + " in " + name + " / " + tl.name + " before exporting.");
                        Debug.LogWarning("The clip at " + Seconds(clip.start) + " in " + name + " (" + NameOf(context) + ") has no " + TlMenu.ShortName(tl.Template.MenuName) + " values. The clip is skipped.", clip.asset);
                        continue;
                    }
                    var ignored = TlClipTimelineEditor.IgnoredByTl(clip, tickRate);
                    if (ignored != null)
                    {
                        if (exporting)
                            throw new InvalidOperationException("Tl: " + name + " / " + tl.name + " at " + Seconds(clip.start) + ": " + ignored);
                        Debug.LogWarning("The clip at " + Seconds(clip.start) + " in " + name + " (" + NameOf(context) + "): " + ignored, clip.asset);
                    }
                    var start = Ticks(clip.start, tickRate);
                    var end = Math.Max(start + 1, Ticks(clip.end, tickRate));
                    try
                    {
                        if (baker.IsActive)
                            data.Bake(ref baker);
                    }
                    catch (Exception error)
                    {
                        Debug.LogWarning(TlMenu.ShortName(data.MenuName) + " baking failed on the clip at " + Seconds(clip.start) + " in " + name + " (" + NameOf(context) + "): " + error.Message + " The clip is skipped.", clip.asset);
                        continue;
                    }
                    foreach (var target in TlDirectorTimelines.IdFields(data))
                        if (!refs.Contains(target))
                            refs.Add(target);
                    var typedClip = new TypedClip { Clock = ((TlClip)clip.asset).Clock, Name = clip.displayName, Type = clipType, Start = start, End = end };
                    typedTrack.Clips.Add(typedClip);
                    written.Add((typedClip, data));
                    typed.Duration = Math.Max(typed.Duration, end);
                }
                if (typedTrack.Clips.Count > 0)
                    typed.Tracks.Add(typedTrack);
            }
            foreach (var marker in TlDirectorTimelines.AllMarkers(timeline).OrderBy(m => m.time))
            {
                if (!route.Includes(marker.parent))
                {
                    typed.Duration = Math.Max(typed.Duration, Ticks(marker.time, tickRate) + 1);
                    continue;
                }
                var data = marker.Data;
                if (data == null)
                {
                    if (exporting)
                        throw new InvalidOperationException("Tl: restore the marker values at " + Seconds(marker.time) + " in " + name + " before exporting.");
                    Debug.LogWarning("The marker at " + Seconds(marker.time) + " in " + name + " (" + NameOf(context) + ") has no values. The marker is skipped.", marker);
                    continue;
                }
                try
                {
                    if (baker.IsActive)
                        data.Bake(ref baker);
                }
                catch (Exception error)
                {
                    Debug.LogWarning(TlMenu.ShortName(data.MenuName) + " baking failed on the marker at " + Seconds(marker.time) + " in " + name + " (" + NameOf(context) + "): " + error.Message + " The marker is skipped.", marker);
                    continue;
                }
                foreach (var target in TlDirectorTimelines.IdFields(data))
                    if (!refs.Contains(target))
                        refs.Add(target);
                var tick = Ticks(marker.time, tickRate);
                var typedMarker = new TypedMarker { Type = data.ClipType, Tick = tick };
                typed.Markers.Add(typedMarker);
                written.Add((typedMarker, data));
                typed.Duration = Math.Max(typed.Duration, tick + 1);
            }
            if (typed.Duration == 0)
                typed.Duration = MutedGlobalMarkerDuration(timeline, tickRate);
            if (timeline.durationMode == TimelineAsset.DurationMode.FixedLength && typed.Duration > authoredDuration)
                Debug.LogWarning($"{name}: Fixed Length cuts Tl Director at tick {authoredDuration}. ECS and export include later content and use {typed.Duration} ticks. Extend Fixed Length to at least {typed.Duration} ticks or move clips and markers inside the cut.", timeline);
            return typed;
        }

#if TL_ENTITIES || TL_STANDIN
        const ushort Marker = 0x8000;

        static byte[] Bake(TypedTimeline typed, LibraryManifest manifest, List<(object item, TlClipData data)> written, List<TimelineAsset> refs, ushort marker)
        {
            Fill(written, refs, marker, typed.Texts);
            return LibraryBake.BakeTyped(typed, manifest);
        }
#endif

        static void Fill(List<(object item, TlClipData data)> written, List<TimelineAsset> refs, ushort marker, List<string> texts)
        {
            TlClipData.LocalIdResolver = asset => asset is TimelineAsset target && refs.IndexOf(target) is var index && index >= 0 ? (ushort)((index + 1) | marker) : (ushort)0;
            texts.Clear();
            TlClipData.TextCollector = text => { if (!texts.Contains(text)) texts.Add(text); };
            try
            {
                foreach (var (item, data) in written)
                {
                    var bytes = new byte[data.ClipSize];
                    data.WriteClip(bytes, 0);
                    if (item is TypedClip clip)
                        clip.Data = bytes;
                    else
                        ((TypedMarker)item).Data = bytes;
                }
            }
            finally
            {
                TlClipData.LocalIdResolver = null;
                TlClipData.TextCollector = null;
            }
        }

#if TL_ENTITIES || TL_STANDIN
        static uint[] Sites(byte[] plain, byte[] marked, int count)
        {
            var sites = new List<uint>();
            if (plain.Length != marked.Length)
                throw new InvalidOperationException("the timeline references could not be located");
            for (var i = 0; i + 1 < plain.Length; i++)
            {
                var a = plain[i] | (plain[i + 1] << 8);
                var b = marked[i] | (marked[i + 1] << 8);
                if (a == b || a < 1 || a > count || b != (a | Marker))
                    continue;
                sites.Add((uint)i);
                sites.Add((uint)a);
                i++;
            }
            return sites.ToArray();
        }

        static TimelineHash AssetResolver(UnityEngine.Object asset) => asset is TimelineAsset timeline ? AssetOf(timeline) : default;
#endif

        internal static uint MutedGlobalMarkerDuration(TimelineAsset timeline, uint tickRate)
        {
            var track = timeline.markerTrack;
            if (track == null || !track.mutedInHierarchy || timeline.durationMode != TimelineAsset.DurationMode.BasedOnClips)
                return 0;
            uint duration = 0;
            var count = track.GetMarkerCount();
            for (var i = 0; i < count; i++)
                if (track.GetMarker(i) is TlMarker { Data: not null } marker)
                    duration = Math.Max(duration, Ticks(marker.time, tickRate) + 1);
            return duration;
        }

        public static uint Ticks(double seconds, uint tickRate)
        {
            return seconds <= 0 ? 0u : (uint)Math.Round(seconds * tickRate);
        }

#if !TL_ENTITIES && !TL_STANDIN
        static TlAssetId PortableAsset(TimelineHash guid)
        {
            var asset = MemoryMarshal.CreateReadOnlySpan(ref guid, 1);
            return MemoryMarshal.Cast<TimelineHash, TlAssetId>(asset)[0];
        }
#endif

        public static TimelineHash AssetOf(TimelineAsset timeline)
        {
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(timeline, out string guid, out long _) && !string.IsNullOrEmpty(guid))
                return new TimelineHash(guid);
            return new TimelineHash(UnityEngine.Hash128.Compute(timeline.name).ToString());
        }

#if TL_ENTITIES || TL_STANDIN
        static IEnumerable<Assembly> KindAssemblies()
        {
            var registry = TimelineKindSets.Registry;
            var names = new HashSet<string>(StringComparer.Ordinal);
            for (var k = 0; k < registry.Count; k++)
                names.Add(registry.SourceOf(k));
            for (var f = 0; f < registry.Feeds.Count; f++)
                names.Add(registry.FeedSourceOf(f));
            if (registry.Count > MostKinds)
                names.ExceptWith(TestKindAssembliesThatDoNotFit(registry, names));
            return TlAssemblies.Loaded()
                .Where(a => names.Contains(a.GetName().Name))
                .OrderBy(a => a.GetName().Name, StringComparer.Ordinal)
                .ToList();
        }

        const int MostKinds = 64;

        static HashSet<string> TestKindAssembliesThatDoNotFit(KindRegistry registry, HashSet<string> kindAssemblies)
        {
            var tests = TestAssemblyPaths(kindAssemblies);
            var fixtures = TlAssemblies.Loaded()
                .Where(a => a.GetName().Name is "Tl.Unity.Tracks.Tests" or "Tl.Unity.Record.Tests")
                .SelectMany(a => a.GetReferencedAssemblies())
                .Select(reference => reference.Name);
            var leftOut = OmittedTestAssemblies(registry, tests, fixtures);
            var testKinds = KindsFrom(registry, leftOut);
            if (testKinds > 0)
                Debug.Log("Tl: " + testKinds + " test-only kinds from " + string.Join(", ", leftOut.OrderBy(a => a, StringComparer.Ordinal)) + " are left out of the timeline kinds, because with them this project has " + registry.Count + " kinds and Tl allows " + MostKinds + ". Timelines that use them play without those kinds; tests that need them are skipped.");
            return leftOut;
        }

        internal static HashSet<string> OmittedTestAssemblies(KindRegistry registry, Dictionary<string, string> tests, IEnumerable<string> fixtures)
        {
            var local = tests.Where(entry => entry.Value.StartsWith("Packages/com.tl.unity/", StringComparison.Ordinal))
                .Select(entry => entry.Key).ToArray();
            var leftOut = WithWholeFeeds(registry, local.Except(fixtures, StringComparer.Ordinal));
            if (registry.Count - KindsFrom(registry, leftOut) > MostKinds)
                leftOut = WithWholeFeeds(registry, local);
            if (registry.Count - KindsFrom(registry, leftOut) > MostKinds)
                leftOut = WithWholeFeeds(registry, tests.Keys);
            return leftOut;
        }

        static HashSet<string> WithWholeFeeds(KindRegistry registry, IEnumerable<string> candidates)
        {
            var leftOut = new HashSet<string>(candidates, StringComparer.Ordinal);
            var changed = true;
            while (changed)
            {
                changed = false;
                for (var f = 0; f < registry.Feeds.Count; f++)
                {
                    var feeder = registry.FeedSourceOf(f);
                    var kind = registry.IndexOf(registry.Feeds[f].Name);
                    if (kind < 0)
                        continue;
                    var owner = registry.SourceOf(kind);
                    if (leftOut.Contains(feeder) == leftOut.Contains(owner))
                        continue;
                    leftOut.Remove(feeder);
                    leftOut.Remove(owner);
                    changed = true;
                }
            }
            return leftOut;
        }

        static int KindsFrom(KindRegistry registry, HashSet<string> assemblies)
        {
            var count = 0;
            for (var k = 0; k < registry.Count; k++)
                if (assemblies.Contains(registry.SourceOf(k)))
                    count++;
            return count;
        }

        static Dictionary<string, string> TestAssemblyPaths(HashSet<string> assemblyNames)
        {
            var tests = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var asset in AssetDatabase.GetAllAssetPaths())
            {
                if (!asset.EndsWith(".asmdef", StringComparison.Ordinal)) continue;
                var file = FileUtil.GetPhysicalPath(asset);
                if (!System.IO.File.Exists(file)) continue;
                var definition = JsonUtility.FromJson<AsmdefTestMarks>(System.IO.File.ReadAllText(file));
                if (definition == null || !assemblyNames.Contains(definition.name)) continue;
                if (definition.defineConstraints != null && definition.defineConstraints.Contains("UNITY_INCLUDE_TESTS")
                    || definition.optionalUnityReferences != null && definition.optionalUnityReferences.Contains("TestAssemblies"))
                    tests[definition.name] = asset;
            }
            return tests;
        }

        [Serializable]
        sealed class AsmdefTestMarks
        {
            public string name = "";
            public string[] defineConstraints;
            public string[] optionalUnityReferences;
        }

#endif
        static string Seconds(double seconds) => seconds.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " s";

        static string NameOf(UnityEngine.Object context) => context == null ? "no object" : context.name;
    }
}
