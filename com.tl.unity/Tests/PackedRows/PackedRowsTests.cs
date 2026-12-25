#pragma warning disable CS0618
using System;
using System.Collections.Generic;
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
        public static void Apply(in int one, ref Lamp lamp) => lamp.Beats += one;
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
}
