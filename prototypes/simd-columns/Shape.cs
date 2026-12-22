using System.Globalization;
using KindPure;
using Tl;
using Tl.Gen.Tlb;

namespace SimdColumns;

public static unsafe class Shape
{
    public const int Timelines = 500, Tracks = 16, Shortest = 30, Spread = 31;
    const int Overlap = 5;

    public static int DurationOf(int timeline) => Shortest + timeline * 7 % Spread;

    public static uint Next(ref uint state)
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

    static TypedClip Clip<T>(uint start, uint end, T data) where T : unmanaged => new() { Type = typeof(T), Start = start, End = end, Data = Raw(data) };

    public static byte[] Library(int live, float scale, bool finite)
    {
        var names = new List<string>();
        for (var i = 0; i < Timelines; i++) names.Add("shape" + (i + 1).ToString("D4", CultureInfo.InvariantCulture));
        var manifest = LibraryBake.Manifest(names, new List<string>(), 60);
        var kinds = LibraryBake.Kinds(new[] { typeof(WalkTrack).Assembly });
        var parts = new List<LibraryPart>();
        var state = 0x9E3779B9u;
        for (var i = 0; i < Timelines; i++)
        {
            var duration = DurationOf(i);
            var timeline = new TypedTimeline { Name = names[i], Duration = (uint)duration, Loops = !finite || i % 4 != 3 };
            for (var track = 0; track < Tracks; track++)
            {
                var covered = Math.Max(1, duration * live / Tracks);
                var start = Next(ref state) % (uint)(duration - covered + 1);
                var end = start + (uint)covered;
                var split = (track < 4 || track == 8 || track == 9) && covered >= 2 * Overlap - 1;
                var firstEnd = split ? start + (uint)((covered + Overlap) / 2) : end;
                var secondStart = firstEnd - Overlap;
                var seed = i + track;
                var typed = new TypedTrack { Name = "t" + track };
                if (track < 8)
                {
                    typed.Type = typeof(ArcTrack);
                    typed.Data = Raw(new ArcTrack { Scale = scale });
                    typed.Clips.Add(Clip(start, firstEnd, new ArcClip { Velocity = 1 + seed % 5 }));
                    if (split) typed.Clips.Add(Clip(secondStart, end, new ArcClip { Velocity = 1 + (seed + 2) % 5 }));
                }
                else if (track < 12)
                {
                    var priority = (byte)(seed % 3);
                    typed.Type = typeof(WalkTrack);
                    typed.Data = Raw(new WalkTrack { Scale = scale });
                    var walk = new WalkClip { Speed = 1 + priority, Priority = priority };
                    typed.Clips.Add(Clip(start, firstEnd, walk));
                    if (split) typed.Clips.Add(Clip(secondStart, end, walk));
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
