using System.Globalization;
using System.Runtime.InteropServices;
using KindPure;
using Tl;
using Tl.Gen.Tlb;

namespace EventDriven;

public sealed record Shape(string Name, int Timelines, int Scale, string Lifts = "whole", string Ends = "loop", int LiftTracks = 8, int WalkTracks = 4, int HitTracks = 2, int StatTracks = 2)
{
    public int Tracks => LiftTracks + WalkTracks + HitTracks + StatTracks;
}

public static class Shapes
{
    const int Shortest = 30, Spread = 31, Overlap = 5;

    static uint Next(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return state;
    }

    static byte[] Raw<T>(T value) where T : unmanaged => MemoryMarshal.AsBytes(new Span<T>(ref value)).ToArray();

    static TypedClip Clip<T>(uint start, uint end, T value) where T : unmanaged => new() { Type = typeof(T), Start = start, End = end, Data = Raw(value) };

    public static int DurationOf(Shape shape, int timeline) => (Shortest + timeline * 7 % Spread) * shape.Scale;

    public static List<TypedTimeline> Build(Shape shape)
    {
        var timelines = new List<TypedTimeline>();
        var state = 0x9E3779B9u;
        for (var i = 0; i < shape.Timelines; i++)
        {
            var duration = DurationOf(shape, i);
            var timeline = new TypedTimeline { Name = "shape" + (i + 1).ToString("D4", CultureInfo.InvariantCulture), Duration = (uint)duration };
            timeline.Loops = shape.Ends == "loop" || i % 4 == 0;
            if (shape.Ends != "loop" && i % 4 == 2) timeline.Hold = true;
            if (shape.Ends == "chain" && i % 8 == 3) timeline.Next = "shape" + ((i + 1) % shape.Timelines + 1).ToString("D4", CultureInfo.InvariantCulture);
            if (shape.Ends != "loop" && i % 8 == 5) timeline.Channel = "c" + i % 3;
            for (var track = 0; track < shape.Tracks; track++)
            {
                var kind = track < shape.LiftTracks ? 0 : track < shape.LiftTracks + shape.WalkTracks ? 1 : track < shape.Tracks - shape.StatTracks ? 2 : 3;
                var blends = kind == 0 ? track < 4 : kind == 1 && track - shape.LiftTracks < 2;
                var covered = Math.Max(1, duration / 2);
                var start = Next(ref state) % (uint)(duration - covered + 1);
                var end = start + (uint)covered;
                var split = blends && covered >= 2 * Overlap - 1;
                var firstEnd = split ? start + (uint)((covered + Overlap) / 2) : end;
                var secondStart = firstEnd - Overlap;
                var seed = i + track;
                var typed = new TypedTrack { Name = "t" + track };
                if (kind == 0)
                {
                    typed.Type = typeof(ArcTrack);
                    typed.Data = Raw(new ArcTrack { Scale = 1f });
                    float Value(int k) => shape.Lifts == "whole" ? 1 + (seed + k) % 5 : (float)((1 + (seed + k) % 5) * 0.1 + Next(ref state) % 1000 * 0.001);
                    if (shape.Lifts == "curve")
                        for (var at = start; at < end; at++) typed.Clips.Add(Clip(at, at + 1, new ArcClip { Velocity = 1 + (at - start + (uint)seed) % 7 }));
                    else
                    {
                        typed.Clips.Add(Clip(start, firstEnd, new ArcClip { Velocity = Value(0) }));
                        if (split) typed.Clips.Add(Clip(secondStart, end, new ArcClip { Velocity = Value(2) }));
                    }
                }
                else if (kind == 1)
                {
                    var priority = (byte)(seed % 3);
                    typed.Type = typeof(WalkTrack);
                    typed.Data = Raw(new WalkTrack { Scale = 1f });
                    WalkClip Of(int k) => new() { Speed = shape.Lifts == "whole" ? 1 + priority : 1 + (seed + k) % 7, Priority = priority };
                    typed.Clips.Add(Clip(start, firstEnd, Of(0)));
                    if (split) typed.Clips.Add(Clip(secondStart, end, Of(1)));
                }
                else if (kind == 2)
                {
                    typed.Type = typeof(HitTrack);
                    typed.Data = Raw(new HitTrack { Scale = 1f });
                    typed.Clips.Add(Clip(start, end, new HitClip { Amount = 1 + seed % 5 }));
                }
                else
                {
                    typed.Type = typeof(StatTrack);
                    typed.Data = Raw(new StatTrack { Scale = 1f });
                    typed.Clips.Add(Clip(start, end, new StatClip { Delta = 1 + seed % 3 }));
                }
                timeline.Tracks.Add(typed);
            }
            timelines.Add(timeline);
        }
        return timelines;
    }

    public static byte[] Bake(List<TypedTimeline> timelines)
    {
        var names = timelines.ConvertAll(static t => t.Name!);
        var channels = timelines.Where(static t => t.Channel != null).Select(static t => t.Channel!).Distinct().ToList();
        var manifest = LibraryBake.Manifest(names, channels, 60);
        var kinds = LibraryBake.Kinds(new[] { typeof(WalkTrack).Assembly });
        var parts = new List<LibraryPart>();
        foreach (var timeline in timelines)
        {
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            parts.Add(new LibraryPart { Name = timeline.Name!, Tlb = tlb, Kinds = LibraryBake.KindPayload(timeline.Name!, tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }
}
