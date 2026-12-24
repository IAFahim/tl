using Tl.Systems.Tests;
using Xunit;

namespace Tl.Rewind.Tests;

public sealed unsafe class SmallGameTests
{
    static readonly int[] Rings = [1, 3, 9, 40, 400];

    static string Shot(PlaybackTable p)
    {
        var text = new System.Text.StringBuilder();
        for (var e = 0; e < p.EntityCapacity; e++)
        {
            p.Settle(e);
            text.Append(e).Append(':').Append(p.PlayingBits[e >> 6] >> e & 1);
            var s = p.SlotsOf(e);
            for (var i = 0; i < p.SlotCountOf(e); i++)
            {
                text.Append($" [{s[i].Timeline} t{s[i].Tick} c{s[i].Channel} {(int)s[i].Flags} r{s[i].Rate} p{s[i].Phase} k{p.InstanceKeyOf(e, i)}");
                var h = p.HistoryOf(e, i);
                foreach (var b in System.Runtime.InteropServices.MemoryMarshal.AsBytes(new ReadOnlySpan<MotionHistory>(in h))) text.Append(b == 0 ? "" : $".{b}");
                text.Append(']');
            }
            text.Append('\n');
        }
        return text.ToString();
    }

    static string? Play(int seed, bool kindly, int horizon, bool meddle)
    {
        var r = new Random(seed);
        const int N = 70;
        var ring = Rings[seed % Rings.Length];
        var limit = seed % 4 == 3 ? 60_000 : 0;
        using var world = new TimelineWorld(UseTests.Library);
        using var players = new PlaybackTable(N, 1 + seed % 3, horizon);
        using var kinds = kindly ? new KindStore(world, players) : null;
        var own = new int[r.Next(1, 300)];
        using var buffer = new RewindBuffer(players, ring, limit) { KeyCopies = seed % 3 != 0 }.Keep(own);
        var seen = new Dictionary<long, string> { [0] = Shot(players) };
        var datas = new Dictionary<long, int[]> { [0] = [.. own] };
        using var image = new PlaybackImage();
        var way = true;
        void Ask()
        {
            var e = r.Next(N);
            var t = (ushort)r.Next(1, 4);
            switch (r.Next(12))
            {
                case 0: players.StopAll(e); break;
                case 1: players.Pause(e, t); break;
                case 2: players.Resume(e, t); break;
                case 3: players.Reverse(e, t, r.Next(2) == 0); break;
                case 4: players.SetSpeed(e, t, (ushort)r.Next(0, 80)); break;
                case 5: players.Seek(e, t, (ushort)r.Next(9)); break;
                case 6: players.Stop(e, t); break;
                case 7: players.Reset(e); break;
                default: for (var n = r.Next(1, 7); n > 0; n--) players.Start(e, (ushort)r.Next(1, 4), (ushort)r.Next(9), (uint)r.Next(3)); break;
            }
        }
        void Go(bool f)
        {
            if (kindly) { world.Tick(players, f); return; }
            world.ApplyRequests(players, f);
            world.Advance(players, f);
        }
        void Step()
        {
            for (var n = r.Next(3) == 0 ? r.Next(6) : 0; n > 0; n--) Ask();
            if (r.Next(12) == 0) way = !way;
            for (var n = r.Next(10) == 0 ? r.Next(4) : 1; n > 0; n--) Go(way);
            for (var n = r.Next(4); n > 0; n--) own[r.Next(own.Length)] = r.Next();
        }
        void Meddle()
        {
            switch (r.Next(7))
            {
                case 0: Step(); break;
                case 1: Ask(); world.ApplyRequests(players, way); break;
                case 2: own[r.Next(own.Length)]++; break;
                case 3: players.Save(image); break;
                case 4: if (image.Length != 0) players.Restore(image); break;
                case 5: Go(!way); break;
                default: _ = players.View; break;
            }
        }
        string? Look(string what)
        {
            var now = Shot(players);
            if (!own.SequenceEqual(datas[buffer.Now])) return $"seed {seed} {what} at {buffer.Now}: own";
            if (now == seen[buffer.Now]) return null;
            var (a, b) = (seen[buffer.Now].Split('\n'), now.Split('\n'));
            var at = Enumerable.Range(0, a.Length).First(i => a[i] != b[i]);
            return $"seed {seed} {what} at {buffer.Now} of {buffer.Oldest}..{buffer.Latest}: right {a[at]} mine {b[at]}";
        }
        for (var t = 0; t < 250; t++)
        {
            Step();
            buffer.Record();
            (seen[buffer.Latest], datas[buffer.Latest]) = (Shot(players), [.. own]);
            if (r.Next(12) != 0) continue;
            var trail = "";
            var facing = way;
            for (var n = r.Next(2, 30); n > 0; n--)
            {
                var span = buffer.Latest - buffer.Oldest;
                var to = r.Next(5) switch { 0 => buffer.Oldest + r.NextInt64(span + 1), 1 => Math.Max(buffer.Oldest, buffer.Now - r.Next(1, 9)), 2 => Math.Min(buffer.Latest, buffer.Now + r.Next(3)), _ => Math.Max(buffer.Oldest, buffer.Now - 1) };
                trail += $" {to}";
                if (!buffer.GoTo(to)) return $"seed {seed} refused {to}";
                if (Look("went" + trail) is { } bad) return bad;
                if (meddle && buffer.Looking && r.Next(4) == 0) { trail += " m"; Meddle(); }
            }
            way = facing;
            if (r.Next(3) == 0)
            {
                buffer.GoTo(buffer.Oldest + r.NextInt64(buffer.Latest - buffer.Oldest + 1));
                if (Look("before resume" + trail) is { } bad) return bad;
                var strayed = meddle && buffer.Looking && r.Next(2) == 0;
                if (strayed) Meddle();
                buffer.Resume(); players.Thaw();
                (seen[buffer.Latest], datas[buffer.Latest]) = (Shot(players), [.. own]);
                buffer.GoTo(buffer.Latest);
                if (Look("resumed" + trail) is { } worse) return worse;
            }
            else { buffer.Return(); if (Look("returned" + trail) is { } bad) return bad; }
        }
        return null;
    }

    [Theory]
    [InlineData(false, 0, 0)]
    [InlineData(false, 64, 100)]
    [InlineData(false, 64, 180)]
    [InlineData(true, 0, 0)]
    public void SmallGamesShowWhatTheyShowedBefore(bool kinds, int horizon, int first)
    {
        for (var seed = first; seed < first + 80; seed++)
        {
            Assert.Null(Play(seed, kinds, horizon, false));
            Assert.Null(Play(seed, kinds, horizon, true));
        }
    }
}
