using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Tl.Gen.CSharp.Analysis;
using Tl.Gen.CSharp.Model;

namespace Tl.Gen.CSharp;

internal sealed class SystemEmitter
{
    readonly StringBuilder _source = new();

    internal static string Emit(IReadOnlyList<SystemAssignment> assignments, string id, int feedKey = 0)
        => new SystemEmitter().EmitSource(assignments, id, feedKey);

    string EmitSource(IReadOnlyList<SystemAssignment> assignments, string id, int feedKey)
    {
        _source.Append("using __PF = Tl.PlaybackFlags;\nusing __FF = Tl.FrameFlags;\nusing __Store = Tl.KindStore;\nusing __KEF = Tl.KindEntryFlags;\nusing __Unsafe = System.Runtime.CompilerServices.Unsafe;\n");
        _source.Append("namespace TlSystems\n");
        _source.Append("{\n");
        W($"internal sealed class TlCompiled_{id} {{ }}");
        var systems = assignments.Select(a => (a, shape: new KernelShape(a, id))).ToArray();
        foreach (var (a, shape) in systems) EmitSystem(a, shape, feedKey);
        _source.Append("}\n");
        foreach (var (a, shape) in systems) EmitRun(a, shape);
        return _source.ToString().Replace("\r\n", "\n");
    }

    void W(string text)
    {
        _source.Append(text.Replace("global::Tl.", "Tl.").Replace("global::System.", "System.").Replace("global::TlSystems.", "TlSystems.")).Append('\n');
    }

    void Open(string header) => W(header + "\n{");

    void Close(int count = 1)
    {
        for (var i = 0; i < count; i++) _source.Append("}\n");
    }

    static ConsumerMethod? FoldOf(SystemConsumer consumer)
    {
        foreach (var method in consumer.Methods)
            if (method.Kind == ConsumerMethodKind.Fold) return method;
        return null;
    }

    void EmitFrameHelper(SystemConsumer consumer, int index)
    {
        Open($"internal static void Frame_{index}(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out {consumer.TrackTypeName} track, out {consumer.ClipTypeName} clip, out Tl.Frame<{consumer.TrackTypeName}, {consumer.ClipTypeName}> frame)");
        W($"track = *({consumer.TrackTypeName}*)trackPtr;");
        W($"clip = *({consumer.ClipTypeName}*)firstPtr;");
        Open("if (secondPtr != null)");
        W($"{consumer.ClipTypeName} __second = *({consumer.ClipTypeName}*)secondPtr;");
        if (consumer.ClipBlendable)
        {
            W("static T __Blend<T>(T first, in T second, float factor) where T : unmanaged, Tl.IBlend<T> { first.Blend(in first, in second, factor, out var result); return result; }");
            W("clip = __Blend(clip, in __second, blend);");
        }
        else if (consumer.TrackBlendable)
            W("track.Blend(in clip, in __second, blend, out clip);");
        else
            W($"throw new System.InvalidOperationException(\"{consumer.ConsumerTypeName}: blended window without IBlend.\");");
        Close();
        W("var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;");
        W("if (withinClip == 0) __flags |= __FF.ClipStart;");
        W("if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;");
        W("if (tick == 0) __flags |= __FF.TimelineStart;");
        W("if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;");
        W($"frame = new Tl.Frame<{consumer.TrackTypeName}, {consumer.ClipTypeName}>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);");
        Close();
    }

    static string Sanitize(string typeName)
    {
        var builder = new StringBuilder();
        foreach (var c in typeName) builder.Append(char.IsLetterOrDigit(c) ? c : '_');
        return builder.ToString();
    }

    static string Bare(string typeName) => typeName.StartsWith("global::", StringComparison.Ordinal) ? typeName.Substring(8) : typeName;

    sealed class KernelShape
    {
        public readonly List<SystemField> Columns = new(), Contexts = new(), Events = new();
        public readonly List<int> UsedColumns = new(), UsedContexts = new();
        public readonly string Safe;

        public KernelShape(SystemAssignment a, string id)
        {
            foreach (var f in a.System.Fields)
                switch (f.Kind)
                {
                    case SystemFieldKind.Column:
                    case SystemFieldKind.ColumnReadOnly: Columns.Add(f); break;
                    case SystemFieldKind.Context: Contexts.Add(f); break;
                    case SystemFieldKind.Events: Events.Add(f); break;
                }
            Safe = $"{id}_{Sanitize(a.System.TypeName)}";
            foreach (var c in a.Consumers)
                foreach (var m in c.Methods) Bind(m.Params);
            foreach (var k in a.Kinds)
            {
                Bind(k.ApplyParams);
                if (k.IdleParams is not null) Bind(k.IdleParams);
            }
            UsedColumns.Sort();
            UsedContexts.Sort();
        }

        void Bind(IReadOnlyList<ConsumerParam> ps)
        {
            foreach (var p in ps)
            {
                if (p.Kind is not (ConsumerParamKind.Column or ConsumerParamKind.ColumnReadOnly)) continue;
                var i = Find(Columns, p.TypeName);
                if (i >= 0 && (p.Kind == ConsumerParamKind.ColumnReadOnly || Columns[i].Kind == SystemFieldKind.Column))
                    Mark(UsedColumns, i);
                else Mark(UsedContexts, Find(Contexts, p.TypeName));
            }
        }

        static void Mark(List<int> used, int i) { if (i >= 0 && !used.Contains(i)) used.Add(i); }
        public static int Find(List<SystemField> fields, string type)
        {
            for (var i = 0; i < fields.Count; i++) if (fields[i].ElementTypeName == type) return i;
            return -1;
        }
        public int Column(string type, bool writable)
        {
            foreach (var i in UsedColumns)
                if (Columns[i].ElementTypeName == type && (!writable || Columns[i].Kind == SystemFieldKind.Column)) return i;
            return -1;
        }
        public int Context(string type)
        {
            foreach (var i in UsedContexts) if (Contexts[i].ElementTypeName == type) return i;
            return -1;
        }
    }

    static bool IsTlFrame(IReadOnlyList<ConsumerParam> parameters)
        => parameters.Count > 0
            && parameters[0].Kind == ConsumerParamKind.Frame
            && parameters[0].TypeName.StartsWith("global::Tl.TlFrame<", StringComparison.Ordinal);

    static bool HasEvents(SystemAssignment assignment)
        => assignment.Consumers.Any(static consumer => consumer.Methods.Any(IsEvent));

    static bool IsEvent(ConsumerMethod method) => method.Kind is ConsumerMethodKind.ExecuteActive or ConsumerMethodKind.OnClipStart or ConsumerMethodKind.OnClipEnd;

    void EmitSystem(SystemAssignment assignment, KernelShape shape, int feedKey)
    {
        var consumers = assignment.Consumers;
        Open($"internal static unsafe class TlSystem_{shape.Safe}");
        for (var c = 0; c < consumers.Count; c++)
            if (!consumers[c].IsMarker) EmitFrameHelper(consumers[c], c);
        Open(BaseSig(shape, "Run", false));
        var hasEvents = HasEvents(assignment);
        if (hasEvents) W($"RunClose(world, players, forward{FullArgs(shape, false)}); RunEventRange(world, players, forward{FullArgs(shape, true)});");
        EmitKindLoops(assignment, shape);
        Close();
        EmitKindMethods(assignment, shape, feedKey);
        if (hasEvents) EmitEventMethods(assignment, shape);
        Close();
    }

    void EmitEntityScanOpen()
    {
        W("var __pl = players.SystemPlaying; var __w1 = __endWord < players.PlayingWords ? __endWord : players.PlayingWords;");
        Open("for (var __w = __firstWord; __w < __w1; __w++)");
        Open("for (var __b = __pl[__w]; __b != 0; __b &= __b - 1)");
        W("var __e = (__w << 6) + __Store.TrailingZeros(__b);");
        W("if (__e >= __n) continue;");
        W("#if TL_CHECKED");
        W("Tl.Checked.Visited();");
        W("#endif");
    }

    void EmitEventLoop(SystemAssignment assignment, KernelShape shape, bool bound)
    {
        W("var __eks = players.Kinds; var __ehs = __eks != null && __eks.HasSamples;");
        EmitEntityScanOpen();
        W("var __count = __pview.CountOf(__e); var __prun = __pview.RunOf(__e);");
        W("var __smp = __ehs ? __eks.SamplesOf(__e) : 0; var __pcs = __smp == 0 ? null : __eks.CrossingsOf(__e); ushort __pq = 0;");
        Open("for (var __s = 0; __s < __count; __s++)");
        W("var __ps = __prun + __s;");
        W("var __pb = *__ps; __pb.Tick = __pview.TickOf(__ps);");
        W("var __pk = 1; Tl.KindCrossing* __pc = null; var __pw = false;");
        Open("if (__pq < __smp && __pcs[__pq].Slot == __s)");
        W("__pc = __pcs + __pq++; while (__pq < __smp && __pcs[__pq].Slot == __s) __pq++; __pk = (int)(__pcs + __pq - __pc);");
        Close();
        Open("else if (__pb.Rate != 0)");
        W("__pk = Tl.PlaybackRules.Crossed(in __pb);");
        W("if (__pk > 1) { __pw = __eks == null && (__pk = Tl.PlaybackRules.Rewind(ref __pb, __pk, __view.Timelines, __view.TimelineCount, forward)) != 0; if (!__pw) __pk = 1; }");
        Close();
        Open("for (var __j = 0; __j < __pk; __j++)");
        W("if (__pc != null) __pb = __pc[__j].AsPlayback(); else if (__pw) Tl.PlaybackRules.Advance(ref __pb, __view.Timelines, __view.TimelineCount, forward);");
        W("if (__pb.Timeline == 0 || (__pb.Flags & (__PF.Ended | __PF.Paused | __PF.Stopping)) != 0 && !Tl.PlaybackRules.Resumes(__pb.Flags, forward)) continue;");
        EmitEventFrame(assignment, shape, false, bound);
        Close(4);
    }

    void EmitClearPulses(SystemAssignment a, string ks, string limit)
    {
        foreach (var pk in a.Kinds) if (pk.PrecombinedPulses) W($"{ks}.ClearPulseHits({ks}.IndexOf(\"{pk.Id}\"), {limit});");
    }

    void EmitKindLoops(SystemAssignment assignment, KernelShape shape)
    {
        if (assignment.Kinds.Count == 0) return;
        W("var __ks = players.Kinds;");
        Open("if (__ks != null)");
        W($"Kinds(world, players, __ks, forward{KindArgs(shape, false)});");
        EmitClearPulses(assignment, "__ks", "__n");
        Close();
    }

    static string ListArgs(KernelShape s, Func<int, string> col, string mid, Func<int, string> ctx, Func<int, string>? ev = null)
    {
        var sb = new StringBuilder();
        foreach (var i in s.UsedColumns) sb.Append(", ").Append(col(i));
        sb.Append(", ").Append(mid);
        foreach (var i in s.UsedContexts) sb.Append(", ").Append(ctx(i));
        if (ev != null) for (var i = 0; i < s.Events.Count; i++) sb.Append(", ").Append(ev(i));
        return sb.ToString();
    }

    static string KindArgs(KernelShape shape, bool typed, string words = "0, 2147483647")
        => ListArgs(shape, i => typed ? $"{shape.Columns[i].ElementTypeName}* __c{i}" : $"__c{i}", typed ? "int __n, int __firstWord, int __endWord" : $"__n, {words}", i => $"ref {(typed ? shape.Contexts[i].ElementTypeName + " " : "")}__ctx{i}");

    void EmitEventMethods(SystemAssignment a, KernelShape s)
    {
        var chained = string.Join(" || ", a.Consumers.Where(static c => c.Methods.Any(IsEvent)).Select(static c => $"world.Chains({c.PairKey}UL)"));
        foreach (var (name, range) in new[] { ("RunClose", false), ("RunEventRange", true) })
        {
            W(BaseSig(s, name, range));
            var args = FullArgs(s, range, "__firstWord, __endWord");
            W($"{{\nif (players.Params.Bound != 0 && ({chained})) {name}Bound(world, players, forward{args}); else {name}Plain(world, players, forward{args});\n}}");
            foreach (var bound in new[] { false, true })
            {
                W(BaseSig(s, name + (bound ? "Bound" : "Plain"), range));
                W("{");
                if (range) { W("var __view = world.SystemView; var __pview = players.SystemView;"); EmitEventLoop(a, s, bound); }
                else { W("var __view = world.SystemView; _ = players.SystemPlaying;"); EmitCloseLoop(a, s, bound); }
                W("}");
            }
        }
    }
    static string PArgs(KernelShape s, bool tail = true)
        => ListArgs(s, i => $"__s->__c{i}", "__s->__n, __fw, __ew", i => $"ref *({s.Contexts[i].ElementTypeName}*)__s->__x{i}", tail ? i => $"__se{i}" : null);
    void EmitKindMethods(SystemAssignment assignment, KernelShape shape, int feedKey)
    {
        var values = new List<int>();
        for (var i = 0; i < assignment.Kinds.Count && values.Count < 10; i++)
            if (assignment.Kinds[i].Precombined) values.Add(i);
        var packs = assignment.Kinds.Select(k => Packs(shape, k)).ToList();
        var runs = new List<List<int>>();
        var run = new List<int>();
        for (var i = 0; i < assignment.Kinds.Count; i++)
        {
            var kind = assignment.Kinds[i];
            var ctx = BindsContext(shape, kind.ApplyParams);
            if (!ctx) foreach (var f in FeedersOf(assignment, kind)) if (BindsContext(shape, f.feeder.Method.Params)) { ctx = true; break; }
            var fuses = values.Contains(i) && kind.Group.Length == 0 && kind.IdleParams is null && !ctx;
            if (fuses)
                run.Add(i);
            else
            {
                if (run.Count >= 2) runs.Add(run);
                run = new List<int>();
            }
        }
        if (run.Count >= 2) runs.Add(run);
        var head = $"(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward{KindArgs(shape, true)})";
        var args = KindArgs(shape, false, "__firstWord, __endWord");
        Open("internal static void Kinds" + head);
        int rAt = 0, from = 0;
        for (var i = 0; i < assignment.Kinds.Count; i++)
        {
            var cur = rAt < runs.Count ? runs[rAt] : null;
            if (packs[i] && (i == 0 || !packs[i - 1])) W($"{(cur != null && i > cur[0] ? "" : "var ")}__w{from = i} = Packed_{i}(world, players, __ks, forward{args}, {i});");
            var name = rAt == 0 ? "Fused" : $"Fused_{rAt}";
            if (cur != null && i == cur[0])
            {
                foreach (var k in cur)
                    if (k != i && packs[k] && !packs[k - 1]) W($"var __w{k} = Packed_{k}(world, players, __ks, forward{args}, 64);");
                W($"if (!{name}(world, players, __ks, forward{args}, {(cur.Any(k => packs[k] != packs[i]) ? "__ks.PackRecord == 0" : packs[i] ? $"__w{from}" : "true")}))\n{{");
            }
            if (packs[i] && i != from) W($"if (!__w{from} && !__ks.IsPacking(__ks.IndexOf(\"{assignment.Kinds[i - 1].Id}\"))) Packed_{from}(world, players, __ks, forward{args}, {i});");
            W($"if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf(\"{assignment.Kinds[i].Id}\"))) Kind_{i}_Bound(world, players, __ks, forward{args}, false); else Kind_{i}(world, players, __ks, forward{args});");
            if (cur == null || i != cur[cur.Count - 1]) continue;
            W($"}}\nelse if (players.Params.Bound != 0 && ({string.Join(" || ", cur.ConvertAll(k => $"__ks.FedByParams(__ks.IndexOf(\"{assignment.Kinds[k].Id}\"))"))}))\n{{");
            foreach (var k in cur) W($"Kind_{k}_Bound(world, players, __ks, forward{args}, true);");
            Close();
            rAt++;
        }
        Close();
        for (var i = 0; i < packs.Count; i++)
            if (packs[i] && (i == 0 || !packs[i - 1]))
            {
                var end = i;
                while (end < packs.Count && packs[end]) end++;
                EmitPacked(assignment, shape, i, end, head);
            }
        for (var i = 0; i < assignment.Kinds.Count; i++)
        {
            foreach (var bound in new[] { false, true })
            {
                var name = $"Kind_{i}{(bound ? "_Bound" : "")}";
                var signature = bound ? head.Insert(head.Length - 1, ", bool __only") : head;
                var call = $"world, players, __ks, forward{args}{(bound ? ", __only" : "")}";
                W($"internal static void {name}{signature} {{ if (__ks.HasSamples) {name}Walk<Tl.KindCrossing>({call}); else {name}Walk<byte>({call}); }}");
                Open($"static void {name}Walk<TCrossing>{signature} where TCrossing : unmanaged");
                W("var __view = world.SystemView;");
                W("var __pview = players.SystemView;");
                EmitKind(assignment, shape, assignment.Kinds[i], feedKey, i, values.Contains(i), bound);
                Close();
            }
            if (values.Contains(i)) EmitValuesStruct(assignment, shape, assignment.Kinds[i], i, true);
            else if (assignment.Kinds[i].PrecombinedPulses) EmitValuesStruct(assignment, shape, assignment.Kinds[i], i, false);
        }
        if (values.Count == 0) return;
        Open("internal struct KindFill : Tl.IKindFill");
        W("public __Store Store;");
        Open("public void Add(ref Tl.KindBuild __b)");
        foreach (var i in values)
        {
            var kind = assignment.Kinds[i];
            W($"{{ var __r = Store.Join(\"{kind.Id}\", sizeof({kind.ValueTypeName}), \"{Signature(assignment, kind)}\", 0, out var __me); var __s = default(KindSpans_{i}); {kind.ValueTypeName} __id; {Identity(kind, "__id")}{(kind.Inferred ? $"__b.Exact = {(kind.Ordered ? 2 : 1)}; " : "")}__b.Add<{kind.ValueTypeName}, KindSpans_{i}>(Store.IndexOf(\"{kind.Id}\"), __me, __r, ref __s, __id); }}");
        }
        Close(2);
        for (var r = 0; r < runs.Count; r++) EmitFused(assignment, shape, runs[r], head.Insert(head.Length - 1, ", bool __on"), r == 0 ? "Fused" : $"Fused_{r}");
    }

    static bool Packs(KernelShape shape, KindDecl k)
        => (k.Precombined || k.PrecombinedPulses) && k.Group.Length == 0 && k.IdleParams is null && !BindsContext(shape, k.ApplyParams) && (k.Monoid != 0 || k.Adds || k.Each && k.Linear);

    static int LaneType(string type) => type switch { "sbyte" => 0, "byte" => 1, "short" => 2, "ushort" => 3, "int" => 4, "uint" => 5, "long" => 6, "ulong" => 7, "float" => 8, "double" => 9, _ => 10 };

    void EmitPacked(SystemAssignment assignment, KernelShape shape, int first, int end, string head)
    {
        var kinds = Enumerable.Range(first, end - first).ToList();
        foreach (var i in kinds)
        {
            var k = assignment.Kinds[i];
            var fields = k.Monoid != 0 ? k.LaneFields : [new LaneField("", k.ValueTypeName)];
            W($"static void Lanes_{i}(__Store __ks, int __kid) {{ {k.ValueTypeName} __v = default; var __l = new Tl.KindLanes({(k.Monoid != 0 ? k.Monoid : 1)}, {(k.Linear ? "true" : "false")}, sizeof({k.ValueTypeName})); {string.Concat(fields.Select(static f => $"__l.Add(&__v, &{LanePath("__v", f.Path)}, {LaneType(f.Type)}); "))}__ks.AddLanes(__kid, __l, {(k.PrecombinedPulses ? "true" : "false")}); }}");
        }
        W($"[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]\nstatic bool Packed_{first}{head.Insert(head.Length - 1, ", int __go")}\n{{\nbool __open = true, __any = false;");
        foreach (var i in kinds) W($"var __kid{i} = __ks.IndexOf(\"{assignment.Kinds[i].Id}\"); if (!__ks.HasLanes(__kid{i})) Lanes_{i}(__ks, __kid{i}); __open &= {i} < __go || __ks.IsPacking(__kid{i}); __any |= __ks.IsPacking(__kid{i}); var __pk{i} = __ks.PackedOf({i} >= __go && __open ? __kid{i} : 64);");
        W($"var __size = __ks.PackRecord; if (__size == 0) return !__any; var __need = __ks.PackLanes({string.Join(" | ", kinds.ConvertAll(static i => $"1ul << __kid{i}"))});");
        W("var __view = world.SystemView; var __words = players.PlayingWords; var __ph = players.Params.Bound != 0 ? players.Params.Header : null; var __room = stackalloc byte[__size + 64]; __room += -(long)__room & 63;");
        foreach (var i in kinds) W($"var __kt{i} = __ks.Table(__kid{i}); var __dt{i} = stackalloc {assignment.Kinds[i].ValueTypeName}[64];");
        var lanes = kinds.Select(i => Vectors(shape, assignment.Kinds[i])).ToList();
        var most = lanes.Max(static l => l?.Reads.Count(static r => r.Param == 0) ?? 0);
        if (most != 0) W($"var __lanes = stackalloc int[{most * 64}];");
        W("for (var __kw = __firstWord < 0 ? 0 : __firstWord; __kw < __endWord && __kw < __words; __kw++)\n{");
        W("var __lim = __n - (__kw << 6); if (__lim <= 0) break;");
        W($"var __on = ({string.Join(" | ", kinds.ConvertAll(static i => $"__pk{i}[__kw]"))}) & (__lim >= 64 ? ~0ul : (1ul << __lim) - 1); if (__on == 0) continue;");
        W("var __totals = __ks.PackTotals(__kw, __need, __room);");
        foreach (var i in kinds)
        {
            var k = assignment.Kinds[i];
            var tail = ApplyTail(shape, k);
            W($"if (__kt{i} != null)\n{{\nvar __rows = __on & __pk{i}[__kw] & __kt{i}->Enabled[__kw];");
            if (k.Precombined) W($"if (__ph != null && (uint)__kw < (uint)(__ph->Count + 63 >> 6) && __ks.FedByParams(__kid{i})) __rows &= ~__ph->Words[__kw];");
            W($"var __hit = __rows == 0 ? 0ul : __ks.PackRows(__kid{i}, __kw, __totals, __rows); var __act = __kt{i}->Active[__kw] & __rows; var __calm = __hit & ~__act;");
            if (lanes[i - first] is { } code) EmitVector(shape, k, code, i);
            W($"if ((__calm | __hit & __act) != 0) __ks.PackRead(__kid{i}, __totals, __calm | __hit & __act, __dt{i});");
            W($"for (var __b = __calm; __b != 0; __b &= __b - 1)\n{{\nvar __bit = __Store.TrailingZeros(__b); var __e = (__kw << 6) + __bit;\n{k.TypeName}.Apply(in __dt{i}[__bit]{tail});\n}}");
            W("for (; __act != 0; __act &= __act - 1)\n{\nvar __bit = __Store.TrailingZeros(__act); var __e = (__kw << 6) + __bit; var __row = __e; const int __smp = 0;");
            W($"var __kt = __kt{i}; var __routes = __ks.Join(\"{k.Id}\", sizeof({k.ValueTypeName}), \"{Signature(assignment, k)}\", 0, out var __me); var __stride = __kt->Stride; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __pulses = 0; var __deferred = __kt->Deferred[__row];");
            W("for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < 1; __batch.Advance())\n{\nvar __own = __batch.Substep >= 0 && (__hit >> __bit & 1) != 0;");
            W(k.Each ? $"if (__own) {k.TypeName}.Apply(in __dt{i}[__bit]{tail});" : $"var __total = __own ? __dt{i}[__bit] : default; var __has = __own;");
            EmitEntries(assignment, shape, k, FeedersOf(assignment, k), 8, tail, false);
            EmitTotal(k, tail);
            W("}\nif (__len != 0) __kt->Clear(__row);\n}\n}");
        }
        W("}\nreturn __open || !__any;\n}");
    }

    static LaneCode? Vectors(KernelShape shape, KindDecl k)
    {
        if (k.Lanes is not { } code) return null;
        var columns = code.Reads.Where(static r => r.Param != 0).Select(r => k.ApplyParams[r.Param - 1]).Distinct().Select(p => shape.Column(p.TypeName, p.Kind == ConsumerParamKind.Column)).ToList();
        return columns.Contains(-1) || columns.Distinct().Count() != columns.Count ? null : code;
    }

    void EmitVector(KernelShape shape, KindDecl k, LaneCode code, int i)
    {
        const string V = "System.Runtime.Intrinsics.Vector256";
        W($"#if NET10_0_OR_GREATER\nif (__lim >= 64 && System.Numerics.BitOperations.PopCount(__calm) > 7 && ({string.Join(" | ", code.Reads.Where(static r => r.Param != 0).Select(r => $"sizeof({k.ApplyParams[r.Param - 1].TypeName})").Distinct())}) % 4 == 0)\n{{");
        var totals = 0;
        for (var r = 0; r < code.Reads.Count; r++)
            if (code.Reads[r].Param == 0) W($"var __t{r} = ({code.Reads[r].Type}*)__ks.PackLane(__kid{i}, __totals, (int)((byte*)&{LanePath($"__dt{i}[0]", code.Reads[r].Path)} - (byte*)__dt{i}), __lanes + {64 * totals++});");
        W("for (int __j = 0, __at = __kw << 6; __j < 64; __j += 8, __at += 8)\n{");
        for (var r = 0; r < code.Reads.Count; r++)
        {
            var read = code.Reads[r];
            if (read.Param == 0) W($"var __v{r} = {V}.Load(__t{r} + __j);");
            else W($"var __o{r} = Tl.KindSimd.Load({At(r)}); var __v{r} = __o{r};");
        }
        W(code.Code);
        for (var r = 0; r < code.Reads.Count; r++)
            if (code.Reads[r].Write) W($"Tl.KindSimd.Store({At(r)}, {V}.ConditionalSelect(Tl.KindSimd.Mask<{code.Reads[r].Type}>(__calm, __j), __v{r}, __o{r}));");
        W("}\n__calm = 0;\n}\n#endif");

        string At(int r)
        {
            var p = k.ApplyParams[code.Reads[r].Param - 1];
            var column = shape.Column(p.TypeName, p.Kind == ConsumerParamKind.Column);
            return $"&{LanePath($"__c{column}[__at]", code.Reads[r].Path)}, sizeof({p.TypeName})";
        }
    }

    static bool BindsContext(KernelShape shape, IReadOnlyList<ConsumerParam> ps)
    {
        foreach (var p in ps)
            if (p.Kind == ConsumerParamKind.Context || (p.Kind is (ConsumerParamKind.Column or ConsumerParamKind.ColumnReadOnly) && shape.Column(p.TypeName, p.Kind == ConsumerParamKind.Column) < 0 && shape.Context(p.TypeName) >= 0))
                return true;
        return false;
    }

    static string ApplyTail(KernelShape shape, KindDecl kind)
    {
        var args = CallArgs(shape, kind.ApplyParams);
        return args.Length == 0 ? "" : ", " + args;
    }

    static string Signature(SystemAssignment assignment, KindDecl kind)
    {
        var parts = FeedersOf(assignment, kind).ConvertAll(static f => $"{f.feeder.ConsumerMetadata}.{f.feeder.MethodName}:{(int)f.feeder.Trigger}");
        if (kind.Group.Length > 0) parts.Insert(0, "@" + kind.Group);
        return string.Join("\\n", parts);
    }

    static string LanePath(string root, string path) => path.Length == 0 ? root : root + "." + path;

    static string Identity(KindDecl k, string target)
    {
        var sb = new StringBuilder($"{target} = default; ");
        if (Lanes(k))
            foreach (var f in k.LaneFields)
                sb.Append($"{LanePath(target, f.Path)} = {k.Monoid switch { 1 => f.Type == "float" ? "-0f" : f.Type == "double" ? "-0d" : "0", 2 => f.Type + ".MinValue", 3 => f.Type + ".MaxValue", _ => f.Type == "bool" ? "false" : "0" }}; ");
        return sb.ToString();
    }

    static bool Lanes(KindDecl k) => k.Monoid is > 0 and < 5;

    static string LaneOp(KindDecl k, string total, string next)
    {
        if (k.Monoid == 5) return (k.LaneFields[0].Path.Length == 0 ? "" : $"if ({next}.{k.LaneFields[0].Path} >= {total}.{k.LaneFields[0].Path}) ") + $"{total} = {next}; ";
        var sb = new StringBuilder();
        foreach (var f in k.LaneFields)
        {
            var t = LanePath(total, f.Path);
            var n = LanePath(next, f.Path);
            sb.Append(k.Monoid switch { 1 => $"{t} += {n}; ", 2 => $"{t} = System.Math.Max({t}, {n}); ", 3 => $"{t} = System.Math.Min({t}, {n}); ", _ => $"{t} |= {n}; " });
        }
        return sb.ToString();
    }

    void EmitLaw(KindDecl k)
    {
        var t = k.ValueTypeName;
        W($"{t} __last; bool __seen;");
        W($"void __Law(in {t} __v)\n{{\n{t} __a, __b;");
        var check = $"{LaneOp(k, "__a", "__v")}{k.TypeName}.Combine(ref __b, in __v); __Same(__a, __b);";
        if (k.Monoid != 5) W($"{Identity(k, "__a")}__b = __a; {check}");
        W($"__a = __v; __b = __v; {check}");
        W($"if (__seen) {{ __a = __last; __b = __last; {check} }}");
        W("__last = __v; __seen = true;\n}");
        var differs = "if (" + string.Join(" || ", k.LaneFields.Skip(k.Monoid == 5 ? 1 : 0).Select(f => f.Type switch
            {
                "float" => $"System.BitConverter.SingleToInt32Bits({LanePath("__a", f.Path)}) != System.BitConverter.SingleToInt32Bits({LanePath("__b", f.Path)})",
                "double" => $"System.BitConverter.DoubleToInt64Bits({LanePath("__a", f.Path)}) != System.BitConverter.DoubleToInt64Bits({LanePath("__b", f.Path)})",
                _ => $"{LanePath("__a", f.Path)} != {LanePath("__b", f.Path)}",
            })) + ") ";
        W($"static void __Same({t} __a, {t} __b)\n{{\n{differs}throw new System.InvalidOperationException(\"Tl: kind '{k.Id}' declares Combine = {SystemReader.MonoidName(k.Monoid)}, but {k.TypeName.Replace("global::", "")}.Combine gives a different result on values from the library; fix Combine or the declaration.\");\n}}");
    }

    static string Acc(KindDecl k, string item, string total = "__total", string has = "__has", string sep = "\n")
        => $"if ({has}) {k.TypeName}.Combine(ref {total}, in {item});{sep}else {{ {total} = {item}; {has} = true; }}";

    static string ApplyOrAccumulate(KindDecl kind, string item, string tail, string separator = "\n")
        => kind.Each ? $"{kind.TypeName}.Apply(in {item}{tail});" : Acc(kind, item, sep: separator);

    void EmitFused(SystemAssignment assignment, KernelShape shape, List<int> fused, string head, string name)
    {
        var f0 = fused[0];
        W($"internal static bool {name}{head}\n{{\nif (!__on) return false; var __view = world.SystemView; var __pview = players.SystemView; var __kfill = new KindFill {{ Store = __ks }}; var __pl = __ks.Playing; var __ph = players.Params.Bound != 0 ? players.Params.Header : null;");
        foreach (var i in fused)
        {
            var kind = assignment.Kinds[i];
            W($"var __routes{i} = __ks.Join(\"{kind.Id}\", sizeof({kind.ValueTypeName}), \"{Signature(assignment, kind)}\", 0, out var __me{i}); var __kid{i} = __ks.IndexOf(\"{kind.Id}\"); var __kt{i} = __ks.Table(__kid{i});");
            W($"if (__kt{i} == null || __routes{i} == null || !__ks.RowsAreEntities(__kid{i})) return false; var __fd{i} = __ph != null && __ks.FedByParams(__kid{i});");
            W($"var __kv{i} = __ks.SpanValues(__kid{i}, __me{i}, ref __kfill); if (__kv{i} == null || {(kind.Ordered ? $"__kv{i}->Mixed || " : "")}__kv{i}->Data != __kv{f0}->Data) return false;");
        }
        W($"if (!({string.Join(" || ", fused.ConvertAll(static i => $"__fd{i}"))})) __ph = null;");
        W("var __pka = __ks.PackedOf(-1);");
        foreach (var i in fused) if (Packs(shape, assignment.Kinds[i])) W($"var __pk{i} = __ks.PackedOf(__kid{i});");
        W($"var __vrow = __kv{f0}->Row; var __vdata = __kv{f0}->Data; var __vstride = (nuint)__kv{f0}->Stride; var __vtc = (uint)__kv{f0}->TimelineCount; var __vhead = __vdata + (forward ? 0 : __kv{f0}->Back - __kv{f0}->Front);");
        W("var __pslots = __pview.Slots; var __pcounts = __pview.Counts; var __pspilled = __pview.Spilled; var __pblocks = __pview.Blocks; var __pspe = (nuint)__pview.SlotsPerEntity; var __hasSamples = __ks.HasSamples;");
        W($"var __pdn = __pview.Dense; var __porg = __pview.Origins; var __clk = __pview.Clock; var __dh = stackalloc ulong[{fused.Count}];");
        foreach (var i in fused) W($"var __dt{i} = stackalloc {assignment.Kinds[i].ValueTypeName}[64];");
        foreach (var i in fused)
            W($"var __vsh{i} = __kv{i}->Shift; var __vfr{i} = __kv{i}->Front; var __vbk{i} = __kv{i}->Back; var __vf{i} = forward ? __vfr{i} : __vbk{i}; var __vb{i} = __vsh{i} + (forward ? 1 : 2); var __vm{i} = 1u << __vb{i};");
        W($"for (var __kw = __firstWord < 0 ? 0 : __firstWord; __kw < __endWord && __kw < __kt{f0}->Words; __kw++)\n{{");
        W("var __plw = __pl[__kw];");
        foreach (var i in fused) W($"var __ka{i} = __kt{i}->Active[__kw]; var __kb{i} = __kt{i}->Enabled[__kw] & (__ka{i} | __plw){(Packs(shape, assignment.Kinds[i]) ? $" & ~__pk{i}[__kw]" : "")};");
        W("var __bw = 0ul; if (__ph != null)\n{\n__bw = (uint)__kw < (uint)(__ph->Count + 63 >> 6) ? __ph->Words[__kw] : 0ul;");
        foreach (var i in fused) W($"__kb{i} &= ~__bw;");
        Close();
        foreach (var i in fused)
            if (!assignment.Kinds[i].Foreign && assignment.Kinds[i].Accepts == 2)
                DropDisabled(i.ToString(), $"__ka{i} & ~__bw", false);
        W($"var __kba = {string.Join(" | ", fused.ConvertAll(static i => $"__kb{i}"))};");
        W("if (__kba == 0) continue;");
        var columns = new List<string>();
        foreach (var c in shape.UsedColumns) columns.Add($"__c{c}");
        W("var __spw = __pspilled[__kw]; var __dnw = __pdn == null ? 0ul : __pdn[__kw] & __kba & ~__pka[__kw]; var __lim = __n - (__kw << 6);");
        W($"var __dna = __dnw & ~({string.Join(" | ", fused.ConvertAll(static i => $"__ka{i}"))}) & (__lim >= 64 ? ~0ul : __lim <= 0 ? 0ul : (1ul << __lim) - 1);");
        var rest = $"__dna, __kw << 6, __porg, __pcounts, __pspe, __clk, __vdata, __vhead, __vstride, {string.Join(", ", fused.ConvertAll(static i => $"__kb{i}, __vb{i}, __vf{i}, __dt{i}"))}, __dh{string.Concat(columns.ConvertAll(static c => ", " + c))}";
        W($"if (__dnw != 0) {{ __Unsafe.InitBlock(__dh, 0, {fused.Count * 8}); var __left = __pspe > 4 ? __dnw : (__dnw & __spw) | {name}Small(__dnw & ~__spw, {rest}); if (__left != 0) {name}Dense(__pview.BlockOrigins, __pslots, __spw, __left, {rest}); }}");
        W("for (var __kb = __kba & ~__dna; __kb != 0; __kb &= __kb - 1)\n{\nvar __bit = __Store.TrailingZeros(__kb); var __row = (__kw << 6) + __bit; var __e = __row;\nif (__e >= __n) break;\nif ((__pka[__kw] >> __bit & 1) != 0) players.Settle(__e);");
        W("var __inline = __pslots + (nuint)__e * __pspe; var __run = (__spw >> __bit & 1) == 0 ? __inline : __pblocks + *(int*)__inline; var __cnt = __pcounts[__e]; var __smp = __hasSamples ? __ks.SamplesOf(__e) : 0; var __sampled = __smp != 0; var __copies = __sampled ? __ks.CrossingsOf(__e) : null; var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);");
        foreach (var i in fused) W($"{assignment.Kinds[i].ValueTypeName} __ft{i} = default; var __fh{i} = false;");
        Open("if ((__dnw >> __bit & 1) != 0)");
        for (var j = 0; j < fused.Count; j++) W($"__ft{fused[j]} = __dt{fused[j]}[__bit]; __fh{fused[j]} = (__dh[{j}] >> __bit & 1) != 0;");
        Close();
        Open("else if (!__sampled)");
        Open("for (var __i = 0; __i < __cnt; __i++)");
        W("var __pb = __run + __i; var __tid = __pb->Timeline; if (__tid == 0) continue;");
        Open("if (((byte)__pb->Flags | __pb->Rate) == 0)");
        W("var __t0 = (uint)(__tid - 1); if (__t0 >= __vtc) continue; var __vr0 = __vrow[__t0]; if (__vr0 < 0) continue;");
        W("var __at = __vdata + (nuint)(__vr0 + __pb->Tick) * __vstride; var __m = *(uint*)__at;");
        foreach (var i in fused)
            W(DenseAccumulate(assignment.Kinds[i], i, $"(__m & __vm{i})", $"__at + __vf{i}"));
        Close();
        Open("else if (__pb->Rate == 0 && Tl.KindScore.Listed(__pb->Flags) && (__pb->Flags & __PF.Paused) == 0)");
        W($"var __hd = __kv{f0}->HeadOf(__tid, __pb->Tick); if (__hd == null) continue; var __m = *__hd; var __bk = forward ? (__pb->Flags & __PF.Reverse) != 0 : (__pb->Flags & __PF.Reverse) == 0; var __d = __bk ? 2 : 1;");
        foreach (var i in fused)
            W(DenseAccumulate(assignment.Kinds[i], i, $"(__m >> (__vsh{i} + __d) & 1)", $"(byte*)__hd + (__bk ? __vbk{i} : __vfr{i})"));
        Close(3);
        foreach (var i in fused)
        {
            var kind = assignment.Kinds[i];
            var tail = ApplyTail(shape, kind);
            W($"if ((__kb{i} >> __bit & 1) != 0)\n{{");
            W($"if (!__sampled && (__ka{i} >> __bit & 1) == 0) {{ if (__fh{i}) {kind.TypeName}.Apply(in __ft{i}{tail}); }}");
            W("else\n{");
            W("if ((__dnw >> __bit & 1) != 0) players.Settle(__e);");
            W($"var __kt = __kt{i}; var __kv = __kv{i}; var __routes = __routes{i}; var __me = __me{i}; var __stride = __kt->Stride; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __pulses = 0;");
            W($"var __deferred = __kt->Deferred[__row];\n{BatchLoop}\n{{\nvar __sj = __batch.Substep; var __total = __sj < 0 ? default : __ft{i}; var __has = __sj >= 0 && __fh{i};\nif (__sj >= 0 && __sampled)\n{{");
            EmitValueWalk(kind, false);
            Close();
            EmitEntries(assignment, shape, kind, FeedersOf(assignment, kind), 8, tail, false);
            EmitTotal(kind, tail);
            W("}\nif (__len != 0) __kt->Clear(__row);\n}\n}");
        }
        W("}\n}\nreturn true;\n}");
        var typed = new List<string>();
        foreach (var c in shape.UsedColumns) typed.Add($", {shape.Columns[c].ElementTypeName}* __c{c}");
        var sig = $"(ulong __bits, ulong __apply, int __base, ushort* __porg, int* __pcounts, nuint __pspe, ushort __clk, byte* __vdata, byte* __vhead, nuint __vstride, {string.Join(", ", fused.ConvertAll(i => $"ulong __kb{i}, int __vb{i}, int __vf{i}, {assignment.Kinds[i].ValueTypeName}* __dt{i}"))}, ulong* __dh{string.Concat(typed)})\n{{{string.Concat(fused.ConvertAll(i => $"\nvar __vm{i} = 1u << __vb{i}; var __vd{i} = __vdata + __vf{i};"))}";
        var hot = "[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]\nstatic ";
        var lanes = fused.Exists(i => Lanes(assignment.Kinds[i]));
        W($"{hot}ulong {name}Small{sig}");
        W($"var __hot = __bits & __apply & {string.Join(" & ", fused.ConvertAll(static i => $"__kb{i}"))}; __bits &= ~__hot;");
        W("for (; __hot != 0; __hot &= __hot - 1)\n{\nvar __bit = __Store.TrailingZeros(__hot); var __e = __base + __bit; var __org = __porg + (nuint)__e * __pspe;");
        DenseTotals(assignment, fused, lanes, false);
        W("switch (__pcounts[__e])\n{");
        for (var c = 1; c <= 4; c++)
        {
            W($"case {c}:");
            for (var s = 0; s < c; s++) DenseSlot(assignment, fused, lanes, s.ToString());
            W("break;");
        }
        W("default:\n__bits |= 1ul << __bit;\ncontinue;\n}");
        DenseHas(assignment, fused, false);
        foreach (var i in fused) W($"if (__fh{i}) {assignment.Kinds[i].TypeName}.Apply(in __ft{i}{ApplyTail(shape, assignment.Kinds[i])});");
        W("}\nreturn __bits;\n}");
        W($"{hot}void {name}Dense(ushort* __pborg, Tl.Playback* __pslots, ulong __spw, {sig.Substring(1)}");
        W("for (; __bits != 0; __bits &= __bits - 1)\n{\nvar __bit = __Store.TrailingZeros(__bits); var __e = __base + __bit;");
        W("var __org = (__spw >> __bit & 1) == 0 ? __porg + (nuint)__e * __pspe : __pborg + *(int*)(__pslots + (nuint)__e * __pspe);");
        DenseTotals(assignment, fused, lanes, true);
        W("for (nint __i = 0, __cnt = __pcounts[__e]; __i < __cnt; __i++)");
        DenseSlot(assignment, fused, lanes, "__i");
        DenseHas(assignment, fused, true);
        W("if ((__apply >> __bit & 1) != 0)\n{");
        foreach (var i in fused) W($"if ((__kb{i} >> __bit & 1) != 0 && __fh{i}) {assignment.Kinds[i].TypeName}.Apply(in __ft{i}{ApplyTail(shape, assignment.Kinds[i])});");
        W("continue;\n}");
        for (var j = 0; j < fused.Count; j++) W($"__dt{fused[j]}[__bit] = __ft{fused[j]}; if (__fh{fused[j]}) __dh[{j}] |= 1ul << __bit;");
        W("}\n}");
    }

    void DenseTotals(SystemAssignment assignment, List<int> fused, bool lanes, bool pick)
    {
        foreach (var i in fused)
        {
            var k = assignment.Kinds[i];
            W(Lanes(k) ? $"{k.ValueTypeName} __ft{i}; {Identity(k, $"__ft{i}")}" : $"{k.ValueTypeName} __ft{i} = default; " + (pick && k.Monoid == 5 ? $"nuint __bo{i} = 0; long __bp{i} = -1L << 40;" : $"var __fh{i} = false;"));
        }
        if (lanes) W("var __any = 0u;");
    }

    void DenseSlot(SystemAssignment assignment, List<int> fused, bool lanes, string slot)
    {
        var pick = slot == "__i";
        W($"{{\nvar __ro = (nuint)(ushort)(__org[{slot}] + __clk) * __vstride; var __m = *(uint*)(__vhead + __ro);" + (lanes ? " __any |= __m;" : ""));
        foreach (var i in fused)
        {
            var k = assignment.Kinds[i];
            W(Lanes(k) ? $"{{ var __rv{i} = ({k.ValueTypeName}*)(__vd{i} + __ro); {LaneOp(k, $"__ft{i}", $"(*__rv{i})")}}}"
                : pick && k.Monoid == 5 ? $"__Store.Pick(ref __bo{i}, ref __bp{i}, __m >> __vb{i}, {(k.LaneFields[0].Path.Length == 0 ? "0" : $"(({k.ValueTypeName}*)(__vd{i} + __ro))->{k.LaneFields[0].Path}")}, __ro);"
                : DenseAccumulate(k, i, $"(__m & __vm{i})", $"__vd{i} + __ro"));
        }
        Close();
    }

    static string DenseAccumulate(KindDecl kind, int index, string mask, string address)
        => $"if ({mask} != 0) {{ ref readonly var __sv = ref *({kind.ValueTypeName}*)({address}); {Acc(kind, "__sv", $"__ft{index}", $"__fh{index}", " ")} }}";

    void DenseHas(SystemAssignment assignment, List<int> fused, bool pick)
    {
        foreach (var i in fused)
            if (Lanes(assignment.Kinds[i])) W($"var __fh{i} = (__any & __vm{i}) != 0;");
            else if (pick && assignment.Kinds[i].Monoid == 5) W($"var __fh{i} = __bp{i} != -1L << 40; if (__fh{i}) __ft{i} = *({assignment.Kinds[i].ValueTypeName}*)(__vd{i} + __bo{i});");
    }

    static List<(int consumer, FeederDecl feeder)> FeedersOf(SystemAssignment assignment, KindDecl kind)
    {
        var feeders = new List<(int consumer, FeederDecl feeder)>();
        for (var c = 0; c < assignment.Consumers.Count; c++)
            foreach (var feeder in assignment.Consumers[c].Feeders)
                if (feeder.KindName == kind.Id) feeders.Add((c, feeder));
        feeders.Sort(static (a, b) =>
        {
            var by = string.CompareOrdinal(a.feeder.ConsumerMetadata, b.feeder.ConsumerMetadata);
            return by != 0 ? by : string.CompareOrdinal(a.feeder.MethodName, b.feeder.MethodName);
        });
        return feeders;
    }

    void EmitValuesStruct(SystemAssignment assignment, KernelShape shape, KindDecl kind, int index, bool spans)
    {
        var value = kind.ValueTypeName;
        var law = kind.Monoid != 0;
        Open($"internal struct {(spans ? "KindSpans" : "KindPulses")}_{index} : Tl.IKindSpanValues<{value}>");
        if (law)
        {
            EmitLaw(kind);
            W($"public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out {value} __v)\n{{\nif (!__Evaluate(__r, __def, __tl, __tick, __backward, out __v)) return false;\n__Law(in __v);\nreturn true;\n}}");
        }
        Open($"{(law ? "bool __Evaluate" : "public bool Evaluate")}(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out {value} __v)");
        W("__v = default;");
        if (!spans) W("if (__tick < __def->WindowStart || __tick >= __def->WindowEnd) return false;");
        EmitFrameFlags(null, null);
        EmitCases(assignment, shape, FeedersOf(assignment, kind), spans, false, precomputed: true);
        W("return true;");
        Close();
        W(law
            ? $"public void Combine(ref {value} total, in {value} next) {{ var __a = total; {LaneOp(kind, "__a", "next")}{kind.TypeName}.Combine(ref total, in next); __Same(__a, total); }}"
            : spans
            ? $"public void Combine(ref {value} total, in {value} next) => {kind.TypeName}.Combine(ref total, in next);"
            : $"public void Combine(ref {value} total, in {value} next) {{ }}");
        Close();
    }

    void EmitValueWalk(KindDecl kind, bool trackListed = true)
    {
        EmitPlaybackWalkOpen();
        W("var __vr = __kv->RowOf(__pb.Timeline, __pb.Tick);");
        W("if (__vr == null) continue;");
        EmitStepFilter(trackListed);
        W("if ((__pb.Flags & __PF.Paused) != 0) continue;");
        W("var __bk = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;");
        W("if ((*(uint*)__vr >> __kv->Shift & (__bk ? 4u : 2u)) == 0) continue;");
        W($"ref readonly var __sv = ref *({kind.ValueTypeName}*)(__vr + (__bk ? __kv->Back : __kv->Front));");
        if (kind.Ordered && trackListed) W("if (__has && (*(uint*)__vr >> __kv->Shift & 1) == 0) { __mix = true; __has = false; break; }");
        W(Acc(kind, "__sv"));
        Close();
    }

    void EmitKind(SystemAssignment assignment, KernelShape shape, KindDecl kind, int feedKey, int index, bool values, bool bound)
    {
        var feeders = FeedersOf(assignment, kind);
        var valueAt = kind.Group.Length > 0 ? 12 : 8;
        var value = kind.ValueTypeName;
        var tail = ApplyTail(shape, kind);
        var feed = kind.Foreign;
        var spanless = !feed && kind.Accepts == 1;
        W("{");
        W($"var __routes = __ks.Join(\"{kind.Id}\", sizeof({value}), \"{Signature(assignment, kind)}\", {(feed ? feedKey : 0)}, out var __me);");
        W($"var __kid = __ks.IndexOf(\"{kind.Id}\");");
        W("var __kt = __ks.Table(__kid);");
        Open("if (__kt != null && __routes != null)");
        W("if (__firstWord < 0) __firstWord = 0;");
        W("if (__endWord > __kt->Words) __endWord = __kt->Words;");
        W("if (__firstWord > __endWord) __firstWord = __endWord;");
        W("var __stride = __kt->Stride;");
        if (!spanless)
        {
            W("var __score = __ks.Score;");
            W("var __pl = __ks.Playing;");
            W("var __whole = __ks.RowsAreEntities(__kid);");
        }
        W("var __lst = __ks.ListedOf(__kid);");
        var packs = Packs(shape, kind);
        if (packs) W("var __pk = __ks.PackedOf(__kid);");
        if (bound) W("var __ph = players.Params.Header; var __fed = __ks.FedByParams(__kid);");
        if (values) W("var __kfill = new KindFill { Store = __ks }; var __kv = __ks.SpanValues(__kid, __me, ref __kfill);");
        if (kind.PrecombinedPulses)
        {
            W($"var __kpe = default(KindPulses_{index}); var __kpv = __ks.DispatchPulseValues<{value}, KindPulses_{index}>(__kid, __me, ref __kpe);");
            Open("if (__kpv != null)");
            W("var __hp = __ks.PendingHits(__kid);");
            W("var __lo = __firstWord == 0 ? 0 : __hp->LowerBound(__firstWord << 6);");
            W("var __hi = __endWord >= __kt->Words ? __hp->Count : __hp->LowerBound(__endWord << 6);");
            W($"var __hits = __hp->Items; var __ps = __kpv->Start; var __pv = ({value}*)__kpv->Data; var __ken = __kt->Enabled; var __kac = __kt->Active;");
            Open("for (var __idx = __lo; __idx < __hi; )");
            W("var __e = __hits[__idx].Entity;");
            W("if (__e >= __n) break;");
            W("var __ew = __e >> 6; var __eb = 1ul << (__e & 63);");
            W("if ((__ken[__ew] & __eb) == 0) { while (__idx < __hi && __hits[__idx].Entity == __e) __idx++; continue; }");
            if (!kind.Each) W($"{value} __total = default; var __has = false;");
            Open("do");
            W("var __cell = __hits[__idx++].Cell;");
            W("for (var __p = __ps[__cell]; __p < __ps[__cell + 1]; __p++)");
            W(ApplyOrAccumulate(kind, "__pv[__p]", tail, " "));
            W("} while (__idx < __hi && __hits[__idx].Entity == __e);");
            Open("if ((__kac[__ew] & __eb) != 0)");
            W("var __row = __e; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __smp = 0; var __deferred = __kt->Deferred[__row]; var __batch = new Tl.KindBatch(0); var __pulses = 0;");
            EmitEntries(assignment, shape, kind, feeders, valueAt, tail, bound);
            W("if (__len != 0) __kt->Clear(__row);");
            Close();
            EmitTotal(kind, tail);
            Close(2);
        }
        Open("for (var __kw = __firstWord; __kw < __endWord; __kw++)");
        if (!feed && kind.Accepts != 0) DropDisabled("", "__kt->Active[__kw]", bound);
        W(spanless ? "var __kb = __kt->Enabled[__kw] & __kt->Active[__kw];" : "var __kb = __kt->Enabled[__kw] & (__whole ? __kt->Active[__kw] | __lst[__kw] | __pl[__kw] : ~0ul);");
        if (packs) W(bound ? "__kb &= ~(__fed && (uint)__kw < (uint)(__ph->Count + 63 >> 6) ? __pk[__kw] & ~__ph->Words[__kw] : __pk[__kw]);" : "__kb &= ~__pk[__kw];");
        if (bound) W("if (__only) __kb &= (uint)__kw < (uint)(__ph->Count + 63 >> 6) ? __ph->Words[__kw] : 0ul;");
        Open("while (__kb != 0)");
        W("var __row = (__kw << 6) + __Store.TrailingZeros(__kb);");
        W("__kb &= __kb - 1;");
        W("var __e = __kt->Entity[__row];");
        W("if (__e >= __n) continue;");
        if (bound) W("if (__only && ((uint)__e >= (uint)__ph->Count || __ph->Layouts[__e] == 0)) continue;");
        W("var __len = (int)__kt->Length[__row];");
        W("byte* __data = __kt->Data(__row);");
        if (!spanless) W("if (__pview.IsDense(__e)) players.Settle(__e);");
        W("var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);");
        W("var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;");
        W("var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);");
        if (!feed)
        {
            W("var __pulses = 0;");
            if (!spanless) W("var __listed = false;");
            W("var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);");
            W("var __deferred = __kt->Deferred[__row];");
            Open(BatchLoop);
            if (!spanless) W("var __sj = __batch.Substep;");
            if (!kind.Each)
            {
                W($"{value} __total = default;");
                W("var __has = false;");
            }
        }
        if (feed)
        {
            EmitDrop("(__q->Flags & __KEF.Span) != 0" + (kind.Group.Length > 0 ? " && __kt->KindOf(__q) == __kid" : "") + " && (__routes[__q->Feeder] >> 8) == __me");
            EmitEntries(assignment, shape, kind, feeders, valueAt, tail, bound, true);
        }
        if (!feed && !spanless) Open("if (__sj >= 0)");
        if (values)
        {
            if (kind.Ordered) W("var __mix = false;");
            Open(bound ? "if (__kv != null && (!__fed || (uint)__e >= (uint)__ph->Count || __ph->Layouts[__e] == 0))" : "if (__kv != null)");
            EmitValueWalk(kind);
            Close();
            Open(kind.Ordered ? "else __mix = true; if (__mix)" : "else");
        }
        if (!spanless) EmitSpanWalk(assignment, shape, kind, feeders, feed, valueAt, tail, bound);
        if (values) Close();
        if (!feed && !spanless) Close();
        if (!feed) EmitEntries(assignment, shape, kind, feeders, valueAt, tail, bound);
        if (!feed)
        {
            EmitTotal(kind, tail);
            Close();
            W(spanless ? "__lst[__row >> 6] &= ~(1ul << (__row & 63));" : "if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));");
            if (kind.Group.Length == 0) W("if (__len != 0) __kt->Clear(__row);");
            else
            {
                Open("if (__smp != 0 || __pulses != 0)");
                EmitDrop("__kt->KindOf(__q) == __kid");
                Close();
            }
        }
        Close(2);
        if (kind.IdleParams is not null) EmitIdle(shape, kind);
        Close(2);
    }

    void EmitTotal(KindDecl kind, string tail)
    {
        if (!kind.Each) W($"if (__has) {kind.TypeName}.Apply(in __total{tail});");
    }

    const string BatchLoop = "for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())";

    void DropDisabled(string suffix, string active, bool bound)
    {
        var t = "__kt" + suffix;
        W($"for (var __d = {active} & ~{t}->Enabled[__kw]; __d != 0; __d &= __d - 1)");
        W("{");
        if (suffix.Length > 0) W($"var __kt = {t}; var __stride = __kt->Stride;");
        W("var __row = (__kw << 6) + __Store.TrailingZeros(__d); var __e = __kt->Entity[__row]; if (__e >= __n) continue;");
        if (bound) W("if (__only && ((uint)__kw >= (uint)(__ph->Count + 63 >> 6) || (__ph->Words[__kw] & (1ul << __row)) == 0 || (uint)__e >= (uint)__ph->Count || __ph->Layouts[__e] == 0)) continue;");
        W("var __len = (int)__kt->Length[__row]; var __data = __kt->Data(__row);");
        EmitDrop($"__q->Timeline != 0 && (__q->Flags & (__KEF.Pulse | __KEF.Span)) == __KEF.Pulse && __kt->KindOf(__q) == __kid{suffix}");
        Close();
    }

    void EmitDrop(string drop)
    {
        W("var __kept = 0;");
        Open("for (var __j = 0; __j < __len; __j++)");
        W("var __q = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);");
        W($"if ({drop}) {{ if ((__q->Flags & __KEF.Deferred) != 0) __kt->Deferred[__row]--; continue; }}");
        W("if (__kept != __j) __kt->CopyEntry(__row, __j, __kept);");
        W("__kept++;");
        Close();
        W("__len = __kept;");
        W("if (__kept == 0) __kt->Clear(__row); else __kt->Length[__row] = (ushort)__kept;");
    }

    void EmitPlaybackWalkOpen()
    {
        Open("for (var __q = 0; __q < __cnt + __smp; __q++)");
        W("var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;");
        W("var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];");
        W("if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;");
    }

    void EmitStepFilter(bool trackListed)
    {
        var listed = trackListed ? "__listed = true; " : "";
        W($"if (!__sample) {{ {listed}if (__sj != 0 || __pb.Rate != 0) continue; }}");
        W("else if (__copies[__q].Substep != __sj) continue;");
    }

    void EmitSpanWalk(SystemAssignment assignment, KernelShape shape, KindDecl kind, List<(int consumer, FeederDecl feeder)> feeders, bool feed, int valueAt, string tail, bool bound)
    {
        EmitPlaybackWalkOpen();
        W("var __cell = __score.CellOf(__pb.Timeline, __pb.Tick, __kid);");
        W("if (__cell < 0) continue; var __f = __score.Start[__cell]; var __end = __score.Start[__cell + 1]; if (__f == __end) continue;");
        if (feed) W("if (!__sample && __pb.Rate != 0) continue;");
        else EmitStepFilter(true);
        W("if ((__pb.Flags & __PF.Paused) != 0) continue;");
        EmitSlotHead();
        Open("for (; __f < __end; __f++)");
        W("var __sp = __score.Spans + __f;");
        W("var __r = __routes[__sp->Ordinal];");
        W("if ((__r >> 8) != __me) continue;");
        W("var __def = __sp->Step;");
        W("if (__def == null) continue;");
        EmitFrameFlags("Tl.KindScore.Synthetic(__pb.Flags, __tick, __def, __backward)", null);
        W($"{kind.ValueTypeName} __v = default;");
        EmitCases(assignment, shape, feeders, true, bound);
        if (feed)
        {
            W("var __add = __kt->Append(__row);");
            W("*__add = new Tl.KindEntry { Timeline = __pb.Timeline, Step = __sp->Window, Slot = (byte)__i, Feeder = __sp->Ordinal, Flags = __KEF.Span | __KEF.Pulse | __KEF.Ready };");
            W("if (__sample) __kt->SetProvenance(__row, __kt->Length[__row] - 1, new Tl.KindProvenance(0, 0, __copies[__q].Substep));");
            if (kind.Group.Length > 0) W("*(ushort*)((byte*)__add + 8) = (ushort)__kid;");
            W($"__Unsafe.WriteUnaligned((byte*)__add + {valueAt}, __v);");
        }
        else W(ApplyOrAccumulate(kind, "__v", tail));
        Close(2);
    }

    void EmitEntryHead()
    {
        W("var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;");
        W("var __backward = __prov.Direction < 0;");
        EmitFrameFlags("(__en->Flags & __KEF.Synthetic) != 0", "(__en->Flags & __KEF.Interrupted) != 0");
    }

    void EmitSlotHead()
    {
        W("var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__pb.Timeline));");
        W("ushort __tick = __pb.Tick;");
        W("var __backward = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;");
    }

    void EmitFrameFlags(string? synthetic, string? interrupted)
    {
        void Flag(string? t, string f) { if (t != null) W($"if ({t}) __kflags |= __FF.{f};"); }
        W("var __kflags = __FF.None;");
        Flag("__backward", "Reverse"); Flag(synthetic, "Synthetic"); Flag(interrupted, "Interrupted");
        Flag("__tick == 0", "TimelineStart"); Flag("__tick == (ushort)(__tl->Duration - 1)", "TimelineEnd");
        W("var __ok = false;");
    }

    void EmitCases(SystemAssignment assignment, KernelShape shape, List<(int consumer, FeederDecl feeder)> feeders, bool spans, bool bound, bool precomputed = false)
    {
        var any = false;
        for (var i = 0; i < feeders.Count; i++)
        {
            var (c, feeder) = feeders[i];
            if ((feeder.Trigger == FeederTrigger.Span) != spans) continue;
            if (!any) { W("switch (__r & 0xff)"); W("{"); any = true; }
            var consumer = assignment.Consumers[c];
            Open($"case {i}:");
            if (feeder.Trigger == FeederTrigger.Marker)
            {
                W($"byte* __mptr{c};");
                W($"if (!Tl.MarkerTableRegistry.TryResolve(world, __tl->Id, __ks.MarkerOf(__en->Timeline, __en->Step), sizeof({consumer.MarkerTypeName}), out __mptr{c})) throw new System.InvalidOperationException(\"Tl: marker values are not published for this library.\");");
                W($"{consumer.MarkerTypeName} __m{c} = *({consumer.MarkerTypeName}*)__mptr{c};");
                W($"var __mf{c} = new Tl.MarkerFrame<{consumer.MarkerTypeName}>(in __m{c}, __tick, 0, __kflags);");
                W($"__v = {consumer.ConsumerTypeName}.{feeder.MethodName}({CallArgs(shape, feeder.Method.Params, $"__mf{c}")});");
            }
            else
            {
                if (!spans && !precomputed)
                {
                    W("var __def = __ks.StepOf(__en->Timeline, __en->Step, __tick);");
                    W("if (__def == null || __tick < __def->WindowStart || __tick >= __def->WindowEnd) break;");
                }
                EmitMaterialize(consumer, c, "__kflags", bound);
                if (feeder.Method.Params.Any(static p => p.Kind == ConsumerParamKind.FoldFeed)) EmitFeeds(consumer, c);
                var frameVar = $"__f{c}";
                if (IsTlFrame(feeder.Method.Params))
                {
                    frameVar = $"__tf{c}";
                    W($"var {frameVar} = new Tl.TlFrame<{consumer.ClipTypeName}>(in __f{c});");
                }
                W($"__v = {consumer.ConsumerTypeName}.{feeder.MethodName}({CallArgs(shape, feeder.Method.Params, frameVar, $"__fd{c}_")});");
            }
            W("__ok = true;");
            W("break;");
            Close();
        }
        if (any) Close();
        W(precomputed ? "if (!__ok) return false;" : "if (!__ok) continue;");
    }

    void EmitEntries(SystemAssignment assignment, KernelShape shape, KindDecl kind, List<(int consumer, FeederDecl feeder)> feeders, int valueAt, string tail, bool bound, bool feed = false)
    {
        var value = kind.ValueTypeName;
        var address = $"(byte*)__en + {valueAt}";
        var read = $"__v = __Unsafe.ReadUnaligned<{value}>({address});";
        Open("for (var __j = 0; __j < __len; __j++)");
        W("var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);");
        if (kind.Group.Length > 0) W("if (__kt->KindOf(__en) != __kid) continue;");
        if (feed) W("if (__en->Timeline == 0 || (__en->Flags & (__KEF.Span | __KEF.Ready)) != 0) continue;");
        if (!feed)
        {
            Open("if ((__deferred | __smp) != 0)");
            W("if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }");
            W("else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;");
            Close();
        }
        W($"{value} __v = default;");
        if (!feed)
        {
            W("__pulses++;");
            Open("if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)");
            W(read);
            W("__en->Flags &= ~__KEF.Ready;");
            Close();
            Open("else");
        }
        W("var __r = __routes[__en->Feeder];");
        W("if ((__r >> 8) != __me) continue;");
        W("var __prov = __kt->Provenance(__row, __j);");
        EmitEntryHead();
        EmitCases(assignment, shape, feeders, false, bound);
        if (feed)
        {
            W($"__Unsafe.WriteUnaligned({address}, __v);");
            W("__en->Flags |= __KEF.Ready;");
        }
        else
        {
            Close();
            if (kind.Accepts == 2 && kind.IdleParams is not null) W("__listed = true;");
            W(ApplyOrAccumulate(kind, "__v", tail));
        }
        Close();
    }

    void EmitIdle(KernelShape shape, KindDecl kind)
    {
        var idleArgs = CallArgs(shape, kind.IdleParams!);
        Open("for (var __kw = __firstWord; __kw < __endWord; __kw++)");
        W("var __kb = ~(__kt->Active[__kw] | __lst[__kw]) & __kt->Enabled[__kw];");
        Open("while (__kb != 0)");
        W("var __e = __kt->Entity[(__kw << 6) + __Store.TrailingZeros(__kb)];");
        W("__kb &= __kb - 1;");
        W("if (__e >= __n) continue;");
        W($"{kind.TypeName}.Idle({idleArgs});");
        Close(2);
    }

    static string BaseSig(KernelShape s, string name, bool range)
        => $"internal static void {name}(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward{ListArgs(s, i => $"{s.Columns[i].ElementTypeName}* __c{i}", range ? "int __n, int __firstWord, int __endWord" : "int __n", i => $"ref {s.Contexts[i].ElementTypeName} __ctx{i}", i => $"{s.Events[i].TypeName} __ev{i}")})";
    static string FullArgs(KernelShape s, bool range, string words = "0, 2147483647")
        => ListArgs(s, i => $"__c{i}", range ? $"__n, {words}" : "__n", i => $"ref __ctx{i}", i => $"__ev{i}");
    void EmitCloseLoop(SystemAssignment assignment, KernelShape shape, bool bound)
    {
        W("var __closing = players.Closing;");
        Open("for (var __ci = 0; __ci < __closing->Count; __ci++)");
        W("__closing->Get(__ci, out var __e, out var __s, out var __pb);");
        W("var __interrupted = __s >= 0;");
        W("if (!__interrupted) { if (__e >= __n) continue; __s = ~__s; }");
        EmitEventFrame(assignment, shape, true, bound);
        Close();
    }

    void EmitEventFrame(SystemAssignment assignment, KernelShape shape, bool closing, bool bound)
    {
        EmitSlotHead();
        W("if (__tl is null || __tl->Duration == 0) continue;");
        if (closing) W("if (__tick >= __tl->Duration) __tick = (ushort)(__tl->Duration - 1);");
        W("var __stage = Tl.LibraryViewReader.StageAt(__tl, __tick); if (__stage == null) continue;");
        var interrupted = closing ? "__interrupted ? __FF.Interrupted : " : "";
        W($"var __base = {interrupted}((__pb.Flags & __PF.StartPending) != 0 && __tick > 0) || (__pb.Flags & __PF.ReenterPending) != 0 ? __FF.Synthetic : __FF.None;");
        for (var i = 0; i < shape.Events.Count; i++)
            W($"var __eb{i} = __ev{i}; __eb{i}.Bind(__e, __s);");
        Open("for (var __i = 0; __i < __stage->StepCount; __i++)");
        W("var __def = __stage->Steps + __i; if (__tick < __def->WindowStart || __tick >= __def->WindowEnd) continue;");
        for (var c = 0; c < assignment.Consumers.Count; c++)
        {
            var consumer = assignment.Consumers[c];
            var methods = consumer.Methods.Where(IsEvent).ToArray();
            if (methods.Length == 0) continue;
            var matches = closing && !methods.Any(m => m.Kind == ConsumerMethodKind.OnClipEnd) ? "!__interrupted && " : "";
            Open($"if ({matches}__def->PairKey == {consumer.PairKey}UL)");
            EmitMaterialize(consumer, c, "__base", bound);
            foreach (var method in methods)
            {
                var natural = closing ? "!__interrupted && " : "";
                const string boundary = " && (__pb.Flags & __PF.ReenterPending) == 0";
                var condition = method.Kind switch
                {
                    ConsumerMethodKind.OnClipStart => $"if ({natural}__tick == __def->WindowStart{boundary}) ",
                    ConsumerMethodKind.OnClipEnd => $"if ({(closing ? "__interrupted || " : "")}__tick == __def->WindowEnd - 1{boundary}) ",
                    _ => closing ? "if (!__interrupted) " : "",
                };
                W($"{condition}{consumer.ConsumerTypeName}.{method.Kind}({CallArgs(shape, method.Params, $"__f{c}", eventClip: consumer.ClipTypeName)});");
            }
            Close();
        }
        Close();
    }

    void EmitMaterialize(SystemConsumer consumer, int index, string flags, bool bound)
    {
        var clip = consumer.ClipTypeName;
        W($"byte* __row{index} = (byte*)__def->FrameRow;");
        W($"byte* __first{index} = __row{index} + sizeof({consumer.TrackTypeName});");
        W($"byte* __second{index} = __def->FactorSpan == 0 ? null : __first{index} + sizeof({clip});");
        W($"float __blend{index} = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));");
        W($"ushort __len{index} = (ushort)(__def->WindowEnd - __def->WindowStart);");
        W($"ushort __within{index} = (ushort)(__tick - __def->WindowStart);");
        W($"sbyte __dir{index} = __backward ? (sbyte)-1 : (sbyte)1;");
        if (bound) W($"{clip} __pf{index}, __ps{index};\nif ((__def->FirstBind | __def->SecondBind) != 0) {{ __first{index} = players.Params.Copy(__first{index}, (byte*)&__pf{index}, sizeof({clip}), __tl->Binds, __def->FirstBind, __e); if (__second{index} != null) __second{index} = players.Params.Copy(__second{index}, (byte*)&__ps{index}, sizeof({clip}), __tl->Binds, __def->SecondBind, __e); }}");
        W($"Frame_{index}(__row{index}, __first{index}, __second{index}, __blend{index}, __tick, __len{index}, __within{index}, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir{index}, {flags}, out var __t{index}, out var __cc{index}, out var __f{index});");
    }

    void EmitFeeds(SystemConsumer consumer, int index)
    {
        var fold = FoldOf(consumer);
        if (fold is null) return;
        for (var o = 0; o < fold.Params.Count; o++)
            W($"{fold.Params[o].TypeName} __fd{index}_{o} = default;");
        var args = string.Join(", ", fold.Params.Select((p, o) => $"{p.Modifier}__fd{index}_{o}"));
        W($"{consumer.ConsumerTypeName}.Fold(in __f{index}, {args});");
    }

    static string CallArgs(KernelShape shape, IReadOnlyList<ConsumerParam> parameters, string frame = "", string feedPrefix = "", string? eventClip = null)
    {
        var args = new List<string>();
        var start = 0;
        if (parameters.Count > 0 && parameters[0].Kind is ConsumerParamKind.Frame or ConsumerParamKind.MarkerFrame)
        {
            args.Add(eventClip is not null && IsTlFrame(parameters) ? $"new global::Tl.TlFrame<{eventClip}>(in {frame})" : $"in {frame}");
            start = 1;
        }
        for (var p = start; p < parameters.Count; p++)
        {
            var parameter = parameters[p];
            switch (parameter.Kind)
            {
                case ConsumerParamKind.FoldFeed:
                    args.Add($"in {feedPrefix}{parameter.FoldIndex}");
                    break;
                case ConsumerParamKind.Column:
                case ConsumerParamKind.ColumnReadOnly:
                case ConsumerParamKind.Context:
                {
                    var writable = parameter.Kind == ConsumerParamKind.Column;
                    var column = parameter.Kind == ConsumerParamKind.Context ? -1 : shape.Column(parameter.TypeName, writable);
                    args.Add(column >= 0 ? $"{(writable ? "ref" : "in")} __c{column}[__e]" : $"{parameter.Modifier}__ctx{shape.Context(parameter.TypeName)}");
                    break;
                }
                case ConsumerParamKind.Events:
                    args.Add($"ref __eb{KernelShape.Find(shape.Events, SystemReader.EventElement(parameter.TypeName))}");
                    break;
            }
        }
        return string.Join(", ", args);
    }

    void EmitRun(SystemAssignment assignment, KernelShape shape)
    {
        var system = assignment.System;
        var bare = Bare(system.TypeName);
        var dot = bare.LastIndexOf('.');
        var ns = dot < 0 ? "" : bare.Substring(0, dot);
        var shortName = bare.Substring(Math.Max(dot, bare.LastIndexOf('+')) + 1);
        var safe = shape.Safe;
        void LenCheck()
        {
            W("players.Kinds?.Sync(world);");
            var columns = shape.Columns;
            if (columns.Count > 0)
                W($"var __bind = players.Kinds; if (__bind != null) {{ {string.Concat(columns.Select(static f => $"if (this.{f.Name}.IsEmpty) this.{f.Name} = __bind.Column<{f.ElementTypeName}>(); "))}}}");
            W("int __len = players.EntityCapacity;");
            var first = true;
            foreach (var field in columns)
            {
                if (first) { W($"__len = this.{field.Name}.Length;"); first = false; }
                else W($"if (this.{field.Name}.Length != __len) throw new System.ArgumentException(\"{system.TypeName}: column {field.Name} lengths differ.\");");
            }
            W($"if (__len > players.EntityCapacity) throw new System.ArgumentException(\"{system.TypeName}: column length exceeds table capacity.\");");
        }
        var pins = new List<string>();
        foreach (var i in shape.UsedColumns) pins.Add($"fixed ({shape.Columns[i].ElementTypeName}* __p{i} = this.{shape.Columns[i].Name})");
        void WithPins(Action body)
        {
            foreach (var pin in pins) { W(pin); W("{"); }
            body();
            foreach (var pin in pins) Close();
        }
        string Args()
            => ListArgs(shape, i => $"__p{i}", "__len", i => $"ref this.{shape.Contexts[i].Name}", i => $"this.{shape.Events[i].Name}");
        if (ns.Length > 0) { W($"namespace {ns}"); W("{"); }
        Open($"partial struct {shortName}");
        Open($"public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward = true)");
        W("if (world is null) throw new System.ArgumentNullException(nameof(world));");
        W("if (players is null) throw new System.ArgumentNullException(nameof(players));");
        LenCheck();
        WithPins(() => W($"TlSystems.TlSystem_{safe}.Run(world, players, forward{Args()});"));
        Close();
        if (assignment.Parallel)
        {
            var hasEvents = HasEvents(assignment);
            var eventCount = shape.Events.Count;
            var init = new StringBuilder("var __st = new __PS { ");
            W("unsafe struct __PS { public System.IntPtr __w; public System.IntPtr __p;");
            foreach (var i in shape.UsedColumns) { W($"public {shape.Columns[i].ElementTypeName}* __c{i};"); init.Append($"__c{i} = __p{i}, "); }
            W("public int __n; public int __forward;");
            foreach (var i in shape.UsedContexts) W($"public void* __x{i};");
            for (var i = 0; i < eventCount; i++) W($"public {shape.Events[i].TypeName}* __ev{i};");
            Close();
            W("static unsafe void __PChunk(void* __p, int __fw, int __ew, int __chunk) { var __s = (__PS*)__p; var world = (Tl.TimelineWorld)Tl.TlWorkers.Target(__s->__w); var players = (Tl.PlaybackTable)Tl.TlWorkers.Target(__s->__p); var forward = __s->__forward != 0;");
            for (var i = 0; i < eventCount; i++) W($"{shape.Events[i].TypeName} __se{i} = __s->__ev{i}[__chunk].Writer;");
            if (hasEvents) W($"TlSystems.TlSystem_{safe}.RunEventRange(world, players, forward{PArgs(shape)});");
            if (assignment.Kinds.Count > 0) W($"var __ks = players.Kinds; if (__ks != null) TlSystems.TlSystem_{safe}.Kinds(world, players, __ks, forward{PArgs(shape, false)});");
            Close();
            Open("public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, Tl.TlWorkers workers)");
            W("if (world is null) throw new System.ArgumentNullException(nameof(world)); if (players is null) throw new System.ArgumentNullException(nameof(players)); if (workers is null) throw new System.ArgumentNullException(nameof(workers));");
            LenCheck();
            WithPins(() =>
            {
                W($"if (workers.WorkerCount == 1) {{ TlSystems.TlSystem_{safe}.Run(world, players, forward{Args()}); return; }}");
                if (hasEvents) W($"TlSystems.TlSystem_{safe}.RunClose(world, players, forward{Args()});");
                W("var __words = players.PlayingWords; var __chunks = System.Math.Min(workers.WorkerCount * 8, __words); if (__chunks <= 0) return; var __ends = stackalloc int[__chunks]; Tl.TlWorkers.Split(players.SystemPlaying, __words, __ends, __chunks);");
                for (var i = 0; i < eventCount; i++)
                {
                    var type = shape.Events[i].TypeName;
                    W($"var __segs{i} = stackalloc {type}[__chunks]; new System.Span<{type}>(__segs{i}, __chunks).Clear();");
                    init.Append($"__ev{i} = __segs{i}, ");
                }
                if (eventCount > 0) W("try {");
                for (var i = 0; i < eventCount; i++)
                    W($"for (var __i = 0; __i < __chunks; __i++) __segs{i}[__i] = new {shape.Events[i].TypeName}(128);");
                foreach (var i in shape.UsedContexts) init.Append($"__x{i} = __Unsafe.AsPointer(ref this.{shape.Contexts[i].Name}), ");
                init.Append("__n = __len, __forward = forward ? 1 : 0 };");
                W(init.ToString());
                W("var __wh = Tl.TlWorkers.Pin(world); var __ph = Tl.TlWorkers.Pin(players); __st.__w = __wh; __st.__p = __ph; try { workers.Run(&__PChunk, &__st, __ends, __chunks); } finally { Tl.TlWorkers.Free(__wh); Tl.TlWorkers.Free(__ph); }");
                if (assignment.Kinds.Any(static k => k.PrecombinedPulses))
                {
                    Open("if (players.Kinds != null)");
                    EmitClearPulses(assignment, "players.Kinds", "__len");
                    Close();
                }
                for (var i = 0; i < eventCount; i++) W($"this.{shape.Events[i].Name}.ConcatSegments(__segs{i}, __chunks);");
                if (eventCount > 0) W("} finally {");
                for (var i = 0; i < eventCount; i++) W($"for (var __j = 0; __j < __chunks; __j++) __segs{i}[__j].Dispose();");
                if (eventCount > 0) Close();
            });
            Close();
        }
        Close();
        if (ns.Length > 0) Close();
    }
}
