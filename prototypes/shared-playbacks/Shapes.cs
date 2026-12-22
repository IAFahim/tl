using System.Globalization;
using KindPure;
using Tl;
using Tl.Gen.Tlb;

namespace SharedPlaybacks;

public enum Starts { KindShape, Random, UnitTypes, Pool, Sorted }

public static unsafe class Shapes
{
    public const int TimelineCount = 500, Tracks = 16, Shortest = 30, Spread = 31, Live = 8;
    const int BlendOverlap = 5;

    public static int DurationOf(int timeline, int stretch) => (Shortest + timeline * 7 % Spread) * stretch;

    public static uint Next(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return state;
    }

    static byte[] Raw<T>(T value) where T : unmanaged => new Span<byte>(&value, sizeof(T)).ToArray();

    public static byte[] Library(bool loops, bool rough, int stretch)
    {
        var names = new List<string>();
        for (var i = 0; i < TimelineCount; i++) names.Add("shape" + (i + 1).ToString("D4", CultureInfo.InvariantCulture));
        var manifest = LibraryBake.Manifest(names, new List<string>(), 60);
        var kinds = LibraryBake.Kinds([typeof(WalkTrack).Assembly]);
        var parts = new List<LibraryPart>();
        var state = 0x9E3779B9u;
        for (var i = 0; i < TimelineCount; i++)
        {
            var duration = DurationOf(i, stretch);
            var timeline = new TypedTimeline { Name = names[i], Duration = (uint)duration, Loops = loops };
            for (var track = 0; track < Tracks; track++)
            {
                var covered = Math.Max(1, duration * Live / Tracks);
                var start = Next(ref state) % (uint)(duration - covered + 1);
                var end = start + (uint)covered;
                var blends = (track < 4 || track == 8 || track == 9) && covered >= 2 * BlendOverlap - 1;
                var firstEnd = blends ? start + (uint)((covered + BlendOverlap) / 2) : end;
                var secondStart = firstEnd - BlendOverlap;
                var seed = i + track;
                var typed = new TypedTrack { Name = "t" + track };
                if (track < 8)
                {
                    typed.Type = typeof(ArcTrack);
                    typed.Data = Raw(new ArcTrack { Scale = rough ? 0.1f + track * 0.37f : 1f });
                    Clips(typeof(ArcClip), Raw(new ArcClip { Velocity = Velocity(seed) }), Raw(new ArcClip { Velocity = Velocity(seed + 2) }));
                }
                else if (track < 12)
                {
                    var priority = (byte)(seed % 3);
                    typed.Type = typeof(WalkTrack);
                    typed.Data = Raw(new WalkTrack { Scale = rough ? 0.3f + seed % 11 * 0.21f : 1f });
                    var walk = Raw(new WalkClip { Speed = 1 + priority, Priority = priority });
                    Clips(typeof(WalkClip), walk, walk);
                }
                else if (track < 14)
                {
                    typed.Type = typeof(HitTrack);
                    typed.Data = Raw(new HitTrack { Scale = 1f });
                    typed.Clips.Add(Clip(typeof(HitClip), start, end, Raw(new HitClip { Amount = 1 + seed % 5 })));
                }
                else
                {
                    typed.Type = typeof(StatTrack);
                    typed.Data = Raw(new StatTrack { Scale = 1f });
                    typed.Clips.Add(Clip(typeof(StatClip), start, end, Raw(new StatClip { Delta = 1 + seed % 3 })));
                }
                timeline.Tracks.Add(typed);

                float Velocity(int of) => rough ? 1f + of % 5 * 0.71f : 1 + of % 5;

                void Clips(Type type, byte[] first, byte[] second)
                {
                    typed.Clips.Add(Clip(type, start, firstEnd, first));
                    if (blends) typed.Clips.Add(Clip(type, secondStart, end, second));
                }
            }
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            parts.Add(new LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, kinds) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    static TypedClip Clip(Type type, uint start, uint end, byte[] data) => new() { Type = type, Start = start, End = end, Data = data };

    public static void Place(Starts starts, int pool, int rows, int entity, int slot, int stretch, ref uint state, out int timeline, out int tick)
    {
        switch (starts)
        {
            case Starts.KindShape:
                timeline = 1 + (entity * 7 + slot * 13) % TimelineCount;
                tick = (entity * 31 + slot * 17) % (Shortest * stretch);
                return;
            case Starts.UnitTypes:
                timeline = 1 + (entity % 64 * 7 + slot * 13) % TimelineCount;
                tick = (int)(Next(ref state) % (uint)DurationOf(timeline - 1, stretch));
                return;
            case Starts.Pool:
                var member = (uint)entity * 2654435769u;
                member = (uint)((ulong)(member ^ member >> 15) * (uint)pool >> 32);
                var seed = (member + 1) * 7919u + (uint)slot * 104729u ^ 0x5BD1E995u;
                for (var i = 0; i < 4; i++) Next(ref seed);
                timeline = 1 + (int)(Next(ref seed) % TimelineCount);
                tick = (int)(Next(ref seed) % (uint)DurationOf(timeline - 1, stretch));
                return;
            case Starts.Sorted:
                timeline = 1 + (int)((long)entity * TimelineCount / rows);
                tick = (int)((entity - (long)(timeline - 1) * rows / TimelineCount) * DurationOf(timeline - 1, stretch) * TimelineCount / rows) % DurationOf(timeline - 1, stretch);
                return;
            default:
                timeline = 1 + (int)(Next(ref state) % TimelineCount);
                tick = (int)(Next(ref state) % (uint)DurationOf(timeline - 1, stretch));
                return;
        }
    }
}
