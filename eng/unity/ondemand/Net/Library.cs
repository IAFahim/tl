using System.Runtime.InteropServices;
using Arena;
using Tl;
using Tl.Gen.Tlb;

namespace OnDemandHost;

public static class Library
{
    static byte[] Raw<T>(T value) where T : unmanaged => MemoryMarshal.AsBytes(new Span<T>(ref value)).ToArray();

    static TypedTrack Track<TTrack, T>(ref Dice dice, int duration, T first, T second) where TTrack : unmanaged where T : unmanaged
    {
        var track = new TypedTrack { Type = typeof(TTrack), Data = Raw(default(TTrack)) };
        if (typeof(TTrack).GetField("Scale") != null) track.Data = Raw(1f);
        var at = dice.Next(Math.Max(1, duration / 2));
        while (at < duration && track.Clips.Count < 4)
        {
            var end = Math.Min(duration, at + 1 + dice.Next(Math.Max(1, duration / 2)));
            track.Clips.Add(new TypedClip { Type = typeof(T), Start = (uint)at, End = (uint)end, Data = Raw(track.Clips.Count % 2 == 0 ? first : second) });
            at = end + dice.Next(1 + duration / 6);
        }
        return track;
    }

    static TypedTrack Free<T>(ref Dice dice, int duration, T first, T second) where T : unmanaged => Track<TlNoSettings<T>, T>(ref dice, duration, first, second);

    public static byte[] Bake(uint seed, int count, bool whole, bool chains)
    {
        var dice = new Dice(seed);
        var names = Enumerable.Range(1, count).Select(static i => "line" + i.ToString("D4")).ToList();
        var manifest = LibraryBake.Manifest(names, [], 60);
        var kinds = LibraryBake.Kinds([typeof(ArenaRow).Assembly]);
        var parts = new List<LibraryPart>();
        for (var i = 0; i < count; i++)
        {
            var duration = chains ? 1 + dice.Next(3) : 2 + dice.Next(58);
            var line = new TypedTimeline { Name = names[i], Duration = (uint)duration };
            if (chains) line.Next = names[(i + 1) % count];
            else
                switch (dice.Next(6))
                {
                    case 0 or 1 or 2: line.Loops = true; break;
                    case 3: line.Hold = true; break;
                    case 4: line.Next = names[dice.Next(count)]; break;
                }
            for (var n = 2 + dice.Next(5); n > 0; n--)
            {
                int a = 1 + dice.Next(8), b = 1 + dice.Next(8);
                float x = whole ? a : a / 7f, y = whole ? b : b / 9f;
                line.Tracks.Add(dice.Next(21) switch
                {
                    0 => Free(ref dice, duration, new RageClip { Gain = a }, new RageClip { Gain = b }),
                    1 => Free(ref dice, duration, new ScoreClip { Points = a, Bonus = x }, new ScoreClip { Points = b, Bonus = y }),
                    2 => Free(ref dice, duration, new StanceClip { Kind = a, Lean = x }, new StanceClip { Kind = b, Lean = y }),
                    3 => Free(ref dice, duration, new ShieldClip { Strength = a, Glow = x }, new ShieldClip { Strength = b, Glow = y }),
                    4 => Free(ref dice, duration, new TrailClip { By = a - 4 }, new TrailClip { By = b }),
                    5 => Free(ref dice, duration, new HeatClip { Rate = x }, new HeatClip { Rate = -y }),
                    6 => Free(ref dice, duration, new BiteClip { Damage = (byte)(9 * a) }, new BiteClip { Damage = (byte)(12 * b) }),
                    7 => Free(ref dice, duration, new IncomeClip { Coins = x }, new IncomeClip { Coins = 30 * y }),
                    8 => Free(ref dice, duration, new DepositClip { Coins = a << 17 }, new DepositClip { Coins = b << 16 }),
                    9 => Free(ref dice, duration, new DigClip { Amount = a }, new DigClip { Amount = 2 * b }),
                    10 => Free(ref dice, duration, new OrbitClip { Speed = x, Priority = a % 3 }, new OrbitClip { Speed = -y, Priority = b % 3 }),
                    11 => Free(ref dice, duration, new ClearMixClip(), new ClearMixClip()),
                    12 => Free(ref dice, duration, new SetMixClip { To = 5 * a }, new SetMixClip { To = 6 * b }),
                    13 => Free(ref dice, duration, new BoostMixClip { By = a }, new BoostMixClip { By = b }),
                    14 => Free(ref dice, duration, new DripMixClip { By = a }, new DripMixClip { By = b }),
                    15 => Free(ref dice, duration, new ShowMixClip { Peak = a }, new ShowMixClip { Peak = b }),
                    16 => Free(ref dice, duration, new LiftClip { To = 7 * a }, new LiftClip { To = 4 * b }),
                    17 => Free(ref dice, duration, new ClimbClip { By = a }, new ClimbClip { By = b }),
                    18 => Free(ref dice, duration, new TideClip { To = a }, new TideClip { To = b }),
                    19 => dice.Next(2) == 0 ? Free(ref dice, duration, new MastClip { To = a }, new MastClip { To = b }) : Free(ref dice, duration, new RopeClip { By = a }, new RopeClip { By = b }),
                    _ => dice.Next(4) switch
                    {
                        0 => Track<KindPure.WalkTrack, KindPure.WalkClip>(ref dice, duration, new() { Speed = x, Priority = (byte)(a % 3) }, new() { Speed = -y, Priority = (byte)(b % 3) }),
                        1 => Track<KindPure.ArcTrack, KindPure.ArcClip>(ref dice, duration, new() { Velocity = x }, new() { Velocity = -y }),
                        2 => Track<KindPure.HitTrack, KindPure.HitClip>(ref dice, duration, new() { Amount = a }, new() { Amount = b }),
                        _ => Track<KindPure.StatTrack, KindPure.StatClip>(ref dice, duration, new() { Delta = a }, new() { Delta = -b }),
                    },
                });
            }
            var tlb = LibraryBake.BakeTyped(line, manifest);
            parts.Add(new LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }
}
