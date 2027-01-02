using static Tl.Gen.CSharp.Model.ConsumerMethodKind;

namespace Tl.Gen.CSharp;

internal static class KindText
{
    const string Flag = "global::Tl.FrameFlags.";

    internal static ConsumerMethod? FoldOf(SystemConsumer consumer) => consumer.Methods.FirstOrDefault(static m => m.Kind == Fold);

    internal static bool IsTlFrame(IReadOnlyList<ConsumerParam> parameters)
        => parameters.Count > 0
            && parameters[0].Kind == ConsumerParamKind.Frame
            && parameters[0].TypeName.StartsWith("global::Tl.TlFrame<", StringComparison.Ordinal);

    internal static List<(int consumer, FeederDecl feeder)> FeedersOf(SystemAssignment assignment, KindDecl kind)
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

    internal static string Bare(string type) => type.StartsWith("global::", StringComparison.Ordinal) ? type.Substring(8) : type;

    internal static string Shapes(IEnumerable<SystemConsumer> consumers)
    {
        static string Size(string type) => type.Length == 0 ? "0" : $"sizeof({type})";
        var rows = consumers.Select(static c => $"({c.PairKey}UL, {c.Layout}UL, {Size(c.TrackTypeName)}, {Size(c.ClipTypeName)}, \"{Bare(c.TrackTypeName + c.MarkerTypeName)}\", \"{Bare(c.ClipTypeName)}\")").Distinct().OrderBy(static r => r, StringComparer.Ordinal);
        return $"new (ulong, ulong, int, int, string, string)[] {{ {string.Join(", ", rows)} }}";
    }

    internal static bool HoldsMixedRates(KindDecl kind) => kind.Sets && !kind.Each && !kind.Foreign && kind.Accepts != 1;

    internal static string SetterAny(string rated = "")
        => $"var __any = __smp != 0; for (var __i = 0; {rated}!__any && __i < __cnt; __i++) __any = __run[__i].Rate == 0;";

    // At tick zero, a built score has a cell exactly when its timeline mask includes the kind.
    // Keep the reverse scan of a removed slot out of the live sample path.
    internal static string SetterState(string slot, string copies, string score, string rated = "")
        => $"var {slot} = __run[__i]; var __q = __smp + __i; var __still = {rated}({slot}.Rate != 0 || __sj != 0);\n"
            + $"if ({rated}__p < __smp && {copies}[__p].Slot == __i)\n{{\n__q = __p;\n"
            + $"while (++__p < __smp && {copies}[__p].Slot == __i) if ({copies}[__p].Substep <= __sj) __q = __p;\n"
            + $"{slot} = {copies}[__q].AsPlayback(); __still = {copies}[__q].Substep != __sj;\n}}\n"
            + $"var __out = {rated}(({slot}.Flags & global::Tl.PlaybackFlags.Paused) != 0 || __still && (!__any || {slot}.Rate > ({slot}.Phase & 15)));\n"
            + $"if ({rated}!__moved && !__still && !__out) __moved = {slot}.Timeline == 0\n"
            + $"? __q < __smp && __Departed({copies}, __q, __i, {score}.Masks, {score}.TimelineCount, __kid)\n"
            + $": (__q < __smp || global::Tl.KindScore.Listed({slot}.Flags)) && {slot}.Timeline <= {score}.TimelineCount && ({score}.Masks[{slot}.Timeline - 1].KindMask >> __kid & 1) != 0;\n"
            + "static bool __Departed(global::Tl.KindCrossing* samples, int at, int slot, global::Tl.LibraryKindTimeline* masks, int count, int kind)\n{\n"
            + "var id = samples[at].Tick;\nwhile (true)\n{\n"
            + "if (id != 0 && id <= count && (masks[id - 1].KindMask >> kind & 1) != 0) return true;\n"
            + "if (--at < 0 || samples[at].Slot != slot) return false;\nid = samples[at].Timeline;\n}\n}";

    internal static string SetterFilter(string slot, string rated = "")
        => $"__listed |= __sj == __sk - 1; if (__out) continue; if ({rated}!__still) __moved = true; if (__still) {slot}.Flags &= ~global::Tl.PlaybackFlags.Began;";

    internal static string StepBack(string timelines, string count, string forward, string copies, string predecessor, string slot = "__pb")
        => $"var __owes = {slot}.Rate != 0 && ({slot}.Phase & 64) != 0;\n"
            + $"if ({forward} == (({slot}.Flags & global::Tl.PlaybackFlags.Reverse) != 0) != __owes)\n{{\n"
            + $"var __at = new global::Tl.Playback {{ Timeline = {slot}.Timeline, Tick = {slot}.Tick, Flags = {slot}.Flags & global::Tl.PlaybackFlags.Reverse }};\n"
            + $"if ({slot}.Tick == 0 && (uint)({slot}.Timeline - 1) < (uint){count} && (({slot}.Flags & global::Tl.PlaybackFlags.HasSideState) != 0 || {timelines}[{slot}.Timeline - 1].Loop > 1))\n{{\n"
            + $"var __before = global::Tl.KindRules.SetterPredecessor({copies}, __smp, __q, out var __laps);\n"
            + $"if (__before < 0) __before = {predecessor};\n"
            + $"if (!global::Tl.KindRules.SetPredecessor(ref {slot}, {timelines}, {count}, __before)) continue;\n}}\n"
            + $"else if (global::Tl.PlaybackRules.Advance(ref __at, {timelines}, {count}, __at.Flags != 0) == global::Tl.AdvanceResult.Kept && global::Tl.KindScore.Listed(__at.Flags)) {{ {slot}.Tick = __at.Tick; {slot}.Flags &= ~(global::Tl.PlaybackFlags.Began | global::Tl.PlaybackFlags.ReenterPending); }}\n"
            + "else continue;\n}";

    internal static bool Lanes(KindDecl k) => k.Monoid is > 0 and < 5;

    internal static string LanePath(string root, string path) => path.Length == 0 ? root : root + "." + path;

    internal static string Identity(KindDecl k, string target)
    {
        var sb = new StringBuilder($"{target} = default; ");
        if (Lanes(k))
            foreach (var f in k.LaneFields)
                sb.Append($"{LanePath(target, f.Path)} = {k.Monoid switch { 1 => f.Type == "float" ? "-0f" : f.Type == "double" ? "-0d" : "0", 2 => f.Type + ".MinValue", 3 => f.Type + ".MaxValue", _ => f.Type == "bool" ? "false" : "0" }}; ");
        return sb.ToString();
    }

    internal static string LaneOp(KindDecl k, string total, string next)
    {
        if (k.Monoid == 5) return (k.LaneFields[0].Path.Length == 0 ? "" : $"if ({next}.{k.LaneFields[0].Path} >= {total}.{k.LaneFields[0].Path}) ") + $"{total} = {next}; ";
        var sb = new StringBuilder();
        foreach (var f in k.LaneFields)
        {
            var t = LanePath(total, f.Path);
            var n = LanePath(next, f.Path);
            sb.Append(k.Monoid switch { 1 => $"{t} += {n}; ", 2 => $"{t} = global::System.Math.Max({t}, {n}); ", 3 => $"{t} = global::System.Math.Min({t}, {n}); ", _ => $"{t} |= {n}; " });
        }
        return sb.ToString();
    }

    static string Law(KindDecl k)
    {
        var t = k.ValueTypeName;
        var check = $"{LaneOp(k, "__a", "__v")}{k.TypeName}.Combine(ref __b, in __v); __Same(__a, __b);";
        var fields = k.LaneFields.Skip(k.Monoid == 5 ? 1 : 0).Select(static f =>
        {
            var bits = f.Type switch { "float" => "*(int*)&", "double" => "*(long*)&", _ => "" };
            return $"{bits}{LanePath("__a", f.Path)} != {bits}{LanePath("__b", f.Path)}";
        });
        return $"{t} __last; bool __seen;\nvoid __Law(in {t} __v)\n{{\n{t} __a, __b;\n"
            + (k.Monoid == 5 ? "" : $"{Identity(k, "__a")}__b = __a; {check}\n")
            + $"__a = __v; __b = __v; {check}\nif (__seen) {{ __a = __last; __b = __last; {check} }}\n__last = __v; __seen = true;\n}}\n"
            + $"static void __Same({t} __a, {t} __b)\n{{\nif ({string.Join(" || ", fields)}) throw new global::System.InvalidOperationException(\"Tl: kind '{k.Id}' declares Combine = {SystemReader.MonoidName(k.Monoid)}, but {k.TypeName.Replace("global::", "")}.Combine gives a different result on values from the library; fix Combine or the declaration.\");\n}}\n";
    }

    internal static string Blend(SystemConsumer consumer, string second, string factor)
        => $"{{\n{consumer.ClipTypeName} __second = *({consumer.ClipTypeName}*){second};\n"
            + (consumer.ClipBlendable ? $"static T __Blend<T>(T first, in T second, float factor) where T : unmanaged, global::Tl.IBlend<T> {{ first.Blend(in first, in second, factor, out var result); return result; }}\nclip = __Blend(clip, in __second, {factor});"
                : consumer.TrackBlendable ? $"track.Blend(in clip, in __second, {factor}, out clip);"
                : $"throw new global::System.InvalidOperationException(\"{consumer.ConsumerTypeName.Replace("global::", "")}: blended window without IBlend.\");")
            + "\n}";

    internal static string ClipFlags(string direction, string extra, string within, string length, string tick, string duration)
        => $"var __flags = ({direction} < 0 ? {Flag}Reverse : {Flag}None) | {extra};\n"
            + $"if ({within} == 0) __flags |= {Flag}ClipStart;\n"
            + $"if ({within} == (ushort)({length} - 1)) __flags |= {Flag}ClipEnd;\n"
            + $"if ({tick} == 0) __flags |= {Flag}TimelineStart;\n"
            + $"if ({tick} == (ushort)({duration} - 1)) __flags |= {Flag}TimelineEnd;";

    internal static string Frame(SystemConsumer consumer, string name)
    {
        string track = consumer.TrackTypeName, clip = consumer.ClipTypeName, frame = $"global::Tl.Frame<{track}, {clip}>";
        return $"internal static void {name}(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, global::Tl.FrameFlags extra, out {track} track, out {clip} clip, out {frame} frame)\n"
            + $"{{\ntrack = *({track}*)trackPtr;\nclip = *({clip}*)firstPtr;\nif (secondPtr != null)\n{Blend(consumer, "secondPtr", "blend")}\n{ClipFlags("direction", "extra", "withinClip", "windowLength", "tick", "duration")}\n"
            + $"frame = new {frame}(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);\n}}";
    }

    internal static string KindFlags(string? synthetic = null, string? interrupted = null)
    {
        static string When(string? test, string flag) => test is null ? "" : $"\nif ({test}) __kflags |= {Flag}{flag};";
        return $"var __kflags = {Flag}None;" + When("__backward", "Reverse") + When(synthetic, "Synthetic") + When(interrupted, "Interrupted")
            + When("__tick == 0", "TimelineStart") + When("__tick == (ushort)(__tl->Duration - 1)", "TimelineEnd");
    }

    internal static string Clip(SystemConsumer consumer, int index, string frame, string flags, string? table = null, string row = "", string bound = "")
    {
        var clip = consumer.ClipTypeName;
        return $"byte* __row{index} = (byte*)__def->FrameRow;\n"
            + $"byte* __first{index} = __row{index} + sizeof({consumer.TrackTypeName});\n"
            + $"byte* __second{index} = __def->FactorSpan == 0 ? null : __first{index} + sizeof({clip});\n"
            + $"float __blend{index} = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));\n"
            + $"ushort __len{index} = (ushort)(__def->WindowEnd - __def->WindowStart);\n"
            + $"ushort __within{index} = (ushort)(__tick - __def->WindowStart);\n"
            + $"sbyte __dir{index} = __backward ? (sbyte)-1 : (sbyte)1;\n"
            + (table is null ? "" : $"{clip} __pf{index}, __ps{index};\nif ((__def->FirstBind | __def->SecondBind) != 0{bound}) {{ var __pe{index} = {row}; __first{index} = {table}.Copy(__first{index}, (byte*)&__pf{index}, sizeof({clip}), __tl->Binds, __def->FirstBind, __pe{index}); if (__second{index} != null) __second{index} = {table}.Copy(__second{index}, (byte*)&__ps{index}, sizeof({clip}), __tl->Binds, __def->SecondBind, __pe{index}); }}\n")
            + $"{frame}(__row{index}, __first{index}, __second{index}, __blend{index}, __tick, __len{index}, __within{index}, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir{index}, {flags}, out var __t{index}, out var __cc{index}, out var __f{index});";
    }

    internal static string Feeder(SystemConsumer consumer, FeederDecl feeder, int index, bool lanes, out string frame)
    {
        var tl = IsTlFrame(feeder.Method.Params);
        frame = tl ? $"__tf{index}" : $"__f{index}";
        return (feeder.Method.Params.Any(static p => p.Kind == ConsumerParamKind.FoldFeed) ? Folds(consumer, index, lanes) : "")
            + (tl ? $"var {frame} = new global::Tl.TlFrame<{consumer.ClipTypeName}>(in __f{index});\n" : "");
    }

    internal static string Folds(SystemConsumer consumer, int index, bool lanes)
    {
        if (FoldOf(consumer) is not { } fold) return "";
        var run = $"{consumer.ConsumerTypeName}.Fold(in __f{index}, {string.Join(", ", fold.Params.Select((p, o) => $"{p.Modifier}__fd{index}_{o}"))});\n";
        var text = string.Concat(fold.Params.Select((p, o) => $"{p.TypeName} __fd{index}_{o} = default;\n"));
        if (!lanes) return text + run;
        var at = 0;
        var reads = string.Concat(fold.Params.Select((p, o) => $"__fd{index}_{o} = *({p.TypeName}*)(__lane{index} + {(at += fold.FoldSizes[o]) - fold.FoldSizes[o]});\n"));
        return $"byte* __lane{index} = (byte*)__def->FoldLane + (((uint)__tick - __def->WindowStart) * 2u + (__backward ? 1u : 0u)) * (uint){at};\n{text}if (__def->FoldLane == null)\n{{\n{run}}}\nelse\n{{\n{reads}}}\n";
    }

    internal static string Evaluate(SystemAssignment assignment, List<(int consumer, FeederDecl feeder)> feeders, bool? spans, bool lanes, Func<int, string> frame, Func<SystemConsumer, int, string>? marker)
    {
        var text = new StringBuilder("switch (__r)\n{\n");
        for (var i = 0; i < feeders.Count; i++)
        {
            var (c, feeder) = feeders[i];
            if (spans is { } only && (feeder.Trigger == FeederTrigger.Span) != only) continue;
            var consumer = assignment.Consumers[c];
            var input = $"__mf{c}";
            text.Append($"case {i}:\n{{\n").Append(feeder.Trigger == FeederTrigger.Marker ? marker!(consumer, c) + "\n" : Clip(consumer, c, frame(c), "__kflags") + "\n" + Feeder(consumer, feeder, c, lanes, out input));
            text.Append($"__v = {consumer.ConsumerTypeName}.{feeder.MethodName}({string.Join(", ", feeder.Method.Params.Select(p => p.Kind == ConsumerParamKind.FoldFeed ? $"in __fd{c}_{p.FoldIndex}" : $"in {input}"))});\nreturn true;\n}}\n");
        }
        return text.Append("}\nreturn false;").ToString();
    }

    internal static string Values(SystemAssignment assignment, KindDecl kind, string name, bool spans, bool lanes, Func<int, string> frame, string world = "", Func<SystemConsumer, int, string>? marker = null)
    {
        var value = kind.ValueTypeName;
        var law = kind.Monoid != 0 && !(spans && kind.Listed);
        var feeders = FeedersOf(assignment, kind);
        var marked = !spans && feeders.Any(static f => f.feeder.Trigger == FeederTrigger.Marker);
        const string args = "(int __r, global::Tl.LibraryStep* __def, global::Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out ";
        var text = new StringBuilder($"internal struct {name} : global::Tl.IKindSpanValues<{value}>\n{{\n");
        if (marked) text.Append(world);
        if (law) text.Append($"{Law(kind)}public bool Evaluate{args}{value} __v)\n{{\nif (!__Evaluate(__r, __def, __tl, __tick, __backward, out __v)) return false;\n__Law(in __v);\nreturn true;\n}}\n");
        text.Append($"{(law ? "bool __Evaluate" : "public bool Evaluate")}{args}{value} __v)\n{{\n__v = default;\n");
        if (!spans) text.Append($"if ({(marked ? "(ulong)__def > 65536 && (" : "")}__tick < __def->WindowStart || __tick >= __def->WindowEnd{(marked ? ")" : "")}) return false;\n");
        text.Append(KindFlags()).Append('\n').Append(Evaluate(assignment, feeders, spans, lanes, frame, marker));
        return text.Append("\n}\n").Append(law
            ? $"public void Combine(ref {value} total, in {value} next) {{ var __a = total; {LaneOp(kind, "__a", "next")}{kind.TypeName}.Combine(ref total, in next); __Same(__a, total); }}\n}}"
            : spans && !kind.Listed
            ? $"public void Combine(ref {value} total, in {value} next) => {kind.TypeName}.Combine(ref total, in next);\n}}"
            : $"public void Combine(ref {value} total, in {value} next) {{ }}\n}}").ToString();
    }
}
