using System.Text;
using Tl.Gen.CSharp.Analysis;
using Tl.Gen.CSharp.Model;
using static Tl.Gen.CSharp.KindText;

namespace Tl.Gen.Unity
{
    internal static partial class UnityKindJobEmitter
    {
        sealed class Shape
        {
            public List<UnityColumn> Columns = new List<UnityColumn>();
            public List<UnityContext> Contexts = new List<UnityContext>();
            public bool[] UsedColumns = new bool[0];
            public bool[] UsedContexts = new bool[0];
        }

        static void W(StringBuilder writer, string text)
        {
            writer.Append(text).Append('\n');
        }

        static string ComponentName(UnitySystemModel model, UnityColumn column)
        {
            return column.Direct ? column.ElementTypeName : UnitySystemEmitter.WrapperName(model, column);
        }

        static bool HasWrapperFallback(UnitySystemModel model, UnityColumn column)
            => column.Direct && model.Namespace != TlGenUnityGenerator.AutoNamespace;

        static string PublicColumnType(UnitySystemModel model, UnityColumn column)
            => HasWrapperFallback(model, column) ? UnitySystemEmitter.WrapperName(model, column) : ComponentName(model, column);

        static void EmitColumnHandles(StringBuilder writer, UnitySystemModel model, UnityColumn column, string extraAttributes = "")
        {
            var attributes = (column.ReadOnly ? "[ReadOnly] " : "") + extraAttributes;
            W(writer, attributes + "public ComponentTypeHandle<" + PublicColumnType(model, column) + "> " + column.Handle + "Handle;");
            if (HasWrapperFallback(model, column))
                W(writer, attributes + "internal ComponentTypeHandle<" + column.ElementTypeName + "> " + column.Handle + "DirectHandle;");
        }

        static string ColumnPointer(UnitySystemModel model, UnityColumn column, string chunk)
        {
            var handle = column.Handle + "Handle";
            var ptr = "(" + column.ElementTypeName + "*)" + chunk + ".GetComponentDataPtr" + (column.ReadOnly ? "RO" : "RW");
            if (!HasWrapperFallback(model, column))
                return ptr + "(ref " + handle + ")";
            return "(" + chunk + ".Has(ref " + handle + ") ? " + ptr + "(ref " + handle + ") : " + ptr + "(ref " + column.Handle + "DirectHandle))";
        }

        internal static IReadOnlyList<string> ColumnsOf(UnitySystemModel model)
        {
            return ColumnsOf(model, true);
        }

        internal static IReadOnlyList<string> OwnedColumnsOf(UnitySystemModel model)
        {
            return ColumnsOf(model, false);
        }

        static IReadOnlyList<string> ColumnsOf(UnitySystemModel model, bool direct)
        {
            var ns = model.Namespace.StartsWith("global::") ? model.Namespace.Substring(8) : model.Namespace;
            var names = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var column in model.Columns)
            {
                if (column.Direct)
                {
                    if (direct)
                        names.Add(column.ElementTypeName);
                    else if (model.Namespace != TlGenUnityGenerator.AutoNamespace)
                        names.Add("global::" + ns + "." + UnitySystemEmitter.WrapperName(model, column));
                    continue;
                }
                names.Add("global::" + ns + "." + ComponentName(model, column));
            }
            return new List<string>(names);
        }

        static List<ConsumerParam> KindParams(SystemAssignment assignment, KindDecl kind)
        {
            var parameters = new List<ConsumerParam>(kind.ApplyParams);
            if (kind.IdleParams is not null)
                parameters.AddRange(kind.IdleParams);
            foreach (var consumer in assignment.Consumers)
                foreach (var feeder in consumer.Feeders)
                    if (feeder.KindName == kind.Id)
                        parameters.AddRange(feeder.Method.Params);
            return parameters;
        }

        static List<int> KindColumnIndices(UnitySystemModel model, SystemAssignment assignment, KindDecl kind)
        {
            var indices = new List<int>();
            foreach (var parameter in KindParams(assignment, kind))
            {
                if (parameter.Kind != ConsumerParamKind.Column && parameter.Kind != ConsumerParamKind.ColumnReadOnly)
                    continue;
                for (var i = 0; i < model.Columns.Count; i++)
                    if (model.Columns[i].ElementTypeName == parameter.TypeName && (parameter.Kind == ConsumerParamKind.ColumnReadOnly || !model.Columns[i].ReadOnly))
                    {
                        if (!indices.Contains(i))
                            indices.Add(i);
                        break;
                    }
            }
            indices.Sort();
            return indices;
        }

        internal static IReadOnlyList<string> KindColumnsOf(UnitySystemModel model, SystemAssignment assignment, KindDecl kind)
        {
            var ns = model.Namespace.StartsWith("global::") ? model.Namespace.Substring(8) : model.Namespace;
            var names = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var i in KindColumnIndices(model, assignment, kind))
            {
                var column = model.Columns[i];
                names.Add(column.Direct ? column.ElementTypeName : "global::" + ns + "." + ComponentName(model, column));
            }
            return new List<string>(names);
        }

        static Shape ShapeOf(UnitySystemModel model, SystemAssignment assignment, IReadOnlyList<UnityKindInfo> kinds)
        {
            var shape = new Shape();
            shape.Columns.AddRange(model.Columns);
            shape.Contexts.AddRange(model.Contexts);
            shape.UsedColumns = new bool[shape.Columns.Count];
            shape.UsedContexts = new bool[shape.Contexts.Count];
            var parameters = new List<ConsumerParam>();
            foreach (var consumer in assignment.Consumers)
                foreach (var method in consumer.Methods)
                    if (method.Kind == ConsumerMethodKind.Feeder)
                        parameters.AddRange(method.Params);
            foreach (var kind in kinds)
            {
                parameters.AddRange(kind.Decl.ApplyParams);
                if (kind.Decl.IdleParams is not null)
                    parameters.AddRange(kind.Decl.IdleParams);
            }
            foreach (var parameter in parameters)
            {
                if (parameter.Kind != ConsumerParamKind.Column && parameter.Kind != ConsumerParamKind.ColumnReadOnly && parameter.Kind != ConsumerParamKind.Context)
                    continue;
                var at = shape.Columns.FindIndex(c => c.ElementTypeName == parameter.TypeName);
                if (at >= 0 && (parameter.Kind == ConsumerParamKind.ColumnReadOnly || !shape.Columns[at].ReadOnly))
                    shape.UsedColumns[at] = true;
                else
                {
                    var ctx = shape.Contexts.FindIndex(c => c.TypeName == parameter.TypeName);
                    if (ctx >= 0)
                        shape.UsedContexts[ctx] = true;
                }
            }
            return shape;
        }

        static int ColumnOf(Shape shape, string element, bool writable)
        {
            for (var i = 0; i < shape.Columns.Count; i++)
            {
                if (!shape.UsedColumns[i] || shape.Columns[i].ElementTypeName != element)
                    continue;
                if (!writable || !shape.Columns[i].ReadOnly)
                    return i;
            }
            return -1;
        }

        static int ContextOf(Shape shape, string typeName)
        {
            for (var i = 0; i < shape.Contexts.Count; i++)
                if (shape.UsedContexts[i] && shape.Contexts[i].TypeName == typeName)
                    return i;
            return -1;
        }

        static string CallArgs(Shape shape, IReadOnlyList<ConsumerParam> parameters, string frameVar, string rowVar, string feedPrefix)
        {
            var args = new List<string>();
            var start = 0;
            if (parameters.Count > 0 && (parameters[0].Kind == ConsumerParamKind.Frame || parameters[0].Kind == ConsumerParamKind.MarkerFrame))
            {
                args.Add("in " + frameVar);
                start = 1;
            }
            for (var p = start; p < parameters.Count; p++)
            {
                var parameter = parameters[p];
                switch (parameter.Kind)
                {
                    case ConsumerParamKind.FoldFeed:
                        args.Add("in " + feedPrefix + parameter.FoldIndex);
                        break;
                    case ConsumerParamKind.Column:
                    {
                        var at = ColumnOf(shape, parameter.TypeName, true);
                        args.Add(at >= 0 ? "ref __c" + at + "[" + rowVar + "]" : parameter.Modifier + shape.Contexts[ContextOf(shape, parameter.TypeName)].Name);
                        break;
                    }
                    case ConsumerParamKind.ColumnReadOnly:
                    {
                        var at = ColumnOf(shape, parameter.TypeName, false);
                        args.Add(at >= 0 ? "in __c" + at + "[" + rowVar + "]" : parameter.Modifier + shape.Contexts[ContextOf(shape, parameter.TypeName)].Name);
                        break;
                    }
                    case ConsumerParamKind.Context:
                        args.Add(parameter.Modifier + shape.Contexts[ContextOf(shape, parameter.TypeName)].Name);
                        break;
                }
            }
            return string.Join(", ", args);
        }

        static List<int> ApplyColumnIndices(Shape shape, IReadOnlyList<ConsumerParam> parameters)
        {
            var indices = new List<int>();
            foreach (var parameter in parameters)
            {
                if (parameter.Kind != ConsumerParamKind.Column && parameter.Kind != ConsumerParamKind.ColumnReadOnly)
                    continue;
                var at = ColumnOf(shape, parameter.TypeName, parameter.Kind == ConsumerParamKind.Column);
                if (at >= 0 && !indices.Contains(at))
                    indices.Add(at);
            }
            return indices;
        }

        static List<int> ApplyContextIndices(Shape shape, IReadOnlyList<ConsumerParam> parameters)
        {
            var indices = new List<int>();
            foreach (var parameter in parameters)
            {
                if (parameter.Kind == ConsumerParamKind.Context)
                {
                    var at = ContextOf(shape, parameter.TypeName);
                    if (at >= 0 && !indices.Contains(at))
                        indices.Add(at);
                }
                else if (parameter.Kind == ConsumerParamKind.Column || parameter.Kind == ConsumerParamKind.ColumnReadOnly)
                {
                    if (ColumnOf(shape, parameter.TypeName, parameter.Kind == ConsumerParamKind.Column) < 0)
                    {
                        var at = ContextOf(shape, parameter.TypeName);
                        if (at >= 0 && !indices.Contains(at))
                            indices.Add(at);
                    }
                }
            }
            return indices;
        }

        static string ColumnArgs(Shape shape, bool typed)
        {
            var args = new StringBuilder();
            for (var i = 0; i < shape.Columns.Count; i++)
                if (shape.UsedColumns[i])
                    args.Append(typed ? ", " + shape.Columns[i].ElementTypeName + "* __c" + i : ", __c" + i);
            return args.ToString();
        }

        static bool BindsContext(Shape shape, IReadOnlyList<ConsumerParam> ps)
        {
            foreach (var p in ps)
                if (p.Kind == ConsumerParamKind.Context || ((p.Kind == ConsumerParamKind.Column || p.Kind == ConsumerParamKind.ColumnReadOnly) && ColumnOf(shape, p.TypeName, p.Kind == ConsumerParamKind.Column) < 0 && ContextOf(shape, p.TypeName) >= 0))
                    return true;
            return false;
        }

        internal static string Emit(UnitySystemModel model, SystemAssignment assignment, int assignmentIndex, IReadOnlyList<UnityKindInfo> kinds, string moduleId)
        {
            var ns = model.Namespace.StartsWith("global::") ? model.Namespace.Substring(8) : model.Namespace;
            var shape = ShapeOf(model, assignment, kinds);
            var writer = new StringBuilder();
            W(writer, "using Unity.Burst;");
            W(writer, "using Unity.Collections;");
            W(writer, "using Unity.Entities;");
            W(writer, "using Unity.Jobs;");
            W(writer, "namespace " + ns);
            W(writer, "{");
            foreach (var column in model.Columns)
                if (!column.Direct || model.Namespace != TlGenUnityGenerator.AutoNamespace)
                    W(writer, "public struct " + UnitySystemEmitter.WrapperName(model, column) + " : IComponentData { public " + column.ElementTypeName + " Value; }");
            W(writer, "[BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]");
            W(writer, "public unsafe partial struct " + model.SystemTypeName + "ChunkJob : IJobChunk");
            W(writer, "{");
            W(writer, "[global::Unity.Collections.LowLevel.Unsafe.NativeDisableUnsafePtrRestriction] public global::Tl.LibraryView View;");
            W(writer, "[global::Unity.Collections.LowLevel.Unsafe.NativeDisableUnsafePtrRestriction] public global::Tl.Unity.KindIndex Index;");
            W(writer, "public bool Forward;");
            W(writer, "[ReadOnly] public BufferTypeHandle<global::Tl.Unity.Playback> PlaybackHandle;");
            W(writer, "[ReadOnly] public ComponentTypeHandle<global::Tl.Unity.TimelineClock> ClockHandle;");
            W(writer, "[ReadOnly] public BufferTypeHandle<global::Tl.Unity.PlaybackCrossing> CrossingHandle;");
            if (kinds.Any(static k => k.Decl.Sets))
                W(writer, "[ReadOnly] public BufferTypeHandle<global::Tl.Unity.PlaybackSideState> SetterSides;");
            W(writer, "[" + Unsafe + "NativeDisableContainerSafetyRestriction] public BufferTypeHandle<global::Tl.Unity.KindEntryProvenance> ProvenanceHandle;");
            W(writer, "[ReadOnly] public ComponentTypeHandle<global::Tl.Unity.TimelinePlaying> PlayingHandle;");
            W(writer, "[ReadOnly] public ComponentTypeHandle<global::Tl.Unity.TimelineParamRow> ParamRowHandle;");
            W(writer, "[global::Unity.Collections.LowLevel.Unsafe.NativeDisableUnsafePtrRestriction] public global::Tl.ParamRows Params;");
            EmitPackFields(writer, kinds);
            foreach (var column in model.Columns)
                EmitColumnHandles(writer, model, column);
            foreach (var context in model.Contexts)
                W(writer, (context.TypeName.EndsWith("*", StringComparison.Ordinal)
                    ? "[global::Unity.Collections.LowLevel.Unsafe.NativeDisableUnsafePtrRestriction] " : "") + "public " + context.TypeName + " " + context.Name + ";");
            var eventConsumers = EventConsumers(assignment);
            var events = eventConsumers.Count == 0 ? new List<UnityContext>() : new List<UnityContext>(model.Events);
            foreach (var evented in events)
                W(writer, "public BufferTypeHandle<global::Tl.Unity.TimelineEvent<" + evented.TypeName + ">> " + evented.Name + "EventHandle;");
            if (events.Count != 0) W(writer, "public int Ear;");
            for (var k = 0; k < kinds.Count; k++)
            {
                var kind = kinds[k];
                W(writer, "public BufferTypeHandle<" + kind.Entry + "> " + kind.Name + "EntryHandle;");
                W(writer, "public ComponentTypeHandle<" + kind.Active + "> " + kind.Name + "ActiveHandle;");
                W(writer, "[ReadOnly] public ComponentTypeHandle<" + kind.Enabled + "> " + kind.Name + "EnabledHandle;");
                W(writer, "public int KindSlot_" + k + ";");
            }
            var values = new List<int>();
            for (var k = 0; k < kinds.Count && values.Count < 10; k++)
                if (kinds[k].Decl.Precombined)
                    values.Add(k);
            var runs = new List<List<int>>();
            var curRun = new List<int>();
            for (var k = 0; k < kinds.Count; k++)
            {
                var kind = kinds[k].Decl;
                var ctx = BindsContext(shape, kind.ApplyParams);
                if (!ctx)
                    foreach (var f in FeedersOf(assignment, kind))
                        if (NeedsLiveFeeder(shape, f.feeder)) { ctx = true; break; }
                if (values.Contains(k) && kind.Group.Length == 0 && kind.IdleParams is null && !kind.Sets && !ctx)
                    curRun.Add(k);
                else
                {
                    if (curRun.Count >= 2) runs.Add(curRun);
                    curRun = new List<int>();
                }
            }
            if (curRun.Count >= 2) runs.Add(curRun);
            var fusedKinds = new HashSet<int>();
            foreach (var run in runs)
                foreach (var fk in run)
                    fusedKinds.Add(fk);
            for (var k = 0; k < kinds.Count; k++)
                if (fusedKinds.Contains(k))
                    W(writer, "public bool NoEnt_" + k + ";");
            var pulseFast = FastPulses(kinds);
            EmitPackedExecute(writer, model, shape, assignment, kinds, events, runs);
            for (var k = 0; k < kinds.Count; k++)
            {
                EmitPackedKind(writer, model, shape, assignment, kinds[k], k);
                EmitKind(writer, shape, assignment, assignmentIndex, kinds[k], k, values.Contains(k), moduleId);
            }
            for (var k = 0; k < kinds.Count; k++)
                if (values.Contains(k))
                    EmitSpanValues(writer, assignment, assignmentIndex, kinds[k], k);
                else if (kinds[k].Decl.PrecombinedPulses)
                    EmitPulseValues(writer, assignment, assignmentIndex, kinds[k], k);
            if (values.Count > 0)
            {
                W(writer, "public struct KindFill : global::Tl.IKindFill");
                W(writer, "{");
                W(writer, "[global::Unity.Collections.LowLevel.Unsafe.NativeDisableUnsafePtrRestriction] public global::Tl.Unity.KindIndex Index;");
                W(writer, "public void Add(ref global::Tl.KindBuild __b)");
                W(writer, "{");
                foreach (var k in values)
                {
                    var info = kinds[k];
                    W(writer, "var __kid" + k + " = Index.KindOf(" + KindId(info.Key) + ");");
                    W(writer, "if (Index.TakesSpanValues(__kid" + k + ")) { var __s" + k + " = default(KindSpans_" + k + "); " + (info.Decl.Ordered ? "__b.Exact = true; " : "") + "__b.Add<" + info.Decl.ValueTypeName + ", KindSpans_" + k + ">(__kid" + k + ", 0, Index.Routes, ref __s" + k + "); }");
                }
                W(writer, "}");
                W(writer, "}");
            }
            for (var r = 0; r < runs.Count; r++)
                EmitFused(writer, shape, assignment, assignmentIndex, kinds, runs[r], runs.Count == 1 ? "Fused" : "Fused_" + r);
            if (events.Count != 0)
                EmitEvents(writer, events, eventConsumers, assignmentIndex);
            W(writer, "}");
            foreach (var k in pulseFast)
            {
                EmitPulses(writer, model, shape, kinds[k], k);
                EmitFinish(writer, model, shape, kinds[k], k);
            }
            var pulseGroups = PulseGroups(new[] { new PulseSystem { Model = model, Shape = shape, Kinds = kinds } });
            for (var g = 0; g < pulseGroups.Count; g++)
                EmitPulsesJob(writer, model.SystemTypeName + "PulsesJob_" + g, pulseGroups[g], _ => model.SystemTypeName);
            EmitEntry(writer, model, shape, assignment, events, eventConsumers, kinds, values, fusedKinds, pulseFast, pulseGroups);
            W(writer, "}");
            return writer.ToString().Replace("\r\n", "\n");
        }

        static void EmitDropDisabledPulses(StringBuilder writer, UnityKindInfo info, string kind,
            string active, string enabled, string entryHandle, string activeHandle)
        {
            var disabled0 = active + ".ULong0 & ~" + enabled + ".ULong0 & __m0";
            var disabled1 = active + ".ULong1 & ~" + enabled + ".ULong1 & __m1";
            W(writer, "if (((" + disabled0 + ") | (" + disabled1 + ")) != 0)");
            W(writer, "{");
            W(writer, "var __disabledKind = " + kind + ";");
            W(writer, "if (__disabledKind >= 0)");
            W(writer, "{");
            W(writer, "var __disabledRead = chunk.GetBufferAccessorRO(ref " + entryHandle + ");");
            W(writer, "var __disabledEntries = default(BufferAccessor<" + info.Entry + ">);");
            if (info.Decl.Accepts == 1)
                W(writer, "var __disabledActive = default(EnabledMask);");
            W(writer, "var __disabledProvenance = default(BufferAccessor<global::Tl.Unity.KindEntryProvenance>);");
            W(writer, "var __stride = sizeof(" + info.Entry + ");");
            W(writer, "for (var __word = 0; __word < 2; __word++)");
            W(writer, "for (var __bits = __word == 0 ? " + disabled0 + " : " + disabled1 + "; __bits != 0; __bits &= __bits - 1)");
            W(writer, "{");
            W(writer, "var __row = (__word << 6) + (int)global::Unity.Mathematics.math.tzcnt(__bits);");
            W(writer, "var __read = __disabledRead[__row];");
            W(writer, "var __data = (byte*)__read.GetUnsafeReadOnlyPtr();");
            W(writer, "var __kept = 0;");
            W(writer, "while (__kept < __read.Length)");
            W(writer, "{");
            W(writer, "var __entry = (global::Tl.KindEntry*)(__data + (long)__kept * __stride);");
            W(writer, "if (__entry->Timeline != 0 && (__entry->Flags & global::Tl.KindEntryFlags.Pulse) != 0) break;");
            W(writer, "__kept++;");
            W(writer, "}");
            W(writer, "if (__kept == __read.Length)");
            W(writer, "{");
            if (info.Decl.Accepts == 1)
            {
                W(writer, "if (__kept == 0) { var __mask = chunk.GetEnabledMask(ref " + activeHandle + "); __mask[__row] = false; }");
                if (info.Decl.PrecombinedPulses)
                    W(writer, "else global::System.Threading.Interlocked.Increment(ref Index.HeldSeen[__disabledKind]);");
            }
            W(writer, "continue;");
            W(writer, "}");
            W(writer, "if (__disabledEntries.Length == 0)");
            W(writer, "{");
            W(writer, "__disabledEntries = chunk.GetBufferAccessor(ref " + entryHandle + ");");
            W(writer, "__disabledProvenance = chunk.Has(ref ProvenanceHandle) ? chunk.GetBufferAccessor(ref ProvenanceHandle) : default;");
            if (info.Decl.Accepts == 1)
                W(writer, "__disabledActive = chunk.GetEnabledMask(ref " + activeHandle + ");");
            W(writer, "}");
            W(writer, "var __buffer = __disabledEntries[__row];");
            W(writer, "var __sides = new global::Tl.Unity.KindEntrySides(__disabledProvenance.Length == 0 ? default : __disabledProvenance[__row], __disabledKind);");
            W(writer, "var __entries = (byte*)__buffer.GetUnsafePtr();");
            W(writer, "for (var __i = __kept; __i < __buffer.Length; __i++)");
            W(writer, "{");
            W(writer, "var __entry = (global::Tl.KindEntry*)(__entries + (long)__i * __stride);");
            W(writer, "if (__entry->Timeline != 0 && (__entry->Flags & global::Tl.KindEntryFlags.Pulse) != 0) { __sides.Drop(__i, __entry->Flags); continue; }");
            W(writer, "if (__i != __kept)");
            W(writer, "{");
            W(writer, "__sides.Move(__i, __kept, __entry->Flags);");
            W(writer, "global::Unity.Collections.LowLevel.Unsafe.UnsafeUtility.MemCpy(__entries + (long)__kept * __stride, __entry, __stride);");
            W(writer, "}");
            W(writer, "__kept++;");
            W(writer, "}");
            W(writer, "__buffer.ResizeUninitialized(__kept);");
            if (info.Decl.Accepts == 1)
            {
                W(writer, "if (__kept == 0) __disabledActive[__row] = false;");
                if (info.Decl.PrecombinedPulses)
                    W(writer, "else global::System.Threading.Interlocked.Increment(ref Index.HeldSeen[__disabledKind]);");
            }
            W(writer, "}");
            W(writer, "}");
            W(writer, "}");
        }

        sealed class PulseSystem
        {
            public UnitySystemModel Model = null!;
            public Shape Shape = null!;
            public IReadOnlyList<UnityKindInfo> Kinds = null!;
        }

        sealed class PulseGroup
        {
            public readonly List<(int system, int kind)> Kinds = new List<(int system, int kind)>();
            public readonly Dictionary<string, bool> Written = new Dictionary<string, bool>(StringComparer.Ordinal);
            public bool Apart;
        }

        static List<int> FastPulses(IReadOnlyList<UnityKindInfo> kinds)
        {
            var fast = new List<int>();
            for (var k = 0; k < kinds.Count; k++)
                if (kinds[k].Decl.PrecombinedPulses && kinds[k].Decl.IdleParams is null) fast.Add(k);
            return fast;
        }

        static List<PulseGroup> PulseGroups(IReadOnlyList<PulseSystem> systems)
        {
            var groups = new List<PulseGroup>();
            for (var s = 0; s < systems.Count; s++)
                foreach (var k in FastPulses(systems[s].Kinds))
                {
                    var parameters = systems[s].Kinds[k].Decl.ApplyParams;
                    var own = new Dictionary<string, bool>(StringComparer.Ordinal);
                    foreach (var at in ApplyColumnIndices(systems[s].Shape, parameters))
                    {
                        var column = systems[s].Shape.Columns[at];
                        own[column.ElementTypeName] = !column.ReadOnly || own.TryGetValue(column.ElementTypeName, out var writes) && writes;
                    }
                    var apart = BindsContext(systems[s].Shape, parameters);
                    var last = groups.Count == 0 ? null : groups[groups.Count - 1];
                    if (last is null || apart || last.Apart || own.Any(pair => last.Written.TryGetValue(pair.Key, out var writes) && (writes || pair.Value)))
                        groups.Add(last = new PulseGroup { Apart = apart });
                    last.Kinds.Add((s, k));
                    foreach (var pair in own) last.Written[pair.Key] = pair.Value || last.Written.TryGetValue(pair.Key, out var writes) && writes;
                }
            return groups;
        }

        static void EmitPulsesJob(StringBuilder writer, string name, PulseGroup group, Func<int, string> system)
        {
            const string index = "[global::Unity.Collections.LowLevel.Unsafe.NativeDisableUnsafePtrRestriction] public global::Tl.Unity.KindIndex Index;";
            const string burst = "[BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]";
            if (group.Apart)
            {
                var one = system(group.Kinds[0].system);
                W(writer, burst);
                W(writer, "public unsafe struct " + name + " : IJobParallelFor");
                W(writer, "{");
                W(writer, index);
                W(writer, "public " + one + "Pulses_" + group.Kinds[0].kind + " Pulse0;");
                W(writer, "public void Execute(int threadIndex) => Pulse0.Execute(ref Index, threadIndex);");
                W(writer, "}");
                W(writer, burst);
                W(writer, "public unsafe struct " + name + "_Finish : IJob");
                W(writer, "{");
                W(writer, index);
                W(writer, "public " + one + "Finish_" + group.Kinds[0].kind + " Finish0;");
                W(writer, "public void Execute() => Finish0.Execute(ref Index);");
                W(writer, "}");
                return;
            }
            W(writer, burst);
            W(writer, "public unsafe struct " + name + " : IJobParallelFor");
            W(writer, "{");
            W(writer, index);
            for (var i = 0; i < group.Kinds.Count; i++)
            {
                W(writer, "public " + system(group.Kinds[i].system) + "Pulses_" + group.Kinds[i].kind + " Pulse" + i + ";");
                W(writer, "public " + system(group.Kinds[i].system) + "Finish_" + group.Kinds[i].kind + " Finish" + i + ";");
            }
            W(writer, "public void Execute(int threadIndex)");
            W(writer, "{");
            for (var i = 0; i < group.Kinds.Count; i++) W(writer, "Pulse" + i + ".Execute(ref Index, threadIndex);");
            W(writer, "ref var __done = ref Index.PulsesDone[" + string.Join(" : ", group.Kinds.Select((_, i) => i == group.Kinds.Count - 1 ? "Pulse" + i + ".Kind" : "Pulse" + i + ".Kind >= 0 ? Pulse" + i + ".Kind")) + "];");
            W(writer, "if (global::System.Threading.Interlocked.Increment(ref __done) != Index.ThreadCount) return;");
            W(writer, "__done = 0;");
            for (var i = 0; i < group.Kinds.Count; i++) W(writer, "Finish" + i + ".Execute(ref Index);");
            W(writer, "}");
            W(writer, "}");
        }

        static void EmitPulsesSchedule(StringBuilder writer, string name, string local, PulseGroup group, Func<int, string> system, string contexts = "")
        {
            W(writer, "var " + local + " = new " + name + " { Index = index };");
            if (group.Apart) W(writer, "var " + local + "Finish = new " + name + "_Finish { Index = index };");
            for (var i = 0; i < group.Kinds.Count; i++)
                W(writer, system(group.Kinds[i].system) + "PulsesOf_" + group.Kinds[i].kind + "(ref index, __order" + contexts + ", out " + local + ".Pulse" + i + ", out " + local + (group.Apart ? "Finish" : "") + ".Finish" + i + ");");
            W(writer, "if (" + string.Join(" || ", group.Kinds.Select((_, i) => local + ".Pulse" + i + ".Kind >= 0")) + ") dependsOn = global::Tl.Unity.KindStep.ScheduleThreads(ref " + local + ", in index, dependsOn);");
            if (group.Apart) W(writer, "if (" + local + ".Pulse0.Kind >= 0) dependsOn = global::Tl.Unity.KindStep.ScheduleOne(ref " + local + "Finish, in index, dependsOn);");
        }

        static void EmitPulses(StringBuilder writer, UnitySystemModel model, Shape shape, UnityKindInfo info, int ordinal)
        {
            var kind = info.Decl;
            var value = kind.ValueTypeName;
            var applyCols = ApplyColumnIndices(shape, kind.ApplyParams);
            var applyCtxs = ApplyContextIndices(shape, kind.ApplyParams);
            var applyArgs = CallArgs(shape, kind.ApplyParams, "", "__row", "");
            var tail = applyArgs.Length == 0 ? "" : ", " + applyArgs;
            W(writer, "public unsafe struct " + model.SystemTypeName + "Pulses_" + ordinal);
            W(writer, "{");
            W(writer, "public int Kind;");
            W(writer, "public int OrderVersion;");
            W(writer, "[ReadOnly] [global::Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction] public ComponentTypeHandle<" + info.Enabled + "> EnabledHandle;");
            foreach (var ci in applyCols)
            {
                var col = shape.Columns[ci];
                EmitColumnHandles(writer, model, col, "[global::Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction] ");
            }
            foreach (var xi in applyCtxs)
            {
                var ctx = shape.Contexts[xi];
                W(writer, "public " + ctx.TypeName + " " + ctx.Name + ";");
            }
            W(writer, "public void Execute(ref global::Tl.Unity.KindIndex Index, int threadIndex)");
            W(writer, "{");
            W(writer, "if (Kind < 0 || Index.TickFastPulses == null || (*Index.TickFastPulses >> Kind & 1) == 0) return;");
            W(writer, "if (Index.TickOrderVersion == null || *Index.TickOrderVersion != OrderVersion) return;");
            W(writer, "var lane = Index.PulseLanes + (Kind * Index.ThreadCount + threadIndex);");
            W(writer, "var n = lane->Count;");
            W(writer, "if (n == 0) return;");
            W(writer, "var items = lane->Items;");
            W(writer, "var pv = Index.PulseValuesTable + Index.KindCount + Kind;");
            W(writer, "var starts = pv->Start;");
            W(writer, "var vals = (" + value + "*)pv->Data;");
            W(writer, "if (starts == null || vals == null) return;");
            W(writer, "var lastChunk = default(ArchetypeChunk);");
            W(writer, "var lastValid = false;");
            W(writer, "var lastEn = default(global::Unity.Burst.Intrinsics.v128);");
            foreach (var ci in applyCols)
                W(writer, shape.Columns[ci].ElementTypeName + "* __c" + ci + " = null;");
            W(writer, "var kept = 0;");
            W(writer, "var i = 0;");
            W(writer, "while (i < n)");
            W(writer, "{");
            W(writer, "var e = items[i].Entity;");
            W(writer, "var end = i + 1;");
            W(writer, "while (end < n && items[end].Entity == e) end++;");
            W(writer, "var chunk = items[i].Chunk;");
            W(writer, "var __row = items[i].Row;");
            W(writer, "if (!lastValid || !chunk.Equals(lastChunk))");
            W(writer, "{");
            W(writer, "lastChunk = chunk;");
            W(writer, "lastValid = true;");
            W(writer, "lastEn = lastChunk.GetEnableableBits(ref EnabledHandle);");
            foreach (var ci in applyCols)
            {
                var col = shape.Columns[ci];
                W(writer, "__c" + ci + " = " + ColumnPointer(model, col, "lastChunk") + ";");
            }
            W(writer, "}");
            W(writer, "var enBit = (((__row < 64 ? lastEn.ULong0 : lastEn.ULong1) >> (__row & 63)) & 1) != 0;");
            W(writer, "if (!enBit) { i = end; continue; }");
            if (applyCols.Count != 0)
            {
                var checks = new List<string>();
                foreach (var ci in applyCols) checks.Add("__c" + ci + " != null");
                W(writer, "if (" + string.Join(" && ", checks) + ")");
                W(writer, "{");
            }
            if (kind.Each)
            {
                W(writer, "for (var j = i; j < end; j++)");
                W(writer, "{");
                W(writer, "var c = items[j].Cell;");
                W(writer, "for (var p = starts[c]; p < starts[c + 1]; p++) " + kind.TypeName + ".Apply(in vals[p]" + tail + ");");
                W(writer, "}");
            }
            else
            {
                W(writer, value + " __total = default;");
                W(writer, "var __has = false;");
                W(writer, "for (var j = i; j < end; j++)");
                W(writer, "{");
                W(writer, "var c = items[j].Cell;");
                W(writer, "for (var p = starts[c]; p < starts[c + 1]; p++)");
                W(writer, "{");
                W(writer, "if (__has) " + kind.TypeName + ".Combine(ref __total, in vals[p]);");
                W(writer, "else { __total = vals[p]; __has = true; }");
                W(writer, "}");
                W(writer, "}");
                W(writer, "if (__has) " + kind.TypeName + ".Apply(in __total" + tail + ");");
            }
            if (applyCols.Count != 0)
            {
                W(writer, "}");
                W(writer, "else");
                W(writer, "{");
                W(writer, "for (var j = i; j < end; j++) items[kept++] = items[j];");
                W(writer, "}");
            }
            W(writer, "i = end;");
            W(writer, "}");
            W(writer, "lane->Keep(kept);");
            W(writer, "if (kept > 0) global::System.Threading.Interlocked.Increment(ref Index.SpillCount[Kind]);");
            W(writer, "}");
            W(writer, "}");
        }

        static void EmitFinish(StringBuilder writer, UnitySystemModel model, Shape shape, UnityKindInfo info, int ordinal)
        {
            var kind = info.Decl;
            var value = kind.ValueTypeName;
            var applyCols = ApplyColumnIndices(shape, kind.ApplyParams);
            var applyCtxs = ApplyContextIndices(shape, kind.ApplyParams);
            var applyArgs = CallArgs(shape, kind.ApplyParams, "", "__row", "");
            var tail = applyArgs.Length == 0 ? "" : ", " + applyArgs;
            W(writer, "public unsafe struct " + model.SystemTypeName + "Finish_" + ordinal);
            W(writer, "{");
            W(writer, "public int Kind;");
            W(writer, "public int OrderVersion;");
            W(writer, "[ReadOnly] [global::Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction] public EntityStorageInfoLookup Storage;");
            W(writer, "[global::Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction] public BufferTypeHandle<" + info.Entry + "> EntryHandle;");
            W(writer, "[global::Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction] public BufferTypeHandle<global::Tl.Unity.KindEntryProvenance> ProvenanceHandle;");
            W(writer, "[global::Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction] public ComponentTypeHandle<" + info.Active + "> ActiveHandle;");
            W(writer, "[ReadOnly] [global::Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction] public ComponentTypeHandle<" + info.Enabled + "> EnabledHandle;");
            foreach (var ci in applyCols)
            {
                var col = shape.Columns[ci];
                EmitColumnHandles(writer, model, col, "[global::Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction] ");
            }
            foreach (var xi in applyCtxs)
            {
                var ctx = shape.Contexts[xi];
                W(writer, "public " + ctx.TypeName + " " + ctx.Name + ";");
            }
            W(writer, "public void Execute(ref global::Tl.Unity.KindIndex Index)");
            W(writer, "{");
            W(writer, "if (Kind < 0 || Index.HeldBufferKinds == null) return;");
            W(writer, "var fast = Index.TickFastPulses != null && (*Index.TickFastPulses >> Kind & 1) != 0;");
            W(writer, "var direct = Index.TickOrderVersion != null && *Index.TickOrderVersion == OrderVersion;");
            W(writer, "var spilled = false;");
            W(writer, "if (fast && !direct)");
            W(writer, "{");
            W(writer, "var pv = Index.PulseValuesTable + Index.KindCount + Kind;");
            W(writer, "var starts = pv->Start;");
            W(writer, "if (starts == null || pv->Data == null)");
            W(writer, "{");
            W(writer, "for (var th = 0; th < Index.ThreadCount; th++) (Index.PulseLanes + (Kind * Index.ThreadCount + th))->Clear();");
            W(writer, "}");
            W(writer, "else");
            W(writer, "{");
            W(writer, "var vbytes = pv->Stride;");
            W(writer, "var stride = sizeof(" + info.Entry + ");");
            W(writer, "var vals = (" + value + "*)pv->Data;");
            W(writer, "var lastChunk = default(ArchetypeChunk);");
            W(writer, "var lastValid = false;");
            W(writer, "var lastEn = default(global::Unity.Burst.Intrinsics.v128);");
            foreach (var ci in applyCols)
                W(writer, shape.Columns[ci].ElementTypeName + "* __c" + ci + " = null;");
            W(writer, "for (var th = 0; th < Index.ThreadCount; th++)");
            W(writer, "{");
            W(writer, "var lane = Index.PulseLanes + (Kind * Index.ThreadCount + th);");
            W(writer, "var n = lane->Count;");
            W(writer, "if (n == 0) continue;");
            W(writer, "var items = lane->Items;");
            W(writer, "var i = 0;");
            W(writer, "while (i < n)");
            W(writer, "{");
            W(writer, "var e = items[i].Entity;");
            W(writer, "var end = i + 1;");
            W(writer, "while (end < n && items[end].Entity == e) end++;");
            W(writer, "if (!Storage.Exists(e)) { i = end; continue; }");
            W(writer, "var info = Storage[e];");
            W(writer, "var chunk = info.Chunk;");
            W(writer, "if (!chunk.Has(ref EnabledHandle)) { i = end; continue; }");
            W(writer, "var __row = info.IndexInChunk;");
            W(writer, "if (!lastValid || !chunk.Equals(lastChunk))");
            W(writer, "{");
            W(writer, "lastChunk = chunk;");
            W(writer, "lastValid = true;");
            W(writer, "lastEn = lastChunk.GetEnableableBits(ref EnabledHandle);");
            foreach (var ci in applyCols)
            {
                var col = shape.Columns[ci];
                W(writer, "__c" + ci + " = " + ColumnPointer(model, col, "lastChunk") + ";");
            }
            W(writer, "}");
            W(writer, "var enBit = (((__row < 64 ? lastEn.ULong0 : lastEn.ULong1) >> (__row & 63)) & 1) != 0;");
            var checks2 = new List<string> { "enBit" };
            foreach (var ci in applyCols) checks2.Add("__c" + ci + " != null");
            W(writer, "if (" + string.Join(" && ", checks2) + ")");
            W(writer, "{");
            if (kind.Each)
            {
                W(writer, "for (var j = i; j < end; j++)");
                W(writer, "{");
                W(writer, "var c = items[j].Cell;");
                W(writer, "for (var p = starts[c]; p < starts[c + 1]; p++) " + kind.TypeName + ".Apply(in vals[p]" + tail + ");");
                W(writer, "}");
            }
            else
            {
                W(writer, value + " __total = default;");
                W(writer, "var __has = false;");
                W(writer, "for (var j = i; j < end; j++)");
                W(writer, "{");
                W(writer, "var c = items[j].Cell;");
                W(writer, "for (var p = starts[c]; p < starts[c + 1]; p++)");
                W(writer, "{");
                W(writer, "if (__has) " + kind.TypeName + ".Combine(ref __total, in vals[p]);");
                W(writer, "else { __total = vals[p]; __has = true; }");
                W(writer, "}");
                W(writer, "}");
                W(writer, "if (__has) " + kind.TypeName + ".Apply(in __total" + tail + ");");
            }
            W(writer, "}");
            W(writer, "else if (enBit && chunk.Has(ref EntryHandle))");
            W(writer, "{");
            W(writer, "var added = 0;");
            W(writer, "for (var j = i; j < end; j++) { var c = items[j].Cell; var cnt = starts[c + 1] - starts[c]; if (cnt > 0) added += cnt; }");
            W(writer, "if (added > 0)");
            W(writer, "{");
            W(writer, "var acc = chunk.GetBufferAccessor(ref EntryHandle);");
            W(writer, "var buf = acc[__row];");
            W(writer, "var sides = new global::Tl.Unity.KindEntrySides(chunk.GetBufferAccessor(ref ProvenanceHandle)[__row], Kind);");
            W(writer, "var len = buf.Length;");
            W(writer, "buf.ResizeUninitialized(len + added);");
            W(writer, "var dstBase = (byte*)buf.GetUnsafePtr() + (long)len * stride;");
            W(writer, "var at = 0;");
            W(writer, "for (var j = i; j < end; j++)");
            W(writer, "{");
            W(writer, "var c = items[j].Cell;");
            W(writer, "var s = starts[c];");
            W(writer, "var cnt = starts[c + 1] - s;");
            W(writer, "if (cnt <= 0) continue;");
            W(writer, "var src = pv->Data + (long)s * vbytes;");
            W(writer, "for (var p = 0; p < cnt; p++)");
            W(writer, "{");
            W(writer, "var dst = dstBase + (long)at * stride;");
            W(writer, "global::Unity.Collections.LowLevel.Unsafe.UnsafeUtility.MemClear(dst, stride);");
            W(writer, "*(global::Tl.KindEntry*)dst = new global::Tl.KindEntry { Timeline = items[j].Timeline, Slot = items[j].Slot, Flags = global::Tl.KindEntryFlags.Pulse | global::Tl.KindEntryFlags.Ready };");
            W(writer, "sides.Set(len + at, (global::Tl.KindEntry*)dst, " + info.FiringOffset + ", items[j].Provenance);");
            W(writer, "global::Unity.Collections.LowLevel.Unsafe.UnsafeUtility.MemCpy(dst + Index.ValueOffset(Kind), src + (long)p * vbytes, vbytes);");
            W(writer, "at++;");
            W(writer, "}");
            W(writer, "}");
            W(writer, "if (len == 0) chunk.SetComponentEnabled(ref ActiveHandle, __row, true);");
            W(writer, "spilled = true;");
            W(writer, "}");
            W(writer, "}");
            W(writer, "i = end;");
            W(writer, "}");
            W(writer, "lane->Clear();");
            W(writer, "}");
            W(writer, "}");
            W(writer, "Index.SpillCount[Kind] = 0;");
            W(writer, "}");
            W(writer, "else if (Index.SpillCount[Kind] > 0)");
            W(writer, "{");
            W(writer, "var pv = Index.PulseValuesTable + Index.KindCount + Kind;");
            W(writer, "var starts = pv->Start;");
            W(writer, "if (starts == null || pv->Data == null)");
            W(writer, "{");
            W(writer, "for (var th = 0; th < Index.ThreadCount; th++) (Index.PulseLanes + (Kind * Index.ThreadCount + th))->Clear();");
            W(writer, "}");
            W(writer, "else");
            W(writer, "{");
            W(writer, "var vbytes = pv->Stride;");
            W(writer, "var stride = sizeof(" + info.Entry + ");");
            W(writer, "for (var th = 0; th < Index.ThreadCount; th++)");
            W(writer, "{");
            W(writer, "var lane = Index.PulseLanes + (Kind * Index.ThreadCount + th);");
            W(writer, "var n = lane->Count;");
            W(writer, "if (n == 0) continue;");
            W(writer, "var items = lane->Items;");
            W(writer, "for (var i = 0; i < n; i++)");
            W(writer, "{");
            W(writer, "var e = items[i].Entity;");
            W(writer, "if (!Storage.Exists(e)) continue;");
            W(writer, "var info = Storage[e];");
            W(writer, "if (!info.Chunk.Has(ref EntryHandle)) continue;");
            W(writer, "var c = items[i].Cell;");
            W(writer, "var s = starts[c];");
            W(writer, "var cnt = starts[c + 1] - s;");
            W(writer, "if (cnt <= 0) continue;");
            W(writer, "var acc = info.Chunk.GetBufferAccessor(ref EntryHandle);");
            W(writer, "var buf = acc[info.IndexInChunk];");
            W(writer, "var sides = new global::Tl.Unity.KindEntrySides(info.Chunk.GetBufferAccessor(ref ProvenanceHandle)[info.IndexInChunk], Kind);");
            W(writer, "var len = buf.Length;");
            W(writer, "buf.ResizeUninitialized(len + cnt);");
            W(writer, "var dstBase = (byte*)buf.GetUnsafePtr() + (long)len * stride;");
            W(writer, "var src = pv->Data + (long)s * vbytes;");
            W(writer, "for (var p = 0; p < cnt; p++)");
            W(writer, "{");
            W(writer, "var dst = dstBase + (long)p * stride;");
            W(writer, "global::Unity.Collections.LowLevel.Unsafe.UnsafeUtility.MemClear(dst, stride);");
            W(writer, "*(global::Tl.KindEntry*)dst = new global::Tl.KindEntry { Timeline = items[i].Timeline, Slot = items[i].Slot, Flags = global::Tl.KindEntryFlags.Pulse | global::Tl.KindEntryFlags.Ready };");
            W(writer, "sides.Set(len + p, (global::Tl.KindEntry*)dst, " + info.FiringOffset + ", items[i].Provenance);");
            W(writer, "global::Unity.Collections.LowLevel.Unsafe.UnsafeUtility.MemCpy(dst + Index.ValueOffset(Kind), src + (long)p * vbytes, vbytes);");
            W(writer, "}");
            W(writer, "if (len == 0) info.Chunk.SetComponentEnabled(ref ActiveHandle, info.IndexInChunk, true);");
            W(writer, "spilled = true;");
            W(writer, "}");
            W(writer, "lane->Clear();");
            W(writer, "}");
            W(writer, "}");
            W(writer, "Index.SpillCount[Kind] = 0;");
            W(writer, "}");
            W(writer, "var held = (byte)(spilled || Index.HeldSeen[Kind] != 0 ? 1 : 0);");
            W(writer, "if (Index.HeldBufferKinds[Kind] != held) Index.HeldBufferKinds[Kind] = held;");
            W(writer, "Index.HeldSeen[Kind] = 0;");
            W(writer, "Index.SlowCount[Kind] = 0;");
            W(writer, "}");
            W(writer, "}");
        }

        static readonly (string field, string type, string getter, bool readOnly) SetterSideHandle =
            ("SetterSides", "BufferTypeHandle<global::Tl.Unity.PlaybackSideState>", "GetBufferTypeHandle<global::Tl.Unity.PlaybackSideState>", true);

        static readonly (string field, string type, string getter, bool readOnly) PlaybackEntityHandle =
            ("EntityHandle", "EntityTypeHandle", "GetEntityTypeHandle", true);

        static void EmitCreateHandles(StringBuilder writer, List<(string field, string type, string getter, bool readOnly)> handles)
        {
            foreach (var handle in handles)
                W(writer, "jobs._" + handle.field + " = state." + handle.getter + "(" + (handle.getter == "GetEntityTypeHandle" ? "" : handle.readOnly ? "true" : "false") + ");");
        }

        static void EmitEntry(StringBuilder writer, UnitySystemModel model, Shape shape, SystemAssignment assignment, List<UnityContext> events, List<(int index, SystemConsumer consumer)> consumers, IReadOnlyList<UnityKindInfo> kinds, List<int> values, HashSet<int> fusedKinds, List<int> pulseFast, List<PulseGroup> pulseGroups)
        {
            var handles = new List<(string field, string type, string getter, bool readOnly)>();
            handles.Add(("PlaybackHandle", "BufferTypeHandle<global::Tl.Unity.Playback>", "GetBufferTypeHandle<global::Tl.Unity.Playback>", true));
            handles.Add(("ClockHandle", "ComponentTypeHandle<global::Tl.Unity.TimelineClock>", "GetComponentTypeHandle<global::Tl.Unity.TimelineClock>", true));
            handles.Add(("CrossingHandle", "BufferTypeHandle<global::Tl.Unity.PlaybackCrossing>", "GetBufferTypeHandle<global::Tl.Unity.PlaybackCrossing>", true));
            handles.Add(("ProvenanceHandle", "BufferTypeHandle<global::Tl.Unity.KindEntryProvenance>", "GetBufferTypeHandle<global::Tl.Unity.KindEntryProvenance>", false));
            handles.Add(("PlayingHandle", "ComponentTypeHandle<global::Tl.Unity.TimelinePlaying>", "GetComponentTypeHandle<global::Tl.Unity.TimelinePlaying>", true));
            handles.Add(("ParamRowHandle", "ComponentTypeHandle<global::Tl.Unity.TimelineParamRow>", "GetComponentTypeHandle<global::Tl.Unity.TimelineParamRow>", true));
            handles.Add(("DenseChunkHandle", "ComponentTypeHandle<global::Tl.Unity.TimelineDenseChunk>", "GetComponentTypeHandle<global::Tl.Unity.TimelineDenseChunk>", true));
            var setters = kinds.Any(static k => k.Decl.Sets);
            if (setters) handles.Add(SetterSideHandle);
            if (pulseFast.Count > 0 || setters) handles.Add(PlaybackEntityHandle);
            foreach (var column in model.Columns)
            {
                var component = PublicColumnType(model, column);
                handles.Add((column.Handle + "Handle", "ComponentTypeHandle<" + component + ">", "GetComponentTypeHandle<" + component + ">", column.ReadOnly));
                if (HasWrapperFallback(model, column))
                    handles.Add((column.Handle + "DirectHandle", "ComponentTypeHandle<" + column.ElementTypeName + ">", "GetComponentTypeHandle<" + column.ElementTypeName + ">", column.ReadOnly));
            }
            foreach (var evented in events)
                handles.Add((evented.Name + "EventHandle", "BufferTypeHandle<global::Tl.Unity.TimelineEvent<" + evented.TypeName + ">>", "GetBufferTypeHandle<global::Tl.Unity.TimelineEvent<" + evented.TypeName + ">>", false));
            foreach (var kind in kinds)
            {
                handles.Add((kind.Name + "EntryHandle", "BufferTypeHandle<" + kind.Entry + ">", "GetBufferTypeHandle<" + kind.Entry + ">", false));
                handles.Add((kind.Name + "ActiveHandle", "ComponentTypeHandle<" + kind.Active + ">", "GetComponentTypeHandle<" + kind.Active + ">", false));
                handles.Add((kind.Name + "EnabledHandle", "ComponentTypeHandle<" + kind.Enabled + ">", "GetComponentTypeHandle<" + kind.Enabled + ">", true));
            }
            var name = model.SystemTypeName;
            W(writer, (model.Namespace == TlGenUnityGenerator.AutoNamespace ? "internal" : "public") + " static partial class TimelineJobs");
            W(writer, "{");
            W(writer, "public unsafe struct " + name);
            W(writer, "{");
            W(writer, "public bool DenseEnabled;");
            W(writer, "EntityQuery _query;");
            W(writer, "EntityQuery _params;");
            var away = kinds.Any(static k => k.Fires);
            W(writer, "EntityQuery _dense" + (away ? ", _away" : "") + ";");
            if (pulseFast.Count > 0)
                W(writer, "EntityStorageInfoLookup _Storage;");
            foreach (var handle in handles)
                W(writer, handle.type + " _" + handle.field + ";");
            W(writer, "public static " + name + " Create(ref SystemState state)");
            W(writer, "{");
            W(writer, "var jobs = default(" + name + ");");
            W(writer, "jobs.DenseEnabled = true;");
            W(writer, "jobs._params = state.GetEntityQuery(ComponentType.ReadOnly<global::Tl.Unity.TimelineParams>());");
            if (pulseFast.Count > 0)
                W(writer, "jobs._Storage = state.GetEntityStorageInfoLookup();");
            W(writer, "jobs._dense = new EntityQueryBuilder(Allocator.Temp).WithAll<global::Tl.Unity.TimelineDense>().WithOptions(EntityQueryOptions.IncludeSystems).Build(ref state);");
            if (away) W(writer, "jobs._away = global::Tl.Unity.KindPackView.AwayRows(ref state);");
            if (kinds.Count == 1 && !kinds[0].Spans && !kinds[0].Fires && kinds[0].Decl.IdleParams is null && events.Count == 0)
            {
                W(writer, "var builder = new EntityQueryBuilder(Allocator.Temp).WithAll<global::Tl.Unity.Playback>().WithAllRW<" + kinds[0].Entry + ">().WithAllRW<" + kinds[0].Active + ">();");
                W(writer, "jobs._query = builder.Build(ref state);");
                W(writer, "builder.Dispose();");
            }
            else
            {
                W(writer, "var builder = new EntityQueryBuilder(Allocator.Temp).WithAll<global::Tl.Unity.Playback>();");
                W(writer, "var any = new NativeList<ComponentType>(" + (kinds.Count + events.Count) + ", Allocator.Temp);");
                foreach (var kind in kinds)
                    W(writer, "any.Add(ComponentType.ReadWrite<" + kind.Entry + ">());");
                foreach (var evented in events)
                    W(writer, "any.Add(ComponentType.ReadWrite<global::Tl.Unity.TimelineEvent<" + evented.TypeName + ">>());");
                W(writer, "builder.WithAny(ref any);");
                W(writer, "jobs._query = builder.Build(ref state);");
                W(writer, "any.Dispose();");
                W(writer, "builder.Dispose();");
            }
            EmitCreateHandles(writer, handles);
            W(writer, "return jobs;");
            W(writer, "}");
            var contextParams = new StringBuilder();
            var contextArgs = new StringBuilder();
            foreach (var context in model.Contexts)
            {
                contextParams.Append(", " + context.TypeName + " " + context.Name);
                contextArgs.Append(", " + context.Name);
            }
            W(writer, "public JobHandle Schedule(ref SystemState state, global::Tl.LibraryView view, global::Tl.Unity.KindIndex index, bool forward" + contextParams + ", JobHandle dependsOn)");
            W(writer, "{");
            W(writer, "Tables(ref index, dependsOn);");
            W(writer, "return Start(ref state, in view, ref index, forward" + contextArgs + ", dependsOn);");
            W(writer, "}");
            W(writer, "internal JobHandle Start(ref SystemState state, in global::Tl.LibraryView view, ref global::Tl.Unity.KindIndex index, bool forward" + contextParams + ", JobHandle dependsOn)");
            W(writer, "{");
            W(writer, "var job = Prepare(ref state, in view, ref index, forward" + contextArgs + ");");
            W(writer, "return Pulses(ref state, ref index" + contextArgs + ", " + (away ? "Away(in job.Pack, ref index, " : "") + "global::Tl.Unity.KindStep.Schedule(ref job, _query, in index, dependsOn)" + (away ? ")" : "") + ");");
            W(writer, "}");
            if (away) W(writer, "public JobHandle Away(in global::Tl.Unity.KindPackView pack, ref global::Tl.Unity.KindIndex index, JobHandle dependsOn) => pack.Away(_away, _PlaybackHandle, _EntityHandle, in index, dependsOn);");
            W(writer, "public void Tables(ref global::Tl.Unity.KindIndex index, JobHandle dependsOn)");
            W(writer, "{");
            for (var k = 0; k < kinds.Count; k++)
                W(writer, "var __id" + k + " = index.KindOf(" + KindId(kinds[k].Key) + ");");
            EmitTables(writer, name, kinds, values, assignment);
            EmitRegister(writer, kinds);
            W(writer, "}");
            EmitLanes(writer, kinds);
            W(writer, "public " + name + "ChunkJob Prepare(ref SystemState state, in global::Tl.LibraryView view, ref global::Tl.Unity.KindIndex index, bool forward" + contextParams + ")");
            W(writer, "{");
            foreach (var handle in handles)
                W(writer, "_" + handle.field + ".Update(ref state);");
            if (pulseFast.Count > 0)
                W(writer, "_Storage.Update(ref state);");
            for (var k = 0; k < kinds.Count; k++)
                W(writer, "var __id" + k + " = index.KindOf(" + KindId(kinds[k].Key) + ");");
            if (events.Count != 0)
            {
                W(writer, "var __keys = stackalloc ulong[" + 2 * consumers.Count + "];");
                for (var c = 0; c < consumers.Count; c++)
                {
                    var consumer = consumers[c].consumer;
                    var when = (EventMethod(consumer, ConsumerMethodKind.OnClipStart) != null ? 1 : 0) | (EventMethod(consumer, ConsumerMethodKind.OnClipEnd) != null ? 2 : 0) | (EventMethod(consumer, ConsumerMethodKind.ExecuteActive) != null ? 4 : 0);
                    W(writer, "__keys[" + 2 * c + "] = " + consumer.PairKey + "UL;");
                    W(writer, "__keys[" + (2 * c + 1) + "] = " + when + "UL;");
                }
            }
            W(writer, "var job = new " + name + "ChunkJob { View = view, Index = index, Forward = forward, Params = global::Tl.Unity.TimelineParams.Of(_params, index)");
            for (var k = 0; k < kinds.Count; k++)
                W(writer, ", KindSlot_" + k + " = __id" + k + " + 2");
            for (var k = 0; k < kinds.Count; k++)
                if (fusedKinds.Contains(k))
                    W(writer, ", NoEnt_" + k + (kinds[k].Decl.Accepts == 0 ? " = __id" + k + " >= 0 && !index.PerEntity(__id" + k + ")" : " = false"));
            var pulses = pulseFast.ConvertAll(static k => "((uint)__id" + k + " < 64u ? 1ul << __id" + k + " : 0ul)");
            W(writer, ", Pack = global::Tl.Unity.KindPackView.Of(in _dense, in index, forward, " + (pulses.Count == 0 ? "0ul" : string.Join(" | ", pulses)) + ")");
            foreach (var handle in handles)
                W(writer, ", " + handle.field + " = _" + handle.field);
            foreach (var context in model.Contexts)
                W(writer, ", " + context.Name + " = " + context.Name);
            if (events.Count != 0) W(writer, ", Ear = global::Tl.Unity.KindDense.Listen(index.Dense, __keys, " + consumers.Count + ")");
            W(writer, " };");
            W(writer, "return job;");
            W(writer, "}");
            foreach (var k in pulseFast)
            {
                var info = kinds[k];
                var both = new List<string> { "Kind = index.KindOf(" + KindId(info.Key) + ")", "OrderVersion = __order", "EnabledHandle = _" + info.Name + "EnabledHandle" };
                foreach (var ci in ApplyColumnIndices(shape, info.Decl.ApplyParams))
                {
                    var col = shape.Columns[ci];
                    both.Add(col.Handle + "Handle = _" + col.Handle + "Handle");
                    if (HasWrapperFallback(model, col)) both.Add(col.Handle + "DirectHandle = _" + col.Handle + "DirectHandle");
                }
                foreach (var xi in ApplyContextIndices(shape, info.Decl.ApplyParams))
                    both.Add(shape.Contexts[xi].Name + " = " + shape.Contexts[xi].Name);
                W(writer, "internal void PulsesOf_" + k + "(ref global::Tl.Unity.KindIndex index, int __order" + contextParams + ", out " + name + "Pulses_" + k + " __pulse, out " + name + "Finish_" + k + " __finish)");
                W(writer, "{");
                W(writer, "__pulse = new " + name + "Pulses_" + k + " { " + string.Join(", ", both) + " };");
                W(writer, "__finish = new " + name + "Finish_" + k + " { " + string.Join(", ", both) + ", Storage = _Storage, ProvenanceHandle = _ProvenanceHandle, EntryHandle = _" + info.Name + "EntryHandle, ActiveHandle = _" + info.Name + "ActiveHandle };");
                W(writer, "}");
            }
            W(writer, "public JobHandle Pulses(ref SystemState state, ref global::Tl.Unity.KindIndex index" + contextParams + ", JobHandle dependsOn)");
            W(writer, "{");
            if (pulseGroups.Count != 0) W(writer, "var __order = state.EntityManager.GetComponentOrderVersion<global::Tl.Unity.Playback>();");
            for (var g = 0; g < pulseGroups.Count; g++)
                EmitPulsesSchedule(writer, name + "PulsesJob_" + g, "__pulses" + g, pulseGroups[g], static _ => "", contextArgs.ToString());
            W(writer, "return dependsOn;");
            W(writer, "}");
            W(writer, "}");
            W(writer, "}");
        }

        static bool SharesData(SystemAssignment assignment, KindDecl pulses, KindDecl later)
        {
            var theirs = KindParams(assignment, later).Where(Shared).ToList();
            return pulses.ApplyParams.Where(Shared).Any(p => theirs.Any(q => q.TypeName == p.TypeName && (p.Kind != ConsumerParamKind.ColumnReadOnly || q.Kind != ConsumerParamKind.ColumnReadOnly)));
        }

        static bool Shared(ConsumerParam parameter) => parameter.Kind is ConsumerParamKind.Column or ConsumerParamKind.ColumnReadOnly or ConsumerParamKind.Context;

        static void EmitTables(StringBuilder writer, string name, IReadOnlyList<UnityKindInfo> kinds, List<int> values, SystemAssignment assignment)
        {
            foreach (var k in values)
                W(writer, "if (index.NeedsSpanValues(__id" + k + ")) { dependsOn.Complete(); var __kfill = new " + name + "ChunkJob.KindFill { Index = index }; index.SpanValues(__id" + k + ", ref __kfill); }");
            for (var k = 0; k < kinds.Count; k++)
                if (kinds[k].Decl.PrecombinedPulses)
                    W(writer, "if (index.NeedsPulseValues(__id" + k + ")) { dependsOn.Complete(); var __kp" + k + " = default(" + name + "ChunkJob.KindPulses_" + k + "); index.PulseValues<" + kinds[k].Decl.ValueTypeName + ", " + name + "ChunkJob.KindPulses_" + k + ">(__id" + k + ", ref __kp" + k + ");" + (kinds.Skip(k + 1).Any(later => SharesData(assignment, kinds[k].Decl, later.Decl)) ? " index.KeepsTurn(__id" + k + ");" : "") + " }");
        }

        static int KindId(string name)
        {
            var hash = 2166136261u;
            foreach (var c in name)
            {
                hash ^= c;
                hash *= 16777619u;
            }
            return unchecked((int)hash);
        }

        static void EmitSlotTick(StringBuilder writer, KindDecl kind, bool packs)
        {
            W(writer, "ushort __tick = __i >= __cnt ? __pb->Tick : " + (packs ? "__dense ? Pack.TickOf(__pb) : " : "") + "global::Tl.Unity.TimelineTicks.Real(__pb, __clock);");
            if (!kind.Sets) return;
            W(writer, "__play.Tick = __tick;");
            W(writer, StepBack("Index.Timelines", "Index.TimelineCount", "Forward", "__cross",
                "Index.SetterPredecessor(in chunk, ref SetterSides, EntityHandle, __row, __sample ? __cross[__q].Slot : __i)", "__play"));
            W(writer, "__tick = __play.Tick;");
        }

        static void EmitSlotWalk(StringBuilder writer, KindDecl kind, string kindIdVar, bool packs, bool held)
        {
            W(writer, "var __spans = (Index.SpanKinds >> " + kindIdVar + " & 1) != 0;");
            W(writer, "for (var __q = " + (held ? "(__sj == 0 ? __smp : 0)" : "0") + "; __spans && __q < __cnt + __smp; __q++)");
            W(writer, "{");
            W(writer, "var __i = __q < __smp ? __cnt + __q : __q - __smp;");
            W(writer, "var __sample = __q < __smp; var __play = __sample ? __cross[__q].AsPlayback() : __run[__i]; var __pb = &__play;");
            W(writer, "if (__pb->Timeline == 0 || !global::Tl.KindScore.Listed(__pb->Flags)) continue;");
            var side = kind.Sets ? " && (__pb->Flags & global::Tl.PlaybackFlags.HasSideState) == 0" : "";
            W(writer, "if ((uint)(__pb->Timeline - 1) >= (uint)Index.Score.TimelineCount || (Index.Score.Masks[__pb->Timeline - 1].KindMask >> " + kindIdVar + " & 1) == 0" + side + ") continue;");
            if (held)
            {
                W(writer, $"if (!({SetterHold("__play", "__cross")})) continue;");
                W(writer, ClearSetterGap("__play"));
            }
            EmitSlotTick(writer, kind, packs);
            W(writer, "var __cell = Index.Score.CellOf(__pb->Timeline, __tick, " + kindIdVar + ");");
            W(writer, "if (__cell < 0 || Index.Score.Start[__cell] == Index.Score.Start[__cell + 1]) continue;");
        }

        static void EmitSpanHead(StringBuilder writer)
        {
            W(writer, "if ((__pb->Flags & global::Tl.PlaybackFlags.Paused) != 0) continue;");
            W(writer, "var __tl = Index.Timelines + (__pb->Timeline - 1);");
            W(writer, "var __backward = Forward ? (__pb->Flags & global::Tl.PlaybackFlags.Reverse) != 0 : (__pb->Flags & global::Tl.PlaybackFlags.Reverse) == 0;");
            W(writer, "for (var __f = Index.Score.Start[__cell]; __f < Index.Score.Start[__cell + 1]; __f++)");
            W(writer, "{");
            W(writer, "var __sp = Index.Score.Spans + __f;");
            W(writer, "var __r = Index.Routes[__sp->Feeder];");
        }

        static void EmitSpanFrame(StringBuilder writer)
        {
            W(writer, "var __def = __sp->Step;");
            W(writer, "if (__def == null) continue;");
            W(writer, KindFlags("global::Tl.KindScore.Synthetic(__pb->Flags, __tick, __def, __backward)"));
        }

        static void EmitCases(StringBuilder writer, Shape shape, SystemAssignment assignment, int assignmentIndex, List<(int consumer, FeederDecl feeder)> feeders, string selector, bool spans, bool pulsesOnly = false, string frameArchive = "", bool saveFrame = false)
        {
            var any = false;
            for (var i = 0; i < feeders.Count; i++)
            {
                var (c, feeder) = feeders[i];
                if (spans && feeder.Trigger != FeederTrigger.Span) continue;
                if (pulsesOnly && feeder.Trigger == FeederTrigger.Span) continue;
                if (!any) { W(writer, "switch (" + selector + ")"); W(writer, "{"); any = true; }
                var consumer = assignment.Consumers[c];
                W(writer, "case " + i + ":");
                W(writer, "{");
                var marker = feeder.Trigger == FeederTrigger.Marker;
                var frameVar = marker ? "__mf" + c : IsTlFrame(feeder.Method.Params) ? "__tf" + c : "__f" + c;
                var folds = !marker && feeder.Method.Params.Any(static p => p.Kind == ConsumerParamKind.FoldFeed) ? FoldOf(consumer)!.Params : new List<ConsumerParam>();
                if (frameArchive.Length != 0) W(writer, "var __word = 0;");
                if (frameArchive.Length != 0 && !saveFrame)
                {
                    var frameType = marker ? "global::Tl.MarkerFrame<" + consumer.MarkerTypeName + ">" :
                        IsTlFrame(feeder.Method.Params) ? "global::Tl.TlFrame<" + consumer.ClipTypeName + ">" :
                        "global::Tl.Frame<" + consumer.TrackTypeName + ", " + consumer.ClipTypeName + ">";
                    W(writer, "var " + frameVar + " = " + frameArchive + ".Read<" + frameType + ">(__frameSides, __kid, __j, ref __word);");
                    for (var o = 0; o < folds.Count; o++)
                        W(writer, "var __fd" + c + "_" + o + " = " + frameArchive + ".Read<" + folds[o].TypeName + ">(__frameSides, __kid, __j, ref __word);");
                }
                else if (marker)
                {
                    W(writer, "byte* __mptr" + c + " = Index.MarkerOf(__en->Timeline, __en->Step);");
                    W(writer, "if (__mptr" + c + " == null) break;");
                    W(writer, consumer.MarkerTypeName + " __m" + c + " = *(" + consumer.MarkerTypeName + "*)__mptr" + c + ";");
                    W(writer, "var " + frameVar + " = new global::Tl.MarkerFrame<" + consumer.MarkerTypeName + ">(in __m" + c + ", __tick, 0, __kflags);");
                }
                else
                {
                    if (!spans)
                    {
                        W(writer, "var __def = Index.StepInWindow(__en->Timeline, __en->Step, __tick);");
                        W(writer, "if (__def == null) break;");
                    }
                    EmitMaterialize(writer, consumer, assignmentIndex, c);
                    writer.Append(Feeder(consumer, feeder, c, true, out _));
                }
                if (saveFrame)
                {
                    W(writer, frameArchive + ".Save(__frameSides, __kid, __j, ref __word, " + frameVar + ");");
                    for (var o = 0; o < folds.Count; o++)
                        W(writer, frameArchive + ".Save(__frameSides, __kid, __j, ref __word, __fd" + c + "_" + o + ");");
                }
                else
                    W(writer, "__v = " + consumer.ConsumerTypeName + "." + feeder.MethodName + "(" + CallArgs(shape, feeder.Method.Params, frameVar, "__row", marker ? "" : "__fd" + c + "_") + ");");
                W(writer, "__ok = true;");
                W(writer, "break;");
                W(writer, "}");
            }
            if (any)
                W(writer, "}");
            W(writer, "if (!__ok) continue;");
        }

        static KindDecl Checked(KindDecl kind) => kind.Inferred ? kind with { Monoid = 0 } : kind;

        static void EmitSpanValues(StringBuilder writer, SystemAssignment assignment, int assignmentIndex, UnityKindInfo info, int ordinal)
            => W(writer, Values(assignment, Checked(info.Decl), "KindSpans_" + ordinal, true, true, c => UnityKindEmitter.FrameOf(assignmentIndex, c)));

        static void EmitPulseValues(StringBuilder writer, SystemAssignment assignment, int assignmentIndex, UnityKindInfo info, int ordinal)
            => W(writer, Values(assignment, Checked(info.Decl), "KindPulses_" + ordinal, false, true, c => UnityKindEmitter.FrameOf(assignmentIndex, c)));

        static void EmitStepFilter(StringBuilder writer, KindDecl kind)
        {
            if (HoldsMixedRates(kind))
                W(writer, $"if (!__sample) {{ __listed = true; if (__pb->Rate != 0) {{ __wantHeld |= __cnt > 1 && {SetterGap("__run[__i]")}; continue; }} if (__sj != 0) continue; }}");
            else W(writer, "if (__i < __cnt) { __listed = true; if (__sj != 0 || __pb->Rate != 0) continue; }");
            W(writer, "else if (__cross[__q].Substep != __sj) continue;");
        }

        static void EmitSpans(StringBuilder writer, Shape shape, SystemAssignment assignment, int assignmentIndex, KindDecl kind, List<(int consumer, FeederDecl feeder)> feeders, string tail, bool held)
        {
            W(writer, "{");
            EmitSlotWalk(writer, kind, "__kid", true, held);
            if (!held) EmitStepFilter(writer, kind);
            EmitSpanHead(writer);
            W(writer, "if ((__r >> 8) != 0) continue;");
            EmitSpanFrame(writer);
            W(writer, kind.ValueTypeName + " __v = default;");
            W(writer, "var __ok = false;");
            EmitCases(writer, shape, assignment, assignmentIndex, feeders, "__r & 0xff", true);
            if (kind.Each) W(writer, kind.TypeName + ".Apply(in __v" + tail + ");");
            else
            {
                W(writer, "if (__has) " + kind.TypeName + ".Combine(ref __total, in __v);");
                W(writer, "else { __total = __v; __has = true; }");
            }
            W(writer, "}");
            W(writer, "}");
            W(writer, "}");
        }

        static void EmitValueWalk(StringBuilder writer, KindDecl kind, bool packs)
        {
            W(writer, "for (var __q = 0; __q < __cnt + __smp; __q++)");
            W(writer, "{");
            W(writer, "var __i = __q < __smp ? __cnt + __q : __q - __smp;");
            W(writer, "var __sample = __q < __smp; var __play = __sample ? __cross[__q].AsPlayback() : __run[__i]; var __pb = &__play;");
            W(writer, "if (__pb->Timeline == 0 || !global::Tl.KindScore.Listed(__pb->Flags)) continue;");
            EmitSlotTick(writer, kind, packs);
            W(writer, "var __vh = __kv->HeadOf(__pb->Timeline, __tick);");
            W(writer, "if (__vh == null || (uint)(__kv->Row[__pb->Timeline - 1] + __tick) >= (uint)__kv->Rows || (*__vh >> __kv->Shift & 1) == 0) continue;");
            W(writer, "var __vr = (byte*)__vh;");
            EmitStepFilter(writer, kind);
            W(writer, "if ((__pb->Flags & global::Tl.PlaybackFlags.Paused) != 0) continue;");
            W(writer, "var __bk = Forward ? (__pb->Flags & global::Tl.PlaybackFlags.Reverse) != 0 : (__pb->Flags & global::Tl.PlaybackFlags.Reverse) == 0;");
            W(writer, "if ((*(uint*)__vr >> __kv->Shift & (__bk ? 4u : 2u)) == 0) continue;");
            W(writer, "ref readonly var __sv = ref *(" + kind.ValueTypeName + "*)(__vr + (__bk ? __kv->Back : __kv->Front));");
            W(writer, "if (__has) " + kind.TypeName + ".Combine(ref __total, in __sv);");
            W(writer, "else { __total = __sv; __has = true; }");
            W(writer, "}");
        }

        static void EmitCrossings(StringBuilder writer)
        {
            W(writer, "var __crossings = chunk.Has(ref CrossingHandle) ? chunk.GetBufferAccessor(ref CrossingHandle) : default;");
        }

        static void EmitRowHead(StringBuilder writer)
        {
            W(writer, "var __pbuf = __playbacks[__row];");
            W(writer, "var __run = (global::Tl.Playback*)__pbuf.GetUnsafeReadOnlyPtr();");
            W(writer, "var __cnt = __pbuf.Length;");
            W(writer, "var __smp = __copies == null ? 0 : (int)__copies[__row].Copies;");
            W(writer, "var __cross = __smp == 0 || __crossings.Length == 0 ? null : (global::Tl.KindCrossing*)__crossings[__row].GetUnsafeReadOnlyPtr();");
            W(writer, "if (__cross == null) __smp = 0;");
            W(writer, "var __clock = __clocks == null ? (ushort)0 : __clocks[__row];");
        }

        static void EmitBatchFilter(StringBuilder writer, string sampled, string firingAt = "0")
        {
            W(writer, "if ((__en->Flags & global::Tl.KindEntryFlags.Deferred) != 0) { if (!__batch.Includes(__side.Read(__j))) continue; }");
            if (sampled == "false") W(writer, "else if (__batch.Substep != 0) continue;");
            else W(writer, "else if (__batch.Substep != (" + sampled + " ? __side.Read(__j, __en, " + firingAt + ").Substep : 0)) continue;");
        }

        static bool TracksIdlePulses(KindDecl kind) => kind.Accepts == 2 && kind.IdleParams is not null;

        static void EmitEntryWalk(StringBuilder writer, Shape shape, SystemAssignment assignment, int assignmentIndex, KindDecl kind, List<(int consumer, FeederDecl feeder)> feeders, string strideVar, string tail, string frameArchive = "")
        {
            var value = kind.ValueTypeName;
            W(writer, "for (var __j = 0; __j < __len; __j++)");
            W(writer, "{");
            W(writer, "var __en = (global::Tl.KindEntry*)(__data + (long)__j * " + strideVar + ");");
            var firingAt = kind.Group.Length == 0 ? strideVar + " - 4" : "8";
            EmitBatchFilter(writer, "__sampled", firingAt);
            W(writer, value + " __v = default;");
            W(writer, "if (__en->Timeline == 0 || (__en->Flags & global::Tl.KindEntryFlags.Ready) != 0)");
            W(writer, "__v = *(" + value + "*)((byte*)__en + " + (kind.Group.Length == 0 ? 8 : 12) + ");");
            if (frameArchive.Length != 0)
            {
                W(writer, "else if ((__en->Flags & " + frameArchive + ".Captured) != 0)");
                W(writer, "{");
                W(writer, "var __ok = false;");
                EmitCases(writer, shape, assignment, assignmentIndex, feeders, "__en->Feeder", false, pulsesOnly: true, frameArchive: frameArchive);
                W(writer, "}");
            }
            W(writer, "else if (__en->Owner != 0 || __en->Timeline > Index.TimelineCount) continue;");
            W(writer, "else");
            W(writer, "{");
            EmitEntryFrame(writer, firingAt);
            W(writer, "var __ok = false;");
            EmitCases(writer, shape, assignment, assignmentIndex, feeders, "__en->Feeder", false);
            W(writer, "}");
            if (TracksIdlePulses(kind))
                W(writer, "if (__row < 64) __pulsedLo |= 1ul << __row; else __pulsedHi |= 1ul << (__row - 64);");
            if (kind.Each)
                W(writer, kind.TypeName + ".Apply(in __v" + tail + ");");
            else
            {
                W(writer, "if (__has) " + kind.TypeName + ".Combine(ref __total, in __v);");
                W(writer, "else { __total = __v; __has = true; }");
            }
            W(writer, "}");
        }

        static void EmitEntryFrame(StringBuilder writer, string firingAt)
        {
            W(writer, "var __prov = __side.Read(__j, __en, " + firingAt + ");");
            W(writer, "var __tl = Index.Timelines + (__en->Timeline - 1);");
            W(writer, "var __tick = __prov.Tick;");
            W(writer, "var __backward = __prov.Direction < 0;");
            W(writer, KindFlags("(__en->Flags & global::Tl.KindEntryFlags.Synthetic) != 0", "(__en->Flags & global::Tl.KindEntryFlags.Interrupted) != 0"));
        }

        static void EmitFused(StringBuilder writer, Shape shape, SystemAssignment assignment, int assignmentIndex, IReadOnlyList<UnityKindInfo> kinds, List<int> fused, string name)
        {
            var f0 = fused[0];
            var bitParams = new StringBuilder(", global::Unity.Burst.Intrinsics.v128 __epl");
            foreach (var i in fused)
                bitParams.Append(", global::Unity.Burst.Intrinsics.v128 __ema" + i + ", global::Unity.Burst.Intrinsics.v128 __eme" + i);
            W(writer, "bool " + name + "(in ArchetypeChunk chunk, BufferAccessor<global::Tl.Unity.Playback> __playbacks" + bitParams + ColumnArgs(shape, true) + ")");
            W(writer, "{");
            W(writer, "if (Pack.Settles) return false;");
            W(writer, "if (Params.Header != null && Index.ChainedKinds != 0 && chunk.Has(ref ParamRowHandle)) return false;");
            foreach (var i in fused)
            {
                W(writer, "var __kid" + i + " = KindSlot_" + i + " != 0 ? KindSlot_" + i + " - 2 : Index.KindOf(" + KindId(kinds[i].Key) + ");");
                W(writer, "if (__kid" + i + " < 0) return false;");
                W(writer, "var __kv" + i + " = Index.Values + __kid" + i + ";");
                W(writer, "if (__kv" + i + "->Data == null || __kv" + i + "->Data != __kv" + f0 + "->Data) return false;");
            }
            W(writer, "var __vrow = __kv" + f0 + "->Row; var __vdata = __kv" + f0 + "->Data; var __vstride = (nuint)__kv" + f0 + "->Stride; var __vtc = (uint)__kv" + f0 + "->TimelineCount; var __vrows = (uint)__kv" + f0 + "->Rows;");
            foreach (var i in fused)
            {
                W(writer, "var __vsh" + i + " = __kv" + i + "->Shift; var __vlm" + i + " = 1u << __vsh" + i + "; var __vm" + i + " = 1u << (__vsh" + i + " + (Forward ? 1 : 2)); var __vfr" + i + " = __kv" + i + "->Front; var __vbk" + i + " = __kv" + i + "->Back; var __vf" + i + " = Forward ? __vfr" + i + " : __vbk" + i + ";");
                W(writer, "var __noEnt" + i + " = NoEnt_" + i + ";");
            }
            W(writer, "var __anySampled = Index.SampledCount == null || *Index.SampledCount != 0;");
            W(writer, "var __clocks = (ushort*)chunk.GetComponentDataPtrRO(ref ClockHandle);");
            W(writer, "var __count = chunk.Count;");
            W(writer, "var __m0 = __count >= 64 ? ~0ul : (1ul << __count) - 1;");
            W(writer, "var __m1 = __count <= 64 ? 0ul : (__count >= 128 ? ~0ul : (1ul << (__count - 64)) - 1);");
            W(writer, "__m0 &= ~Skip.ULong0;");
            W(writer, "__m1 &= ~Skip.ULong1;");
            var fastCond = new List<string> { "!__anySampled", "__clocks == null" };
            foreach (var i in fused)
            {
                fastCond.Add("__noEnt" + i);
                fastCond.Add("(((__ema" + i + ".ULong0 | __epl.ULong0) & __eme" + i + ".ULong0 & __m0) == __m0)");
                fastCond.Add("(((__ema" + i + ".ULong1 | __epl.ULong1) & __eme" + i + ".ULong1 & __m1) == __m1)");
            }
            W(writer, "if (" + string.Join(" && ", fastCond) + ")");
            W(writer, "{");
            foreach (var i in fused)
                W(writer, "ulong __n" + i + "_0 = 0, __n" + i + "_1 = 0;");
            W(writer, "ulong __dn0 = 0, __dn1 = 0;");
            W(writer, "for (var __kw = 0; __kw < 2; __kw++)");
            W(writer, "for (var __kb = __kw == 0 ? __m0 : __m1; __kb != 0; __kb &= __kb - 1)");
            W(writer, "{");
            W(writer, "var __row = (__kw << 6) + (int)global::Unity.Mathematics.math.tzcnt(__kb);");
            W(writer, "var __pbuf = __playbacks[__row];");
            W(writer, "var __run = (global::Tl.Playback*)__pbuf.GetUnsafeReadOnlyPtr();");
            W(writer, "var __cnt = __pbuf.Length;");
            W(writer, "if (global::Tl.Unity.DenseSlots.IsDense(__run, __cnt)) { if (__row < 64) __dn0 |= 1ul << __row; else __dn1 |= 1ul << (__row - 64); continue; }");
            foreach (var i in fused)
                W(writer, kinds[i].Decl.ValueTypeName + " __ft" + i + " = default; var __fh" + i + " = false; var __fl" + i + " = false;");
            W(writer, "for (var __i = 0; __i < __cnt; __i++)");
            W(writer, "{");
            W(writer, "var __pb = __run + __i; var __tid = __pb->Timeline; if (__tid == 0) continue;");
            W(writer, "if (((byte)__pb->Flags | __pb->Rate) == 0)");
            W(writer, "{");
            W(writer, "var __t0 = (uint)(__tid - 1); if (__t0 >= __vtc) continue; var __vr0 = __vrow[__t0]; if (__vr0 < 0 || (uint)(__vr0 + __pb->Tick) >= __vrows) continue;");
            W(writer, "var __at = __vdata + (nuint)(__vr0 + __pb->Tick) * __vstride; var __m = *(uint*)__at;");
            foreach (var i in fused)
            {
                var kind = kinds[i].Decl;
                W(writer, "if ((__m & __vlm" + i + ") != 0) { __fl" + i + " = true; if ((__m & __vm" + i + ") != 0) { ref readonly var __sv = ref *(" + kind.ValueTypeName + "*)(__at + __vf" + i + "); if (__fh" + i + ") " + kind.TypeName + ".Combine(ref __ft" + i + ", in __sv); else { __ft" + i + " = __sv; __fh" + i + " = true; } } }");
            }
            W(writer, "}");
            W(writer, "else if (global::Tl.KindScore.Listed(__pb->Flags))");
            W(writer, "{");
            W(writer, "ushort __tick = global::Tl.Unity.TimelineTicks.Real(__pb, 0);");
            W(writer, "var __hd = __kv" + f0 + "->HeadOf(__tid, __tick); if (__hd == null || (uint)(__vrow[__tid - 1] + __tick) >= __vrows) continue; var __m = *__hd;");
            W(writer, "var __emit = __pb->Rate == 0 && (__pb->Flags & global::Tl.PlaybackFlags.Paused) == 0;");
            W(writer, "var __bk = Forward ? (__pb->Flags & global::Tl.PlaybackFlags.Reverse) != 0 : (__pb->Flags & global::Tl.PlaybackFlags.Reverse) == 0;");
            W(writer, "var __d = __bk ? 2 : 1;");
            foreach (var i in fused)
            {
                var kind = kinds[i].Decl;
                W(writer, "if ((__m & __vlm" + i + ") != 0) { __fl" + i + " = true; if (__emit && (__m >> (__vsh" + i + " + __d) & 1) != 0) { ref readonly var __sv = ref *(" + kind.ValueTypeName + "*)((byte*)__hd + (__bk ? __vbk" + i + " : __vfr" + i + ")); if (__fh" + i + ") " + kind.TypeName + ".Combine(ref __ft" + i + ", in __sv); else { __ft" + i + " = __sv; __fh" + i + " = true; } } }");
            }
            W(writer, "}");
            W(writer, "}");
            foreach (var i in fused)
            {
                var info = kinds[i];
                var kind = info.Decl;
                var applyArgs = CallArgs(shape, kind.ApplyParams, "", "__row", "");
                var tail = applyArgs.Length == 0 ? "" : ", " + applyArgs;
                W(writer, "if (__fh" + i + ") " + kind.TypeName + ".Apply(in __ft" + i + tail + ");");
                W(writer, "if (__fl" + i + ") { if (__row < 64) __n" + i + "_0 |= 1ul << __row; else __n" + i + "_1 |= 1ul << (__row - 64); }");
            }
            W(writer, "}");
            foreach (var i in fused)
            {
                var info = kinds[i];
                W(writer, "var __d" + i + "_0 = (__n" + i + "_0 ^ __ema" + i + ".ULong0) & __m0 & ~__dn0;");
                W(writer, "var __d" + i + "_1 = (__n" + i + "_1 ^ __ema" + i + ".ULong1) & __m1 & ~__dn1;");
                W(writer, "if ((__d" + i + "_0 | __d" + i + "_1) != 0)");
                W(writer, "{");
                W(writer, "var __act" + i + " = chunk.GetEnabledMask(ref " + info.Name + "ActiveHandle);");
                W(writer, "while (__d" + i + "_0 != 0) { var __b = (int)global::Unity.Mathematics.math.tzcnt(__d" + i + "_0); __d" + i + "_0 &= __d" + i + "_0 - 1; __act" + i + "[__b] = (__n" + i + "_0 >> __b & 1) != 0; }");
                W(writer, "while (__d" + i + "_1 != 0) { var __b = (int)global::Unity.Mathematics.math.tzcnt(__d" + i + "_1); __d" + i + "_1 &= __d" + i + "_1 - 1; __act" + i + "[64 + __b] = (__n" + i + "_1 >> __b & 1) != 0; }");
                W(writer, "}");
            }
            W(writer, "return true;");
            W(writer, "}");
            EmitCrossings(writer);
            W(writer, "var __provenance = chunk.Has(ref ProvenanceHandle) ? chunk.GetBufferAccessor(ref ProvenanceHandle) : default;");
            W(writer, "var __copies = __anySampled ? (global::Tl.Unity.TimelinePlaying*)chunk.GetComponentDataPtrRO(ref PlayingHandle) : null;");
            foreach (var i in fused)
            {
                var info = kinds[i];
                W(writer, "var __stride" + i + " = sizeof(" + info.Entry + ");");
                W(writer, "var __acc" + i + " = default(BufferAccessor<" + info.Entry + ">); var __accReady" + i + " = false;");
                W(writer, "var __active" + i + " = default(EnabledMask); var __actReady" + i + " = false;");
            }
            W(writer, "for (var __kw = 0; __kw < 2; __kw++)");
            W(writer, "{");
            W(writer, "if (__kw == 1 && __count <= 64) break;");
            W(writer, "var __eplw = __kw == 0 ? __epl.ULong0 : __epl.ULong1;");
            foreach (var i in fused)
            {
                W(writer, "var __ema" + i + "w = __kw == 0 ? __ema" + i + ".ULong0 : __ema" + i + ".ULong1;");
                W(writer, "var __eme" + i + "w = (__kw == 0 ? __m0 : __m1) & (__kw == 0 ? __eme" + i + ".ULong0 : __eme" + i + ".ULong1);");
                W(writer, "var __kb" + i + " = (__ema" + i + "w | __eplw) & __eme" + i + "w;");
            }
            W(writer, "var __kba = " + string.Join(" | ", fused.ConvertAll(static i => "__kb" + i)) + ";");
            W(writer, "while (__kba != 0)");
            W(writer, "{");
            W(writer, "var __bit = (int)global::Unity.Mathematics.math.tzcnt(__kba);");
            W(writer, "__kba &= __kba - 1;");
            W(writer, "var __row = (__kw << 6) + __bit;");
            W(writer, "if (__row >= __count) break;");
            EmitRowHead(writer);
            W(writer, "if (global::Tl.Unity.DenseSlots.IsDense(__run, __cnt)) continue;");
            W(writer, "var __sampled = __smp != 0;");
            foreach (var i in fused)
                W(writer, kinds[i].Decl.ValueTypeName + " __ft" + i + " = default; var __fh" + i + " = false; var __fl" + i + " = false;");
            W(writer, "if (!__sampled)");
            W(writer, "{");
            W(writer, "if (__clocks == null)");
            W(writer, "{");
            W(writer, "for (var __i = 0; __i < __cnt; __i++)");
            W(writer, "{");
            W(writer, "var __pb = __run + __i; var __tid = __pb->Timeline; if (__tid == 0) continue;");
            W(writer, "if (((byte)__pb->Flags | __pb->Rate) == 0)");
            W(writer, "{");
            W(writer, "var __t0 = (uint)(__tid - 1); if (__t0 >= __vtc) continue; var __vr0 = __vrow[__t0]; if (__vr0 < 0 || (uint)(__vr0 + __pb->Tick) >= __vrows) continue;");
            W(writer, "var __at = __vdata + (nuint)(__vr0 + __pb->Tick) * __vstride; var __m = *(uint*)__at;");
            foreach (var i in fused)
            {
                var kind = kinds[i].Decl;
                W(writer, "if ((__m & __vlm" + i + ") != 0) { __fl" + i + " = true; if ((__m & __vm" + i + ") != 0) { ref readonly var __sv = ref *(" + kind.ValueTypeName + "*)(__at + __vf" + i + "); if (__fh" + i + ") " + kind.TypeName + ".Combine(ref __ft" + i + ", in __sv); else { __ft" + i + " = __sv; __fh" + i + " = true; } } }");
            }
            W(writer, "}");
            W(writer, "else if (global::Tl.KindScore.Listed(__pb->Flags))");
            W(writer, "{");
            W(writer, "ushort __tick = global::Tl.Unity.TimelineTicks.Real(__pb, 0);");
            W(writer, "var __hd = __kv" + f0 + "->HeadOf(__tid, __tick); if (__hd == null || (uint)(__vrow[__tid - 1] + __tick) >= __vrows) continue; var __m = *__hd;");
            W(writer, "var __emit = __pb->Rate == 0 && (__pb->Flags & global::Tl.PlaybackFlags.Paused) == 0;");
            W(writer, "var __bk = Forward ? (__pb->Flags & global::Tl.PlaybackFlags.Reverse) != 0 : (__pb->Flags & global::Tl.PlaybackFlags.Reverse) == 0;");
            W(writer, "var __d = __bk ? 2 : 1;");
            foreach (var i in fused)
            {
                var kind = kinds[i].Decl;
                W(writer, "if ((__m & __vlm" + i + ") != 0) { __fl" + i + " = true; if (__emit && (__m >> (__vsh" + i + " + __d) & 1) != 0) { ref readonly var __sv = ref *(" + kind.ValueTypeName + "*)((byte*)__hd + (__bk ? __vbk" + i + " : __vfr" + i + ")); if (__fh" + i + ") " + kind.TypeName + ".Combine(ref __ft" + i + ", in __sv); else { __ft" + i + " = __sv; __fh" + i + " = true; } } }");
            }
            W(writer, "}");
            W(writer, "}");
            W(writer, "}");
            W(writer, "else");
            W(writer, "{");
            W(writer, "for (var __i = 0; __i < __cnt; __i++)");
            W(writer, "{");
            W(writer, "var __pb = __run + __i; var __tid = __pb->Timeline; if (__tid == 0) continue;");
            W(writer, "if ((((byte)__pb->Flags | __pb->Rate) | __clock) == 0)");
            W(writer, "{");
            W(writer, "var __t0 = (uint)(__tid - 1); if (__t0 >= __vtc) continue; var __vr0 = __vrow[__t0]; if (__vr0 < 0 || (uint)(__vr0 + __pb->Tick) >= __vrows) continue;");
            W(writer, "var __at = __vdata + (nuint)(__vr0 + __pb->Tick) * __vstride; var __m = *(uint*)__at;");
            foreach (var i in fused)
            {
                var kind = kinds[i].Decl;
                W(writer, "if ((__m & __vlm" + i + ") != 0) { __fl" + i + " = true; if ((__m & __vm" + i + ") != 0) { ref readonly var __sv = ref *(" + kind.ValueTypeName + "*)(__at + __vf" + i + "); if (__fh" + i + ") " + kind.TypeName + ".Combine(ref __ft" + i + ", in __sv); else { __ft" + i + " = __sv; __fh" + i + " = true; } } }");
            }
            W(writer, "}");
            W(writer, "else if (global::Tl.KindScore.Listed(__pb->Flags))");
            W(writer, "{");
            W(writer, "ushort __tick = global::Tl.Unity.TimelineTicks.Real(__pb, __clock);");
            W(writer, "var __hd = __kv" + f0 + "->HeadOf(__tid, __tick); if (__hd == null || (uint)(__vrow[__tid - 1] + __tick) >= __vrows) continue; var __m = *__hd;");
            W(writer, "var __emit = __pb->Rate == 0 && (__pb->Flags & global::Tl.PlaybackFlags.Paused) == 0;");
            W(writer, "var __bk = Forward ? (__pb->Flags & global::Tl.PlaybackFlags.Reverse) != 0 : (__pb->Flags & global::Tl.PlaybackFlags.Reverse) == 0;");
            W(writer, "var __d = __bk ? 2 : 1;");
            foreach (var i in fused)
            {
                var kind = kinds[i].Decl;
                W(writer, "if ((__m & __vlm" + i + ") != 0) { __fl" + i + " = true; if (__emit && (__m >> (__vsh" + i + " + __d) & 1) != 0) { ref readonly var __sv = ref *(" + kind.ValueTypeName + "*)((byte*)__hd + (__bk ? __vbk" + i + " : __vfr" + i + ")); if (__fh" + i + ") " + kind.TypeName + ".Combine(ref __ft" + i + ", in __sv); else { __ft" + i + " = __sv; __fh" + i + " = true; } } }");
            }
            W(writer, "}");
            W(writer, "}");
            W(writer, "}");
            W(writer, "}");
            foreach (var i in fused)
            {
                var info = kinds[i];
                var kind = info.Decl;
                var value = kind.ValueTypeName;
                var applyArgs = CallArgs(shape, kind.ApplyParams, "", "__row", "");
                var tail = applyArgs.Length == 0 ? "" : ", " + applyArgs;
                var feeders = FeedersOf(assignment, kind);
                W(writer, "if ((__kb" + i + " >> __bit & 1) != 0)");
                W(writer, "{");
                W(writer, "if (!__sampled && __noEnt" + i + ")");
                W(writer, "{");
                W(writer, "if (__fh" + i + ") " + kind.TypeName + ".Apply(in __ft" + i + tail + ");");
                W(writer, "if (__fl" + i + " != ((__ema" + i + "w >> __bit & 1) != 0)) { if (!__actReady" + i + ") { __active" + i + " = chunk.GetEnabledMask(ref " + info.Name + "ActiveHandle); __actReady" + i + " = true; } __active" + i + "[__row] = __fl" + i + "; }");
                W(writer, "}");
                W(writer, "else");
                W(writer, "{");
                W(writer, "var __kv = __kv" + i + ";");
                W(writer, "var __listed = false;");
                W(writer, "var __len = 0;");
                W(writer, "byte* __data = null;");
                W(writer, "var __buf = default(DynamicBuffer<" + info.Entry + ">);");
                W(writer, "if (!__noEnt" + i + ")");
                W(writer, "{");
                W(writer, "if (!__accReady" + i + ") { __acc" + i + " = chunk.GetBufferAccessor(ref " + info.Name + "EntryHandle); __accReady" + i + " = true; }");
                W(writer, "__buf = __acc" + i + "[__row]; __len = __buf.Length; __data = (byte*)__buf.GetUnsafePtr();");
                W(writer, "}");
                W(writer, "var __side = new global::Tl.Unity.KindEntrySides(__len == 0 || __provenance.Length == 0 ? default : __provenance[__row], __kid" + i + ");");
                W(writer, "var __sk = __sampled ? global::Tl.KindRules.Depth(__cross, __smp) : 1;");
                W(writer, "for (var __batch = new global::Tl.KindBatch(__len == 0 ? 0 : __side.DeferredCount); __batch.Substep < __sk; __batch.Advance())");
                W(writer, "{");
                W(writer, "var __sj = __batch.Substep;");
                W(writer, value + " __total = __sj >= 0 ? __ft" + i + " : default;");
                W(writer, "var __has = __sj >= 0 && __fh" + i + ";");
                W(writer, "if (__sj >= 0 && __sampled)");
                W(writer, "{");
                EmitValueWalk(writer, kind, false);
                W(writer, "}");
                W(writer, "else __listed |= __fl" + i + ";");
                W(writer, "if (__len != 0)");
                W(writer, "{");
                EmitEntryWalk(writer, shape, assignment, assignmentIndex, kind, feeders, "__stride" + i, tail);
                W(writer, "}");
                W(writer, "if (__has) " + kind.TypeName + ".Apply(in __total" + tail + ");");
                W(writer, "}");
                W(writer, "if (__len != 0)");
                W(writer, "{");
                W(writer, "var __kept = 0;");
                W(writer, "for (var __j = 0; __j < __len; __j++)");
                W(writer, "{");
                W(writer, "var __en = (global::Tl.KindEntry*)(__data + (long)__j * __stride" + i + ");");
                W(writer, "if ((__en->Flags & global::Tl.KindEntryFlags.Pulse) != 0 || __en->Timeline == 0) { __side.Drop(__j, __en->Flags); continue; }");
                W(writer, "if (__kept != __j) { __side.Move(__j, __kept, __en->Flags); global::Unity.Collections.LowLevel.Unsafe.UnsafeUtility.MemCpy(__data + (long)__kept * __stride" + i + ", __en, __stride" + i + "); }");
                W(writer, "__kept++;");
                W(writer, "}");
                W(writer, "__buf.ResizeUninitialized(__kept);");
                W(writer, "__listed |= __kept != 0;");
                W(writer, "}");
                W(writer, "if (!__noEnt" + i + " && __buf.Capacity > " + info.Capacity + " && __buf.Length <= " + info.Capacity + ") __buf.TrimExcess();");
                W(writer, "if (__listed != ((__ema" + i + "w >> __bit & 1) != 0)) { if (!__actReady" + i + ") { __active" + i + " = chunk.GetEnabledMask(ref " + info.Name + "ActiveHandle); __actReady" + i + " = true; } __active" + i + "[__row] = __listed; }");
                W(writer, "}");
                W(writer, "}");
            }
            W(writer, "}");
            W(writer, "}");
            W(writer, "return true;");
            W(writer, "}");
        }

        static void EmitKind(StringBuilder writer, Shape shape, SystemAssignment assignment, int assignmentIndex, UnityKindInfo info, int ordinal, bool useValues, string moduleId)
        {
            var kind = info.Decl;
            var feeders = FeedersOf(assignment, kind);
            var frameArchive = CapturesPulseFrames(shape, feeders) ? PulseFrames(moduleId) : "";
            var spanless = kind.Accepts == 1;
            var value = kind.ValueTypeName;
            var applyArgs = CallArgs(shape, kind.ApplyParams, "", "__row", "");
            var tail = applyArgs.Length == 0 ? "" : ", " + applyArgs;
            W(writer, "void Kind_" + ordinal + "(in ArchetypeChunk chunk" + PackedParams(kind) + ColumnArgs(shape, true) + ")");
            W(writer, "{");
            if (!spanless)
                W(writer, "var __clocks = (ushort*)chunk.GetComponentDataPtrRO(ref ClockHandle);");
            W(writer, "var __kid = KindSlot_" + ordinal + " != 0 ? KindSlot_" + ordinal + " - 2 : Index.KindOf(" + KindId(info.Key) + ");");
            W(writer, "if (__kid < 0) return;");
            if (useValues)
                W(writer, "var __kv = Index.Values + __kid; var __prw = Params.Header != null && Index.Chained(__kid) ? (global::Tl.Unity.TimelineParamRow*)chunk.GetComponentDataPtrRO(ref ParamRowHandle) : null;");
            EmitCrossings(writer);
            W(writer, "var __provenance = chunk.Has(ref ProvenanceHandle) ? chunk.GetBufferAccessor(ref ProvenanceHandle) : default;");
            W(writer, "var __copies = (global::Tl.Unity.TimelinePlaying*)chunk.GetComponentDataPtrRO(ref PlayingHandle);");
            if (!spanless) W(writer, "var __epl = chunk.GetEnableableBits(ref PlayingHandle);");
            W(writer, "var __acc = chunk.GetBufferAccessor(ref " + info.Name + "EntryHandle);");
            W(writer, "var __ema = chunk.GetEnableableBits(ref " + info.Name + "ActiveHandle);");
            W(writer, "var __eme = chunk.GetEnableableBits(ref " + info.Name + "EnabledHandle);");
            if (!spanless) W(writer, "__eme = new global::Unity.Burst.Intrinsics.v128(__eme.ULong0 & ~Skip.ULong0, __eme.ULong1 & ~Skip.ULong1);");
            W(writer, "var __stride = sizeof(" + info.Entry + ");");
            W(writer, "var __count = chunk.Count;");
            W(writer, "var __active = chunk.GetEnabledMask(ref " + info.Name + "ActiveHandle);");
            if (TracksIdlePulses(kind)) W(writer, "ulong __pulsedLo = 0, __pulsedHi = 0;");
            W(writer, "for (var __kw = 0; __kw < 2; __kw++)");
            W(writer, "{");
            W(writer, "if (__kw == 1 && __count <= 64) break;");
            W(writer, spanless ? "var __kb = __kw == 0 ? __ema.ULong0 & __eme.ULong0 : __ema.ULong1 & __eme.ULong1;" : "var __kb = __kw == 0 ? (__ema.ULong0 | __epl.ULong0) & __eme.ULong0 : (__ema.ULong1 | __epl.ULong1) & __eme.ULong1;");
            W(writer, "while (__kb != 0)");
            W(writer, "{");
            W(writer, "var __row = (__kw << 6) + (int)global::Unity.Mathematics.math.tzcnt(__kb);");
            W(writer, "__kb &= __kb - 1;");
            W(writer, "if (__row >= __count) break;");
            W(writer, "var __buf = __acc[__row];");
            W(writer, "var __len = __buf.Length;");
            W(writer, "byte* __data = (byte*)__buf.GetUnsafePtr();");
            if (spanless)
            {
                W(writer, "var __smp = __copies == null ? 0 : (int)__copies[__row].Copies;");
                W(writer, "var __cross = __smp == 0 || __crossings.Length == 0 ? null : (global::Tl.KindCrossing*)__crossings[__row].GetUnsafeReadOnlyPtr();");
                W(writer, "var __sampled = __cross != null;");
                W(writer, "var __sk = __sampled ? global::Tl.KindRules.Depth(__cross, __smp) : 1;");
            }
            else
            {
                EmitRowHead(writer);
                EmitDense(writer);
                W(writer, "var __listed = false;");
                W(writer, "var __sampled = __smp != 0;");
                W(writer, "var __sk = __sampled ? global::Tl.KindRules.Depth(__cross, __smp) : 1;");
            }
            W(writer, "var __side = new global::Tl.Unity.KindEntrySides(__provenance.Length == 0 ? default : __provenance[__row], __kid);");
            if (frameArchive.Length != 0)
                W(writer, "var __frameSides = __provenance.Length == 0 ? default : __provenance[__row];");
            W(writer, "for (var __batch = new global::Tl.KindBatch(__len == 0 ? 0 : __side.DeferredCount); __batch.Substep < __sk; __batch.Advance())");
            W(writer, "{");
            if (info.Fires) EmitOwn(writer, shape, kind, ordinal, tail);
            else if (!kind.Each)
            {
                W(writer, value + " __total = default;");
                W(writer, "var __has = false;");
            }
            if (!spanless)
            {
                W(writer, "var __sj = __batch.Substep;");
                W(writer, "if (__sj >= 0)");
                W(writer, "{");
                if (HoldsMixedRates(kind)) W(writer, "var __wantHeld = __sj > 0 && __cnt > 1;");
            }
            if (useValues)
            {
                W(writer, "if (__kv->Data != null && (__prw == null || (uint)__prw[__row].Value >= (uint)Params.Header->Count || Params.Header->Layouts[__prw[__row].Value] == 0))");
                W(writer, "{");
                EmitValueWalk(writer, kind, true);
                W(writer, "}");
                W(writer, "else");
                W(writer, "{");
            }
            if (!spanless) EmitSpans(writer, shape, assignment, assignmentIndex, kind, feeders, tail, false);
            if (useValues) W(writer, "}");
            if (HoldsMixedRates(kind))
            {
                W(writer, "if (__wantHeld)");
                W(writer, "{");
                W(writer, "var __moved = __has;");
                W(writer, "for (var __q = 0; !__moved && __q < __smp; __q++) __moved = __cross[__q].Substep == __sj && (__cross[__q].Flags & global::Tl.PlaybackFlags.Paused) == 0 && (__cross[__q].Timeline == 0 || Index.Score.CellOf(__cross[__q].Timeline, 0, __kid) >= 0);");
                W(writer, "for (var __i = 0; !__moved && __sj == 0 && __i < __cnt; __i++) __moved = __run[__i].Rate == 0 && global::Tl.KindScore.Listed(__run[__i].Flags) && (__run[__i].Flags & global::Tl.PlaybackFlags.Paused) == 0 && Index.Score.CellOf(__run[__i].Timeline, 0, __kid) >= 0;");
                W(writer, "if (__moved)");
                W(writer, "{");
                EmitSpans(writer, shape, assignment, assignmentIndex, kind, feeders, tail, true);
                W(writer, "}");
                W(writer, "}");
            }
            if (!spanless) W(writer, "}");
            EmitEntryWalk(writer, shape, assignment, assignmentIndex, kind, feeders, "__stride", tail, frameArchive);
            if (!kind.Each)
                W(writer, "if (__has) " + kind.TypeName + ".Apply(in __total" + tail + ");");
            W(writer, "}");
            if (spanless)
            {
                W(writer, "if (__len != 0) { __side.Clear(); __buf.ResizeUninitialized(0); }");
                W(writer, "__active[__row] = false;");
                W(writer, "if (__buf.Capacity > " + info.Capacity + ") __buf.TrimExcess();");
            }
            else
            {
                W(writer, "if (__len != 0)");
                W(writer, "{");
                W(writer, "var __kept = 0;");
                W(writer, "for (var __j = 0; __j < __len; __j++)");
                W(writer, "{");
                W(writer, "var __en = (global::Tl.KindEntry*)(__data + (long)__j * __stride);");
                W(writer, "if ((__en->Flags & global::Tl.KindEntryFlags.Pulse) != 0 || __en->Timeline == 0) { __side.Drop(__j, __en->Flags); continue; }");
                W(writer, "if (__kept != __j) { __side.Move(__j, __kept, __en->Flags); global::Unity.Collections.LowLevel.Unsafe.UnsafeUtility.MemCpy(__data + (long)__kept * __stride, __en, __stride); }");
                W(writer, "__kept++;");
                W(writer, "}");
                W(writer, "__buf.ResizeUninitialized(__kept);");
                W(writer, "__listed |= __kept != 0;");
                W(writer, "}");
                W(writer, "__active[__row] = __listed;");
                W(writer, "if (__buf.Capacity > " + info.Capacity + " && __buf.Length <= " + info.Capacity + ") __buf.TrimExcess();");
            }
            W(writer, "}");
            W(writer, "}");
            if (kind.IdleParams is not null)
                EmitIdle(writer, shape, kind, info);
            W(writer, "}");
        }

        static void EmitIdle(StringBuilder writer, Shape shape, KindDecl kind, UnityKindInfo info)
        {
            var idleArgs = CallArgs(shape, kind.IdleParams!, "", "__row", "");
            W(writer, "var __ia = chunk.GetEnableableBits(ref " + info.Name + "ActiveHandle);");
            W(writer, "var __ie = chunk.GetEnableableBits(ref " + info.Name + "EnabledHandle);");
            W(writer, "for (var __iw = 0; __iw < 2; __iw++)");
            W(writer, "{");
            W(writer, "if (__iw == 1 && __count <= 64) break;");
            W(writer, "var __ib = __iw == 0 ? ~__ia.ULong0 & __ie.ULong0" + (info.Spans ? " & ~Skip.ULong0" : "") + " : ~__ia.ULong1 & __ie.ULong1" + (info.Spans ? " & ~Skip.ULong1" : "") + ";");
            if (TracksIdlePulses(kind)) W(writer, "__ib &= ~(__iw == 0 ? __pulsedLo : __pulsedHi);");
            W(writer, "while (__ib != 0)");
            W(writer, "{");
            W(writer, "var __row = (__iw << 6) + (int)global::Unity.Mathematics.math.tzcnt(__ib);");
            W(writer, "__ib &= __ib - 1;");
            W(writer, "if (__row >= __count) break;");
            W(writer, kind.TypeName + ".Idle(" + idleArgs + ");");
            W(writer, "}");
            W(writer, "}");
        }

        static List<(int index, SystemConsumer consumer)> EventConsumers(SystemAssignment assignment)
        {
            var list = new List<(int, SystemConsumer)>();
            for (var c = 0; c < assignment.Consumers.Count; c++)
            {
                var consumer = assignment.Consumers[c];
                if (consumer.IsMarker)
                    continue;
                foreach (var method in consumer.Methods)
                    if (UnityKindPlan.IsEventMethod(method))
                    {
                        list.Add((c, consumer));
                        break;
                    }
            }
            return list;
        }

        static ConsumerMethod? EventMethod(SystemConsumer consumer, ConsumerMethodKind kind)
        {
            foreach (var method in consumer.Methods)
                if (method.Kind == kind && UnityKindPlan.IsEventMethod(method))
                    return method;
            return null;
        }

        static string EventArgs(IReadOnlyList<UnityContext> events, ConsumerMethod method, int index, SystemConsumer consumer)
        {
            var args = new StringBuilder(IsTlFrame(method.Params) ? "new global::Tl.TlFrame<" + consumer.ClipTypeName + ">(in __f" + index + ")" : "in __f" + index);
            for (var p = 1; p < method.Params.Count; p++)
            {
                var element = UnityKindPlan.EventElement(method.Params[p].TypeName);
                var at = -1;
                for (var e = 0; e < events.Count; e++)
                    if (events[e].TypeName == element)
                        at = e;
                args.Append(", ref __eb" + at);
            }
            return args.ToString();
        }

        static void EmitEventSteps(StringBuilder writer, IReadOnlyList<UnityContext> events, List<(int index, SystemConsumer consumer)> consumers, int assignment, bool closing)
        {
            W(writer, "for (var __i = 0; __i < __stage->StepCount; __i++)");
            W(writer, "{");
            W(writer, "var __def = __stage->Steps + __i;");
            W(writer, "if (__tick < __def->WindowStart || __tick >= __def->WindowEnd) continue;");
            foreach (var (index, consumer) in consumers)
            {
                var active = EventMethod(consumer, ConsumerMethodKind.ExecuteActive);
                var start = EventMethod(consumer, ConsumerMethodKind.OnClipStart);
                var end = EventMethod(consumer, ConsumerMethodKind.OnClipEnd);
                if (closing && end == null)
                    continue;
                W(writer, "if (__def->PairKey == " + consumer.PairKey + "UL)");
                W(writer, "{");
                EmitMaterialize(writer, consumer, assignment, index);
                if (closing)
                    W(writer, consumer.ConsumerTypeName + ".OnClipEnd(" + EventArgs(events, end!, index, consumer) + ");");
                else
                {
                    if (active != null)
                        W(writer, consumer.ConsumerTypeName + ".ExecuteActive(" + EventArgs(events, active, index, consumer) + ");");
                    if (start != null)
                        W(writer, "if (__tick == __def->WindowStart && (__pb->Flags & global::Tl.PlaybackFlags.ReenterPending) == 0) " + consumer.ConsumerTypeName + ".OnClipStart(" + EventArgs(events, start, index, consumer) + ");");
                    if (end != null)
                        W(writer, "if (__tick == __def->WindowEnd - 1 && (__pb->Flags & global::Tl.PlaybackFlags.ReenterPending) == 0) " + consumer.ConsumerTypeName + ".OnClipEnd(" + EventArgs(events, end, index, consumer) + ");");
                }
                W(writer, "}");
            }
            W(writer, "}");
        }

        static ulong EventPairs(List<(int index, SystemConsumer consumer)> consumers)
        {
            ulong pairs = 0;
            foreach (var (_, consumer) in consumers)
                pairs |= 1ul << (int)(consumer.PairKey >> 58);
            return pairs;
        }

        static void EmitSlotHeader(StringBuilder writer, IReadOnlyList<UnityContext> events, List<(int index, SystemConsumer consumer)> consumers, bool closing)
        {
            var pairs = EventPairs(consumers);
            if (!closing) W(writer, "var __pq = 0;");
            W(writer, "for (var __s = 0; __s < __n; __s++)");
            W(writer, "{");
            if (closing)
            {
                W(writer, "var __pb = __pbs + __s;");
                W(writer, "if (__pb->Timeline == 0 || (__pb->Flags & global::Tl.PlaybackFlags.Stopping) == 0) continue;");
            }
            else
            {
                W(writer, "global::Tl.Playback __pcopy = default;");
                W(writer, "global::Tl.KindCrossing* __pc = null;");
                W(writer, "int __pk;");
                W(writer, "if (__pq < __smp && __pcs[__pq].Slot == __s)");
                W(writer, "{");
                W(writer, "var __first = __pq++;");
                W(writer, "while (__pq < __smp && __pcs[__pq].Slot == __s) __pq++;");
                W(writer, "__pc = __pcs + __first; __pk = __pq - __first;");
                W(writer, "}");
                W(writer, "else");
                W(writer, "{");
                W(writer, "__pcopy = __pbs[__s];");
                W(writer, "if (__pcopy.Timeline == 0 || (__pcopy.Rate != 0 && global::Tl.PlaybackRules.Crossed(in __pcopy) == 0)) continue;");
                W(writer, "global::Tl.Unity.TimelineTicks.Decode(&__pcopy, __clock);");
                W(writer, "__pk = 1;");
                W(writer, "}");
                W(writer, "for (var __j = 0; __j < __pk; __j++)");
                W(writer, "{");
                W(writer, "var __play = __pc == null ? __pcopy : __pc[__j].AsPlayback(); var __pb = &__play;");
                W(writer, "if (__pb->Timeline == 0 || (__pb->Flags & (global::Tl.PlaybackFlags.Ended | global::Tl.PlaybackFlags.Paused | global::Tl.PlaybackFlags.Stopping)) != 0) continue;");
            }
            W(writer, "if (Index.LacksPairs(__pb->Timeline, " + pairs + "UL)) continue;");
            W(writer, "var __tl = global::Tl.LibraryViewReader.GetTimeline(in View, new global::Tl.TimelineId(__pb->Timeline));");
            W(writer, "if (__tl == null || __tl->Duration == 0) continue;");
            if (closing)
            {
                W(writer, "var __rt = global::Tl.Unity.TimelineTicks.Real(__pb, __clock);");
                W(writer, "var __tick = __rt < __tl->Duration ? __rt : (ushort)(__tl->Duration - 1);");
            }
            else
                W(writer, "var __tick = __pb->Tick;");
            W(writer, "var __stage = global::Tl.LibraryViewReader.StageAt(__tl, __tick);");
            W(writer, "if (__stage == null) continue;");
            W(writer, "var __backward = Forward ? (__pb->Flags & global::Tl.PlaybackFlags.Reverse) != 0 : (__pb->Flags & global::Tl.PlaybackFlags.Reverse) == 0;");
            if (closing)
                W(writer, "var __kflags = (__backward ? global::Tl.FrameFlags.Reverse : global::Tl.FrameFlags.None) | global::Tl.FrameFlags.Interrupted;");
            else
            {
                W(writer, "var __kflags = __backward ? global::Tl.FrameFlags.Reverse : global::Tl.FrameFlags.None;");
                W(writer, "if (((__pb->Flags & global::Tl.PlaybackFlags.StartPending) != 0 && __tick > 0) || (__pb->Flags & global::Tl.PlaybackFlags.ReenterPending) != 0) __kflags |= global::Tl.FrameFlags.Synthetic;");
            }
            W(writer, "if (__tick == 0) __kflags |= global::Tl.FrameFlags.TimelineStart;");
            W(writer, "if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= global::Tl.FrameFlags.TimelineEnd;");
            for (var e = 0; e < events.Count; e++)
                W(writer, "__eb" + e + ".Bind(0, __s);");
        }

        static void EmitEvents(StringBuilder writer, IReadOnlyList<UnityContext> events, List<(int index, SystemConsumer consumer)> consumers, int assignment)
        {
            var closes = false;
            foreach (var (_, consumer) in consumers)
                closes |= EventMethod(consumer, ConsumerMethodKind.OnClipEnd) != null;
            W(writer, "void Events(in ArchetypeChunk chunk, BufferAccessor<global::Tl.Unity.Playback> __playbacks, global::Tl.Playback* __copy, " + V128 + " __heard)");
            W(writer, "{");
            W(writer, "var __clocks = (ushort*)chunk.GetComponentDataPtrRO(ref ClockHandle);");
            EmitCrossings(writer);
            W(writer, "var __copies = (global::Tl.Unity.TimelinePlaying*)chunk.GetComponentDataPtrRO(ref PlayingHandle);");
            for (var e = 0; e < events.Count; e++)
            {
                var type = events[e].TypeName;
                W(writer, "byte* __h" + e + " = stackalloc byte[global::Tl.Events<" + type + ">.HeaderBytes];");
                W(writer, "var __has" + e + " = chunk.Has(ref " + events[e].Name + "EventHandle);");
                W(writer, "var __acc" + e + " = __has" + e + " ? chunk.GetBufferAccessor(ref " + events[e].Name + "EventHandle) : default;");
            }
            W(writer, "for (var __row = 0; __row < chunk.Count; __row++)");
            W(writer, "{");
            for (var e = 0; e < events.Count; e++)
            {
                var type = events[e].TypeName;
                W(writer, "var __o" + e + " = default(DynamicBuffer<global::Tl.Unity.TimelineEvent<" + type + ">>);");
                W(writer, "var __cap" + e + " = 0;");
                W(writer, "if (__has" + e + ") { __o" + e + " = __acc" + e + "[__row]; __o" + e + ".Clear(); __cap" + e + " = __o" + e + ".Capacity < 8 ? 8 : __o" + e + ".Capacity; }");
            }
            W(writer, "if (((__row < 64 ? __heard.ULong0 >> __row : __heard.ULong1 >> (__row - 64)) & 1) == 0) continue;");
            W(writer, "var __slots = __playbacks[__row];");
            W(writer, "var __pbs = (global::Tl.Playback*)__slots.GetUnsafeReadOnlyPtr();");
            W(writer, "var __n = __slots.Length;");
            W(writer, "var __clock = __clocks == null ? (ushort)0 : __clocks[__row];");
            W(writer, "if (global::Tl.Unity.DenseSlots.IsDense(__pbs, __n)) { __n = global::System.Math.Max(0, Pack.Settle(__pbs, __n, __copy)); __pbs = __copy; __clock = 0; }");
            W(writer, "var __smp = __copies == null || __crossings.Length == 0 ? 0 : (int)__copies[__row].Copies; var __pcs = __smp == 0 ? null : (global::Tl.KindCrossing*)__crossings[__row].GetUnsafeReadOnlyPtr();");
            W(writer, "if (__n == 0) continue;");
            W(writer, "while (true)");
            W(writer, "{");
            for (var e = 0; e < events.Count; e++)
            {
                var type = events[e].TypeName;
                W(writer, "global::Tl.Events<" + type + "> __eb" + e + ";");
                W(writer, "if (__has" + e + ") { __o" + e + ".EnsureCapacity(__cap" + e + "); __eb" + e + " = new global::Tl.Events<" + type + ">(__h" + e + ", (global::Tl.EventRecord<" + type + ">*)__o" + e + ".GetUnsafePtr(), __o" + e + ".Capacity); }");
                W(writer, "else __eb" + e + " = new global::Tl.Events<" + type + ">(__h" + e + ", null, 0);");
            }
            if (closes)
            {
                EmitSlotHeader(writer, events, consumers, true);
                EmitEventSteps(writer, events, consumers, assignment, true);
                W(writer, "}");
            }
            EmitSlotHeader(writer, events, consumers, false);
            EmitEventSteps(writer, events, consumers, assignment, false);
            W(writer, "}");
            W(writer, "}");
            var retry = new StringBuilder();
            for (var e = 0; e < events.Count; e++)
            {
                W(writer, "if (__has" + e + " && __eb" + e + ".Dropped != 0) __cap" + e + " = __o" + e + ".Capacity * 2;");
                retry.Append(e == 0 ? "" : " || ").Append("(__has" + e + " && __eb" + e + ".Dropped != 0)");
            }
            W(writer, "if (" + retry + ") continue;");
            for (var e = 0; e < events.Count; e++)
                W(writer, "if (__has" + e + ") { var __count" + e + " = __eb" + e + ".Count; __eb" + e + ".Drain(); __o" + e + ".ResizeUninitialized(__count" + e + "); }");
            W(writer, "break;");
            W(writer, "}");
            W(writer, "}");
            W(writer, "}");
        }

        static void EmitMaterialize(StringBuilder writer, SystemConsumer consumer, int assignment, int index)
            => W(writer, Clip(consumer, index, UnityKindEmitter.FrameOf(assignment, index), "__kflags", "Params", "global::Tl.Unity.TimelineParamRow.Of(in chunk, ref ParamRowHandle, __row)", " && Params.Header != null"));

    }
}
