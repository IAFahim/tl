using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PackGame;
using Tl;
using Tl.Rewind.Tests;
using Tl.Systems.Tests;

public static unsafe partial class PackStressHost
{
    sealed partial class Game
    {
        public ulong[] Seen(Arm arm)
        {
            var parts = new ulong[arm.Columns.Count + 4];
            for (var c = 0; c < arm.Columns.Count; c++)
            {
                var column = arm.Columns[c];
                var hash = TlStateHash.Begin();
                hash.Bytes(column.At, column.Stride * (column.Type == typeof(Ledger) ? 1 : script.Rows));
                parts[c] = hash.Value;
            }
            var slots = TlStateHash.Begin();
            var view = Reads(arm);
            for (var e = 0; e < script.Rows; e++) slots.Slots(in view, arm.Players, e);
            parts[^4] = slots.Value;
            var playing = TlStateHash.Begin();
            for (var w = 0; w < arm.Players.PlayingWords; w++) playing.Lane(arm.Players.Playing[w]);
            parts[^3] = playing.Value;
            parts[^2] = (ulong)(uint)arm.Kinds.DroppedPulses << 32 | (uint)arm.Players.DroppedStarts;
            var events = TlStateHash.Begin();
            Raise(ref events, arm.Hums);
            Raise(ref events, arm.Dings);
            Raise(ref events, arm.Tunes);
            parts[^1] = events.Value;
            return parts;
        }

        static void Raise<T>(ref TlStateHash hash, Events<T> events) where T : unmanaged
        {
            foreach (var record in events.Drain())
            {
                hash.Int(record.Entity.Index);
                hash.Int(record.Slot);
                var value = record.Value;
                hash.Column(in value);
            }
        }

        public bool Tick(Arm arm, bool forward, bool early, Action? between)
        {
            int i = first[Step], end = first[Step + 1];
            while (end > i && acts[end - 1].Frame > 0) end--;
            for (var s = 0; s < _runs.Length; s++) (_runs[s], _spans[s]) = (1, script.Rows);
            for (var a = i; a < end; a++)
            {
                if (acts[a].Op == PackOp.Skip) _runs[acts[a].A] = 0;
                if (acts[a].Op == PackOp.Twice) _runs[acts[a].A] = 2;
                if (acts[a].Op == PackOp.Short) _spans[acts[a].A] = Math.Clamp(acts[a].B, 1, script.Rows);
            }
            Arm[] lead = [arm];
            if (early)
                for (; i < end && acts[i].At == 0; i++) { if (acts[i].Op == PackOp.Flip) forward = !forward; }
            else Do(lead, ref i, end, 0, 0, ref forward);
            if (between != null)
            {
                var turned = forward;
                between();
                forward = turned;
            }
            arm.World.Tick(arm.Players, forward, arm.Workers);
            Do(lead, ref i, end, 1, 0, ref forward);
            for (var s = 0; s < _runs.Length; s++)
            {
                for (var n = 0; n < _runs[s]; n++) arm.Run(s, forward, _spans[s], Step);
                Do(lead, ref i, end, s + 2, 0, ref forward);
            }
            return forward;
        }

        public string Explain(Arm mine, Arm theirs)
        {
            arms[0] = mine;
            arms[1] = theirs;
            var fault = Columns() ?? Slots();
            return fault == null ? "" : $"entity {fault.Entity}: {fault.Where}, new {fault.New}, old {fault.Old}";
        }
    }

    static Game Playing(PackScript script, byte[][] libraries, PackAct[] acts, Arm arm)
    {
        var first = new int[script.Steps + 2];
        foreach (var act in acts)
            if (act.Step < script.Steps) first[act.Step + 1]++;
        for (var step = 0; step <= script.Steps; step++) first[step + 1] += first[step];
        return new Game(script, libraries, [arm, arm], acts, first, new PackTally());
    }

    static Arm Straight(PackScript script, byte[][] libraries)
    {
        var arm = new Arm("straight", libraries[0], script, 0, script.References[0].Set);
        arm.Players.KeepHandovers = true;
        return arm;
    }

    static PackAct[] Wrong(PackScript script, int seed)
    {
        var random = new Random(seed);
        var acts = new List<PackAct>();
        foreach (var act in script.Sorted())
        {
            if (act.Op is PackOp.Reload || random.Next(3) == 0) continue;
            acts.Add(random.Next(3) == 0 ? act with { Entity = random.Next(script.Rows) } : act);
            if (random.Next(6) == 0) acts.Add(new PackAct(PackOp.StopAll) { Step = act.Step, Frame = act.Frame, At = act.At, Entity = random.Next(script.Rows) });
        }
        return acts.ToArray();
    }

    public static PackFault? Rewind(Journey journey, byte[][] libraries, JourneyTally tally)
    {
        var script = journey.Script;
        var right = script.Sorted();
        var seen = new ulong[script.Steps + 1][];
        var ways = new bool[script.Steps + 1];
        using (var straight = Straight(script, libraries))
        {
            var game = Playing(script, libraries, right, straight);
            ways[0] = true;
            seen[0] = game.Seen(straight);
            for (var t = 0; t < script.Steps; t++)
            {
                game.Step = t;
                ways[t + 1] = game.Tick(straight, ways[t], false, null);
                seen[t + 1] = game.Seen(straight);
            }
        }
        using var arm = new Arm("rewound", libraries[0], script, script.Workers, script.New);
        var doing = "start";
        var now = 0;
        try
        {
            using var buffer = journey.Open(arm.Players);
            foreach (var column in arm.Columns)
                typeof(RewindBuffer).GetMethods().Single(static m => m.Name == "Keep" && m.GetParameters().Length == 1).MakeGenericMethod(column.Type).Invoke(buffer, [column.Values]);
            var over = new ulong[]?[script.Steps + 2];
            var main = Playing(script, libraries, right, arm);
            PackFault? fault = null;

            bool Agrees(string where, long tick, bool played = false)
            {
                if (fault != null) return false;
                var mine = main.Seen(arm);
                var theirs = over[tick] ?? seen[tick];
                for (var p = 0; p < mine.Length; p++)
                {
                    if (mine[p] == (played || p < mine.Length - 1 ? theirs[p] : TlStateHash.Seed)) continue;
                    var name = p < arm.Columns.Count ? arm.Columns[p].Name : (mine.Length - p) switch { 4 => "slots, keys or motion history", 3 => "playing bits", 2 => "dropped counts", _ => "events" };
                    var detail = "";
                    if (over[tick] == null)
                    {
                        using var straight = Straight(script, libraries);
                        var game = Playing(script, libraries, right, straight);
                        var way = true;
                        for (var t = 0; t < tick; t++)
                        {
                            game.Step = t;
                            way = game.Tick(straight, way, false, null);
                        }
                        detail = main.Explain(arm, straight);
                    }
                    fault = new PackFault(now, -1, $"{where} at tick {tick} of {buffer.Oldest} to {buffer.Latest}: {name}", detail, "");
                    return false;
                }
                return true;
            }

            bool Land(long tick)
            {
                tally.Landings++;
                tally.Farthest = Math.Max(tally.Farthest, buffer.Latest - tick);
                doing = $"go from {buffer.Now} to {tick} of {buffer.Oldest} to {buffer.Latest}";
                if (!buffer.GoTo(tick)) throw new InvalidOperationException("GoTo refused.");
                return Agrees("after going to", tick);
            }

            long To(int back) => Math.Max(buffer.Oldest, buffer.Latest - back);

            void Meddle(Random random)
            {
                if (!buffer.Looking || random.Next(3) != 0) return;
                doing = $"meddle at {buffer.Now}";
                var entity = random.Next(script.Rows);
                switch (random.Next(4))
                {
                    case 0:
                        var column = arm.Columns[random.Next(arm.Columns.Count)];
                        (column.At)[random.Next(column.Stride * (column.Type == typeof(Ledger) ? 1 : script.Rows))] ^= 1;
                        break;
                    case 1:
                        arm.Players.StopAll(entity);
                        break;
                    case 2:
                        if (arm.Params is { } values) values.ValuesOf(entity)[random.Next(3)] ^= 1;
                        break;
                    default:
                        arm.World.Tick(arm.Players, random.Next(2) == 0, arm.Workers);
                        arm.Discard();
                        break;
                }
            }

            bool Look(Trip trip)
            {
                var random = new Random(trip.Seed);
                if (!Land(To(trip.Back))) return false;
                for (var n = random.Next(4); n > 0; n--)
                    switch (random.Next(3))
                    {
                        case 0:
                            if (!Land(buffer.Oldest + random.NextInt64(buffer.Latest - buffer.Oldest + 1))) return false;
                            break;
                        case 1:
                            for (var k = random.Next(1, 20); k > 0 && buffer.Now > buffer.Oldest; k--)
                            {
                                Meddle(random);
                                if (!Land(buffer.Now - 1)) return false;
                            }
                            break;
                        default:
                            for (var k = random.Next(1, 20); k > 0 && buffer.Now < buffer.Latest; k--)
                            {
                                Meddle(random);
                                if (!Land(buffer.Now + 1)) return false;
                            }
                            break;
                    }
                if (buffer.Looking && random.Next(2) == 0) for (var k = 0; k < 3 && buffer.Now > buffer.Oldest; k++) { buffer.Back(); if (!Agrees("after stepping back", buffer.Now)) return false; }
                doing = "return";
                buffer.Return();
                tally.Looks++;
                return Agrees("after returning", buffer.Latest);
            }

            void Record()
            {
                doing = "record";
                var oldest = buffer.Oldest;
                buffer.Record();
                if (buffer.Oldest == buffer.Latest) tally.Restarts++;
                over[buffer.Latest - 1] = over[buffer.Latest] = null;
                tally.Steps++;
                tally.Bytes = Math.Max(tally.Bytes, buffer.NativeBytes);
                tally.Packed += script.Packed(arm.Kinds);
                tally.Entities += script.Rows;
            }

            var next = 0;
            var reach = 0L;
            while (buffer.Latest < script.Steps && fault == null)
            {
                now = main.Step = (int)buffer.Latest;
                Action? between = null;
                Trip? cut = null;
                while (next < journey.Trips.Count && journey.Trips[next].At < now) next++;
                if (next < journey.Trips.Count && journey.Trips[next].At == now && now >= reach)
                {
                    var trip = journey.Trips[next++];
                    reach = now;
                    doing = trip.ToString();
                    switch (trip.Kind)
                    {
                        case TripKind.Look:
                            if (!Look(trip)) return fault;
                            break;
                        case TripKind.Cut:
                            if (!Land(To(trip.Back))) return fault;
                            doing = "resume";
                            buffer.Resume();
                            tally.Resumes++;
                            if (!Agrees("after resuming", buffer.Latest)) return fault;
                            continue;
                        case TripKind.Wrong:
                        {
                            var other = Playing(script, libraries, Wrong(script, trip.Seed), arm);
                            var way = ways[now];
                            var made = 0;
                            for (; made < trip.Length && buffer.Latest < script.Steps && buffer.Latest - now < journey.Ticks && buffer.Oldest <= now; made++)
                            {
                                other.Step = (int)buffer.Latest;
                                doing = $"wrong step {other.Step} of {trip}";
                                way = other.Tick(arm, way, made == 0 && over[now] != null, null);
                                arm.Discard();
                                Record();
                            }
                            if (buffer.Oldest > now) return null;
                            var from = Math.Max(buffer.Oldest, now - (trip.Seed % 3 == 0 ? trip.Back : 0));
                            tally.Wrong += made;
                            if (!Land(from)) return fault;
                            doing = "resume after wrong steps";
                            buffer.Resume();
                            tally.Resumes++;
                            if (!Agrees("after resuming from wrong steps", from)) return fault;
                            continue;
                        }
                        default:
                            cut = trip.Kind == TripKind.EarlyCut ? trip : null;
                            between = () =>
                            {
                                var mine = main.Seen(arm);
                                if (cut is { } gone)
                                {
                                    if (!Land(Math.Max(buffer.Oldest, Math.Min(buffer.Latest - 1, buffer.Latest - gone.Back)))) return;
                                    doing = "resume between";
                                    buffer.Resume();
                                    tally.Resumes++;
                                    Agrees("after resuming with writes on top", buffer.Latest);
                                    return;
                                }
                                over[buffer.Latest] = mine;
                                Look(trip);
                            };
                            break;
                    }
                }
                if (cut != null && buffer.Oldest == buffer.Latest || between != null && right.Any(act => act.Step == now && act.Op == PackOp.Reload)) (between, cut) = (null, null);
                if (cut != null)
                {
                    doing = "acts before a cut";
                    main.Before(arm, ways[now], over[now] != null);
                    between!();
                    arm.Discard();
                    continue;
                }
                doing = "step";
                ways[now + 1] = main.Tick(arm, ways[now], over[now] != null, between);
                if (fault != null) return fault;
                Record();
                if (buffer.Latest != now + 1) throw new InvalidOperationException("Record did not add one tick.");
                Agrees("after playing", buffer.Latest, true);
            }
            if (fault == null && buffer.Oldest < buffer.Latest)
                for (var tick = buffer.Oldest; tick <= buffer.Latest; tick += Math.Max(1, (buffer.Latest - buffer.Oldest) / 50)) if (!Land(tick)) break;
            if (fault != null || (script.Seed & 2) != 0) return fault;
            var last = new Random(script.Seed);
            var stop = buffer.Oldest + last.NextInt64(buffer.Latest - buffer.Oldest + 1);
            while (over[stop] != null) stop++;
            if (!Land(stop)) return fault;
            doing = $"play on from {stop} without a kind store";
            buffer.Resume();
            buffer.Dispose();
            using var alone = Straight(script, libraries);
            var same = Playing(script, libraries, right, alone);
            var turn = true;
            for (same.Step = 0; same.Step < stop; same.Step++) turn = same.Tick(alone, turn, false, null);
            arm.Kinds.Dispose();
            alone.Kinds.Dispose();
            for (var step = 0; step < 100; step++)
            {
                if (last.Next(16) == 0) turn = !turn;
                arm.World.Advance(arm.Players, turn);
                alone.World.Advance(alone.Players, turn);
                var differs = main.Explain(arm, alone);
                if (differs != "") return new PackFault((int)stop, -1, $"{step + 1} ticks after losing the kind store at tick {stop}", differs, "");
            }
            tally.Alone++;
            return null;
        }
        catch (Exception error)
        {
            return new PackFault(now, -1, "exception during " + doing, error.GetType().Name + ": " + error.Message, error.StackTrace ?? "");
        }
    }

    public static PackFault? Rollback(Journey journey, byte[][] libraries, JourneyTally tally)
    {
        const int Sync = 64;
        var script = journey.Script;
        var right = script.Sorted().Where(static act => act.Op != PackOp.Reload).ToArray();
        var random = new Random(script.Seed * 31 + journey.Ticks);
        var often = new[] { 5, 30, 100 }[random.Next(3)];
        var arrives = new int[right.Length];
        for (var a = 0; a < right.Length; a++)
        {
            var at = right[a].Step;
            arrives[a] = random.Next(100) >= often ? at : Math.Min(at + random.Next(1, journey.Ticks), (at / Sync + 1) * Sync);
        }
        var seen = new ulong[script.Steps + 1][];
        using (var straight = Straight(script, libraries))
        {
            var game = Playing(script, libraries, right, straight);
            var forward = true;
            for (var t = 0; t < script.Steps; t++)
            {
                game.Step = t;
                forward = game.Tick(straight, forward, false, null);
                seen[t + 1] = game.Seen(straight);
            }
        }
        using var arm = new Arm("client", libraries[0], script, script.Workers, script.New);
        var now = 0;
        try
        {
            using var buffer = journey.Open(arm.Players);
            foreach (var column in arm.Columns)
                typeof(RewindBuffer).GetMethods().Single(static m => m.Name == "Keep" && m.GetParameters().Length == 1).MakeGenericMethod(column.Type).Invoke(buffer, [column.Values]);
            var ways = new bool[script.Steps + 1];
            ways[0] = true;
            Game game = null!;

            void Play()
            {
                var t = game.Step = (int)buffer.Latest;
                arm.Discard();
                ways[t + 1] = game.Tick(arm, ways[t], false, null);
                buffer.Record();
                tally.Steps++;
                tally.Packed += script.Packed(arm.Kinds);
                tally.Entities += script.Rows;
            }

            for (now = 0; now <= script.Steps; now++)
            {
                game = Playing(script, libraries, right.Where((_, a) => arrives[a] <= now || now == script.Steps).ToArray(), arm);
                var from = now;
                var waiting = 0;
                for (var a = 0; a < right.Length; a++)
                {
                    if (right[a].Step >= now) continue;
                    if (arrives[a] == now || now == script.Steps && arrives[a] > now) from = Math.Min(from, right[a].Step);
                    if (arrives[a] > now && now < script.Steps) waiting++;
                }
                if (from < now)
                {
                    if (!buffer.Again(from, Play)) throw new InvalidOperationException($"Can't go back {now - from} ticks.");
                    tally.Landings++;
                    tally.Wrong += now - from;
                    tally.Farthest = Math.Max(tally.Farthest, now - from);
                }
                if (now != 0 && waiting == 0)
                {
                    var mine = game.Seen(arm);
                    tally.Looks++;
                    for (var p = 0; p < mine.Length; p++)
                        if (mine[p] != seen[now][p]) return new PackFault(now, -1, $"after going back {now - from} at tick {now}: part {p} of {mine.Length}", "", "");
                }
                if (now < script.Steps) Play();
            }
            return null;
        }
        catch (Exception error)
        {
            return new PackFault(now, -1, "exception", error.GetType().Name + ": " + error.Message, error.StackTrace ?? "");
        }
    }

    sealed partial class Game
    {
        public void Before(Arm arm, bool forward, bool early)
        {
            int i = first[Step], end = first[Step + 1];
            while (end > i && acts[end - 1].Frame > 0) end--;
            if (!early) Do([arm], ref i, end, 0, 0, ref forward);
        }
    }
}
