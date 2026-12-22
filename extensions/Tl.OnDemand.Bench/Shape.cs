using System.Globalization;
using KindPure;
using Tl;
using Tl.Gen.Tlb;

namespace Tl.OnDemand.Bench;

public readonly record struct ShapeOptions(int Stretch = 1, int Live = 8, float Grain = 1f, bool Rough = false, bool Finite = false);

public static unsafe class Shape
{
    public const int Timelines = 500;
    const int Tracks = 16;
    const int Overlap = 5;

    public static int DurationOf(int timeline, int stretch) => (30 + timeline * 7 % 31) * stretch;

    static bool Blends(int track) => track < 4 || track == 8 || track == 9;

    static uint Next(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return state;
    }

    static byte[] Raw<T>(T value) where T : unmanaged
    {
        var bytes = new byte[sizeof(T)];
        fixed (byte* at = bytes) *(T*)at = value;
        return bytes;
    }

    static TypedClip Clip<T>(uint start, uint end, T data) where T : unmanaged
        => new() { Type = typeof(T), Start = start, End = end, Data = Raw(data) };

    public static byte[] Library(ShapeOptions o)
    {
        var names = Enumerable.Range(1, Timelines).Select(static i => "shape" + i.ToString("D4", CultureInfo.InvariantCulture)).ToList();
        var manifest = LibraryBake.Manifest(names, new List<string>(), 60);
        var kinds = LibraryBake.Kinds(new[] { typeof(WalkTrack).Assembly });
        var parts = new List<LibraryPart>();
        var state = 0x9E3779B9u;
        for (var i = 0; i < Timelines; i++)
        {
            var duration = DurationOf(i, o.Stretch);
            var timeline = new TypedTimeline { Name = names[i], Duration = (uint)duration, Loops = !o.Finite || i % 3 != 0 };
            for (var track = 0; track < Tracks; track++)
            {
                var covered = Math.Max(1, duration * o.Live / Tracks);
                var start = Next(ref state) % (uint)(duration - covered + 1);
                var end = start + (uint)covered;
                var split = Blends(track) && covered >= 2 * Overlap - 1;
                var firstEnd = split ? start + (uint)((covered + Overlap) / 2) : end;
                var second = firstEnd - Overlap;
                var seed = i + track;
                var typed = new TypedTrack { Name = "t" + track };
                if (track < 8)
                {
                    typed.Type = typeof(ArcTrack);
                    typed.Data = Raw(new ArcTrack { Scale = 1f });
                    typed.Clips.Add(Clip(start, firstEnd, new ArcClip { Velocity = (1 + seed % 5) * o.Grain }));
                    if (split) typed.Clips.Add(Clip(second, end, new ArcClip { Velocity = (1 + (seed + 2) % 5) * o.Grain }));
                }
                else if (track < 12)
                {
                    var priority = (byte)(seed % 3);
                    float Pace(int salt) => o.Rough ? (1 + (seed * 5 + salt) % 7) * o.Grain : 1 + priority;
                    typed.Type = typeof(WalkTrack);
                    typed.Data = Raw(new WalkTrack { Scale = 1f });
                    typed.Clips.Add(Clip(start, firstEnd, new WalkClip { Speed = Pace(0), Priority = priority }));
                    if (split) typed.Clips.Add(Clip(second, end, new WalkClip { Speed = Pace(3), Priority = priority }));
                }
                else if (track < 14)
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
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            parts.Add(new LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, kinds) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }
}
