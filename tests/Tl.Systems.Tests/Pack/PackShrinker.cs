using System.Diagnostics;
using Tl.Gen.Tlb;

namespace Tl.Systems.Tests;

sealed class PackShrinker(Func<PackScript, PackFault?> play, double seconds)
{
    readonly Stopwatch _watch = Stopwatch.StartNew();
    PackScript _best = null!;
    PackFault _fault = null!;

    internal (PackScript Script, PackFault Fault) Shrink(PackScript script, PackFault fault)
    {
        (_best, _fault) = (script, fault);
        Cut();
        Try(_best.With(watch: 1));
        Try(_best.With(workers: 0));
        Try(_best.With(slow: false));
        Try(_best.With(reach: 0));
        Try(_best.With(mute: 0));
        Try(_best.With(limit: 65536));
        if (_fault.Entity >= 0) Try(_best.With(acts: Only(_fault.Entity)));
        Entities();
        Fewer();
        Rename();
        Rows();
        Gaps();
        Tracks();
        Fewer();
        Gaps();
        Values();
        Fewer();
        return (_best, _fault);
    }

    bool Spent => _watch.Elapsed.TotalSeconds > seconds;

    bool Try(PackScript script)
    {
        if (Spent) return false;
        PackFault? fault;
        try { fault = play(script); }
        catch (Exception error) when (error is BakeDiagnosticException or ArgumentException or InvalidOperationException) { return false; }
        if (fault is null || Cause(fault) != Cause(_fault) || fault.Where.Contains("reference") && fault.Where.StartsWith("exception", StringComparison.Ordinal)) return false;
        (_best, _fault) = (script, fault);
        Cut();
        return true;
    }

    static string Cause(PackFault fault) => fault.Where.StartsWith("column", StringComparison.Ordinal) ? fault.Where : fault.Where.Split(' ')[0];

    void Cut()
    {
        if (_fault.Step + 1 >= _best.Steps) return;
        _best = _best.With(steps: _fault.Step + 1, acts: _best.Acts.Where(a => a.Step <= _fault.Step).ToList());
    }

    static bool Global(PackOp op) => op >= PackOp.Flip;

    List<PackAct> Only(int entity) => _best.Acts.Where(a => Global(a.Op) || a.Entity == entity).ToList();

    void Entities()
    {
        var all = _best.Acts.Where(static a => !Global(a.Op)).Select(static a => a.Entity).Distinct().ToList();
        for (var size = all.Count / 2; size > 0 && !Spent; size /= 2)
            for (var i = 0; i < all.Count && !Spent;)
            {
                var gone = all.Skip(i).Take(size).ToHashSet();
                if (gone.Count < all.Count && Try(_best.With(acts: _best.Acts.Where(a => Global(a.Op) || !gone.Contains(a.Entity)).ToList()))) all.RemoveRange(i, gone.Count);
                else i += size;
            }
    }

    void Fewer()
    {
        for (var again = true; again && !Spent;)
        {
            again = false;
            for (var size = Math.Max(1, _best.Acts.Count / 2); size > 0 && !Spent; size /= 2)
                for (var i = 0; i < _best.Acts.Count && !Spent;)
                {
                    var end = _best.Acts.Count - i;
                    var start = Math.Max(0, end - size);
                    var rest = _best.Acts.Where((_, at) => at < start || at >= end).ToList();
                    if (Try(_best.With(acts: rest))) again = true;
                    else i += size;
                }
        }
    }

    void Rename()
    {
        var used = _best.Acts.Where(static a => !Global(a.Op)).Select(static a => a.Entity).Distinct().Order().ToList();
        Try(_best.With(rows: Math.Max(1, used.Count), acts: _best.Acts.Select(a => Global(a.Op) ? a : a with { Entity = used.IndexOf(a.Entity) }).ToList()));
    }

    void Rows()
    {
        var most = _best.Acts.Where(static a => !Global(a.Op)).Select(static a => a.Entity).DefaultIfEmpty().Max() + 1;
        if (most < _best.Rows && !Try(_best.With(rows: most)))
            while (_best.Rows / 2 > most && Try(_best.With(rows: _best.Rows / 2))) { }
        foreach (var slots in new[] { 1, 2, 4, 8, 16, 64 })
            if (slots < _best.Slots && Try(_best.With(slots: slots))) break;
    }

    void Gaps()
    {
        var steps = _best.Acts.Select(static a => a.Step).Append(_best.Steps).Distinct().Order().ToList();
        for (var i = steps.Count - 1; i >= 0 && !Spent; i--)
        {
            var from = steps[i];
            var gap = from - (i == 0 ? 0 : steps[i - 1]) - (i == 0 ? 0 : 1);
            for (var cut = gap; cut > 0 && !Spent;)
            {
                var by = cut;
                if (_best.Steps - by >= 1 && Try(_best.With(steps: _best.Steps - by, acts: _best.Acts.Select(a => a.Step >= from ? a with { Step = a.Step - by } : a).ToList())))
                {
                    from -= by;
                    gap -= by;
                    cut = Math.Min(cut, gap);
                }
                else cut /= 2;
            }
        }
    }

    void Tracks()
    {
        var library = PackLibrary.Make(_best.Flavor, _best.Library, 0, []);
        for (var t = 0; t < library.Timelines.Count; t++)
            for (var k = library.Timelines[t].Tracks.Count - 1; k >= -1 && !Spent; k--)
                Try(_best.With(without: [.. _best.Without, (t, k)]));
    }

    void Values()
    {
        void Each(Func<PackAct, PackAct> change)
        {
            for (var i = 0; i < _best.Acts.Count && !Spent; i++)
            {
                var act = change(_best.Acts[i]);
                if (act == _best.Acts[i]) continue;
                var acts = _best.Acts.ToList();
                acts[i] = act;
                Try(_best.With(acts: acts));
            }
        }
        Each(static a => a with { At = 0 });
        Each(static a => a with { Via = false });
        Each(static a => a with { Key = 0 });
        Each(static a => a with { B = 0 });
        Each(static a => a.Op == PackOp.Detour ? a with { A = 0 } : a);
    }
}
