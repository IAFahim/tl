#pragma warning disable CS0618
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using NUnit.Framework;
using Tl;
using Tl.Gen.Tlb;
using Tl.Unity;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Playback = Tl.Unity.Playback;

namespace PackedRows
{
    [TlState]
    public partial struct Lamp
    {
        public float Light;
        public int Beats;
        public float Rhythm;
    }

    [TlClip("PackedRows/Glow")]
    public struct GlowClip
    {
        public float Amount;
    }

    [TlKind(Combine = KindCombine.Sum)]
    public struct GlowKind
    {
        public static void Combine(ref float total, in float next) => total += next;
        public static void Apply(in float total, ref Lamp lamp) => lamp.Light += total;
    }

    [TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
    public struct BeatKind
    {
        public static void Apply(in int one, ref Lamp lamp)
        {
            lamp.Beats += one;
            lamp.Rhythm = lamp.Rhythm * 0.25f + one;
        }
    }

    public struct Flash
    {
        public int Tick;
    }

    public struct GlowTrack : ITlTrack<GlowClip>
    {
        [Feeds(typeof(GlowKind))]
        public static float Evaluate(in TlFrame<GlowClip> frame) => frame.Clip.Amount;

        [Pulse(typeof(BeatKind), On = ClipEvent.Start)]
        public static int Beat(in TlFrame<GlowClip> frame) => 1;

        public static void OnClipStart(in TlFrame<GlowClip> frame, ref Events<Flash> flashes) => flashes.Raise(new Flash { Tick = frame.Tick });

        public static void OnClipEnd(in TlFrame<GlowClip> frame, ref Events<Flash> flashes) => flashes.Raise(new Flash { Tick = frame.Has(FrameFlags.Interrupted) ? -frame.Tick : 100 + frame.Tick });
    }

    public struct Pushed : IComponentData
    {
        public float Now;
    }

    [TlClip("PackedRows/Push")]
    public struct PushClip
    {
        public float Amount;
    }

    [TlClip("PackedRows/Pull")]
    public struct PullClip
    {
        public float Amount;
    }

    [TlKind]
    public struct PushKind
    {
        public static void Combine(ref float total, in float next) => total += next;
        public static void Apply(in float total, ref Pushed pushed) => pushed.Now = total;
        public static void Idle(ref Pushed pushed) => pushed.Now = 0f;
    }

    public struct PushTrack : ITlTrack<PushClip>
    {
        [Feeds(typeof(PushKind))]
        public static float Evaluate(in TlFrame<PushClip> frame) => frame.Clip.Amount;
    }

    public struct PullTrack : ITlTrack<PullClip>
    {
        [Feeds(typeof(PushKind))]
        public static float Evaluate(in TlFrame<PullClip> frame) => frame.Clip.Amount;
    }

    [TestFixture]
    public unsafe class PackedRowsTests
    {
        const int Rows = 200, Duration = 40, First = 5, FirstEnd = 20, Second = 30;

        static float Amount(int tick) => tick >= First && tick < FirstEnd ? 2.5f : tick >= Second ? 1f : 0f;

        static byte[] Raw<T>(T value) where T : unmanaged
        {
            var bytes = new byte[sizeof(T)];
            fixed (byte* at = bytes) *(T*)at = value;
            return bytes;
        }

        static byte[] Library()
        {
            var names = new List<string> { "gleam", "glow", "halo" };
            var manifest = LibraryBake.Manifest(names, new List<string>(), 60);
            var kinds = LibraryBake.Kinds(new[] { typeof(GlowKind).Assembly });
            var parts = new List<global::Tl.LibraryPart>();
            foreach (var name in names)
            {
                var track = new TypedTrack { Type = typeof(TlNoSettings<GlowClip>) };
                foreach (var (start, end) in new[] { (First, FirstEnd), (Second, Duration) })
                    track.Clips.Add(new TypedClip { Type = typeof(GlowClip), Start = (uint)start, End = (uint)end, Data = Raw(new GlowClip { Amount = Amount(start) }) });
                var tlb = LibraryBake.BakeTyped(new TypedTimeline { Name = name, Duration = Duration, Loops = true, Tracks = { track } }, manifest);
                parts.Add(new global::Tl.LibraryPart { Name = name, Tlb = tlb, Kinds = LibraryBake.KindPayload(name, tlb, kinds) });
            }
            return global::Tl.LibraryAssembler.Assemble(parts, 60, global::Tl.LibrarySettings.Default);
        }

        static IEnumerable<int> Flashes(global::Tl.Playback[] slots)
        {
            foreach (var slot in slots)
            {
                if (slot.Timeline == 0) continue;
                if ((slot.Flags & global::Tl.PlaybackFlags.Stopping) != 0)
                {
                    if (Amount(slot.Tick) != 0f) yield return -slot.Tick;
                    continue;
                }
                if (slot.Tick is First or Second) yield return slot.Tick;
                if (slot.Tick is FirstEnd - 1 or Duration - 1) yield return 100 + slot.Tick;
            }
        }

        [Test]
        public void TheGeneratedSystemPacksItsRowsAndKeepsEveryValue()
        {
            using var library = TlLibrary.FromBytes(Library());
            using var world = new World("TlPackedRows");
            var entities = world.EntityManager;
            library.Publish(entities);
            var tick = world.CreateSystem<TimelineKindTickSystem>();
            var apply = world.CreateSystem(typeof(TlKindSystem<>).MakeGenericType(typeof(GlowKind).Assembly.GetType("Tl.Generated.TlAuto_Tl_Unity_PackedRows_Tests_Jobs", true)));
            var types = new List<ComponentType> { typeof(Playback), typeof(TimelineRequest), typeof(TimelinePlaying), typeof(Lamp) };
            types.AddRange(GlowKindKind.Types);
            types.AddRange(BeatKindKind.Types);
            types.Add(typeof(TimelineEvent<Flash>));
            var rows = new Entity[Rows];
            var light = new float[Rows];
            var beats = new int[Rows];
            for (var e = 0; e < Rows; e++)
            {
                rows[e] = entities.CreateEntity(types.ToArray());
                entities.SetComponentEnabled<TimelinePlaying>(rows[e], false);
                GlowKindKind.Init(entities, rows[e]);
                BeatKindKind.Init(entities, rows[e]);
                for (var k = 0; k <= e % 3; k++)
                    entities.GetBuffer<TimelineRequest>(rows[e]).Add(TimelineRequest.Start(-1, (ushort)(1 + k), (ushort)((e * 7 + k * 11) % Duration)));
            }
            var slots = stackalloc global::Tl.Playback[4];
            int packed = 0, after = 0, moved = 0, cut = 0, both = 0;
            for (var step = 0; step < 3000 && after < 200; step++)
            {
                tick.Update(world.Unmanaged);
                apply.Update(world.Unmanaged);
                entities.CompleteAllTrackedJobs();
                packed = 0;
                var dense = TimelineTicks.Dense(entities);
                for (var e = 0; e < Rows; e++)
                {
                    var raw = entities.GetBuffer<Playback>(rows[e], true);
                    if (raw.Length != 0 && DenseSlots.IsDense((global::Tl.Playback*)raw.GetUnsafeReadOnlyPtr(), raw.Length)) packed++;
                    var count = TimelineTicks.Read(entities, rows[e], slots, 4);
                    Assert.AreEqual(1 + e % 3, count);
                    for (var i = 0; i < count; i++)
                    {
                        Assert.AreEqual(slots[i].Tick, dense.TickAt(raw, i));
                        if (slots[i].Timeline != 0 && (slots[i].Flags & global::Tl.PlaybackFlags.Stopping) == 0) Assert.AreEqual(slots[i].Tick, dense.TickOf(raw, slots[i].Timeline));
                        if (raw[i].Tick != slots[i].Tick) moved++;
                        if (slots[i].Timeline == 0 || (slots[i].Flags & global::Tl.PlaybackFlags.Stopping) != 0) continue;
                        light[e] += Amount(slots[i].Tick);
                        if (step != 0 && slots[i].Tick is First or Second) beats[e]++;
                    }
                    Assert.AreEqual(-1, dense.TickOf(raw, 9));
                    var lamp = entities.GetComponentData<Lamp>(rows[e]);
                    if (step == 0) beats[e] = lamp.Beats;
                    Assert.AreEqual(light[e], lamp.Light, "step " + step + " row " + e);
                    Assert.AreEqual(beats[e], lamp.Beats, "step " + step + " row " + e);
                    if (step == 0) continue;
                    var flashes = new List<int>();
                    foreach (var record in entities.GetBuffer<TimelineEvent<Flash>>(rows[e], true)) flashes.Add(record.Record.Value.Tick);
                    var expected = new List<int>(Flashes(new Span<global::Tl.Playback>(slots, count).ToArray()));
                    CollectionAssert.AreEqual(expected, flashes, "step " + step + " row " + e);
                    foreach (var tickOf in expected) cut += tickOf < 0 ? 1 : 0;
                    if (expected.Count > 1 && expected[0] > 0 && expected[1] < 0) both++;
                }
                if (packed == Rows)
                {
                    if (after++ is 40 or 77 or 78)
                        for (var e = after == 41 ? 2 : after == 78 ? 5 : 11; e < Rows; e += after == 41 ? 6 : 12)
                            entities.GetBuffer<TimelineRequest>(rows[e]).Add(TimelineRequest.Stop(1, 2));
                }
                else Thread.Sleep(1);
            }
            Assert.AreEqual(Rows, packed);
            Assert.Greater(moved, 0);
            Assert.Greater(cut, 0);
            Assert.Greater(both, 0);
        }

        static byte[] Pushes(float pull)
        {
            var names = new List<string> { "alone", "pair" };
            var manifest = LibraryBake.Manifest(names, new List<string>(), 60);
            var kinds = LibraryBake.Kinds(new[] { typeof(PushKind).Assembly });
            var parts = new List<global::Tl.LibraryPart>();
            foreach (var name in names)
            {
                var push = new TypedTrack { Type = typeof(TlNoSettings<PushClip>) };
                push.Clips.Add(new TypedClip { Type = typeof(PushClip), Start = First, End = Duration, Data = Raw(new PushClip { Amount = name == "alone" ? 1e8f : 5f }) });
                var timeline = new TypedTimeline { Name = name, Duration = Duration, Loops = true, Tracks = { push } };
                if (name == "pair" && pull != 0f)
                {
                    var other = new TypedTrack { Type = typeof(TlNoSettings<PullClip>) };
                    other.Clips.Add(new TypedClip { Type = typeof(PullClip), Start = FirstEnd, End = Second, Data = Raw(new PullClip { Amount = pull }) });
                    timeline.Tracks.Add(other);
                }
                var tlb = LibraryBake.BakeTyped(timeline, manifest);
                parts.Add(new global::Tl.LibraryPart { Name = name, Tlb = tlb, Kinds = LibraryBake.KindPayload(name, tlb, kinds) });
            }
            return global::Tl.LibraryAssembler.Assemble(parts, 60, global::Tl.LibrarySettings.Default);
        }

        static void Add(ref float total, float next) => total += next;

        [Test]
        public void AKindThatNamesNoRuleReadsATableUnlessItsSumsWouldRoundAnotherWay([Values(0f, 6f)] float pull)
        {
            using var library = TlLibrary.FromBytes(Pushes(pull));
            using var world = new World("TlPlainKind");
            var entities = world.EntityManager;
            library.Publish(entities);
            var tick = world.CreateSystem<TimelineKindTickSystem>();
            var apply = world.CreateSystem(typeof(TlKindSystem<>).MakeGenericType(typeof(PushKind).Assembly.GetType("Tl.Generated.TlAuto_Tl_Unity_PackedRows_Tests_Jobs", true)));
            var types = new List<ComponentType> { typeof(Playback), typeof(TimelineRequest), typeof(TimelinePlaying), typeof(Pushed) };
            types.AddRange(PushKindKind.Types);
            var rows = new Entity[Rows];
            for (var e = 0; e < Rows; e++)
            {
                rows[e] = entities.CreateEntity(types.ToArray());
                entities.SetComponentEnabled<TimelinePlaying>(rows[e], false);
                PushKindKind.Init(entities, rows[e]);
                for (var k = 0; k < 2; k++)
                    entities.GetBuffer<TimelineRequest>(rows[e]).Add(TimelineRequest.Start(-1, (ushort)(1 + k), (ushort)((e * 7 + k * 2) % Duration)));
            }
            var slots = stackalloc global::Tl.Playback[4];
            int packed = 0, after = 0, idle = 0, joined = 0;
            for (var step = 0; step < 3000 && after < 100; step++)
            {
                tick.Update(world.Unmanaged);
                apply.Update(world.Unmanaged);
                entities.CompleteAllTrackedJobs();
                packed = 0;
                for (var e = 0; e < Rows; e++)
                {
                    var raw = entities.GetBuffer<Playback>(rows[e], true);
                    if (DenseSlots.IsDense((global::Tl.Playback*)raw.GetUnsafeReadOnlyPtr(), raw.Length)) packed++;
                    var total = -0f;
                    var parts = 0;
                    for (int i = 0, count = TimelineTicks.Read(entities, rows[e], slots, 4); i < count; i++)
                    {
                        if (slots[i].Tick < First) continue;
                        Add(ref total, slots[i].Timeline == 1 ? 1e8f : 5f);
                        parts++;
                        if (slots[i].Timeline == 1 || pull == 0f || slots[i].Tick < FirstEnd || slots[i].Tick >= Second) continue;
                        Add(ref total, pull);
                        if (total != 1e8f + (5f + pull)) joined++;
                    }
                    if (parts == 0) idle++;
                    Assert.AreEqual(parts == 0 ? 0f : total, entities.GetComponentData<Pushed>(rows[e]).Now, "step " + step + " row " + e);
                }
                if (packed == Rows) after++;
                else Thread.Sleep(1);
            }
            Assert.AreEqual(Rows, packed);
            Assert.Greater(idle, 0);
            Assert.AreEqual(pull != 0f, joined > 0);
            using var held = entities.CreateEntityQuery(typeof(TimelineLibrary));
            var index = held.GetSingleton<TimelineLibrary>().Kinds;
            Assert.AreEqual(pull == 0f, index.Values[index.KindOf(PushKindKind.Id)].Data != null);
        }
    }

    [TlState]
    public partial struct Blend
    {
        public float Plain;
        public int Both;
        public int Grouped;
        public int Joined;
        public float Own;
        public int Hits;
        public int Idles;
        public float Worn;
        public int Tired;
    }

    [TlClip("PackedRows/Many")]
    public struct ManyClip
    {
        public float Amount;
        public int Count;
        public bool Whole;
    }

    [TlKind]
    public struct PlainKind
    {
        public static void Combine(ref float total, in float next) => total += next;
        public static void Apply(in float total, ref Blend to) => to.Plain = to.Plain * 0.5f + total;
        public static void Idle(ref Blend to) { to.Plain = -1f; to.Idles++; }
    }

    [TlKind(Accepts = KindEntries.Both)]
    public struct BothKind
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int total, ref Blend to) => to.Both = to.Both * 3 + total;
        public static void Idle(ref Blend to) => to.Both += 7;
    }

    [TlKind(Accepts = KindEntries.Both, Group = "PackedRowsGroup")]
    public struct GroupedKind
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int total, ref Blend to) => to.Grouped = to.Grouped * 5 + total;
    }

    [TlKind(Accepts = KindEntries.Both, Group = "PackedRowsGroup")]
    public struct JoinedKind
    {
        public static void Combine(ref int total, in int next) => total = next;
        public static void Apply(in int total, ref Blend to) => to.Joined = to.Joined * 7 + total;
    }

    [TlKind]
    public struct OwnKind
    {
        public static void Combine(ref float total, in float next) => total += next;
        public static void Apply(in float total, ref Blend to) => to.Own += total;
    }

    [TlKind]
    public struct WornKind
    {
        public static void Combine(ref float total, in float next) => total += next;
        public static void Apply(in float total, ref Blend to) => to.Worn = to.Worn * 0.5f + total;
        public static void Idle(ref Blend to) => to.Worn += 0.25f;
    }

    [TlKind(Accepts = KindEntries.Both)]
    public struct TiredKind
    {
        public static void Combine(ref int total, in int next) => total = total * 3 + next;
        public static void Apply(in int total, ref Blend to) => to.Tired = to.Tired * 5 + total;
        public static void Idle(ref Blend to) => to.Tired += 11;
    }

    [TlClip("PackedRows/Ring")]
    public struct RingClip
    {
        public int Count;
    }

    public struct Blow
    {
        public int Count;
        public int Weight;
    }

    [TlKind(Accepts = KindEntries.Pulses)]
    public struct HitKind
    {
        public static void Combine(ref Blow total, in Blow next)
        {
            total.Count += next.Count;
            total.Weight += next.Weight;
        }

        public static void Apply(in Blow total, ref Blend to) => to.Hits = to.Hits * 3 + total.Count * total.Weight;
    }

    public struct Started { public int At; }

    public struct Running { public int At; }

    public struct ManyTrack : ITlTrack<ManyClip>
    {
        [Feeds(typeof(PlainKind))] public static float Plain(in TlFrame<ManyClip> frame) => frame.Clip.Whole ? frame.Clip.Count * 0.25f + frame.WithinClip : frame.Clip.Amount * frame.Progress;
        [Feeds(typeof(GlowKind))] public static float Glow(in TlFrame<ManyClip> frame) => frame.Clip.Count * 1.5f - frame.WithinClip;
        [Feeds(typeof(BothKind))] public static int Both(in TlFrame<ManyClip> frame) => frame.Clip.Count + frame.WithinClip;
        [Pulse(typeof(BothKind), On = ClipEvent.Start)] public static int BothStart(in TlFrame<ManyClip> frame) => 1000 * frame.Clip.Count;
        [Feeds(typeof(GroupedKind))] public static int Grouped(in TlFrame<ManyClip> frame) => frame.Clip.Count;
        [Feeds(typeof(JoinedKind))] public static int Joined(in TlFrame<ManyClip> frame) => frame.Clip.Count + 1;
        [Pulse(typeof(JoinedKind), On = ClipEvent.End)] public static int JoinedEnd(in TlFrame<ManyClip> frame) => 99;
        [Feeds(typeof(OwnKind))] public static float Own(in TlFrame<ManyClip> frame, in Blend blend) => frame.Clip.Amount + blend.Plain * 0.125f;
        [Pulse(typeof(BeatKind), On = ClipEvent.Start)] public static int Beat(in TlFrame<ManyClip> frame) => frame.Direction * (1 + frame.Clip.Count);
        [Pulse(typeof(HitKind), On = ClipEvent.Start)] public static Blow Hit(in TlFrame<ManyClip> frame) => new Blow { Count = 1, Weight = frame.Clip.Count };
        [Pulse(typeof(HitKind), On = ClipEvent.End)] public static Blow HitEnd(in TlFrame<ManyClip> frame) => new Blow { Count = 1, Weight = 100 * frame.Clip.Count };
        public static void OnClipStart(in TlFrame<ManyClip> frame, ref Events<Started> starts) => starts.Raise(new Started { At = frame.Tick });
        public static void OnClipEnd(in TlFrame<ManyClip> frame, ref Events<Started> starts) => starts.Raise(new Started { At = 1000 + frame.Tick + (frame.Has(FrameFlags.Interrupted) ? 5000 : 0) });
        public static void ExecuteActive(in TlFrame<ManyClip> frame, ref Events<Running> runs) => runs.Raise(new Running { At = frame.Tick * 100 + frame.WithinClip });
    }

    public struct RingTrack : ITlTrack<RingClip>
    {
        [Feeds(typeof(GlowKind))] public static float Glow(in TlFrame<RingClip> frame) => frame.Clip.Count;
        [Feeds(typeof(WornKind))] public static float Worn(in TlFrame<RingClip> frame, in Blend blend) => frame.Clip.Count + blend.Idles * 0.125f;
        [Feeds(typeof(TiredKind))] public static int Tired(in TlFrame<RingClip> frame, in Blend blend) => frame.Clip.Count + blend.Both % 7;
        [Pulse(typeof(TiredKind), On = ClipEvent.End)] public static int TiredEnd(in TlFrame<RingClip> frame) => 50 + frame.Clip.Count;
        [Pulse(typeof(BeatKind), On = ClipEvent.Start)] public static int Beat(in TlFrame<RingClip> frame) => frame.Direction * (1 + frame.Clip.Count);
        [Pulse(typeof(HitKind), On = ClipEvent.Start)] public static Blow Hit(in TlFrame<RingClip> frame) => new Blow { Count = 1, Weight = frame.Clip.Count };
        [Pulse(typeof(HitKind), On = ClipEvent.End)] public static Blow HitEnd(in TlFrame<RingClip> frame) => new Blow { Count = 1, Weight = 100 * frame.Clip.Count };
    }

    [DisableAutoCreation]
    public partial struct RandomKindSystem : ISystem
    {
        internal bool Dense;
        EntityQuery _library;
        global::Tl.Generated.TimelineJobs.Fused _jobs;

        public void OnCreate(ref SystemState state)
        {
            _library = state.GetEntityQuery(typeof(TimelineLibrary), typeof(TimelineStep));
            state.RequireForUpdate(_library);
            _jobs.Create(ref state);
        }

        public void OnUpdate(ref SystemState state)
        {
            var library = _library.GetSingleton<TimelineLibrary>();
            _jobs.DenseEnabled = Dense;
            state.Dependency = _jobs.Schedule(ref state, library.View, library.Kinds, _library.GetSingleton<TimelineStep>().Forward, state.Dependency);
        }
    }

    public unsafe class PackedRowsRandomTests
    {
        const int Timelines = 7;
        static readonly int[] s_hits = { HitKindKind.Id, BothKindKind.Id, GroupedKindKind.Id, JoinedKindKind.Id, BeatKindKind.Id, TiredKindKind.Id };

        static byte[] Raw<T>(T value) where T : unmanaged
        {
            var bytes = new byte[sizeof(T)];
            fixed (byte* at = bytes) *(T*)at = value;
            return bytes;
        }

        static byte[] Library(Random random)
        {
            var names = new List<string>();
            for (var n = 0; n < Timelines; n++) names.Add("t" + n);
            var manifest = LibraryBake.Manifest(names, new List<string>(), 60);
            var kinds = LibraryBake.Kinds(new[] { typeof(PlainKind).Assembly });
            var parts = new List<global::Tl.LibraryPart>();
            var whole = random.Next(2) == 0;
            for (var n = 0; n < Timelines; n++)
            {
                var duration = random.Next(3, 60);
                var timeline = new TypedTimeline { Name = names[n], Duration = (uint)duration, Loops = random.Next(3) != 0 };
                if (!timeline.Loops && random.Next(2) == 0) timeline.Hold = true;
                else if (!timeline.Loops && random.Next(2) == 0) timeline.Next = names[random.Next(Timelines)];
                for (var tracks = random.Next(1, 3); tracks > 0; tracks--)
                {
                    var rings = n % 2 == 1;
                    var track = new TypedTrack { Type = rings ? typeof(TlNoSettings<RingClip>) : typeof(TlNoSettings<ManyClip>) };
                    for (var at = random.Next(0, 4); at < duration;)
                    {
                        var end = Math.Min(duration, at + random.Next(1, 20));
                        if (rings) track.Clips.Add(new TypedClip { Type = typeof(RingClip), Start = (uint)at, End = (uint)end, Data = Raw(new RingClip { Count = random.Next(0, 5) }) });
                        else track.Clips.Add(new TypedClip { Type = typeof(ManyClip), Start = (uint)at, End = (uint)end, Data = Raw(new ManyClip { Amount = random.Next(4) == 0 ? 0f : (float)random.NextDouble() * 3f, Count = random.Next(0, 5), Whole = whole }) });
                        at = end + random.Next(0, 9);
                    }
                    if (track.Clips.Count != 0) timeline.Tracks.Add(track);
                }
                var tlb = LibraryBake.BakeTyped(timeline, manifest);
                parts.Add(new global::Tl.LibraryPart { Name = names[n], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[n], tlb, kinds) });
            }
            return global::Tl.LibraryAssembler.Assemble(parts, 60, global::Tl.LibrarySettings.Default);
        }

        sealed class Game : IDisposable
        {
            public readonly World World;
            public EntityManager Entities => World.EntityManager;
            public Entity[] Rows;
            readonly TlLibrary _library;
            readonly SystemHandle _tick, _apply;
            EntityQuery _step;

            public Game(byte[] library, int rows, bool dense)
            {
                World = new World(dense ? "Packed" : "Exact");
                _library = TlLibrary.FromBytes(library);
                _library.Publish(Entities);
                _tick = World.CreateSystem<TimelineKindTickSystem>();
                _apply = World.CreateSystem<RandomKindSystem>();
                World.Unmanaged.GetUnsafeSystemRef<RandomKindSystem>(_apply).Dense = dense;
                _step = Entities.CreateEntityQuery(typeof(TimelineStep));
                Rows = new Entity[rows];
                for (var e = 0; e < rows; e++) Rows[e] = Make(e);
            }

            public Entity Make(int e)
            {
                var types = new List<ComponentType> { typeof(Playback), typeof(TimelineRequest), typeof(TimelinePlaying), typeof(Blend), typeof(Lamp) };
                foreach (var set in new[] { PlainKindKind.Types, GlowKindKind.Types, BothKindKind.Types, GroupedKindKind.Types, JoinedKindKind.Types, OwnKindKind.Types, BeatKindKind.Types, HitKindKind.Types, WornKindKind.Types, TiredKindKind.Types }) types.AddRange(set);
                types.Add(typeof(TimelineEvent<Started>));
                types.Add(typeof(TimelineEvent<Running>));
                var row = Entities.CreateEntity(types.ToArray());
                Entities.SetComponentEnabled<TimelinePlaying>(row, false);
                PlainKindKind.Init(Entities, row);
                GlowKindKind.Init(Entities, row);
                BothKindKind.Init(Entities, row);
                GroupedKindKind.Init(Entities, row);
                JoinedKindKind.Init(Entities, row);
                OwnKindKind.Init(Entities, row);
                BeatKindKind.Init(Entities, row);
                HitKindKind.Init(Entities, row);
                WornKindKind.Init(Entities, row);
                TiredKindKind.Init(Entities, row);
                return row;
            }

            public void Hit(int e, int amount, int kind)
            {
                var sender = Entities.GetComponentData<TimelineKindTick>(_tick).BeginPulses(1);
                var writer = sender.Writer;
                writer.Begin(0);
                if (kind == HitKindKind.Id) new global::Tl.Unity.KindPulses<Blow>(writer, kind).To(Rows[e], new Blow { Count = 1, Weight = amount });
                else new global::Tl.Unity.KindPulses<int>(writer, kind).To(Rows[e], amount);
                writer.End();
            }

            public void Step(bool forward, bool apply = true)
            {
                _step.SetSingleton(new TimelineStep { Forward = forward });
                _tick.Update(World.Unmanaged);
                if (apply) _apply.Update(World.Unmanaged);
                Entities.CompleteAllTrackedJobs();
            }

            public int Packed()
            {
                var packed = 0;
                foreach (var row in Rows)
                {
                    var raw = Entities.GetBuffer<Playback>(row, true);
                    if (raw.Length != 0 && DenseSlots.IsDense((global::Tl.Playback*)raw.GetUnsafeReadOnlyPtr(), raw.Length)) packed++;
                }
                return packed;
            }

            char On<T>(int e) where T : unmanaged, IEnableableComponent => Entities.IsComponentEnabled<T>(Rows[e]) ? '1' : '0';

            public string Text(int e)
            {
                var text = new StringBuilder();
                var b = Entities.GetComponentData<Blend>(Rows[e]);
                var lamp = Entities.GetComponentData<Lamp>(Rows[e]);
                text.Append(BitConverter.SingleToInt32Bits(b.Plain)).Append(' ').Append(BitConverter.SingleToInt32Bits(lamp.Light)).Append(' ').Append(b.Both).Append(' ').Append(b.Grouped).Append(' ').Append(b.Joined).Append(' ')
                    .Append(BitConverter.SingleToInt32Bits(b.Own)).Append(' ').Append(BitConverter.SingleToInt32Bits(lamp.Rhythm)).Append(' ').Append(b.Hits).Append(' ').Append(b.Idles).Append(" starts");
                foreach (var s in Entities.GetBuffer<TimelineEvent<Started>>(Rows[e], true)) text.Append(' ').Append(s.Record.Value.At).Append('/').Append(s.Record.Slot);
                text.Append(" runs");
                foreach (var s in Entities.GetBuffer<TimelineEvent<Running>>(Rows[e], true)) text.Append(' ').Append(s.Record.Value.At).Append('/').Append(s.Record.Slot);
                var slots = stackalloc global::Tl.Playback[64];
                var count = TimelineTicks.Read(Entities, Rows[e], slots, 64);
                text.Append(" active ").Append(On<GlowKindActive>(e)).Append(On<PlainKindActive>(e)).Append(On<BothKindActive>(e)).Append(On<GroupedKindActive>(e)).Append(On<JoinedKindActive>(e)).Append(On<OwnKindActive>(e)).Append(On<HitKindActive>(e)).Append(On<WornKindActive>(e)).Append(On<TiredKindActive>(e)).Append(' ').Append(BitConverter.SingleToInt32Bits(b.Worn)).Append(' ').Append(b.Tired);
                text.Append(" slots");
                for (var i = 0; i < count; i++) text.Append(' ').Append(slots[i].Timeline).Append('@').Append(slots[i].Tick).Append(':').Append(slots[i].Flags).Append('x').Append(slots[i].Rate).Append('+').Append(slots[i].Phase);
                return text.ToString();
            }

            public void Dispose()
            {
                World.Dispose();
                _library.Dispose();
            }
        }

        static TimelineRequest Ask(Random random)
        {
            var timeline = (ushort)random.Next(1, Timelines + 1);
            return random.Next(12) switch
            {
                0 or 1 or 2 or 3 => TimelineRequest.Start(-1, timeline, (ushort)random.Next(0, 4)),
                4 or 5 => TimelineRequest.Stop(-1, timeline),
                6 => TimelineRequest.Pause(-1, timeline),
                7 => TimelineRequest.Resume(-1, timeline),
                8 => TimelineRequest.Seek(-1, timeline, (ushort)random.Next(0, 60)),
                9 => TimelineRequest.Reverse(-1, timeline, random.Next(2) == 0),
                10 => TimelineRequest.SetSpeed(-1, timeline, (ushort)(random.Next(4) switch { 0 => 8, 1 => 32, _ => 16 })),
                _ => random.Next(6) == 0 ? TimelineRequest.StopAll(-1) : TimelineRequest.Start(-1, timeline),
            };
        }

        [Test]
        public void AHitThatWaitedForASkippedConsumerStaysItsOwnBatch([Values(BothKindKind.Id, GroupedKindKind.Id, JoinedKindKind.Id)] int kind, [Values(false, true)] bool again)
        {
            var names = new List<string> { "t0" };
            var manifest = LibraryBake.Manifest(names, new List<string>(), 60);
            var kinds = LibraryBake.Kinds(new[] { typeof(PlainKind).Assembly });
            var timeline = new TypedTimeline { Name = "t0", Duration = 200, Loops = true };
            var track = new TypedTrack { Type = typeof(TlNoSettings<ManyClip>) };
            track.Clips.Add(new TypedClip { Type = typeof(ManyClip), Start = 0, End = 190, Data = Raw(new ManyClip { Amount = 1f, Count = 2, Whole = true }) });
            timeline.Tracks.Add(track);
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            var bytes = global::Tl.LibraryAssembler.Assemble(new List<global::Tl.LibraryPart> { new global::Tl.LibraryPart { Name = "t0", Tlb = tlb, Kinds = LibraryBake.KindPayload("t0", tlb, kinds) } }, 60, global::Tl.LibrarySettings.Default);
            using var dense = new Game(bytes, 3, true);
            using var exact = new Game(bytes, 3, false);
            foreach (var game in new[] { dense, exact })
                for (var e = 0; e < 3; e++) game.Entities.GetBuffer<TimelineRequest>(game.Rows[e]).Add(TimelineRequest.Start(-1, 1));
            for (var step = 0; step < 120; step++)
            {
                if (step == 60) { Assert.AreEqual(3, dense.Packed()); dense.Hit(1, 5, kind); exact.Hit(1, 5, kind); }
                if (step == 61 && again) { dense.Hit(2, 1, BothKindKind.Id); exact.Hit(2, 1, BothKindKind.Id); }
                dense.Step(true, step != 60);
                exact.Step(true, step != 60);
                if (step < 20) Thread.Sleep(2);
                for (var e = 0; e < 3; e++) Assert.AreEqual(exact.Text(e), dense.Text(e), "step " + step + " row " + e);
            }
        }

        [Test]
        public void RandomGamesEndTheSameWithPackedAndExactRows([Range(1, 24)] int seed)
        {
            var random = new Random(seed);
            var bytes = Library(random);
            var rows = random.Next(2) == 0 ? random.Next(1, 12) : random.Next(60, 180);
            using var dense = new Game(bytes, rows, true);
            using var exact = new Game(bytes, rows, false);
            var forward = true;
            var hits = random.Next(3) switch { 0 => 0, 1 => 1, _ => 8 };
            long packed = 0;
            for (var step = 0; step < 400; step++)
            {
                if (random.Next(8) < hits)
                {
                    var e = random.Next(rows);
                    var amount = random.Next(1, 9);
                    var kind = s_hits[random.Next(s_hits.Length)];
                    dense.Hit(e, amount, kind);
                    exact.Hit(e, amount, kind);
                }
                var busy = step < 5 || step % 60 < 12;
                for (var asks = busy ? random.Next(0, rows / 4 + 2) : random.Next(8) == 0 ? 1 : 0; asks > 0; asks--)
                {
                    var e = random.Next(rows);
                    var ask = Ask(random);
                    dense.Entities.GetBuffer<TimelineRequest>(dense.Rows[e]).Add(ask);
                    exact.Entities.GetBuffer<TimelineRequest>(exact.Rows[e]).Add(ask);
                }
                if (random.Next(40) == 0)
                {
                    var e = random.Next(rows);
                    var on = random.Next(2) == 0;
                    foreach (var game in new[] { dense, exact })
                    {
                        game.Entities.SetComponentEnabled<PlainKindEnabled>(game.Rows[e], on);
                        game.Entities.SetComponentEnabled<HitKindEnabled>(game.Rows[e], on);
                        game.Entities.SetComponentEnabled<BothKindEnabled>(game.Rows[e], on);
                        game.Entities.SetComponentEnabled<TiredKindEnabled>(game.Rows[e], on);
                    }
                }
                if (random.Next(90) == 0)
                {
                    var e = random.Next(rows);
                    foreach (var game in new[] { dense, exact })
                    {
                        game.Entities.DestroyEntity(game.Rows[e]);
                        game.Rows[e] = game.Make(e);
                    }
                }
                if (random.Next(50) == 0) forward = !forward;
                var apply = seed % 2 == 0 || random.Next(6) != 0;
                dense.Step(forward, apply);
                exact.Step(forward, apply);
                if (step < 20) Thread.Sleep(2);
                packed += dense.Packed();
                for (var e = 0; e < rows; e++) Assert.AreEqual(exact.Text(e), dense.Text(e), "seed " + seed + " step " + step + " row " + e + (forward ? " forward" : " backward"));
            }
            Assert.Greater(packed, 0, "seed " + seed + " packed no row");
        }
    }
}
