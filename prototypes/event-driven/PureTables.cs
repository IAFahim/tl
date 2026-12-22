using System.Numerics;
using System.Runtime.InteropServices;
using KindPure;
using Tl;
using Tl.Gen.Tlb;

namespace EventDriven;

public sealed class PureTables<TSum> where TSum : unmanaged, INumber<TSum>
{
    public readonly SumMode Mode;
    public readonly Lane[] Lanes;
    public readonly (ushort[] Ticks, int[] First)[] EdgeSets;
    public readonly TSum[] Lifts;
    public readonly sbyte[] LiftCounts;
    public readonly Speed[] Picks;
    public readonly int[] Hurts, Stats;
    public readonly Segment<TSum>[] Segments;
    public readonly int[] SegmentBase;
    public readonly byte[] SegmentAt;
    public readonly byte TopPriority;
    public readonly int Rows;

    public PureTables(IReadOnlyList<TypedTimeline> timelines, SumMode mode)
    {
        Mode = mode;
        var n = timelines.Count;
        Lanes = new Lane[n * 2];
        var names = new Dictionary<string, int>();
        var channels = new Dictionary<string, byte>();
        for (var t = 0; t < n; t++)
        {
            names[timelines[t].Name!] = t;
            Rows += (int)timelines[t].Duration;
        }
        var rows = 0;
        var ticks = Array.ConvertAll(new int[PureHeld<TSum>.Kinds], static _ => new List<ushort>());
        var first = Array.ConvertAll(new int[PureHeld<TSum>.Kinds], _ => new int[n * 2 + 1]);
        var (lifts, counts, picks, hurts, stats) = (new List<TSum>(), new List<sbyte>(), new List<Speed>(), new List<int>(), new List<int>());
        var segments = new List<Segment<TSum>>();
        SegmentAt = new byte[Rows * 2];
        SegmentBase = new int[(Rows * 2 >> 6) + 1];
        for (var l = 0; l < n * 2; l++)
        {
            var timeline = timelines[l % n];
            var duration = (int)timeline.Duration;
            var mirrored = l >= n;
            var channel = (byte)0;
            if (timeline.Channel is { } named && !channels.TryGetValue(named, out channel)) channels[named] = channel = (byte)(channels.Count + 1);
            Lanes[l] = new Lane
            {
                Rows = rows, Duration = duration, Mirror = (ushort)(mirrored ? l - n : l + n),
                Next = (ushort)(timeline.Next is { } next ? names[next] + 1 + (mirrored ? n : 0) : 0), Loops = timeline.Loops ? (byte)1 : (byte)0,
                Holds = timeline.Hold ? (byte)1 : (byte)0, Channel = channel, Mirrored = mirrored ? (byte)1 : (byte)0,
            };
            var values = new Segment<TSum>[duration];
            var pulses = new (int Damage, int Stat)[duration];
            for (var tick = 0; tick < duration; tick++) values[tick] = Evaluate(timeline, mirrored ? duration - 1 - tick : tick, mirrored, out pulses[tick]);
            for (var tick = 0; tick < duration; tick++)
            {
                if ((rows & 63) == 0) SegmentBase[rows >> 6] = Math.Max(0, tick == 0 || !Same(values[tick], values[tick - 1]) ? segments.Count : segments.Count - 1);
                if (tick == 0 || !Same(values[tick], values[tick - 1])) segments.Add(values[tick]);
                SegmentAt[rows] = checked((byte)(segments.Count - 1 - SegmentBase[rows++ >> 6]));
                TopPriority = Math.Max(TopPriority, values[tick].Priority);
                if (tick == 0 && !timeline.Loops) continue;
                var from = values[tick == 0 ? duration - 1 : tick - 1];
                var to = values[tick];
                Mark(to.Lift != from.Lift, 0, lifts, to.Lift - from.Lift);
                Mark(to.Lifts != from.Lifts, 1, counts, (sbyte)(to.Lifts - from.Lifts));
                Mark(to.Priority != from.Priority || to.Speed != from.Speed, 2, picks, new Speed { Value = to.Speed, Priority = to.Priority });
                Mark(pulses[tick].Damage != 0, 3, hurts, pulses[tick].Damage);
                Mark(pulses[tick].Stat != 0, 4, stats, pulses[tick].Stat);

                void Mark<T>(bool changes, int kind, List<T> values, T value)
                {
                    if (!changes) return;
                    ticks[kind].Add((ushort)tick);
                    values.Add(value);
                }
            }
            for (var k = 0; k < ticks.Length; k++) first[k][l + 1] = ticks[k].Count;
        }
        for (var l = 0; l < n * 2; l++) Lanes[l].Backs = Lanes[Lanes[l].Mirror].Rows + Lanes[l].Duration - 1;
        EdgeSets = ticks.Select((t, k) => (t.ToArray(), first[k])).ToArray();
        (Lifts, LiftCounts, Picks, Hurts, Stats) = (lifts.ToArray(), counts.ToArray(), picks.ToArray(), hurts.ToArray(), stats.ToArray());
        Segments = segments.ToArray();
    }

    static bool Same(in Segment<TSum> a, in Segment<TSum> b)
        => MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(in a, 1)).SequenceEqual(MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(in b, 1)));

    static Segment<TSum> Evaluate(TypedTimeline timeline, int tick, bool backward, out (int Damage, int Stat) pulse)
    {
        var row = new Segment<TSum>();
        var speed = default(Speed);
        var lift = -0f;
        pulse = default;
        foreach (var track in timeline.Tracks.OrderBy(t => WindowStart(t, tick)))
        {
            if (track.Type == typeof(ArcTrack) && Frame<ArcTrack, ArcClip>(track, tick, backward, out var arc, out _))
            {
                Jump.Fold(in arc, out var value);
                Lift.Combine(ref lift, Jump.Evaluate(in value));
                row.Lifts = 1;
            }
            else if (track.Type == typeof(WalkTrack) && Frame<WalkTrack, WalkClip>(track, tick, backward, out var walk, out _))
            {
                var next = Walk.Evaluate(in walk);
                if (next.Priority == byte.MaxValue) throw new NotSupportedException("Priority 255 is reserved by the prototype.");
                if (row.Priority == 0) speed = next;
                else Locomotion.Combine(ref speed, in next);
                row.Priority = (byte)(speed.Priority + 1);
            }
            else if (track.Type == typeof(HitTrack) && Frame<HitTrack, HitClip>(track, tick, backward, out var hit, out var struck))
            {
                var amount = Hit.Start(in hit);
                row.Damage += amount;
                if (struck) pulse.Damage += amount;
            }
            else if (track.Type == typeof(StatTrack) && Frame<StatTrack, StatClip>(track, tick, backward, out var stat, out var changed))
            {
                var delta = ChangeStat.Start(in stat);
                row.Stat += delta;
                if (changed) pulse.Stat += delta;
            }
        }
        row.Speed = speed.Value;
        row.Lift = row.Lifts == 0 ? TSum.Zero : TSum.CreateTruncating(lift);
        return row;
    }

    static uint WindowStart(TypedTrack track, int tick)
    {
        var start = uint.MaxValue;
        foreach (var clip in track.Clips)
        {
            if (clip.Start <= tick && (start == uint.MaxValue || clip.Start > start)) start = clip.Start;
            if (clip.End <= tick && (start == uint.MaxValue || clip.End > start)) start = clip.End;
        }
        return start;
    }

    static bool Frame<TTrack, TClip>(TypedTrack track, int tick, bool backward, out Frame<TTrack, TClip> frame, out bool starts)
        where TTrack : unmanaged, IBlend<TClip> where TClip : unmanaged
    {
        frame = default;
        starts = false;
        TypedClip? first = null, second = null;
        foreach (var clip in track.Clips)
            if (tick >= clip.Start && tick < clip.End) { if (first == null) first = clip; else second = clip; }
        if (first == null) return false;
        var data = MemoryMarshal.Read<TTrack>(track.Data);
        var value = MemoryMarshal.Read<TClip>(first.Data);
        if (second != null)
        {
            var span = first.End - second.Start;
            data.Blend(in value, MemoryMarshal.Read<TClip>(second.Data), span <= 1 ? 0.5f : (tick - second.Start) / (float)(span - 1), out value);
        }
        starts = first.Start == tick;
        frame = new Frame<TTrack, TClip>(in data, in value, (ushort)tick, (ushort)(first.End - first.Start), (ushort)(tick - first.Start), 0, backward ? FrameFlags.Reverse : FrameFlags.None);
        return true;
    }
}

public static class SumCertificate
{
    public static SumMode For(IReadOnlyList<TypedTimeline> timelines, int slotsPerEntity)
    {
        var tables = new PureTables<double>(timelines, SumMode.Double);
        var most = 0d;
        var unit = 1024;
        foreach (var row in tables.Segments)
        {
            if (row.Lift == 0) continue;
            most = Math.Max(most, Math.Abs(row.Lift));
            var bits = BitConverter.DoubleToInt64Bits(row.Lift);
            unit = Math.Min(unit, (int)(bits >> 52 & 2047) - 1075 + BitOperations.TrailingZeroCount(bits & 0xF_FFFF_FFFF_FFFF | 1L << 52));
        }
        var range = most * Math.Max(2, slotsPerEntity) / Math.Pow(2, unit);
        return range <= 1 << 24 ? SumMode.Float : range <= 1L << 53 ? SumMode.Double : SumMode.Refold;
    }
}
