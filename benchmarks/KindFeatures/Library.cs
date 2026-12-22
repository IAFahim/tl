using System.Globalization;
using KindExtra;
using Tl;
using Tl.Gen.Tlb;

namespace KindFeatures;

readonly record struct Timeline(int Duration, bool OneShot, bool Chains, bool Holds, ushort Partner, byte Channel);

sealed record LibraryPlan
{
    public bool Entity { get; init; }
    public int Timelines { get; init; } = 500;
    public int Shortest { get; init; } = 30;
    public int Spread { get; init; } = 31;
    public string Extra { get; init; } = "";
    public double ExtraShare { get; init; }
    public double OneShots { get; init; }
    public double Chains { get; init; }
    public double Holds { get; init; }
    public double Channels { get; init; }
    public bool Params { get; init; }
    public int Seed { get; init; }
}

sealed unsafe class Library
{
    const int Tracks = 16, Live = 8, Overlap = 5;
    static readonly Lazy<BakeKinds> Catalog = new(static () => LibraryBake.Kinds([typeof(Library).Assembly]));
    static readonly Dictionary<LibraryPlan, Library> Known = [];

    static readonly Dictionary<string, (Type Track, string[] Kinds)> Extras = new()
    {
        ["sum"] = (typeof(TallyTrack), ["Tally"]),
        ["max"] = (typeof(PeakTrack), ["Peak"]),
        ["min"] = (typeof(TroughTrack), ["Trough"]),
        ["or"] = (typeof(BitsTrack), ["Bits"]),
        ["pick"] = (typeof(RankTrack), ["Choice"]),
        ["wide"] = (typeof(WideTrack), ["Wide"]),
        ["signed"] = (typeof(SignedTrack), ["Signed"]),
        ["tenth"] = (typeof(TenthTrack), ["Tenth"]),
        ["long"] = (typeof(VaultTrack), ["Hoard"]),
        ["each"] = (typeof(EchoTrack), ["Echo"]),
        ["both"] = (typeof(BothTrack), ["Both"]),
        ["custom"] = (typeof(MixTrack), ["MixSum", "MixOrder", "MixPeak"]),
        ["idle"] = (typeof(CaptionTrack), ["Caption"]),
        ["reader"] = (typeof(ReaderTrack), ["Reader"]),
        ["group"] = (typeof(EmberTrack), ["Ember"]),
        ["context"] = (typeof(PacedTrack), ["Paced"]),
        ["events"] = (typeof(NoteTrack), []),
        ["active"] = (typeof(HumTrack), []),
        ["markers"] = (typeof(FootMarker), ["Footfall"]),
    };

    public byte[] Bytes { get; private set; } = [];
    public Timeline[] Timelines { get; private set; } = [];
    public string[] Kinds { get; private set; } = [];
    public long Ticks { get; private set; }

    public static Library Of(LibraryPlan plan)
    {
        if (!Known.TryGetValue(plan, out var library)) Known.Add(plan, library = Bake(plan));
        return library;
    }

    static bool Picked(int at, int of, double share) => share > 0 && at * 211 % of < Math.Max(1, Math.Round(share * of));

    static uint Next(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return state;
    }

    static byte[] Raw<T>(T value) where T : unmanaged => new ReadOnlySpan<byte>(&value, sizeof(T)).ToArray();

    static TypedClip Clip(Type type, uint start, uint end, byte[] data) => new() { Type = type, Start = start, End = end, Data = data };

    static Library Bake(LibraryPlan plan)
    {
        var count = plan.Timelines;
        var half = count / 2;
        var timelines = new Timeline[count];
        var names = new string[count];
        for (var i = 0; i < count; i++)
        {
            var chains = Picked(i % half, half, plan.Chains);
            var holds = !chains && Picked(i, count, plan.Holds);
            var channel = Picked(i % half, half, plan.Channels) ? (byte)(1 + i % half) : (byte)0;
            timelines[i] = new(plan.Shortest + i * 7 % plan.Spread, holds || !chains && Picked(i, count, plan.OneShots), chains, holds, (ushort)(1 + (i + half) % count), channel);
            names[i] = "shape" + (i + 1).ToString("D4", CultureInfo.InvariantCulture);
        }
        var channels = plan.Channels > 0 ? Enumerable.Range(1, half).Select(static c => "channel" + c.ToString("D3", CultureInfo.InvariantCulture)).ToArray() : [];
        var manifest = LibraryBake.Manifest(names, channels, 60);
        var parts = new LibraryPart[count];
        var state = 0x9E3779B9u;
        for (var i = 0; i < count; i++)
        {
            var info = timelines[i];
            var typed = new TypedTimeline
            {
                Name = names[i],
                Duration = (uint)info.Duration,
                Loops = !info.OneShot && !info.Chains,
                Hold = info.Holds,
                Next = info.Chains ? names[info.Partner - 1] : null,
                Channel = info.Channel != 0 ? channels[info.Channel - 1] : null,
            };
            var bound = AddBase(typed, plan, i, ref state);
            if (plan.Extra.Length != 0 && Picked(i, count, plan.ExtraShare)) AddExtra(typed, plan, i);
            var tlb = LibraryBake.BakeTyped(typed, manifest);
            parts[i] = new LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, Catalog.Value), Params = plan.Params ? [bound] : null, Next = info.Chains ? info.Partner : (ushort)0 };
        }
        var settings = LibrarySettings.Default;
        settings.ChannelCount = channels.Length;
        if (plan.Params) settings.Params = [new LibraryParamDecl { Name = "velocity", Type = ParamType.Float }];
        var space = plan.Entity ? "KindGame" : "KindPure";
        var kinds = typeof(Library).Assembly.GetTypes().Where(t => t.Namespace == space && t.IsDefined(typeof(TimelineKindAttribute), false)).Select(static t => t.FullName!).ToList();
        if (plan.Extra.Length != 0) kinds.AddRange(Extras[plan.Extra].Kinds.Select(static k => "KindExtra." + k));
        kinds.Sort(StringComparer.Ordinal);
        return new Library { Bytes = LibraryAssembler.Assemble(parts, 60, settings), Timelines = timelines, Kinds = [.. kinds], Ticks = timelines.Sum(static t => (long)t.Duration) };
    }

    static LibraryParam AddBase(TypedTimeline timeline, LibraryPlan plan, int i, ref uint state)
    {
        var duration = (int)timeline.Duration;
        var pure = !plan.Entity;
        var bound = default(LibraryParam);
        for (var track = 0; track < Tracks; track++)
        {
            var covered = Math.Max(1, duration * Live / Tracks);
            var start = Next(ref state) % (uint)(duration - covered + 1);
            var end = start + (uint)covered;
            var split = (track < 4 || track is 8 or 9) && covered >= 2 * Overlap - 1;
            var firstEnd = split ? start + (uint)((covered + Overlap) / 2) : end;
            var secondStart = firstEnd - Overlap;
            var seed = i + track + plan.Seed;
            var typed = new TypedTrack { Name = "t" + track };
            if (track == 0) bound = new LibraryParam { Name = "velocity", Track = 0, ClipStart = start, FieldOffset = 0, Width = 4 };
            if (track < 8)
            {
                var clip = pure ? typeof(KindPure.ArcClip) : typeof(KindGame.ArcClip);
                (typed.Type, typed.Data) = (pure ? typeof(KindPure.ArcTrack) : typeof(KindGame.ArcTrack), Raw(1f));
                typed.Clips.Add(Clip(clip, start, firstEnd, Raw((float)(1 + seed % 5))));
                if (split) typed.Clips.Add(Clip(clip, secondStart, end, Raw((float)(1 + (seed + 2) % 5))));
            }
            else if (track < 12)
            {
                var clip = pure ? typeof(KindPure.WalkClip) : typeof(KindGame.WalkClip);
                var priority = (byte)(seed % 3);
                var walk = Raw(new KindPure.WalkClip { Speed = 1 + priority, Priority = priority });
                (typed.Type, typed.Data) = (pure ? typeof(KindPure.WalkTrack) : typeof(KindGame.WalkTrack), Raw(1f));
                typed.Clips.Add(Clip(clip, start, firstEnd, walk));
                if (split) typed.Clips.Add(Clip(clip, secondStart, end, walk));
            }
            else if (track < 14)
            {
                (typed.Type, typed.Data) = (pure ? typeof(KindPure.HitTrack) : typeof(KindGame.HitTrack), Raw(1f));
                typed.Clips.Add(Clip(pure ? typeof(KindPure.HitClip) : typeof(KindGame.HitClip), start, end, Raw(1 + seed % 5)));
            }
            else
            {
                (typed.Type, typed.Data) = (pure ? typeof(KindPure.StatTrack) : typeof(KindGame.StatTrack), Raw(1f));
                typed.Clips.Add(Clip(pure ? typeof(KindPure.StatClip) : typeof(KindGame.StatClip), start, end, Raw(1 + seed % 3)));
            }
            timeline.Tracks.Add(typed);
        }
        return bound;
    }

    static void AddExtra(TypedTimeline timeline, LibraryPlan plan, int i)
    {
        var duration = timeline.Duration;
        var amount = 1 + (i + plan.Seed) % 5;
        if (plan.Extra == "markers")
        {
            timeline.Markers.Add(new TypedMarker { Type = typeof(FootMarker), Tick = duration / 4, Data = Raw(amount) });
            timeline.Markers.Add(new TypedMarker { Type = typeof(FootMarker), Tick = duration * 3 / 4, Data = Raw(amount + 1) });
            return;
        }
        var start = duration / 4 + (uint)(i % 5);
        var track = new TypedTrack { Name = "extra", Type = Extras[plan.Extra].Track, Data = Raw(1f) };
        track.Clips.Add(Clip(typeof(DoseClip), start, start + duration / 2, Raw(new DoseClip { Amount = amount, Tenth = amount * 0.1f })));
        timeline.Tracks.Add(track);
    }
}
