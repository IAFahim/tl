using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Fuzz.Repro;

public struct T5ReproClip
{
    public int Value;
}

public struct T5ReproTrack : IBlend<T5ReproClip>
{
    public int Scale;

    public void Blend(in T5ReproClip first, in T5ReproClip second, float factor, out T5ReproClip result)
        => result = first;
}

public struct T5ReproCol
{
    public int Sum;
}

[TimelineKind(Accepts = KindEntries.Both, Mode = KindMode.Combine)]
public struct T5ReproCombineKind
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref T5ReproCol col) => col.Sum += total;
}

[TimelineSystem]
public ref partial struct T5ReproSystem
{
    public Span<T5ReproCol> Col;
}

public struct T5ReproReserveMarker { public int Value; }

[TimelineSystemMember(typeof(T5ReproSystem))]
public struct T5ReproReserveFeeder : IMarker<T5ReproReserveMarker>
{
    [Pulse(typeof(T5ReproCombineKind), On = ClipEvent.Marker)]
    public static int Value(in MarkerFrame<T5ReproReserveMarker> frame) => frame.Marker.Value;
}

public sealed unsafe class T5ChannelReplace256Tests
{
    static byte[] Build258TimelineLibrary(bool withKindReach)
    {
        const int count = 258;
        var names = new string[count];
        for (var i = 0; i < count; i++) names[i] = $"tl_{i + 1:D3}";
        var channels = new[] { "ch_1" };
        var manifest = LibraryBake.Manifest(names, channels, 60);
        var overrides = new Dictionary<string, KindOverride>();
        if (withKindReach)
            overrides[typeof(T5ReproCombineKind).FullName!] = new KindOverride(inline: 260, gamePulses: 8, maxInlineBytes: 64);
        var kinds = LibraryBake.Kinds([typeof(T5ReproCombineKind).Assembly], overrides);
        var parts = new List<LibraryPart>(count);
        for (var i = 0; i < count; i++)
        {
            var typed = new TypedTimeline
            {
                Name = names[i],
                Duration = 20,
                Channel = i < 2 ? "ch_1" : null,
            };
            var track = new TypedTrack
            {
                Name = "tk",
                Type = typeof(T5ReproTrack),
                Data = BitConverter.GetBytes(1),
            };
            track.Clips.Add(new TypedClip
            {
                Type = typeof(T5ReproClip),
                Start = 0,
                End = 20,
                Data = BitConverter.GetBytes(i + 1),
            });
            typed.Tracks.Add(track);
            if (withKindReach && i == count - 1)
                typed.Markers.Add(new TypedMarker { Type = typeof(T5ReproReserveMarker), Tick = 1, Data = BitConverter.GetBytes(1) });
            var tlb = LibraryBake.BakeTyped(typed, manifest);
            parts.Add(new LibraryPart
            {
                Name = names[i],
                Tlb = tlb,
                Kinds = LibraryBake.KindPayload(names[i], tlb, kinds),
                Next = 0,
            });
        }
        var settings = LibrarySettings.Default;
        settings.ChannelCount = 1;
        settings.Kinds = overrides;
        return LibraryAssembler.Assemble(parts, 60, settings);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void KindStore_ReplacingChannelOn256SlotEntity_RefusesReplacementAndKeepsOldPlayback(bool withKindReach)
    {
        var bytes = Build258TimelineLibrary(withKindReach);
        using var world = new TimelineWorld(bytes);
        using var players = new PlaybackTable(1, 256);
        using var store = new KindStore(world, players);

        Assert.Equal(258, world.View.TimelineCount);
        var section = world.View.Kinds;
        if (withKindReach)
        {
            Assert.False(section.IsEmpty);
            var name = typeof(T5ReproCombineKind).FullName!;
            var kind = section.IndexOf(name);
            Assert.True(kind >= 0);
            Assert.Equal(260u, section.Kinds[kind].Capacity);
            var mask = 1ul << kind;
            for (ushort tl = 1; tl <= 257; tl++)
                Assert.Equal(0ul, section.TimelineOf(tl)->KindMask);
            Assert.Equal(mask, section.TimelineOf(258)->KindMask);
            Assert.True(store.IndexOf(name) >= 0);
            _ = store.Pulses<int>(name);
        }
        else
        {
            Assert.True(section.IsEmpty);
            Assert.Equal(0, store.KindCount);
        }

        players.Start(0, 1);
        for (ushort tl = 3; tl <= 257; tl++) players.Start(0, tl);
        world.Tick(players, true);
        Assert.Equal(256, players.SlotCountOf(0));

        players.Start(0, 2);
        world.Tick(players, true);

        var hasTl1 = false;
        var hasTl2 = false;
        for (var i = 0; i < players.SlotCountOf(0); i++)
        {
            ref var slot = ref players.SlotsOf(0)[i];
            if (slot.Timeline == 1 && (slot.Flags & PlaybackFlags.Stopping) == 0) hasTl1 = true;
            if (slot.Timeline == 2) hasTl2 = true;
        }

        Assert.True(hasTl1);
        Assert.False(hasTl2);
        Assert.Equal(256, players.SlotCountOf(0));
    }
}
