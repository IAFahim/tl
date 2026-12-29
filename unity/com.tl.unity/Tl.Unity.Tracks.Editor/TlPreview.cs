#if TL_ENTITIES || TL_STANDIN
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Unity.Collections;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Tl.Unity.Editor
{
    [InitializeOnLoad]
#if UNITY_7000_0_OR_NEWER
    [global::Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class TlPreview
    {
        sealed class Session : IDisposable
        {
            public TlVisibility Visibility;
            public World Baked;
            public BlobAssetStore Blobs;
            public long Version;
            public long Hierarchy;
            public long HierarchyVersion;
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Scale;
            public readonly Dictionary<GameObject, Result> Actors = new Dictionary<GameObject, Result>();
            public readonly List<PreviewActor> PreviewActors = new List<PreviewActor>();
            public bool DrivesOwner;
            public uint LastTick = uint.MaxValue;
            public bool PlayableHandsOver;

            public void Dispose()
            {
                Visibility?.Restore();
                if (Baked != null && Baked.IsCreated)
                    Baked.Dispose();
                if (Blobs.IsCreated)
                    Blobs.Dispose();
            }
        }

        public struct Result
        {
            public bool Ran;
            public int Steps;
            public uint Tick;
            public float3 Position;
            public quaternion Rotation;
            public float Scale;
            public float3 LocalScale;
        }

        public delegate void TickReader(EntityManager entities, Entity director, uint tick);

        public delegate IDisposable ParamsPreview(World world, Entity entity, PlayableDirector director);

        internal readonly struct PreviewActor
        {
            public readonly GameObject Actor;
            public readonly Entity Entity;

            public PreviewActor(GameObject actor, Entity entity)
            {
                Actor = actor;
                Entity = entity;
            }
        }

        internal delegate void PreviewedActorsTick(EntityManager entities, PlayableDirector director, long sessionVersion, IReadOnlyList<PreviewActor> actors);

        internal static event PreviewedActorsTick PreviewedActors;

        public delegate void PreviewedTick(EntityManager entities, Entity director, PlayableDirector directorObject);

        public static event PreviewedTick Previewed;

        public static event Action<PlayableDirector> PreviewEnded;

        public static ParamsPreview PreviewParams;

        sealed class PreviewScope : IDisposable
        {
            public IDisposable Value;

            public void Dispose()
            {
                Value?.Dispose();
                Value = null;
            }
        }

        public static event Action<PlayableDirector> Evaluated;

        public delegate bool SceneEvaluator(PlayableDirector director, uint tick, bool showOnObject, out Result result);

        public static event SceneEvaluator ScenePreview
        {
            add
            {
                if (value != null && !s_Evaluators.Contains(value))
                    s_Evaluators.Add(value);
            }
            remove => s_Evaluators.Remove(value);
        }

        static readonly List<SceneEvaluator> s_Evaluators = new List<SceneEvaluator>();
        static readonly HashSet<PlayableDirector> s_SceneSessions = new HashSet<PlayableDirector>();
        static readonly HashSet<PlayableDirector> s_Disconnected = new HashSet<PlayableDirector>();
        static readonly Dictionary<PlayableDirector, Session> s_Sessions = new Dictionary<PlayableDirector, Session>();
        static List<Type> s_Systems;
        static long s_HierarchyVersion;

        static TlPreview()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess())
                return;
            TlPreviewHook.Evaluate = OnEvaluate;
            TlPreviewHook.MixerDestroyed = MixerDestroyed;
            AssemblyReloadEvents.beforeAssemblyReload += Release;
            EditorApplication.playModeStateChanged += OnPlayMode;
            EditorApplication.update += ForgetStopped;
            EditorApplication.hierarchyChanged += OnHierarchyChanged;
            Undo.undoRedoPerformed += OnHierarchyChanged;
        }

        static void OnHierarchyChanged()
        {
            s_HierarchyVersion++;
            foreach (var pair in s_Sessions)
            {
                if (pair.Key == null)
                    continue;
                var session = pair.Value;
                var hierarchy = HierarchyOf(pair.Key, session);
                if (hierarchy == session.Hierarchy)
                    continue;
                session.Hierarchy = hierarchy;
                session.HierarchyVersion = s_HierarchyVersion;
            }
        }

        static long HierarchyOf(PlayableDirector director, Session session)
        {
            var version = MixChildren(0, director.transform);
            foreach (var actor in session.Actors.Keys)
                if (actor != null && !actor.transform.IsChildOf(director.transform))
                    version = MixChildren(version, actor.transform);
            return version;
        }

        static long MixChildren(long version, Transform root)
        {
            version = version * 31 + root.GetHashCode();
            version = version * 31 + root.childCount;
            if (root.TryGetComponent<Renderer>(out var renderer))
                version = version * 31 + renderer.GetHashCode();
            if (root.TryGetComponent<PlayableDirector>(out var director))
                version = version * 31 + director.GetHashCode();
            for (var i = 0; i < root.childCount; i++)
                version = MixChildren(version, root.GetChild(i));
            return version;
        }

        static void OnPlayMode(PlayModeStateChange change) => Clear();

        static void Release()
        {
            Clear();
            TlPreviewHook.Evaluate = null;
            TlPreviewHook.MixerDestroyed = null;
            AssemblyReloadEvents.beforeAssemblyReload -= Release;
            EditorApplication.playModeStateChanged -= OnPlayMode;
            EditorApplication.update -= ForgetStopped;
            EditorApplication.hierarchyChanged -= OnHierarchyChanged;
            Undo.undoRedoPerformed -= OnHierarchyChanged;
        }

        public static int TickOf(PlayableDirector director) => (int)TlTimelinePacker.Ticks(director.time, TlProjectSettings.instance.TicksPerSecond);

        static void OnEvaluate(PlayableDirector director)
        {
            if (director == null || EditorApplication.isPlayingOrWillChangePlaymode || !AnimationMode.InAnimationMode())
                return;
            if (s_Disconnected.Count != 0) s_Disconnected.Remove(director);
            Evaluated?.Invoke(director);
            var tick = (uint)TickOf(director);
            if (TryScene(director, tick, true, out _))
                return;
            var session = SessionOf(director, out var rebaked);
            if (session == null)
                return;
            if (!rebaked && tick == session.LastTick)
                return;
            session.LastTick = tick;
            session.Visibility?.Sample((int)tick);
            var result = Simulate(session, tick, director, true);
            if (result.Ran && session.DrivesOwner)
                Write(director.transform, result);
        }

        public static Result Evaluate(PlayableDirector director, double time)
        {
            if (director == null)
                return default;
            var tick = TlTimelinePacker.Ticks(time, TlProjectSettings.instance.TicksPerSecond);
            if (TryScene(director, tick, false, out var result))
                return result;
            var session = SessionOf(director, out _);
            if (session == null)
                return default;
            return Simulate(session, tick, director, false);
        }

        static bool TryScene(PlayableDirector director, uint tick, bool show, out Result result)
        {
            for (var i = 0; i < s_Evaluators.Count; i++)
            {
                if (!s_Evaluators[i](director, tick, show, out result))
                    continue;
                if (s_Sessions.TryGetValue(director, out var previous))
                {
                    previous.Dispose();
                    s_Sessions.Remove(director);
                }
                s_SceneSessions.Add(director);
                return true;
            }
            if (s_SceneSessions.Remove(director))
                PreviewEnded?.Invoke(director);
            result = default;
            return false;
        }

        public static long Version(PlayableDirector director) => director == null ? 0 : VersionOf(director);

        public static bool Record(PlayableDirector director, TickReader readTick)
            => Record(director, null, readTick);

        public static bool Record(PlayableDirector director, TlTrack track, TickReader readTick)
        {
            if (director == null || readTick == null)
                return false;
            var session = SessionOf(director, out _);
            if (session == null)
                return false;
            using var world = new World("Tl Preview Record", WorldFlags.Editor);
            DefaultWorldInitialization.AddSystemsToRootLevelSystemGroups(world, Systems());
            var source = session.Baked.EntityManager;
            using (var all = source.UniversalQuery.ToEntityArray(Allocator.Temp))
                TimelineTicks.CopyEntitiesFrom(world.EntityManager, source, all);
            var entities = world.EntityManager;
            using var query = entities.CreateEntityQuery(ComponentType.ReadOnly<TlTimelineSet>(), ComponentType.ReadOnly<Playback>());
            if (query.IsEmpty)
                return false;
            using var players = query.ToEntityArray(Allocator.Temp);
            var actor = track == null ? director.gameObject : TlTrack.TargetOf(director, track);
            if (actor == null) return false;
            var sampled = PlayerOf(entities, players, actor);
            if (sampled == Entity.Null) return false;
            var entity = PlayerOf(entities, players, director.gameObject);
            if (entity == Entity.Null) return false;
            StartActors(entities, players, session);
            if (entities.HasComponent<LocalTransform>(entity))
                StartFromRest(entities, entity, session);
            var init = world.GetExistingSystemManaged<InitializationSystemGroup>();
            var group = world.GetExistingSystemManaged<TlSimulationGroup>();
            var ticksPerSecond = TlProjectSettings.instance.TicksPerSecond;
            var delta = 1f / ticksPerSecond;
            var limit = (int)TlTimelinePacker.Ticks(director.playableAsset is TimelineAsset timeline ? timeline.duration : 0, ticksPerSecond) + 64;
            ushort playable = 0;
            var started = false;
            var lastTick = 0u;
            var read = false;
            using var preview = new PreviewScope();
            for (var step = 0; step < limit; step++)
            {
                world.SetTime(new TimeData(step * (double)delta, delta));
                init.Update();
                if (step == 0 && PreviewParams != null)
                    preview.Value = PreviewParams(world, entity, director);
                group?.Update();
                entities.CompleteAllTrackedJobs();
                if (playable == 0)
                {
                    var set = entities.GetBuffer<TlTimelineSet>(entity, true);
                    playable = set.Length > 0 ? set[0].Id : (ushort)0;
                }
                var playbacks = entities.GetBuffer<Playback>(entity, true);
                var followed = -1;
                for (var i = 0; i < playbacks.Length && playable != 0; i++)
                    if (playbacks[i].Timeline == playable)
                    {
                        followed = i;
                        break;
                    }
                if (followed < 0)
                {
                    if (!started)
                        continue;
                    readTick(entities, sampled, read ? lastTick + 1 : 0);
                    return true;
                }
                started = true;
                var playback = playbacks[followed];
                var now = TimelineTicks.Dense(entities).TickAt(playbacks, followed);
                if ((playback.Flags & global::Tl.PlaybackFlags.StartPending) != 0 || (read && now == lastTick))
                    continue;
                lastTick = now;
                read = true;
                readTick(entities, sampled, lastTick);
            }
            return started;
        }

        public static void Clear()
        {
            var ended = new HashSet<PlayableDirector>(s_Sessions.Keys);
            s_Disconnected.Clear();
            ended.UnionWith(s_SceneSessions);
            s_SceneSessions.Clear();
            foreach (var session in s_Sessions.Values)
                session.Dispose();
            s_Sessions.Clear();
            foreach (var director in ended)
                PreviewEnded?.Invoke(director);
        }

        static void MixerDestroyed(PlayableDirector director)
        {
            if (s_SceneSessions.Contains(director) || s_Sessions.ContainsKey(director))
                s_Disconnected.Add(director);
        }

        static bool CanPreview(PlayableDirector director)
        {
            if (director == null || !director.isActiveAndEnabled || !(director.playableAsset is TimelineAsset timeline)) return false;
            if (director.GetComponent<TlDirector>() != null) return false;
            foreach (var track in timeline.GetOutputTracks())
                if (track is TlTrack && track.hasClips && !track.mutedInHierarchy) return true;
            return false;
        }

        static void ForgetStopped()
        {
            if ((s_Sessions.Count > 0 || s_SceneSessions.Count > 0) && !AnimationMode.InAnimationMode())
                Clear();
            foreach (var director in s_Sessions.Keys)
                if (director == null || !director.isActiveAndEnabled)
                    s_Disconnected.Add(director);
            foreach (var director in s_SceneSessions)
                if (director == null || !director.isActiveAndEnabled)
                    s_Disconnected.Add(director);
            if (s_Disconnected.Count == 0) return;
            var disconnected = s_Disconnected.ToArray();
            s_Disconnected.Clear();
            foreach (var director in disconnected)
            {
                if (CanPreview(director)) continue;
                bool ended = s_SceneSessions.Remove(director);
                if (s_Sessions.TryGetValue(director, out var session))
                {
                    session.Dispose();
                    s_Sessions.Remove(director);
                    ended = true;
                }
                if (ended) PreviewEnded?.Invoke(director);
            }
        }

        static Session SessionOf(PlayableDirector director, out bool rebaked)
        {
            rebaked = false;
            var version = VersionOf(director);
            if (s_Sessions.TryGetValue(director, out var session) && session.Version == version)
                return session;
            var rest = session;
            var position = rest != null ? rest.Position : director.transform.localPosition;
            var rotation = rest != null ? rest.Rotation : director.transform.localRotation;
            var scale = rest != null ? rest.Scale : director.transform.localScale;
            session?.Dispose();
            s_Sessions.Remove(director);
            var settings = TlDirectorTimelines.Settings(director.playableAsset as TimelineAsset);
            var fresh = new Session { Version = version, Position = position, Rotation = rotation, Scale = scale, PlayableHandsOver = settings != null && settings.End == TlEnd.Next && settings.Next != null };
            try
            {
                fresh.Visibility = TlVisibility.Preview(director, TlProjectSettings.instance.TicksPerSecond);
                fresh.Blobs = new BlobAssetStore(128);
                fresh.Baked = new World("Tl Preview Bake", WorldFlags.Editor);
                var timelines = TlDirectorTimelines.Closure(TlDirectorTimelines.Roots(director, director.GetComponent<TlAlsoPlays>())).ToList();
                var tracks = timelines.SelectMany(asset => asset.GetOutputTracks()).OfType<TlTrack>().Where(track => !track.mutedInHierarchy).ToArray();
                fresh.DrivesOwner = tracks.Any(track => TlTrack.TargetOf(director, track) == director.gameObject);
                var roots = new List<GameObject> { director.gameObject };
                foreach (var actor in TlTrackRoute.Actors(director, timelines))
                {
                    if (actor == director.gameObject) continue;
                    if (!actor.transform.IsChildOf(director.transform))
                        roots.Add(actor);
                    if (rest != null && rest.Actors.TryGetValue(actor, out var original))
                        fresh.Actors.Add(actor, original);
                    else
                        fresh.Actors.Add(actor, new Result { Position = actor.transform.localPosition, Rotation = actor.transform.localRotation, LocalScale = actor.transform.localScale });
                }
                if (rest != null && AnimationMode.InAnimationMode())
                    foreach (var pair in rest.Actors)
                        if (pair.Key != null && !fresh.Actors.ContainsKey(pair.Key))
                            Write(pair.Key.transform, pair.Value);
                BakeRoots(fresh.Baked, roots.Where(root => !roots.Any(other => root != other && root.transform.IsChildOf(other.transform))).ToArray(), fresh.Blobs, true);
            }
            catch (Exception error)
            {
                fresh.Dispose();
                if (rest != null)
                    PreviewEnded?.Invoke(director);
                Debug.LogWarning("Tl could not preview " + director.name + ": " + (error.InnerException ?? error).Message, director);
                return null;
            }
            fresh.Hierarchy = HierarchyOf(director, fresh);
            fresh.HierarchyVersion = session == null ? s_HierarchyVersion : session.HierarchyVersion;
            s_Sessions[director] = fresh;
            rebaked = true;
            return fresh;
        }

        static long MixTopology(long version, GameObject actor)
        {
            var transform = actor.transform;
            var parent = transform.parent;
            version = version * 31 + transform.childCount;
            version = version * 31 + transform.hierarchyCount;
            version = version * 31 + (parent == null ? 0 : parent.GetHashCode());
            return version;
        }

        static long VersionOf(PlayableDirector director)
        {
            long version = EditorUtility.GetDirtyCount(director) + EditorUtility.GetDirtyCount(TlProjectSettings.instance);
            version = version * 31 + (s_Sessions.TryGetValue(director, out var session) ? session.HierarchyVersion : s_HierarchyVersion);
            version = MixTopology(version, director.gameObject);
            var rate = TlProjectSettings.instance.TicksPerSecond;
            version = version * 31 + rate;
            var also = director.GetComponent<TlAlsoPlays>();
            if (also != null)
                version += EditorUtility.GetDirtyCount(also);
            foreach (var timeline in TlInspectorModel.Plays(director, also))
            {
                version = version * 31 + EditorUtility.GetDirtyCount(timeline) + timeline.GetHashCode();
                var settings = TlDirectorTimelines.Settings(timeline);
                if (settings != null)
                    version = version * 31 + EditorUtility.GetDirtyCount(settings);
                var markerTrack = timeline.markerTrack;
                if (markerTrack != null)
                {
                    version = version * 31 + markerTrack.GetHashCode();
                    version = version * 31 + EditorUtility.GetDirtyCount(markerTrack);
                    var muted = markerTrack.mutedInHierarchy;
                    version = version * 31 + (muted ? 1 : 0);
                    if (muted)
                        version = version * 31 + MutedMarkerVersion(timeline, markerTrack, rate);
                }
                foreach (var track in timeline.GetOutputTracks())
                {
                    if (!(track is TlTrack))
                        continue;
                    version = version * 31 + EditorUtility.GetDirtyCount(track) + (track.mutedInHierarchy ? 1 : 0);
                    var actor = TlTrack.TargetOf(director, (TlTrack)track);
                    version = version * 31 + (actor == null ? 0 : actor.GetHashCode());
                    if (actor != null)
                        version = MixTopology(version, actor);
                    foreach (var clip in track.GetClips())
                        version = version * 31 + EditorUtility.GetDirtyCount(clip.asset) + Mathf.RoundToInt((float)(clip.start * 1000.0)) * 7 + Mathf.RoundToInt((float)(clip.duration * 1000.0));
                }
            }
            return version;
        }

        static uint MutedMarkerVersion(TimelineAsset timeline, TrackAsset track, uint rate)
        {
            if (timeline.durationMode == TimelineAsset.DurationMode.BasedOnClips)
                return TlTimelinePacker.MutedGlobalMarkerDuration(timeline, rate);
            var count = track.GetMarkerCount();
            for (var i = 0; i < count; i++)
                if (track.GetMarker(i) is TlMarker { Data: not null })
                    return 1;
            return 0;
        }

        static Entity PlayerOf(EntityManager entities, NativeArray<Entity> players, GameObject actor)
        {
            foreach (var player in players)
                if (entities.HasComponent<EntityGuid>(player) && entities.GetComponentData<EntityGuid>(player).OriginatingEntityId == actor.GetEntityId())
                    return player;
            return Entity.Null;
        }

        static void StartActors(EntityManager entities, NativeArray<Entity> players, Session session)
        {
            foreach (var pair in session.Actors)
            {
                if (pair.Key == null) continue;
                var player = PlayerOf(entities, players, pair.Key);
                if (player != Entity.Null && entities.HasComponent<LocalTransform>(player))
                    StartFromRest(entities, player, pair.Value.Position, pair.Value.Rotation, pair.Value.LocalScale);
            }
        }

        static void StartFromRest(EntityManager entities, Entity entity, Session session)
            => StartFromRest(entities, entity, session.Position, session.Rotation, session.Scale);

        static void StartFromRest(EntityManager entities, Entity entity, Vector3 position, Quaternion rotation, Vector3 rest)
        {
            var uniform = rest.x == rest.y && rest.y == rest.z;
            var hasStretch = entities.HasComponent<PostTransformMatrix>(entity);
            entities.SetComponentData(entity, LocalTransform.FromPositionRotationScale(position, rotation, uniform || !hasStretch ? rest.x : 1f));
            if (hasStretch)
                entities.SetComponentData(entity, new PostTransformMatrix { Value = uniform ? float4x4.identity : float4x4.Scale(rest.x, rest.y, rest.z) });
        }

        static float3 LocalScaleOf(EntityManager entities, Entity entity)
        {
            var uniform = entities.GetComponentData<LocalTransform>(entity).Scale;
            if (!entities.HasComponent<PostTransformMatrix>(entity))
                return new float3(uniform);
            var stretch = entities.GetComponentData<PostTransformMatrix>(entity).Value;
            return uniform * new float3(stretch.c0.x, stretch.c1.y, stretch.c2.z);
        }

        static Result Simulate(Session session, uint tick, PlayableDirector director, bool showOnObject)
        {
            using var world = new World("Tl Preview", WorldFlags.Editor);
            DefaultWorldInitialization.AddSystemsToRootLevelSystemGroups(world, Systems());
            var source = session.Baked.EntityManager;
            using (var all = source.UniversalQuery.ToEntityArray(Allocator.Temp))
                TimelineTicks.CopyEntitiesFrom(world.EntityManager, source, all);
            var entities = world.EntityManager;
            using var query = entities.CreateEntityQuery(ComponentType.ReadOnly<TlTimelineSet>(), ComponentType.ReadWrite<LocalTransform>(), ComponentType.ReadOnly<Playback>());
            if (query.IsEmpty)
            {
                if (showOnObject)
                    PreviewEnded?.Invoke(director);
                return default;
            }
            using var players = query.ToEntityArray(Allocator.Temp);
            var entity = PlayerOf(entities, players, director.gameObject);
            if (entity == Entity.Null)
            {
                if (showOnObject)
                    PreviewEnded?.Invoke(director);
                return default;
            }
            StartActors(entities, players, session);
            StartFromRest(entities, entity, session);
            var init = world.GetExistingSystemManaged<InitializationSystemGroup>();
            var group = world.GetExistingSystemManaged<TlSimulationGroup>();
            var delta = 1f / TlProjectSettings.instance.TicksPerSecond;
            var result = new Result { Ran = true };
            var started = false;
            ushort playable = 0;
            var handedOver = false;
            var held = entities.GetComponentData<LocalTransform>(entity);
            var heldScale = LocalScaleOf(entities, entity);
            var limit = (int)tick + 64;
            using var preview = new PreviewScope();
            for (var step = 0; step < limit; step++)
            {
                world.SetTime(new TimeData(step * (double)delta, delta));
                init.Update();
                if (step == 0 && PreviewParams != null)
                    preview.Value = PreviewParams(world, entity, director);
                group?.Update();
                entities.CompleteAllTrackedJobs();
                result.Steps = step + 1;
                if (playable == 0)
                {
                    var set = entities.GetBuffer<TlTimelineSet>(entity, true);
                    playable = set.Length > 0 ? set[0].Id : (ushort)0;
                }
                var playbacks = entities.GetBuffer<Playback>(entity);
                var followed = -1;
                for (var i = 0; i < playbacks.Length && playable != 0; i++)
                    if (playbacks[i].Timeline == playable)
                    {
                        followed = i;
                        break;
                    }
                if (followed < 0)
                {
                    if (!started)
                        continue;
                    handedOver = session.PlayableHandsOver;
                    break;
                }
                started = true;
                var playback = playbacks[followed];
                if ((playback.Flags & global::Tl.PlaybackFlags.StartPending) != 0)
                    continue;
                result.Tick = TimelineTicks.Dense(entities).TickAt(playbacks, followed);
                held = entities.GetComponentData<LocalTransform>(entity);
                heldScale = LocalScaleOf(entities, entity);
                if (result.Tick >= tick)
                    break;
            }
            var transform = handedOver ? held : entities.GetComponentData<LocalTransform>(entity);
            result.Position = transform.Position;
            result.Rotation = transform.Rotation;
            result.Scale = transform.Scale;
            result.LocalScale = handedOver ? heldScale : LocalScaleOf(entities, entity);
            if (showOnObject)
            {
                session.PreviewActors.Clear();
                session.PreviewActors.Add(new PreviewActor(director.gameObject, entity));
                foreach (var actor in session.Actors.Keys)
                {
                    if (actor == null || !actor.activeInHierarchy) continue;
                    var player = PlayerOf(entities, players, actor);
                    if (player == Entity.Null) continue;
                    var local = entities.GetComponentData<LocalTransform>(player);
                    Write(actor.transform, new Result { Ran = true, Tick = result.Tick, Position = local.Position, Rotation = local.Rotation, Scale = local.Scale, LocalScale = LocalScaleOf(entities, player) });
                    session.PreviewActors.Add(new PreviewActor(actor, player));
                }
                Previewed?.Invoke(entities, entity, director);
                PreviewedActors?.Invoke(entities, director, session.Version, session.PreviewActors);
            }
            return result;
        }

        public static void Write(Transform target, Result result)
        {
            Set(target, "m_LocalPosition.x", result.Position.x);
            Set(target, "m_LocalPosition.y", result.Position.y);
            Set(target, "m_LocalPosition.z", result.Position.z);
            Set(target, "m_LocalRotation.x", result.Rotation.value.x);
            Set(target, "m_LocalRotation.y", result.Rotation.value.y);
            Set(target, "m_LocalRotation.z", result.Rotation.value.z);
            Set(target, "m_LocalRotation.w", result.Rotation.value.w);
            Set(target, "m_LocalScale.x", result.LocalScale.x);
            Set(target, "m_LocalScale.y", result.LocalScale.y);
            Set(target, "m_LocalScale.z", result.LocalScale.z);
            target.localPosition = result.Position;
            target.localRotation = result.Rotation;
            target.localScale = result.LocalScale;
        }

        static void Set(Transform target, string property, float value)
        {
            var binding = EditorCurveBinding.FloatCurve("", typeof(Transform), property);
            if (AnimationMode.IsPropertyAnimated(target, property))
                return;
            var serialized = new SerializedObject(target).FindProperty(property);
            var modification = new PropertyModification { target = target, propertyPath = property, value = serialized == null ? value.ToString(CultureInfo.InvariantCulture) : serialized.floatValue.ToString("R", CultureInfo.InvariantCulture) };
            AnimationMode.AddPropertyModification(binding, modification, true);
        }

        static List<Type> Systems()
        {
            if (s_Systems != null)
                return s_Systems;
            var always = new HashSet<Type> { typeof(TlLibrarySystem), typeof(TlTimelineRegisterSystem), typeof(TlPlayOnAwakeSystem), typeof(TlSimulationGroup), typeof(FixedStepSimulationSystemGroup), typeof(SimulationSystemGroup), typeof(InitializationSystemGroup) };
            var result = new List<Type>();
            var indices = DefaultWorldInitialization.GetAllSystemTypeIndices(WorldSystemFilterFlags.Default);
            for (var i = 0; i < indices.Length; i++)
            {
                var type = TypeManager.GetSystemType(indices[i]);
                if (type != null && (always.Contains(type) || UnderTl(type)))
                    result.Add(type);
            }
            foreach (var type in always)
                if (!result.Contains(type))
                    result.Add(type);
            s_Systems = result;
            return result;
        }

        static bool UnderTl(Type type)
        {
            for (var depth = 0; depth < 16 && type != null; depth++)
            {
                var groups = type.GetCustomAttributes(typeof(UpdateInGroupAttribute), true);
                if (groups.Length == 0)
                    return false;
                type = ((UpdateInGroupAttribute)groups[0]).GroupType;
                if (type == typeof(TlSimulationGroup))
                    return true;
            }
            return false;
        }

        public static void InstallSystems(World world, params Type[] additional)
        {
            var systems = new List<Type>(Systems());
            foreach (var type in additional)
                if (!systems.Contains(type))
                    systems.Add(type);
            DefaultWorldInitialization.AddSystemsToRootLevelSystemGroups(world, systems);
        }

        public static void Bake(World world, GameObject root, BlobAssetStore blobs, bool includeEntityGuids = false)
        {
            BakeRoots(world, new[] { root }, blobs, includeEntityGuids);
        }

        static void BakeRoots(World world, GameObject[] roots, BlobAssetStore blobs, bool includeEntityGuids)
        {
            var hybrid = typeof(Baker<>).Assembly;
            var utility = hybrid.GetType("Unity.Entities.BakingUtility", true);
            var flags = Enum.Parse(utility.GetNestedType("BakingFlags", BindingFlags.Public | BindingFlags.NonPublic),
                includeEntityGuids ? "AssignName, AddEntityGUID" : "AssignName");
            var settings = Activator.CreateInstance(hybrid.GetType("Unity.Entities.BakingSettings", true), flags, blobs);
            TlTrackRoute.FindsPicksNow = true;
            try
            {
                utility.GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { world, roots, settings });
            }
            finally
            {
                TlTrackRoute.FindsPicksNow = false;
            }
        }
    }
}
#endif
