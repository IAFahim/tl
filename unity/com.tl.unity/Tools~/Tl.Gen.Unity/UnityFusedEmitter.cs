using System.Text;
using Tl.Gen.CSharp.Model;
using static Tl.Gen.CSharp.KindText;

namespace Tl.Gen.Unity
{
    internal static partial class UnityKindJobEmitter
    {
        internal const string FusedFileName = "TlUnity.Fused.g.cs", AutoFusedFileName = "TlUnity.AutoFused.g.cs";

        internal sealed class FusedSystem
        {
            public UnitySystemModel Model = null!;
            public SystemAssignment Assignment = null!;
            public IReadOnlyList<UnityKindInfo> Kinds = null!;
        }

        internal static string WhyExact(UnitySystemModel model, IReadOnlyList<UnityKindInfo> kinds)
        {
            if (kinds.Count == 0) return "it has no kinds of its own";
            if (model.Contexts.Count != 0) return "it takes a context";
            return "";
        }

        static int LaneType(string type) => type switch { "sbyte" => 0, "byte" => 1, "short" => 2, "ushort" => 3, "int" => 4, "uint" => 5, "long" => 6, "ulong" => 7, "float" => 8, "double" => 9, _ => 10 };

        static IEnumerable<string> EventsOf(FusedSystem system)
            => EventConsumers(system.Assignment).Count == 0 ? Array.Empty<string>() : system.Model.Events.Select(static e => "global::Tl.Unity.TimelineEvent<" + e.TypeName + ">");

        static List<List<int>> Groups(IReadOnlyList<FusedSystem> systems)
        {
            var groups = new List<List<int>>();
            var written = new Dictionary<string, bool>(StringComparer.Ordinal);
            for (var s = 0; s < systems.Count; s++)
            {
                var model = systems[s].Model;
                var own = new Dictionary<string, bool>(StringComparer.Ordinal);
                foreach (var column in model.Columns)
                {
                    own[PublicColumnType(model, column)] = !column.ReadOnly;
                    if (HasWrapperFallback(model, column)) own[column.ElementTypeName] = !column.ReadOnly;
                }
                foreach (var type in EventsOf(systems[s])) own[type] = true;
                if (groups.Count == 0 || own.Any(pair => written.TryGetValue(pair.Key, out var writes) && (writes || pair.Value)))
                {
                    groups.Add(new List<int>());
                    written.Clear();
                }
                groups[groups.Count - 1].Add(s);
                foreach (var pair in own) written[pair.Key] = pair.Value || written.TryGetValue(pair.Key, out var writes) && writes;
            }
            return groups;
        }

        internal static string EmitFused(IReadOnlyList<FusedSystem> systems)
        {
            var first = systems[0].Model;
            var ns = first.Namespace.StartsWith("global::") ? first.Namespace.Substring(8) : first.Namespace;
            var writer = new StringBuilder();
            W(writer, "using Unity.Burst;");
            W(writer, "using Unity.Collections;");
            W(writer, "using Unity.Entities;");
            W(writer, "using Unity.Jobs;");
            W(writer, "namespace " + ns);
            W(writer, "{");
            var groups = Groups(systems);
            Func<List<int>, List<PulseGroup>> pulsesOf = group => PulseGroups(group.ConvertAll(s => new PulseSystem { Model = systems[s].Model, Shape = ShapeOf(systems[s].Model, systems[s].Assignment, systems[s].Kinds), Kinds = systems[s].Kinds }));
            foreach (var group in groups)
            {
                if (group.Count == 1) continue;
                W(writer, "[BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]");
                W(writer, "public unsafe struct TlFusedChunkJob" + group[0] + " : IJobChunk");
                W(writer, "{");
                foreach (var s in group) W(writer, "public " + systems[s].Model.SystemTypeName + "ChunkJob System" + s + ";");
                var needs = new List<string>();
                var clears = new List<string>();
                foreach (var s in group)
                {
                    var prefix = "System" + s + ".";
                    if (systems[s].Kinds.Count != 0) needs.Add(HasEntries(systems[s].Kinds, prefix));
                    if (EventConsumers(systems[s].Assignment).Count == 0) continue;
                    needs.Add(prefix + "MayRaiseEvents()");
                    clears.Add(prefix);
                }
                EmitChunkEntry(writer, "System" + group[0] + ".", group.ConvertAll(static s => "System" + s + "."), needs, clears);
                W(writer, "}");
                var pulses = pulsesOf(group);
                for (var g = 0; g < pulses.Count; g++)
                    EmitPulsesJob(writer, "TlFusedPulsesJob" + group[0] + "_" + g, pulses[g], s => systems[group[s]].Model.SystemTypeName);
            }
            W(writer, (first.Namespace == TlGenUnityGenerator.AutoNamespace ? "internal" : "public") + " static partial class TimelineJobs");
            W(writer, "{");
            W(writer, "public unsafe struct Fused : global::Tl.Unity.ITlKindJobs");
            W(writer, "{");
            W(writer, "public bool DenseEnabled;");
            W(writer, "public ulong Skip;");
            for (var s = 0; s < systems.Count; s++)
                W(writer, "TimelineJobs." + systems[s].Model.SystemTypeName + " _system" + s + ";");
            foreach (var group in groups)
                if (group.Count > 1) W(writer, "EntityQuery _rows" + group[0] + ";");
            W(writer, "public void Create(ref SystemState state)");
            W(writer, "{");
            W(writer, "DenseEnabled = true;");
            for (var s = 0; s < systems.Count; s++)
                W(writer, "_system" + s + " = TimelineJobs." + systems[s].Model.SystemTypeName + ".Create(ref state);");
            foreach (var group in groups)
            {
                if (group.Count == 1) continue;
                W(writer, "{");
                W(writer, "var any = new NativeList<ComponentType>(8, Allocator.Temp);");
                foreach (var s in group)
                {
                    foreach (var info in systems[s].Kinds)
                        W(writer, "any.Add(ComponentType.ReadWrite<" + info.Entry + ">());");
                    foreach (var type in EventsOf(systems[s]))
                        W(writer, "any.Add(ComponentType.ReadWrite<" + type + ">());");
                }
                W(writer, "var builder = new EntityQueryBuilder(Allocator.Temp).WithAll<global::Tl.Unity.Playback>();");
                W(writer, "builder.WithAny(ref any);");
                W(writer, "_rows" + group[0] + " = builder.Build(ref state);");
                W(writer, "any.Dispose();");
                W(writer, "}");
            }
            W(writer, "}");
            W(writer, "public JobHandle Schedule(ref SystemState state, global::Tl.LibraryView view, global::Tl.Unity.KindIndex index, bool forward, JobHandle dependsOn)");
            W(writer, "{");
            for (var s = 0; s < systems.Count; s++)
            {
                W(writer, "_system" + s + ".DenseEnabled = DenseEnabled;");
                W(writer, "if ((Skip >> " + s + " & 1) == 0) _system" + s + ".Tables(ref index, dependsOn);");
            }
            foreach (var group in groups)
            {
                if (group.Count > 1)
                {
                    W(writer, "if ((Skip & " + ((1ul << group.Count) - 1 << group[0]) + "ul) == 0)");
                    W(writer, "{");
                    W(writer, "var job = new TlFusedChunkJob" + group[0] + " { " + string.Join(", ", group.ConvertAll(static s => "System" + s + " = _system" + s + ".Prepare(ref state, in view, ref index, forward)")) + " };");
                    W(writer, "dependsOn = global::Tl.Unity.KindStep.Schedule(ref job, _rows" + group[0] + ", in index, dependsOn);");
                    foreach (var s in group)
                        if (systems[s].Kinds.Any(static k => k.Fires)) W(writer, "dependsOn = _system" + s + ".Away(in job.System" + s + ".Pack, ref index, dependsOn);");
                    var pulses = pulsesOf(group);
                    if (pulses.Count != 0) W(writer, "var __order = state.EntityManager.GetComponentOrderVersion<global::Tl.Unity.Playback>();");
                    for (var g = 0; g < pulses.Count; g++)
                        EmitPulsesSchedule(writer, "TlFusedPulsesJob" + group[0] + "_" + g, "__pulses" + g, pulses[g], s => "_system" + group[s] + ".");
                    W(writer, "}");
                    W(writer, "else");
                    W(writer, "{");
                }
                foreach (var s in group)
                    W(writer, "if ((Skip >> " + s + " & 1) == 0) dependsOn = _system" + s + ".Start(ref state, in view, ref index, forward, dependsOn);");
                if (group.Count > 1) W(writer, "}");
            }
            W(writer, "return dependsOn;");
            W(writer, "}");
            W(writer, "}");
            W(writer, "}");
            W(writer, "}");
            return writer.ToString();
        }

        static void EmitRegister(StringBuilder writer, IReadOnlyList<UnityKindInfo> kinds)
        {
            W(writer, "ulong own = 0, spans = 0, pulses = 0;");
            for (var k = 0; k < kinds.Count; k++)
            {
                var kind = kinds[k].Decl;
                var span = kind.Accepts != 1;
                if (!span && !kind.PrecombinedPulses) continue;
                W(writer, "if ((uint)__id" + k + " < 64u)");
                W(writer, "{");
                W(writer, "own |= 1ul << __id" + k + ";");
                W(writer, "if (DenseEnabled && !index.PerEntity(__id" + k + ")" + (span ? "" : " && (*index.TablePulses >> __id" + k + " & 1) != 0") + ")");
                W(writer, "{");
                W(writer, (span ? "spans" : "pulses") + " |= 1ul << __id" + k + ";");
                if (Packs(kind) || kind.Sets) W(writer, "Lanes_" + k + "(index.Dense, __id" + k + ");");
                W(writer, "}");
                W(writer, "}");
            }
            W(writer, "global::Tl.Unity.KindDense.Register(index.Dense, own, spans, pulses);");
        }

        static void EmitLanes(StringBuilder writer, IReadOnlyList<UnityKindInfo> kinds)
        {
            for (var k = 0; k < kinds.Count; k++)
            {
                var kind = kinds[k].Decl;
                var packs = Packs(kind);
                if (!packs && !kind.Sets) continue;
                W(writer, "static void Lanes_" + k + "(global::Tl.Unity.KindDense* dense, int kind)");
                W(writer, "{");
                W(writer, "if (!global::Tl.Unity.KindDense.NeedsLanes(dense, kind)) return;");
                if (packs) W(writer, kind.ValueTypeName + " value = default;");
                W(writer, "var lanes = new global::Tl.KindLanes(" + (kind.Monoid != 0 ? kind.Monoid : 1) + ", " + (kind.Linear ? "true" : "false") + ", sizeof(" + kind.ValueTypeName + "));");
                if (kind.Sets) W(writer, "lanes.Lists = 8;");
                if (packs && kind.Monoid == 0) W(writer, "lanes.Add(&value, &value, " + LaneType(kind.ValueTypeName) + ");");
                else if (packs)
                    foreach (var field in kind.LaneFields)
                        W(writer, "lanes.Add(&value, &" + LanePath("value", field.Path) + ", " + LaneType(field.Type) + ");");
                W(writer, "global::Tl.Unity.KindDense.Lanes(dense, kind, lanes, " + (kind.Accepts != 1 ? "false" : "true") + ");");
                W(writer, "}");
            }
        }
    }
}
