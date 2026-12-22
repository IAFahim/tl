using System.Runtime.InteropServices;
using KindPure;
using Tl;

namespace SimdColumns;

public sealed unsafe class Data : IDisposable
{
    public readonly int Rows;
    readonly byte* _memory;
    public Bodies Bodies;

    public Data(int rows)
    {
        Rows = rows;
        var room = ((long)rows * 8 + 127) & ~63L;
        _memory = (byte*)NativeMemory.AlignedAlloc((nuint)(room * 5), 64);
        NativeMemory.Clear(_memory, (nuint)(room * 5));
        Bodies = new Bodies { Motion = (Motion*)_memory, WalkStat = (WalkStat*)(_memory + room), JumpPower = (JumpPower*)(_memory + 2 * room), Stamina = (Stamina*)(_memory + 3 * room), Health = (Health*)(_memory + 4 * room) };
        for (var e = 0; e < rows; e++)
        {
            Bodies.WalkStat[e].Value = 1f + e % 7 * 0.13f;
            Bodies.JumpPower[e].Value = 1f + e % 5 * 0.21f;
            Bodies.Health[e].Value = 1_000_000;
        }
    }

    public string? Differs(Data other)
    {
        for (var e = 0; e < Rows; e++)
        {
            ref var a = ref Bodies;
            ref var b = ref other.Bodies;
            if (Bits(a.Motion[e].X) != Bits(b.Motion[e].X)) return $"entity {e} Motion.X {a.Motion[e].X:R} {b.Motion[e].X:R}";
            if (Bits(a.Motion[e].Y) != Bits(b.Motion[e].Y)) return $"entity {e} Motion.Y {a.Motion[e].Y:R} {b.Motion[e].Y:R}";
            if (a.Stamina[e].Value != b.Stamina[e].Value) return $"entity {e} Stamina {a.Stamina[e].Value} {b.Stamina[e].Value}";
            if (a.Health[e].Value != b.Health[e].Value) return $"entity {e} Health {a.Health[e].Value} {b.Health[e].Value}";
        }
        return null;
    }

    static int Bits(float value) => BitConverter.SingleToInt32Bits(value);

    public void Dispose() => NativeMemory.AlignedFree(_memory);
}

public sealed unsafe class Today : IDisposable
{
    public readonly TimelineWorld World;
    public readonly PlaybackTable Players;
    readonly KindStore _store;
    readonly Data _data;

    public static string[] KindNames { get; } = typeof(WalkTrack).Assembly.GetTypes().Where(static t => t.Namespace == "KindPure" && t.IsDefined(typeof(TimelineKindAttribute), false)).Select(static t => t.FullName!).OrderBy(static n => n, StringComparer.Ordinal).ToArray();

    public Today(byte[] library, Data data, int slots)
    {
        _data = data;
        World = new TimelineWorld(library);
        Players = new PlaybackTable(data.Rows, slots);
        var reach = new ulong[data.Rows];
        Array.Fill(reach, (1ul << KindNames.Length) - 1);
        _store = new KindStore(World, Players, KindNames, reach);
    }

    public void Step(bool forward, TlWorkers? workers = null)
    {
        World.Tick(Players, forward, workers);
        ref var b = ref _data.Bodies;
        var n = _data.Rows;
        var m = new Movement { Motion = new(b.Motion, n), WalkStat = new(b.WalkStat, n), JumpPower = new(b.JumpPower, n), Stamina = new(b.Stamina, n) };
        var v = new Vitals { Health = new(b.Health, n) };
        if (workers is null)
        {
            m.Run(World, Players, forward);
            v.Run(World, Players, forward);
            return;
        }
        m.Run(World, Players, forward, workers);
        v.Run(World, Players, forward, workers);
    }

    public string? Differs(Columns columns)
    {
        var view = Players.View;
        for (var e = 0; e < _data.Rows; e++)
            for (var k = 0; k < Math.Max(view.CountOf(e), 1); k++)
            {
                var s = k < view.CountOf(e) ? *view.SlotOf(e, k) : default;
                var live = s.Timeline != 0 && (s.Flags & PlaybackFlags.Stopping) == 0;
                var mine = columns.Read(e, k);
                if (!live && mine.Timeline == 0) continue;
                if (!live || mine.Timeline != s.Timeline || mine.Tick != s.Tick || mine.Live != ((s.Flags & PlaybackFlags.Paused) == 0))
                    return $"entity {e} slot {k} tl {s.Timeline}@{s.Tick} {s.Flags} columns {mine}";
            }
        return null;
    }

    public void Dispose()
    {
        _store.Dispose();
        Players.Dispose();
        World.Dispose();
    }
}
