#pragma warning disable CS0618
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using NUnit.Framework;
using Tl;
using Tl.Derived;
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
    }

    public struct Drum : IComponentData
    {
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
        public static void Apply(in int one, ref Drum drum)
        {
            drum.Beats += one;
            drum.Rhythm = drum.Rhythm * 0.25f + one;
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
            var types = new List<ComponentType> { typeof(Playback), typeof(TimelineRequest), typeof(TimelinePlaying), typeof(Lamp), typeof(Drum) };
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
                    if (step == 0) beats[e] = entities.GetComponentData<Drum>(rows[e]).Beats;
                    Assert.AreEqual(light[e], lamp.Light, "step " + step + " row " + e);
                    Assert.AreEqual(beats[e], entities.GetComponentData<Drum>(rows[e]).Beats, "step " + step + " row " + e);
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

    [TlKind(Accepts = KindEntries.Both)]
    public struct TiredKind
    {
        public static void Combine(ref int total, in int next) => total = total * 3 + next;
        public static void Apply(in int total, ref Blend to) => to.Tired = to.Tired * 5 + total + to.Hits % 3;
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

    public struct Shine : IComponentData
    {
        public int Level;
        public bool On;
    }

    public struct Glare : IComponentData
    {
        public int A, B, C, D, E, F, G, H, I, J;
    }

    public struct Tint : IComponentData
    {
        public int Of;
    }

    public struct Gleam : IComponentData
    {
        public int Seen;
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
        [Feeds(typeof(While<Shine>))] public static Shine Shines(in TlFrame<ManyClip> frame) => new Shine { Level = frame.Clip.Count * 256 + frame.Tick, On = frame.Clip.Whole };
        [Feeds(typeof(While<Glare>))] public static Glare Glares(in TlFrame<ManyClip> frame) => new Glare { A = 1 + frame.Tick, J = frame.WithinClip };
        [Feeds(typeof(While<Gleam>))] public static Gleam Gleams(in TlFrame<ManyClip> frame, in Tint tint) => new Gleam { Seen = tint.Of * 128 + frame.Tick };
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
        [Feeds(typeof(While<Shine>))] public static Shine Shines(in TlFrame<RingClip> frame) => new Shine { Level = frame.Clip.Count * 256 + frame.Tick, On = true };
        [Feeds(typeof(While<Glare>))] public static Glare Glares(in TlFrame<RingClip> frame) => new Glare { A = 1 + frame.Tick, J = frame.WithinClip };
        [Feeds(typeof(While<Gleam>))] public static Gleam Gleams(in TlFrame<RingClip> frame, in Tint tint) => new Gleam { Seen = tint.Of * 128 + frame.Tick };
        [Feeds(typeof(TiredKind))] public static int Tired(in TlFrame<RingClip> frame, in Blend blend) => frame.Clip.Count + blend.Hits % 7;
        [Pulse(typeof(TiredKind), On = ClipEvent.End)] public static int TiredEnd(in TlFrame<RingClip> frame) => 50 + frame.Clip.Count;
        [Pulse(typeof(BeatKind), On = ClipEvent.Start)] public static int Beat(in TlFrame<RingClip> frame) => frame.Direction * (1 + frame.Clip.Count);
        [Pulse(typeof(HitKind), On = ClipEvent.Start)] public static Blow Hit(in TlFrame<RingClip> frame) => new Blow { Count = 1, Weight = frame.Clip.Count };
        [Pulse(typeof(HitKind), On = ClipEvent.End)] public static Blow HitEnd(in TlFrame<RingClip> frame) => new Blow { Count = 1, Weight = 100 * frame.Clip.Count };
    }

    public struct MixedRateSetterClip { public int Bits; }

    public struct MixedRateSetterMark { public int Amount; }

    [TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
    public struct MixedRateMarkKind
    {
        public static void Apply(in int amount, ref Drum drum) => drum.Beats += amount;
    }

    public struct MixedRateSetterTrack : ITlTrack<MixedRateSetterClip>
    {
        [Feeds(typeof(While<Shine>))]
        public static Shine Set(in TlFrame<MixedRateSetterClip> frame) => new Shine { Level = frame.Clip.Bits, On = true };
    }

    public struct MixedRateSetterMarkTrack : IMarker<MixedRateSetterMark>
    {
        [Pulse(typeof(MixedRateMarkKind), On = ClipEvent.Marker)]
        public static int Beat(in MarkerFrame<MixedRateSetterMark> frame) => frame.Direction * frame.Marker.Amount;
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

        static TypedTrack SetterTrack(uint start, uint end, int bits)
        {
            var track = new TypedTrack { Type = typeof(TlNoSettings<MixedRateSetterClip>), Data = new byte[1] };
            track.Clips.Add(new TypedClip { Type = typeof(MixedRateSetterClip), Start = start, End = end, Data = Raw(new MixedRateSetterClip { Bits = bits }) });
            return track;
        }

        [TestCase(false, 0, 0)]
        [TestCase(false, 0, 1)]
        [TestCase(false, 1, 0)]
        [TestCase(false, 1, 1)]
        [TestCase(false, 2, 0)]
        [TestCase(false, 2, 1)]
        [TestCase(false, 2, 2)]
        [TestCase(true, 0, 0)]
        [TestCase(true, 0, 1)]
        [TestCase(true, 1, 0)]
        [TestCase(true, 1, 1)]
        [TestCase(true, 2, 0)]
        [TestCase(true, 2, 1)]
        [TestCase(true, 2, 2)]
        public void TerminalRefreshFollowsOnlyItsOwnContributors(bool dense, int links, int setter)
        {
            var names = new List<string> { "fast", "slow" };
            if (links > 0) names.Add("third");
            if (links > 1) names.Add("zlast");
            var manifest = LibraryBake.Manifest(names, new List<string>(), 60);
            var kinds = LibraryBake.Kinds(new[] { typeof(BeatKind).Assembly });
            var parts = new List<global::Tl.LibraryPart>();
            for (var i = 0; i < names.Count; i++)
            {
                var duration = i == 0 ? 2u : i == 1 ? 24u : 1u;
                var line = new TypedTimeline { Name = names[i], Duration = duration };
                if (i == 0 && links > 0) line.Next = names[2];
                if (i == 2 && links > 1) line.Next = names[3];
                if (i == 1) line.Tracks.Add(SetterTrack(0, duration, 2));
                else
                {
                    var glow = new TypedTrack { Type = typeof(TlNoSettings<GlowClip>), Data = new byte[1] };
                    glow.Clips.Add(new TypedClip { Type = typeof(GlowClip), Start = 0, End = duration, Data = Raw(new GlowClip { Amount = 1 }) });
                    line.Tracks.Add(glow);
                    if (i == 0 && setter == 1 || i == 2 && setter == 2) line.Tracks.Add(SetterTrack(0, duration, 1));
                }
                var tlb = LibraryBake.BakeTyped(line, manifest);
                parts.Add(new global::Tl.LibraryPart { Name = line.Name, Tlb = tlb, Kinds = LibraryBake.KindPayload(line.Name, tlb, kinds), Next = (ushort)global::Tl.LibraryAssembler.NextOf(tlb) });
            }
            using var game = new Game(global::Tl.LibraryAssembler.Assemble(parts, 60, global::Tl.LibrarySettings.Default), dense ? 130 : 1, dense);
            StartMixedRate(game);
            game.Ask(0, TimelineRequest.SetSpeed(-1, 2, 4));
            game.Step(true);
            Assert.AreEqual(1, MixedRateTick(game, 1));
            Assert.AreEqual(0, MixedRateTick(game, 2));
            Assert.AreEqual(setter == 1 ? 3 : 2, game.Shown(0).Item1);
            game.Entities.SetComponentData(game.Rows[0], new Shine { Level = 99 });
            game.Ask(0, TimelineRequest.SetSpeed(-1, 1, (ushort)(dense ? 255 : (links + 1) * 16)));
            game.Step(true, false);
            if (dense)
            {
                var reader = new TimelineSnapshotter();
                var image = TimelineSnapshot.Create();
                try
                {
                    Assert.IsTrue(reader.Capture(game.Entities, ref image));
                    var version = (ushort*)((byte*)image.Data.GetUnsafePtr() + 4);
                    Assert.AreEqual(0x8008, *version);
                    game.Entities.SetComponentData(game.Rows[0], new Shine { Level = 777 });
                    *version = 8;
                    Assert.IsFalse(reader.Restore(game.Entities, in image));
                    Assert.AreEqual(777, game.Shown(0).Item1);
                    *version = 0x8008;
                    Assert.IsTrue(reader.Restore(game.Entities, in image));
                    Assert.AreEqual(99, game.Shown(0).Item1);
                }
                finally { image.Dispose(); reader.Dispose(); }
            }
            Assert.AreEqual(8, sizeof(global::Tl.KindCrossing));
            var copies = game.Entities.GetBuffer<PlaybackCrossing>(game.Rows[0], true);
            Assert.AreEqual(links + 1, copies.Length);
            for (var i = 0; i <= links; i++)
            {
                Assert.AreEqual(0, copies[i].Value.Slot);
                Assert.AreEqual(i, copies[i].Value.Substep);
                Assert.AreEqual(i == links ? 0 : i + 3, copies[i].Value.Timeline);
                Assert.AreEqual(i == links ? 1 : 0, copies[i].Value.Tick);
            }
            Assert.AreEqual(default(global::Tl.Playback), copies[links].Value.AsPlayback());
            game.Consume();
            Assert.AreEqual(0, MixedRateTick(game, 2));
            Assert.AreEqual(2f + links, game.Entities.GetComponentData<Lamp>(game.Rows[0]).Light);
            var shown = game.Shown(0);
            Assert.AreEqual(setter == 0 ? (99, false) : (2, true), (shown.Item1, shown.Item2));
        }

        [Test]
        public void LiveSamplesKeepTheirTickAndRejectAnOriginFlagWithoutADeparture()
        {
            using var game = new Game(MixedRateLibrary(false), 1, false);
            StartMixedRate(game);
            game.Ask(0, TimelineRequest.SetSpeed(-1, 1, 32));
            game.Step(true, false);
            var manager = game.Entities;
            var row = game.Rows[0];
            var reader = new TimelineSnapshotter();
            var saved = TimelineSnapshot.Create();
            var probe = TimelineSnapshot.Create();
            var before = TimelineSnapshot.Create();
            var after = TimelineSnapshot.Create();
            try
            {
                var samples = manager.GetBuffer<PlaybackCrossing>(row);
                Assert.AreEqual(2, samples.Length);
                Assert.AreEqual(1, samples[0].Value.Tick);
                Assert.AreEqual(2, samples[1].Value.Tick);
                Assert.AreEqual(2, samples[1].Value.AsPlayback().Tick);
                Assert.IsTrue(reader.Capture(manager, ref saved));
                var version = (ushort*)((byte*)saved.Data.GetUnsafePtr() + 4);
                Assert.AreEqual(8, *version);
                manager.SetComponentData(row, new Shine { Level = 777 });
                *version = 0x8008;
                Assert.IsFalse(reader.Restore(manager, in saved));
                Assert.AreEqual(777, game.Shown(0).Item1);
                *version = 8;
                Assert.IsTrue(reader.Restore(manager, in saved));

                // Two otherwise identical saves locate the source word without assuming
                // a particular chunk layout, buffer order or size of the snapshot header.
                samples = manager.GetBuffer<PlaybackCrossing>(row);
                var last = samples[1];
                last.Value.Timeline = 0;
                last.Value.Tick = 1;
                samples[1] = last;
                Assert.IsTrue(reader.Capture(manager, ref saved));
                last.Value.Tick = 2;
                samples = manager.GetBuffer<PlaybackCrossing>(row);
                samples[1] = last;
                Assert.IsTrue(reader.Capture(manager, ref probe));
                Assert.AreEqual(saved.Length, probe.Length);
                int offset = -1;
                for (var i = 0; i < saved.Length; i++)
                    if (saved.Data[i] != probe.Data[i])
                    {
                        Assert.AreEqual(-1, offset);
                        offset = i;
                    }
                Assert.Greater(offset, 4);
                version = (ushort*)((byte*)saved.Data.GetUnsafePtr() + 4);
                Assert.AreEqual(0x8008, *version);
                manager.SetComponentData(row, new Shine { Level = 777 });
                Assert.IsTrue(reader.Capture(manager, ref before));
                saved.Data[offset] = 0;
                Assert.IsFalse(reader.Restore(manager, in saved));
                *version = 8;
                Assert.IsFalse(reader.Restore(manager, in saved));
                *version = 0x8008;
                saved.Data[offset] = 3;
                Assert.IsFalse(reader.Restore(manager, in saved));
                Assert.IsTrue(reader.Capture(manager, ref after));
                Assert.AreEqual(before.Length, after.Length);
                for (var i = 0; i < before.Length; i++)
                    if (before.Data[i] != after.Data[i]) Assert.Fail("Rejected image changed byte " + i);
                saved.Data[offset] = 1;
                Assert.IsTrue(reader.Restore(manager, in saved));
            }
            finally { saved.Dispose(); probe.Dispose(); before.Dispose(); after.Dispose(); reader.Dispose(); }
        }

        static byte[] MixedRateLibrary(bool changing)
        {
            var manifest = LibraryBake.Manifest(new List<string> { "fast", "slow" }, new List<string>(), 60);
            var kinds = LibraryBake.Kinds(new[] { typeof(BeatKind).Assembly });
            var fast = new TypedTimeline { Name = "fast", Duration = 24, Tracks = { SetterTrack(0, 24, 1) } };
            var slow = new TypedTimeline { Name = "slow", Duration = 24, Tracks = { SetterTrack(0, changing ? 2u : 24u, 2) } };
            if (changing) slow.Tracks.Add(SetterTrack(2, 3, 4));
            slow.Markers.Add(new TypedMarker { Type = typeof(MixedRateSetterMark), Tick = 2, Data = Raw(new MixedRateSetterMark { Amount = 7 }) });
            var parts = new List<global::Tl.LibraryPart>();
            foreach (var line in new[] { fast, slow })
            {
                var tlb = LibraryBake.BakeTyped(line, manifest);
                parts.Add(new global::Tl.LibraryPart { Name = line.Name, Tlb = tlb, Kinds = LibraryBake.KindPayload(line.Name, tlb, kinds) });
            }
            return global::Tl.LibraryAssembler.Assemble(parts, 60, global::Tl.LibrarySettings.Default);
        }

        static void StartMixedRate(Game game)
        {
            for (var row = 0; row < game.Rows.Length; row++)
            {
                game.Ask(row, TimelineRequest.Start(-1, 1));
                game.Ask(row, TimelineRequest.Start(-1, 2));
            }
            game.Step(true);
        }

        static int MixedRateTick(Game game, ushort timeline)
            => TimelineTicks.Dense(game.Entities).TickOf(game.Entities.GetBuffer<Playback>(game.Rows[0], true), timeline);

        [TestCase(false)]
        [TestCase(true)]
        public void MixedRateSettersKeepBothBitsForwardAndBackward(bool dense)
        {
            using var game = new Game(MixedRateLibrary(false), 130, dense);
            StartMixedRate(game);
            Assert.AreEqual(3, game.Shown(0).Item1);
            game.Ask(0, TimelineRequest.SetSpeed(-1, 2, 8));
            var forwardBits = new int[12];
            var backBits = new int[11];
            var packed = false;
            for (var i = 0; i < forwardBits.Length; i++)
            {
                if (dense) StepWithPackedTables(game, true);
                else game.Step(true);
                packed |= game.Packed() != 0;
                forwardBits[i] = game.Shown(0).Item1;
                Assert.AreEqual(3, game.Shown(1).Item1);
            }
            Assert.AreEqual(7, game.Entities.GetComponentData<Drum>(game.Rows[0]).Beats);
            for (var i = 0; i < backBits.Length; i++)
            {
                game.Step(false);
                packed |= game.Packed() != 0;
                backBits[i] = game.Shown(0).Item1;
                Assert.AreEqual(3, game.Shown(1).Item1);
            }
            Assert.AreEqual(0, game.Entities.GetComponentData<Drum>(game.Rows[0]).Beats);
            CollectionAssert.AreEqual(new[] { 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3 }, forwardBits);
            CollectionAssert.AreEqual(new[] { 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3 }, backBits);
            Assert.AreEqual(dense, packed);
        }

        [TestCase(false, 24, 16, false)]
        [TestCase(true, 24, 16, false)]
        [TestCase(false, 40, 24, false)]
        [TestCase(true, 40, 24, false)]
        [TestCase(false, 24, 24, true)]
        [TestCase(true, 24, 24, true)]
        [TestCase(false, 4, 4, true)]
        [TestCase(true, 8, 8, true)]
        [TestCase(true, 12, 12, true)]
        public void MixedRateSettersKeepBothBitsAcrossSubsteps(bool dense, int fastRate, int slowRate, bool stagger)
        {
            using var game = new Game(MixedRateLibrary(false), 130, dense);
            StartMixedRate(game);
            game.Ask(0, TimelineRequest.SetSpeed(-1, 1, checked((ushort)fastRate)));
            if (stagger) game.Step(true);
            game.Ask(0, TimelineRequest.SetSpeed(-1, 2, checked((ushort)slowRate)));
            for (var i = 0; i < 8; i++)
            {
                game.Step(true);
                Assert.AreEqual(3, game.Shown(0).Item1);
            }
            for (var i = 0; i < 7; i++)
            {
                game.Step(false);
                Assert.AreEqual(3, game.Shown(0).Item1);
            }
        }

        [TestCase(false, 1, 24)]
        [TestCase(true, 1, 24)]
        [TestCase(false, 2, 24)]
        [TestCase(true, 2, 24)]
        [TestCase(false, 1, 1)]
        [TestCase(true, 1, 1)]
        [TestCase(false, 9, 9, 8, 1)]
        [TestCase(true, 9, 9, 8, 1)]
        public void ASetterWhoseClipEndedLeavesWhileTheOtherPlaybackStands(bool dense, int end, int duration, int seek = 0, int speed = 8)
        {
            var manifest = LibraryBake.Manifest(new List<string> { "fast", "slow" }, new List<string>(), 60);
            var kinds = LibraryBake.Kinds(new[] { typeof(BeatKind).Assembly });
            var parts = new List<global::Tl.LibraryPart>();
            foreach (var line in new[] { new TypedTimeline { Name = "fast", Duration = (uint)duration, Tracks = { SetterTrack(0, (uint)end, 1) } }, new TypedTimeline { Name = "slow", Duration = 24, Tracks = { SetterTrack(0, 24, 2) } } })
            {
                var tlb = LibraryBake.BakeTyped(line, manifest);
                parts.Add(new global::Tl.LibraryPart { Name = line.Name, Tlb = tlb, Kinds = LibraryBake.KindPayload(line.Name, tlb, kinds) });
            }
            using var game = new Game(global::Tl.LibraryAssembler.Assemble(parts, 60, global::Tl.LibrarySettings.Default), 130, dense);
            StartMixedRate(game);
            var seen = new List<int> { game.Shown(0).Item1 };
            game.Ask(0, TimelineRequest.SetSpeed(-1, 2, (ushort)speed));
            if (seek != 0) game.Ask(0, TimelineRequest.Seek(-1, 1, (ushort)seek));
            for (var i = 0; i < 6; i++)
            {
                game.Step(true);
                seen.Add(game.Shown(0).Item1);
            }
            CollectionAssert.AreEqual(end == 1 ? new[] { 3, 2, 2, 2, 2, 2, 2 } : new[] { 3, 3, 2, 2, 2, 2, 2 }, seen);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MixedRateSettersUseTheCurrentSpanAcrossPauseAndRateChanges(bool dense)
        {
            using var game = new Game(MixedRateLibrary(true), 130, dense);
            StartMixedRate(game);
            void Check(int tick, int bits, int marks)
                => Assert.AreEqual((tick, bits, marks), (MixedRateTick(game, 2), game.Shown(0).Item1, game.Entities.GetComponentData<Drum>(game.Rows[0]).Beats));

            game.Ask(0, TimelineRequest.SetSpeed(-1, 2, 8));
            game.Step(true);
            Check(0, 3, 0);
            game.Step(true);
            Check(1, 3, 0);
            game.Ask(0, TimelineRequest.Pause(-1, 1));
            game.Ask(0, TimelineRequest.Pause(-1, 2));
            var beforePause = MixedRateTick(game, 1);
            game.Step(true);
            Check(1, 3, 0);
            game.Step(true);
            Check(1, 3, 0);
            Assert.AreEqual(beforePause, MixedRateTick(game, 1));
            game.Ask(0, TimelineRequest.Resume(-1, 1));
            game.Ask(0, TimelineRequest.Resume(-1, 2));
            game.Ask(0, TimelineRequest.SetSpeed(-1, 2, 16));
            game.Step(true);
            Check(2, 5, 7);
            game.Ask(0, TimelineRequest.SetSpeed(-1, 2, 8));
            game.Step(true);
            Check(2, 5, 7);
            game.Step(true);
            Check(3, 1, 7);
            game.Step(true);
            Check(3, 1, 7);
        }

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

            public Game(byte[] library, int rows, bool dense, bool keeps = false)
            {
                World = new World(dense ? "Packed" : "Exact");
                _library = TlLibrary.FromBytes(library);
                _library.Publish(Entities);
                _tick = World.CreateSystem<TimelineKindTickSystem>();
                _apply = World.CreateSystem<RandomKindSystem>();
                World.Unmanaged.GetUnsafeSystemRef<RandomKindSystem>(_apply).Dense = dense;
                _step = Entities.CreateEntityQuery(typeof(TimelineStep));
                if (keeps) Entities.CreateEntity(typeof(TlKeepHandovers));
                Rows = new Entity[rows];
                for (var e = 0; e < rows; e++) Rows[e] = Make(e);
            }

            public Entity Make(int e)
            {
                var types = new List<ComponentType> { typeof(Playback), typeof(TimelineRequest), typeof(TimelinePlaying), typeof(PlaybackSideState), typeof(Blend), typeof(Lamp), typeof(Drum), typeof(Shine), typeof(Glare), typeof(Gleam), typeof(Tint) };
                foreach (var set in new[] { PlainKindKind.Types, GlowKindKind.Types, BothKindKind.Types, GroupedKindKind.Types, JoinedKindKind.Types, OwnKindKind.Types, BeatKindKind.Types, HitKindKind.Types, TiredKindKind.Types, While_PackedRows_ShineKind.Types, While_PackedRows_GlareKind.Types, While_PackedRows_GleamKind.Types, MixedRateMarkKindKind.Types }) types.AddRange(set);
                types.Add(typeof(TimelineEvent<Started>));
                types.Add(typeof(TimelineEvent<Running>));
                var row = Entities.CreateEntity(types.ToArray());
                Entities.SetComponentEnabled<TimelinePlaying>(row, false);
                Entities.SetComponentData(row, new Tint { Of = 3 });
                PlainKindKind.Init(Entities, row);
                GlowKindKind.Init(Entities, row);
                BothKindKind.Init(Entities, row);
                GroupedKindKind.Init(Entities, row);
                JoinedKindKind.Init(Entities, row);
                OwnKindKind.Init(Entities, row);
                BeatKindKind.Init(Entities, row);
                HitKindKind.Init(Entities, row);
                TiredKindKind.Init(Entities, row);
                While_PackedRows_ShineKind.Init(Entities, row);
                While_PackedRows_GlareKind.Init(Entities, row);
                While_PackedRows_GleamKind.Init(Entities, row);
                MixedRateMarkKindKind.Init(Entities, row);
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

            public void Consume()
            {
                _apply.Update(World.Unmanaged);
                Entities.CompleteAllTrackedJobs();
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

            public (int, bool, int, int, int) Shown(int e)
            {
                var shine = Entities.GetComponentData<Shine>(Rows[e]);
                var glare = Entities.GetComponentData<Glare>(Rows[e]);
                return (shine.Level, shine.On, glare.A, glare.J, Entities.GetComponentData<Gleam>(Rows[e]).Seen);
            }

            public ushort Playing(int e)
            {
                var slots = stackalloc global::Tl.Playback[64];
                return TimelineTicks.Read(Entities, Rows[e], slots, 64) == 0 ? (ushort)0 : slots->Timeline;
            }

            public void Ask(int e, TimelineRequest request) => Entities.GetBuffer<TimelineRequest>(Rows[e]).Add(request);

            public string Text(int e, bool applied)
            {
                var text = new StringBuilder();
                var b = Entities.GetComponentData<Blend>(Rows[e]);
                var lamp = Entities.GetComponentData<Lamp>(Rows[e]);
                text.Append(BitConverter.SingleToInt32Bits(b.Plain)).Append(' ').Append(BitConverter.SingleToInt32Bits(lamp.Light)).Append(' ').Append(b.Both).Append(' ').Append(b.Grouped).Append(' ').Append(b.Joined).Append(' ')
                    .Append(BitConverter.SingleToInt32Bits(b.Own)).Append(' ').Append(BitConverter.SingleToInt32Bits(Entities.GetComponentData<Drum>(Rows[e]).Rhythm)).Append(' ').Append(b.Hits).Append(' ').Append(b.Idles).Append(" starts");
                foreach (var s in Entities.GetBuffer<TimelineEvent<Started>>(Rows[e], true)) text.Append(' ').Append(s.Record.Value.At).Append('/').Append(s.Record.Slot);
                text.Append(" runs");
                foreach (var s in Entities.GetBuffer<TimelineEvent<Running>>(Rows[e], true)) text.Append(' ').Append(s.Record.Value.At).Append('/').Append(s.Record.Slot);
                var slots = stackalloc global::Tl.Playback[64];
                var count = TimelineTicks.Read(Entities, Rows[e], slots, 64);
                text.Append(" active ").Append(On<GlowKindActive>(e)).Append(On<PlainKindActive>(e)).Append(On<BothKindActive>(e)).Append(On<GroupedKindActive>(e)).Append(On<JoinedKindActive>(e)).Append(On<OwnKindActive>(e)).Append(applied ? On<HitKindActive>(e) : '-').Append(On<TiredKindActive>(e));
                text.Append(' ').Append(b.Tired).Append(" shows ").Append(Shown(e)).Append(On<While_PackedRows_ShineActive>(e)).Append(On<While_PackedRows_GlareActive>(e)).Append(On<While_PackedRows_GleamActive>(e));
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
                for (var e = 0; e < 3; e++) Assert.AreEqual(exact.Text(e, step != 60), dense.Text(e, step != 60), "step " + step + " row " + e);
            }
        }

        [Test]
        public void RandomGamesEndTheSameWithPackedAndExactRows([Range(1, 24)] int seed)
        {
            var random = new Random(seed);
            var bytes = Library(random);
            var rows = random.Next(2) == 0 ? random.Next(1, 12) : random.Next(60, 180);
            using var dense = new Game(bytes, rows, true, seed % 3 == 0);
            using var exact = new Game(bytes, rows, false, seed % 3 == 0);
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
                for (var e = 0; e < rows; e++) Assert.AreEqual(exact.Text(e, apply), dense.Text(e, apply), "seed " + seed + " step " + step + " row " + e + (forward ? " forward" : " backward"));
            }
            Assert.Greater(packed, 0, "seed " + seed + " packed no row");
        }

        const int Laps = 60, Walkers = 130;

        static byte[] Rings(params (string Name, int Duration, bool Loops, string Next, (int Start, int End, int Count)[] Clips)[] timelines)
            => Rings(false, timelines);

        static byte[] Rings(bool firstUsesMany, params (string Name, int Duration, bool Loops, string Next, (int Start, int End, int Count)[] Clips)[] timelines)
        {
            var names = new List<string>();
            foreach (var timeline in timelines) names.Add(timeline.Name);
            var manifest = LibraryBake.Manifest(names, new List<string>(), 60);
            var kinds = LibraryBake.Kinds(new[] { typeof(PlainKind).Assembly });
            var parts = new List<global::Tl.LibraryPart>();
            foreach (var (name, duration, loops, next, clips) in timelines)
            {
                var timeline = new TypedTimeline { Name = name, Duration = (uint)duration, Loops = loops, Next = next };
                var many = firstUsesMany && parts.Count == 0;
                foreach (var (start, end, count) in clips)
                {
                    var track = new TypedTrack { Type = many ? typeof(TlNoSettings<ManyClip>) : typeof(TlNoSettings<RingClip>) };
                    var type = many ? typeof(ManyClip) : typeof(RingClip);
                    var data = many ? Raw(new ManyClip { Whole = true, Count = count }) : Raw(new RingClip { Count = count });
                    track.Clips.Add(new TypedClip { Type = type, Start = (uint)start, End = (uint)end, Data = data });
                    timeline.Tracks.Add(track);
                }
                var tlb = LibraryBake.BakeTyped(timeline, manifest);
                parts.Add(new global::Tl.LibraryPart { Name = name, Tlb = tlb, Next = next == null ? (ushort)0 : (ushort)(names.IndexOf(next) + 1), Kinds = LibraryBake.KindPayload(name, tlb, kinds) });
            }
            return global::Tl.LibraryAssembler.Assemble(parts, 60, global::Tl.LibrarySettings.Default);
        }

        sealed class Walker
        {
            public int Count, Phase, Rate = 16;
            public bool Back, Paused;
            bool _forward = true, _crossed = true;

            public bool CameBack => !_crossed;

            public void Turn()
            {
                _forward = !_forward;
                if (Rate != 16) Phase = 15 - Phase;
            }

            public void Speed(int rate)
            {
                if (rate == 16) Phase = 0;
                else if (Rate == 16) Phase = _forward == _crossed ? 0 : 15;
                Rate = rate;
            }

            public int Next => Paused ? Count : Count + (_forward ? Phase + Rate >> 4 : -(Phase + Rate >> 4));

            public void Step()
            {
                if (Paused) return;
                if (Next != Count) _crossed = _forward;
                (Count, Phase) = (Next, Phase + Rate & 15);
            }
        }

        static void StepWithPackedTables(Game game, bool forward)
        {
            var waited = KindPackHook.Waits;
            try
            {
                KindPackHook.Waits = true;
                game.Step(forward);
            }
            finally
            {
                KindPackHook.Waits = waited;
            }
        }

        [Test]
        public void ASetterLooksBackToTheRememberedPredecessor([Values] bool dense)
        {
            var bytes = Rings(("first", 3, false, "second", new[] { (0, 3, 2) }), ("second", 4, false, null, new[] { (0, 4, 7) }));
            using var game = new Game(bytes, Walkers, dense, true);
            for (var row = 0; row < Walkers; row++) game.Ask(row, TimelineRequest.Start(-1, 1));
            var packed = false;
            for (var step = 0; step < 3; step++)
            {
                StepWithPackedTables(game, true);
                packed |= game.Packed() != 0;
            }
            Assert.AreEqual((514, true, 3, 2, 386), game.Shown(0));
            StepWithPackedTables(game, true);
            Assert.AreEqual((1792, true, 1, 0, 384), game.Shown(0));
            Assert.AreEqual(dense, packed || game.Packed() != 0);
            StepWithPackedTables(game, false);
            Assert.AreEqual((514, true, 3, 2, 386), game.Shown(0));
        }

        [Test]
        public void ASetterBeforeTheFirstLapOfALoopShowsNothing([Values] bool dense, [Values] bool keeps, [Values(0, 1, 3)] int laps)
        {
            var bytes = Rings(("loop", 4, true, null, new[] { (0, 4, 5) }));
            using var game = new Game(bytes, Walkers, dense, keeps);
            for (var row = 0; row < Walkers; row += 2) game.Ask(row, TimelineRequest.Start(-1, 1));
            for (var step = 0; step < 4 * laps; step++) StepWithPackedTables(game, true);
            for (var row = 1; row < Walkers; row += 2) game.Ask(row, TimelineRequest.Start(-1, 1));
            StepWithPackedTables(game, true);
            var first = game.Shown(0);
            Assert.AreEqual((1, 1280), (first.Item3, first.Item1));
            Assert.AreEqual(first, game.Shown(1));
            if (laps != 0) Assert.AreEqual(dense, game.Packed() != 0);
            StepWithPackedTables(game, false);
            for (var row = 0; row < Walkers; row++)
                Assert.AreEqual(keeps && (row % 2 != 0 || laps == 0) ? 0 : 4, game.Shown(row).Item3, "row " + row);
        }

        [Test]
        public void ASetterOnlySamplesAPredecessorThatTheEntityStillReaches([Values] bool dense)
            => ASetterIgnoresAnUnreachablePredecessor<PlainKindActive>(dense);

        [Test]
        public void ASetterIgnoresAPredecessorMissingAnEntryBuffer([Values] bool dense)
            => ASetterIgnoresAnUnreachablePredecessor<PlainKindEntry>(dense);

        static void ASetterIgnoresAnUnreachablePredecessor<T>(bool dense) where T : unmanaged
        {
            var bytes = Rings(true, ("first", 3, false, "second", new[] { (0, 3, 2) }),
                ("second", 4, false, null, new[] { (0, 4, 7) }));
            using var game = new Game(bytes, Walkers, dense, true);
            for (var row = 0; row < Walkers; row++) game.Ask(row, TimelineRequest.Start(-1, 1));
            for (var step = 0; step < 4; step++) StepWithPackedTables(game, true);
            Assert.AreEqual((2, 2), ((int)game.Playing(0), (int)game.Playing(1)));
            Assert.AreEqual((1792, 1792), (game.Shown(0).Item1, game.Shown(1).Item1));

            game.Entities.RemoveComponent<T>(game.Rows[0]);
            StepWithPackedTables(game, false);
            Assert.AreEqual((2, 2), ((int)game.Playing(0), (int)game.Playing(1)));
            var valuesAtTheBoundary = (game.Shown(0).Item1, game.Shown(1).Item1);
            StepWithPackedTables(game, false);
            Assert.IsFalse(game.Entities.HasComponent<T>(game.Rows[0]));
            Assert.AreEqual((0, 1), ((int)game.Playing(0), (int)game.Playing(1)));
            Assert.AreEqual((0, 514), valuesAtTheBoundary);
        }

        [Test]
        public void ASetterAtTheStartCannotUseAnInstanceKeyAsHistory([Values] bool dense)
        {
            var bytes = Rings(("first", 4, false, null, new[] { (0, 4, 5) }));
            using var game = new Game(bytes, Walkers, dense, true);
            for (var row = 0; row < Walkers; row++) game.Ask(row, TimelineRequest.Start(-1, 1, 0, row == 1 ? 0u : 71u));
            StepWithPackedTables(game, true);
            Assert.AreEqual((1280, true, 1, 0, 384), game.Shown(0));
            Assert.AreEqual(game.Shown(0), game.Shown(1));
            StepWithPackedTables(game, false);
            Assert.AreEqual((0, false, 0, 0, 0), game.Shown(1));
            Assert.AreEqual((0, false, 0, 0, 0), game.Shown(0));
        }

        [Test]
        public void AValueThatIsSetWhileAClipIsOnDependsOnlyOnTheTicksThatAreDone([Values] bool dense, [Values(1, 2, 3, 4, 5)] int timeline)
        {
            var bytes = Rings(("a-loop", 7, true, null, new[] { (0, 1, 5), (2, 6, 3) }), ("b-lap", 1, true, null, new[] { (0, 1, 2) }), ("c-first", 3, false, "d-second", new[] { (0, 2, 4) }), ("d-second", 1, false, "e-third", new[] { (0, 1, 9) }), ("e-third", 5, true, null, new[] { (0, 5, 1), (4, 5, 6) }));
            var expected = new (int, bool, int, int, int)[Laps + 10];
            using (var straight = new Game(bytes, 1, dense, true))
            {
                straight.Ask(0, TimelineRequest.Start(-1, (ushort)timeline));
                for (var at = 1; at < expected.Length; at++)
                {
                    straight.Step(true);
                    expected[at] = straight.Shown(0);
                }
            }
            CollectionAssert.IsNotEmpty(Array.FindAll(expected, static shown => shown.Item1 != 0 && shown.Item2 && shown.Item3 != 0 && shown.Item5 != 0));
            var packed = 0L;
            for (var seed = 0; seed < 12; seed++)
            {
                var random = new Random(seed * 17 + timeline);
                using var game = new Game(bytes, Walkers, dense, true);
                var walkers = new Walker[Walkers];
                for (var e = 0; e < Walkers; e++)
                {
                    walkers[e] = new Walker();
                    game.Ask(e, TimelineRequest.Start(-1, (ushort)timeline));
                }
                var world = true;
                for (var step = 0; step < 120; step++)
                {
                    if (step > 0 && random.Next(seed % 4 == 1 ? 1000 : 6) == 0)
                    {
                        world = !world;
                        foreach (var walker in walkers) walker.Turn();
                    }
                    for (var e = 0; e < Walkers; e++)
                    {
                        var walker = walkers[e];
                        if (step > 0 && seed % 4 != 0 && random.Next(9) == 0) Reverse(e);
                        if (step > 0 && seed % 4 == 2 && random.Next(9) == 0)
                        {
                            walker.Paused = !walker.Paused;
                            game.Ask(e, walker.Paused ? TimelineRequest.Pause(-1, game.Playing(e)) : TimelineRequest.Resume(-1, game.Playing(e)));
                        }
                        if (step > 0 && seed % 4 == 3 && random.Next(9) == 0) Speed(e, random.Next(4) switch { 0 => 16, 1 => 8, 2 => 48, _ => random.Next(1, 60) });
                        if (walker.Next is < 0 or > Laps) Reverse(e);
                        if (walker.Next is < 0 or > Laps) Speed(e, 16);
                        if (walker.Next is < 0 or > Laps) Reverse(e);
                        walker.Step();
                    }
                    game.Step(world);
                    if (step < 20) Thread.Sleep(2);
                    packed += game.Packed();
                    for (var e = 0; e < Walkers; e++)
                    {
                        var by = walkers[e].Count;
                        if (!expected[by].Equals(game.Shown(e)))
                            Assert.Fail("timeline " + timeline + " seed " + seed + " step " + step + " row " + e + (walkers[e].CameBack ? " back" : " on") + " to " + walkers[e].Count + " ticks, world " + (world ? "forward" : "backward") + ": " + expected[by] + " but was " + game.Shown(e) + " " + game.Text(e, true));
                    }
                }

                void Reverse(int e)
                {
                    game.Ask(e, TimelineRequest.Reverse(-1, game.Playing(e), walkers[e].Back = !walkers[e].Back));
                    walkers[e].Turn();
                }

                void Speed(int e, int rate)
                {
                    game.Ask(e, TimelineRequest.SetSpeed(-1, game.Playing(e), (ushort)rate));
                    walkers[e].Speed(rate);
                }
            }
            Assert.AreEqual(dense && timeline != 2, packed != 0);
        }
    }
}
