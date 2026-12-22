using KindPure;
using Tl;

namespace SharedPlaybacks;

public sealed unsafe class Columns : IDisposable
{
    public readonly int Count;
    public readonly PureColumns At;

    public Columns(int count)
    {
        Count = count;
        At = new PureColumns(Memory.Zeroed<Motion>(count), Memory.Zeroed<WalkStat>(count), Memory.Zeroed<JumpPower>(count), Memory.Zeroed<Stamina>(count), Memory.Zeroed<Health>(count));
        for (var e = 0; e < count; e++)
        {
            At.Walk[e].Value = 1f;
            At.Jump[e].Value = 1f;
            At.Health[e].Value = 1_000_000;
        }
    }

    public static string? Differ(Columns a, Columns b)
    {
        for (var e = 0; e < a.Count; e++)
        {
            if (Bits(a.At.Motion[e].X) != Bits(b.At.Motion[e].X)) return $"entity {e} motion.X {a.At.Motion[e].X:R} against {b.At.Motion[e].X:R}";
            if (Bits(a.At.Motion[e].Y) != Bits(b.At.Motion[e].Y)) return $"entity {e} motion.Y {a.At.Motion[e].Y:R} against {b.At.Motion[e].Y:R}";
            if (a.At.Stamina[e].Value != b.At.Stamina[e].Value) return $"entity {e} stamina {a.At.Stamina[e].Value} against {b.At.Stamina[e].Value}";
            if (a.At.Health[e].Value != b.At.Health[e].Value) return $"entity {e} health {a.At.Health[e].Value} against {b.At.Health[e].Value}";
        }
        return null;

        static int Bits(float value) => BitConverter.SingleToInt32Bits(value);
    }

    public ulong Hash()
    {
        var h = TlStateHash.Begin();
        for (var e = 0; e < Count; e++)
        {
            h.Float(At.Motion[e].X);
            h.Float(At.Motion[e].Y);
            h.Int(At.Stamina[e].Value);
            h.Int(At.Health[e].Value);
        }
        return h.Value;
    }

    public void Dispose()
    {
        foreach (var at in new nint[] { (nint)At.Motion, (nint)At.Walk, (nint)At.Jump, (nint)At.Stamina, (nint)At.Health }) Memory.Free((void*)at);
    }
}

public sealed unsafe class TodaysTl : IDisposable
{
    public readonly TimelineWorld World;
    public readonly PlaybackTable Players;
    public readonly KindStore Store;
    readonly int _entities;

    public TodaysTl(byte[] library, int entities, int slots)
    {
        var names = typeof(WalkTrack).Assembly.GetTypes().Where(static t => t.Namespace == "KindPure" && t.IsDefined(typeof(TimelineKindAttribute), false)).Select(static t => t.FullName!).OrderBy(static n => n, StringComparer.Ordinal).ToArray();
        var reach = new ulong[entities];
        Array.Fill(reach, (1ul << names.Length) - 1);
        _entities = entities;
        World = new TimelineWorld(library);
        Players = new PlaybackTable(entities, slots);
        Store = new KindStore(World, Players, names, reach);
    }

    public void Step(in PureColumns c, TlWorkers? workers = null)
    {
        World.Tick(Players, true, workers);
        var movement = new Movement { Motion = new(c.Motion, _entities), WalkStat = new(c.Walk, _entities), JumpPower = new(c.Jump, _entities), Stamina = new(c.Stamina, _entities) };
        var vitals = new Vitals { Health = new(c.Health, _entities) };
        if (workers == null)
        {
            movement.Run(World, Players, true);
            vitals.Run(World, Players, true);
            return;
        }
        movement.Run(World, Players, true, workers);
        vitals.Run(World, Players, true, workers);
    }

    public void Dispose()
    {
        Store.Dispose();
        Players.Dispose();
        World.Dispose();
    }

    public static BakedTimeline[] Bake(byte[] library, bool loops, int stretch)
    {
        var rows = 0;
        var baked = new BakedTimeline[Shapes.TimelineCount];
        for (var t = 0; t < baked.Length; t++)
        {
            baked[t] = new BakedTimeline(new BakedTick[Shapes.DurationOf(t, stretch)], new BakedTick[Shapes.DurationOf(t, stretch)], loops);
            rows += baked[t].Ticks.Length;
        }
        using var tl = new TodaysTl(library, rows, 1);
        using var columns = new Columns(rows);
        for (int t = 0, e = 0; t < baked.Length; t++)
            for (var tick = 0; tick < baked[t].Ticks.Length; tick++) tl.Players.Start(e++, (ushort)(t + 1), (ushort)tick);
        tl.Step(in columns.At);
        var fill = new TlSystems.TlSystem_SharedPlaybacks_global__KindPure_Movement.KindFill { Store = tl.Store };
        tl.Store.Join("KindPure.Lift", sizeof(float), "KindPure.Jump.Evaluate:0", 0, out var liftPart);
        tl.Store.Join("KindPure.Locomotion", sizeof(Speed), "KindPure.Walk.Evaluate:0", 0, out var speedPart);
        var lifts = tl.Store.SpanValues(tl.Store.IndexOf("KindPure.Lift"), liftPart, ref fill);
        var speeds = tl.Store.SpanValues(tl.Store.IndexOf("KindPure.Locomotion"), speedPart, ref fill);
        for (var pass = 0; pass < 2; pass++)
        {
            for (int t = 0, e = 0; t < baked.Length; t++)
            {
                var duration = baked[t].Ticks.Length;
                for (var start = 0; start < duration; start++, e++)
                {
                    var tick = start + pass;
                    if (tick < duration || loops)
                    {
                        tick %= duration;
                        var head = lifts->HeadOf((ushort)(t + 1), (ushort)tick);
                        var hasSpeed = (*head >> speeds->Shift & 2) != 0;
                        var speed = hasSpeed ? *(Speed*)((byte*)head + speeds->Front) : default;
                        var lift = (*head >> lifts->Shift & 2) != 0 ? *(float*)((byte*)head + lifts->Front) : -0f;
                        (pass == 0 ? baked[t].Entries : baked[t].Ticks)[tick] = new BakedTick(lift, hasSpeed, speed.Value, speed.Priority, 1_000_000 - columns.At.Health[e].Value, columns.At.Stamina[e].Value);
                    }
                    columns.At.Health[e].Value = 1_000_000;
                    columns.At.Stamina[e].Value = 0;
                }
                if (pass == 1 && !loops) baked[t].Ticks[0] = baked[t].Entries[0];
            }
            if (pass == 0) tl.Step(in columns.At);
        }
        return baked;
    }
}
