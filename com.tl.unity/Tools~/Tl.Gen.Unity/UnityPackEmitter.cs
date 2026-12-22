using System.Text;
using System.Text.RegularExpressions;
using Tl.Gen.CSharp.Model;

namespace Tl.Gen.Unity
{
    internal static partial class UnityKindJobEmitter
    {
        const string V128 = "global::Unity.Burst.Intrinsics.v128";
        const string PackRows = "global::Tl.Unity.KindPackRows";
        const string SkipInit = "[global::Unity.Burst.CompilerServices.SkipLocalsInit]";
        const string Tzcnt = "(int)global::Unity.Mathematics.math.tzcnt(";
        const string Unsafe = "global::Unity.Collections.LowLevel.Unsafe.";

        static bool Packs(KindDecl kind) => kind.Monoid != 0 || kind.Adds || kind.Each && kind.Linear;

        static void EmitPackFields(StringBuilder writer, IReadOnlyList<UnityKindInfo> kinds)
        {
            W(writer, "public global::Tl.Unity.KindPackView Pack;");
            W(writer, "[ReadOnly] [" + Unsafe + "NativeDisableContainerSafetyRestriction] public ComponentTypeHandle<global::Tl.Unity.TimelineDenseChunk> DenseChunkHandle;");
            if (kinds.Any(static k => k.Pulses))
            {
                W(writer, "[ReadOnly] [" + Unsafe + "NativeDisableContainerSafetyRestriction] public EntityTypeHandle EntityHandle;");
                W(writer, "[" + Unsafe + "NativeSetThreadIndex] public int ThreadIndex;");
                W(writer, "public bool Leave;");
            }
            W(writer, V128 + " Skip;");
        }

        static string Either(string first, string second) => "((" + first + ") | (" + second + ")) != 0";

        static string Bits(string name, string and0, string and1) => "new " + V128 + "(" + name + ".ULong0 & " + and0 + ", " + name + ".ULong1 & " + and1 + ")";

        static string Ready(IReadOnlyList<int> columns)
        {
            var text = new StringBuilder();
            foreach (var c in columns) text.Append(" && __c" + c + " != null");
            return text.ToString();
        }

        static string Present(UnitySystemModel model, Shape shape, IReadOnlyList<int> columns)
        {
            var checks = new List<string>();
            foreach (var c in columns)
            {
                var column = shape.Columns[c];
                checks.Add(HasWrapperFallback(model, column)
                    ? "(chunk.Has(ref " + column.Name + "Handle) || chunk.Has(ref " + column.Name + "DirectHandle))"
                    : "chunk.Has(ref " + column.Name + "Handle)");
            }
            return checks.Count == 1 && checks[0][0] == '(' ? checks[0] : "(" + string.Join(" && ", checks) + ")";
        }

        static string OwnColumns(Shape shape, IReadOnlyList<int> own)
        {
            var args = new StringBuilder();
            for (var c = 0; c < shape.Columns.Count; c++)
                if (shape.UsedColumns[c]) args.Append(own.Contains(c) ? ", __c" + c : ", null");
            return args.ToString();
        }

        static string PackedParams(KindDecl kind)
            => kind.Accepts == 0
                ? ", BufferAccessor<global::Tl.Unity.Playback> __playbacks, global::Tl.Playback* __copy"
                : ", " + V128 + " __own" + (Sums(kind) ? ", " + kind.ValueTypeName + "* __sums" : "") + (kind.Each ? ", BufferAccessor<global::Tl.Unity.Playback> __playbacks" : "");

        static bool Sums(KindDecl kind) => !kind.Each || Packs(kind);

        static string PulseArgs(KindDecl kind, string own, string sums) => own + (Sums(kind) ? ", " + sums : "") + (kind.Each ? ", __playbacks" : "");

        static void EmitPackedExecute(StringBuilder writer, UnitySystemModel model, Shape shape, IReadOnlyList<UnityKindInfo> kinds, List<List<int>> runs)
        {
            var columns = new List<List<int>>();
            for (var k = 0; k < kinds.Count; k++) columns.Add(ApplyColumnIndices(shape, kinds[k].Decl.ApplyParams));
            W(writer, SkipInit);
            W(writer, "public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in " + V128 + " chunkEnabledMask)");
            W(writer, "{");
            if (kinds.Any(static k => k.Pulses)) W(writer, "if (Leave) { LeavePulses(in chunk); return; }");
            W(writer, "var __count = chunk.Count;");
            W(writer, "var __m0 = __count >= 64 ? ~0ul : (1ul << __count) - 1;");
            W(writer, "var __m1 = __count <= 64 ? 0ul : (__count >= 128 ? ~0ul : (1ul << (__count - 64)) - 1);");
            W(writer, "var __epl = chunk.GetEnableableBits(ref PlayingHandle);");
            for (var k = 0; k < kinds.Count; k++)
            {
                var name = kinds[k].Name;
                W(writer, "var __kid" + k + " = KindSlot_" + k + " != 0 ? KindSlot_" + k + " - 2 : Index.KindOf(" + KindId(kinds[k].Key) + ");");
                W(writer, "var __has" + k + " = __kid" + k + " >= 0 && chunk.Has(ref " + name + "EntryHandle);");
                W(writer, "var __a" + k + " = __has" + k + " ? chunk.GetEnableableBits(ref " + name + "ActiveHandle) : default;");
                W(writer, "var __e" + k + " = __has" + k + " ? chunk.GetEnableableBits(ref " + name + "EnabledHandle) : default;");
            }
            for (var k = 0; k < kinds.Count; k++)
                if (kinds[k].Pulses)
                    EmitDropDisabledPulses(writer, kinds[k], "__kid" + k, "__a" + k, "__e" + k, kinds[k].Name + "EntryHandle", kinds[k].Name + "ActiveHandle");
            var wanted = new List<string>();
            for (var k = 0; k < kinds.Count; k++) wanted.Add("(__a" + k + ".ULong# | __epl.ULong#) & __e" + k + ".ULong#");
            for (var w = 0; w < 2; w++)
                W(writer, "var __w" + w + " = (" + string.Join(" | ", wanted).Replace("#", w.ToString()) + ") & __m" + w + ";");
            W(writer, "if ((__w0 | __w1) == 0) return;");
            W(writer, "Skip = default;");
            W(writer, "var __packed = Pack.Begin(in chunk, ref DenseChunkHandle, ref PlaybackHandle, out var __pk);");
            W(writer, "if (__packed)");
            W(writer, "{");
            W(writer, "var __room = stackalloc byte[__pk.Room];");
            W(writer, "__pk.Load(in chunk, ref PlaybackHandle, __room);");
            W(writer, "Skip = new " + V128 + "(__pk.Rows0 & __m0, __pk.Rows1 & __m1);");
            W(writer, "}");
            W(writer, "var __p0 = Skip.ULong0;");
            W(writer, "var __p1 = Skip.ULong1;");
            var users = new List<string> { "__packed" };
            for (var k = 0; k < kinds.Count; k++)
            {
                if (!kinds[k].Pulses) users.Add("__l" + k);
                W(writer, "var __l" + k + " = " + (kinds[k].Pulses
                    ? Either("__a" + k + ".ULong0 & __e" + k + ".ULong0 & __m0", "__a" + k + ".ULong1 & __e" + k + ".ULong1 & __m1")
                    : Either("(__a" + k + ".ULong0 | __epl.ULong0) & __e" + k + ".ULong0 & __m0 & ~__p0", "(__a" + k + ".ULong1 | __epl.ULong1) & __e" + k + ".ULong1 & __m1 & ~__p1")) + ";");
            }
            W(writer, "var __playbacks = " + string.Join(" || ", users) + " ? chunk.GetBufferAccessor(ref PlaybackHandle) : default;");
            if (users.Count > 1) W(writer, "var __copy = stackalloc global::Tl.Playback[256];");
            for (var c = 0; c < shape.Columns.Count; c++)
            {
                if (!shape.UsedColumns[c]) continue;
                var needs = new List<string>();
                for (var k = 0; k < kinds.Count; k++)
                    if (columns[k].Contains(c)) needs.Add("__l" + k);
                W(writer, "var __c" + c + " = " + (needs.Count == 0 ? "false" : string.Join(" || ", needs)) + " ? " + ColumnPointer(model, shape.Columns[c], "chunk") + " : null;");
            }
            for (var k = 0; k < kinds.Count; k++)
            {
                if (!kinds[k].Pulses || columns[k].Count == 0) continue;
                W(writer, "if (__l" + k + " && (" + string.Join(" || ", columns[k].ConvertAll(static c => "__c" + c + " == null")) + ")) global::System.Threading.Interlocked.Increment(ref Index.HeldSeen[__kid" + k + "]);");
            }
            for (var k = 0; k < kinds.Count; k++)
            {
                if (kinds[k].Pulses)
                {
                    W(writer, "if (!(__packed && __has" + k + " && Packed_" + k + "(in chunk, ref __pk, __playbacks, __kid" + k + ", " + Bits("__e" + k, "__p0", "__p1") + ", __a" + k + ", __l" + k + ")) && __l" + k + Ready(columns[k]) + ") Kind_" + k + "(chunk, " + PulseArgs(kinds[k].Decl, "default", "null") + ColumnArgs(shape, false) + ");");
                    continue;
                }
                var at = runs.FindIndex(r => r[0] == k);
                var run = at < 0 ? new List<int> { k } : runs[at];
                W(writer, "if (__packed)");
                W(writer, "{");
                foreach (var i in run)
                    W(writer, "if (__has" + i + ") Packed_" + i + "(in chunk, ref __pk, __playbacks, __copy, __kid" + i + ", " + Bits("__e" + i, "__p0", "__p1") + ", __a" + i + ");");
                W(writer, "}");
                if (at >= 0)
                {
                    var used = new SortedSet<int>();
                    foreach (var i in run) used.UnionWith(columns[i]);
                    W(writer, "if (!((" + string.Join(" || ", run.ConvertAll(static i => "__l" + i)) + ") && " + string.Join(" && ", run.ConvertAll(static i => "__has" + i)) + Ready(new List<int>(used))
                        + " && " + (runs.Count == 1 ? "Fused" : "Fused_" + at) + "(chunk, __playbacks, __epl, " + string.Join(", ", run.ConvertAll(static i => "__a" + i + ", __e" + i)) + ColumnArgs(shape, false) + ")))");
                    W(writer, "{");
                }
                foreach (var i in run)
                    W(writer, "if (__l" + i + Ready(columns[i]) + ") Kind_" + i + "(chunk, __playbacks, __copy" + ColumnArgs(shape, false) + ");");
                if (at >= 0) W(writer, "}");
                k = run[run.Count - 1];
            }
            W(writer, "}");
            if (kinds.Any(static k => k.Pulses)) EmitLeave(writer, kinds);
        }

        static void EmitLeave(StringBuilder writer, IReadOnlyList<UnityKindInfo> kinds)
        {
            W(writer, SkipInit);
            W(writer, "void LeavePulses(in ArchetypeChunk chunk)");
            W(writer, "{");
            W(writer, "if (!Pack.Begin(in chunk, ref DenseChunkHandle, ref PlaybackHandle, out var __pk)) return;");
            W(writer, "var __room = stackalloc byte[__pk.Room];");
            W(writer, "__pk.Load(in chunk, ref PlaybackHandle, __room);");
            for (var k = 0; k < kinds.Count; k++)
            {
                if (!kinds[k].Pulses) continue;
                W(writer, "var __kid" + k + " = KindSlot_" + k + " != 0 ? KindSlot_" + k + " - 2 : Index.KindOf(" + KindId(kinds[k].Key) + ");");
                W(writer, "if ((uint)__kid" + k + " < 64u && (Pack.Lanes >> __kid" + k + " & 1) != 0 && chunk.Has(ref " + kinds[k].Name + "EntryHandle)) Owe_" + k + "(in chunk, ref __pk, __kid" + k + ", __pk.Hits(__kid" + k + ", new " + V128 + "(__pk.Rows0, __pk.Rows1)));");
            }
            W(writer, "}");
        }

        static void EmitOwe(StringBuilder writer, UnityKindInfo info, int ordinal)
        {
            var value = info.Decl.ValueTypeName;
            W(writer, "bool Owe_" + ordinal + "(in ArchetypeChunk chunk, ref " + PackRows + " __pk, int __kid, " + V128 + " __hits)");
            W(writer, "{");
            W(writer, "if ((__hits.ULong0 | __hits.ULong1) == 0) return false;");
            W(writer, "if (Index.TickFastPulses != null && (*Index.TickFastPulses >> __kid & 1) != 0)");
            W(writer, "{");
            W(writer, "__pk.Owe(__kid, __hits, ref Index, ThreadIndex, in chunk, EntityHandle, ref PlaybackHandle);");
            W(writer, "return false;");
            W(writer, "}");
            W(writer, "var __start = Index.PulseValuesTable[__kid].Start;");
            W(writer, "var __values = (" + value + "*)Index.PulseValuesTable[__kid].Data;");
            W(writer, "if (__start == null) return false;");
            W(writer, "var __playbacks = chunk.GetBufferAccessor(ref PlaybackHandle);");
            W(writer, "var __entries = chunk.GetBufferAccessor(ref " + info.Name + "EntryHandle);");
            W(writer, "var __provenance = chunk.Has(ref ProvenanceHandle) ? chunk.GetBufferAccessor(ref ProvenanceHandle) : default;");
            W(writer, "var __active = chunk.GetEnabledMask(ref " + info.Name + "ActiveHandle);");
            W(writer, "var __stride = sizeof(" + info.Entry + ");");
            W(writer, "var __any = false;");
            EmitHitRows(writer, "var __slots = __playbacks[__row];\n"
                + "var __run = (global::Tl.Playback*)__slots.GetUnsafeReadOnlyPtr();\n"
                + "var __buf = __entries[__row];\n"
                + "var __side = new global::Tl.Unity.KindEntrySides(__provenance.Length == 0 ? default : __provenance[__row], __kid);\n"
                + "var __at = 0;\n"
                + "for (var __i = 0; __i < __slots.Length; __i++)\n{\n"
                + "if (__run[__i].Timeline == 0) continue;\n"
                + "var __cell = Pack.PulseCell(in Index, __run + __i);\n"
                + "if (__cell < 0 || (Index.PulseMasks[__cell] >> __kid & 1) == 0) continue;\n"
                + "var __cnt = __start[__cell + 1] - __start[__cell];\n"
                + "var __len = __buf.Length;\n"
                + "__buf.ResizeUninitialized(__len + __cnt);\n"
                + "__side.Insert(__at, __cnt);\n"
                + "var __data = (byte*)__buf.GetUnsafePtr() + (long)__at * __stride;\n"
                + Unsafe + "UnsafeUtility.MemMove(__data + (long)__cnt * __stride, __data, (long)(__len - __at) * __stride);\n"
                + Unsafe + "UnsafeUtility.MemClear(__data, (long)__cnt * __stride);\n"
                + "for (var __p = 0; __p < __cnt; __p++, __data += __stride)\n{\n"
                + "*(global::Tl.KindEntry*)__data = new global::Tl.KindEntry { Timeline = __run[__i].Timeline, Slot = (byte)__i, Flags = global::Tl.KindEntryFlags.Pulse | global::Tl.KindEntryFlags.Ready };\n"
                + "global::Tl.Unity.KindEntrySides.SetFiring((global::Tl.KindEntry*)__data, " + info.FiringOffset + ", Index.PulseProvenance(__cell, __run[__i].Timeline));\n"
                + "*(" + value + "*)(__data + 8) = __values[__start[__cell] + __p];\n"
                + "}\n"
                + "__at += __cnt;\n"
                + "}\n"
                + "if (__at == 0) continue;\n"
                + "__active[__row] = true;\n"
                + "__any = true;");
            W(writer, "if (__any) Index.HeldBufferKinds[__kid] = 1;");
            W(writer, "return __any;");
            W(writer, "}");
        }

        static void EmitColumns(StringBuilder writer, UnitySystemModel model, Shape shape, IReadOnlyList<int> columns)
        {
            foreach (var c in columns) W(writer, "var __c" + c + " = " + ColumnPointer(model, shape.Columns[c], "chunk") + ";");
        }

        static void EmitRead(StringBuilder writer, KindDecl kind)
        {
            if (kind.Lanes is not null) W(writer, "if (__hit != chunk.Count) " + Unsafe + "UnsafeUtility.MemClear(__values, (long)chunk.Count * sizeof(" + kind.ValueTypeName + "));");
            W(writer, "__pk.Read(__kid, __hits, __values);");
        }

        const string HitCount = "global::Unity.Mathematics.math.countbits(__hits.ULong0) + global::Unity.Mathematics.math.countbits(__hits.ULong1)";

        static void EmitPackedKind(StringBuilder writer, UnitySystemModel model, Shape shape, UnityKindInfo info, int ordinal)
        {
            var kind = info.Decl;
            var columns = ApplyColumnIndices(shape, kind.ApplyParams);
            EmitApply(writer, shape, kind, ordinal, columns);
            if (info.Pulses)
            {
                EmitPulseWalk(writer, shape, kind, ordinal);
                EmitOwe(writer, info, ordinal);
                EmitPackedPulses(writer, model, shape, kind, ordinal, columns);
            }
            else EmitPackedSpans(writer, model, shape, info, ordinal, columns);
        }

        static void EmitPackedSpans(StringBuilder writer, UnitySystemModel model, Shape shape, UnityKindInfo info, int ordinal, List<int> columns)
        {
            var kind = info.Decl;
            W(writer, SkipInit);
            W(writer, "void Packed_" + ordinal + "(in ArchetypeChunk chunk, ref " + PackRows + " __pk, BufferAccessor<global::Tl.Unity.Playback> __playbacks, global::Tl.Playback* __copy, int __kid, " + V128 + " __rows, " + V128 + " __active)");
            W(writer, "{");
            W(writer, "if ((__rows.ULong0 | __rows.ULong1) == 0" + (columns.Count == 0 ? "" : " || !" + Present(model, shape, columns)) + ") return;");
            if (Packs(kind))
            {
                W(writer, "if (!__pk.Packs(__kid))");
                W(writer, "{");
            }
            EmitColumns(writer, model, shape, columns);
            W(writer, "var __skip = Skip;");
            W(writer, "Skip = new " + V128 + "(~__rows.ULong0, ~__rows.ULong1);");
            W(writer, "Kind_" + ordinal + "(chunk, __playbacks, __copy" + OwnColumns(shape, columns) + ");");
            W(writer, "Skip = __skip;");
            if (Packs(kind))
            {
                W(writer, "return;");
                W(writer, "}");
                W(writer, "var __hits = __pk.Hits(__kid, __rows);");
                W(writer, "var __hit = " + HitCount + ";");
                W(writer, "if (__hit != 0)");
                W(writer, "{");
                EmitColumns(writer, model, shape, columns);
                W(writer, "var __values = stackalloc " + kind.ValueTypeName + "[128];");
                EmitRead(writer, kind);
                W(writer, "Apply_" + ordinal + "(__values, __hits, __hit, chunk.Count" + string.Concat(columns.ConvertAll(static c => ", __c" + c)) + ");");
                W(writer, "}");
                W(writer, "var __listed = __pk.Listed(__kid, __rows);");
                W(writer, "var __z0 = (__listed.ULong0 ^ __active.ULong0) & __rows.ULong0;");
                W(writer, "var __z1 = (__listed.ULong1 ^ __active.ULong1) & __rows.ULong1;");
                W(writer, "if ((__z0 | __z1) == 0) return;");
                W(writer, "var __mask = chunk.GetEnabledMask(ref " + info.Name + "ActiveHandle);");
                W(writer, "for (; __z0 != 0; __z0 &= __z0 - 1) { var __b = " + Tzcnt + "__z0); __mask[__b] = (__listed.ULong0 >> __b & 1) != 0; }");
                W(writer, "for (; __z1 != 0; __z1 &= __z1 - 1) { var __b = " + Tzcnt + "__z1); __mask[64 + __b] = (__listed.ULong1 >> __b & 1) != 0; }");
            }
            W(writer, "}");
        }

        static void EmitPackedPulses(StringBuilder writer, UnitySystemModel model, Shape shape, KindDecl kind, int ordinal, List<int> columns)
        {
            var value = kind.ValueTypeName;
            var own = string.Concat(columns.ConvertAll(static c => ", __c" + c));
            W(writer, SkipInit);
            W(writer, "bool Packed_" + ordinal + "(in ArchetypeChunk chunk, ref " + PackRows + " __pk, BufferAccessor<global::Tl.Unity.Playback> __playbacks, int __kid, " + V128 + " __rows, " + V128 + " __active, bool __live)");
            W(writer, "{");
            W(writer, "if ((uint)__kid >= 64u || (Pack.Lanes >> __kid & 1) == 0 || (__rows.ULong0 | __rows.ULong1) == 0) return false;");
            W(writer, "var __hits = __pk.Hits(__kid, __rows);");
            W(writer, "var __hit = " + HitCount + ";");
            W(writer, "if (__hit == 0) return false;");
            if (columns.Count != 0)
            {
                W(writer, "if (!" + Present(model, shape, columns) + ")");
                W(writer, "{");
                W(writer, "if (Owe_" + ordinal + "(in chunk, ref __pk, __kid, __hits)) global::System.Threading.Interlocked.Increment(ref Index.HeldSeen[__kid]);");
                W(writer, "return false;");
                W(writer, "}");
            }
            EmitColumns(writer, model, shape, columns);
            if (Sums(kind))
            {
                W(writer, "var __values = stackalloc " + value + "[128];");
                if (Packs(kind))
                {
                    W(writer, "var __sums = __pk.Packs(__kid) ? __values : null;");
                    W(writer, "if (__sums != null)");
                    W(writer, "{");
                    EmitRead(writer, kind);
                    W(writer, "}");
                }
                if (!kind.Each)
                {
                    if (Packs(kind)) W(writer, "else");
                    if (Packs(kind)) W(writer, "{");
                    if (kind.Lanes is not null) W(writer, Unsafe + "UnsafeUtility.MemClear(__values, (long)chunk.Count * sizeof(" + value + "));");
                    EmitHitRows(writer, "if (!Walk_" + ordinal + "(__playbacks[__row], __kid, out __values[__row])) { if (__w == 0) __hits.ULong0 &= ~(1ul << __row); else __hits.ULong1 &= ~(1ul << (__row - 64)); }");
                    if (Packs(kind)) W(writer, "}");
                }
            }
            W(writer, "if (__live)");
            W(writer, "{");
            W(writer, "var __fast = Index.TickFastPulses != null && (*Index.TickFastPulses >> __kid & 1) != 0;");
            W(writer, "Kind_" + ordinal + "(chunk, " + PulseArgs(kind, "__fast ? default : __hits", kind.Each ? "__sums" : "__values") + OwnColumns(shape, columns) + ");");
            W(writer, "if (!__fast) __hits = " + Bits("__hits", "~__active.ULong0", "~__active.ULong1") + ";");
            W(writer, "}");
            if (kind.Each)
            {
                if (Packs(kind)) W(writer, "if (__sums == null)");
                if (Packs(kind)) W(writer, "{");
                EmitHitRows(writer, "Walk_" + ordinal + "(__playbacks[__row], __kid, __row" + own + ");");
                if (Packs(kind)) W(writer, "return true;");
                if (Packs(kind)) W(writer, "}");
            }
            if (Sums(kind)) W(writer, "Apply_" + ordinal + "(__values, __hits, " + HitCount + ", chunk.Count" + own + ");");
            W(writer, "return true;");
            W(writer, "}");
        }

        static void EmitHitRows(StringBuilder writer, string body)
        {
            W(writer, "for (var __w = 0; __w < 2; __w++)");
            W(writer, "for (var __b = __w == 0 ? __hits.ULong0 : __hits.ULong1; __b != 0; __b &= __b - 1)");
            W(writer, "{");
            W(writer, "var __row = (__w << 6) + " + Tzcnt + "__b);");
            W(writer, body);
            W(writer, "}");
        }

        static string ColumnParams(Shape shape, IReadOnlyList<int> columns, bool apart)
        {
            var text = new StringBuilder();
            foreach (var c in columns) text.Append(", " + (apart ? "[NoAlias] " : "") + shape.Columns[c].ElementTypeName + "* __c" + c);
            return text.ToString();
        }

        static string ApplyTail(Shape shape, KindDecl kind)
        {
            var args = CallArgs(shape, kind.ApplyParams, "", "__row", "");
            return args.Length == 0 ? "" : ", " + args;
        }

        static void EmitApply(StringBuilder writer, Shape shape, KindDecl kind, int ordinal, List<int> columns)
        {
            if (!Packs(kind) && (kind.Accepts == 0 || kind.Each)) return;
            var tail = ApplyTail(shape, kind);
            var apply = kind.TypeName + ".Apply(in __t[__row]" + tail + ");";
            W(writer, SkipInit);
            W(writer, "static void Apply_" + ordinal + "([NoAlias] " + kind.ValueTypeName + "* __t, " + V128 + " __hits, int __hit, int __count" + ColumnParams(shape, columns, true) + ")");
            W(writer, "{");
            if (kind.Lanes is { } lanes)
            {
                W(writer, "if (__hit == __count)");
                W(writer, "{");
                W(writer, "for (var __row = 0; __row < __count; __row++) " + apply);
                W(writer, "return;");
                W(writer, "}");
                W(writer, "if (__hit * 8 > __count)");
                W(writer, "{");
                W(writer, "var __on = stackalloc int[128];");
                W(writer, PackRows + ".Spread(__hits, __count, __on);");
                W(writer, "for (var __row = 0; __row < __count; __row++)");
                W(writer, "{");
                var stores = new List<string>();
                var written = new SortedSet<int>();
                foreach (var read in lanes.Reads)
                {
                    if (!read.Write) continue;
                    var parameter = kind.ApplyParams[read.Param - 1];
                    var c = ColumnOf(shape, parameter.TypeName, parameter.Kind == ConsumerParamKind.Column);
                    written.Add(c);
                    stores.Add(LanePath("__c" + c + "[__row]", read.Path) + " = __on[__row] != 0 ? " + LanePath("__n" + c, read.Path) + " : " + LanePath("__o" + c, read.Path) + ";");
                }
                foreach (var c in written) W(writer, "var __o" + c + " = __c" + c + "[__row]; var __n" + c + " = __o" + c + ";");
                W(writer, Regex.Replace(apply, @"__c(\d+)\[__row\]", m => written.Contains(int.Parse(m.Groups[1].Value)) ? "__n" + m.Groups[1].Value : m.Value));
                foreach (var store in stores) W(writer, store);
                W(writer, "}");
                W(writer, "return;");
                W(writer, "}");
            }
            EmitHitRows(writer, apply);
            W(writer, "}");
        }

        static void EmitPulseWalk(StringBuilder writer, Shape shape, KindDecl kind, int ordinal)
        {
            var value = kind.ValueTypeName;
            W(writer, (kind.Each ? "void" : "bool") + " Walk_" + ordinal + "(DynamicBuffer<global::Tl.Unity.Playback> __slots, int __kid, "
                + (kind.Each ? "int __row" + ColumnParams(shape, ApplyColumnIndices(shape, kind.ApplyParams), false) : "out " + value + " __total") + ")");
            W(writer, "{");
            if (!kind.Each)
            {
                W(writer, "__total = default;");
                W(writer, "var __has = false;");
            }
            W(writer, "var __run = (global::Tl.Playback*)__slots.GetUnsafeReadOnlyPtr();");
            W(writer, "var __start = Index.PulseValuesTable[__kid].Start;");
            W(writer, "var __data = (" + value + "*)Index.PulseValuesTable[__kid].Data;");
            W(writer, "for (var __i = 0; __start != null && __i < __slots.Length; __i++)");
            W(writer, "{");
            W(writer, "if (__run[__i].Timeline == 0) continue;");
            W(writer, "var __cell = Pack.PulseCell(in Index, __run + __i);");
            W(writer, "if (__cell < 0 || (Index.PulseMasks[__cell] >> __kid & 1) == 0) continue;");
            W(writer, "for (var __p = __start[__cell]; __p < __start[__cell + 1]; __p++)");
            W(writer, kind.Each
                ? kind.TypeName + ".Apply(in __data[__p]" + ApplyTail(shape, kind) + ");"
                : "if (__has) " + kind.TypeName + ".Combine(ref __total, in __data[__p]); else { __total = __data[__p]; __has = true; }");
            W(writer, "}");
            if (!kind.Each) W(writer, "return __has;");
            W(writer, "}");
        }

        static void EmitSettled(StringBuilder writer)
        {
            W(writer, "if (global::Tl.Unity.DenseSlots.IsDense(__run, __cnt))");
            W(writer, "{");
            W(writer, "__cnt = Pack.Settle(__run, __cnt, __copy);");
            W(writer, "if (__cnt < 0) continue;");
            W(writer, "__run = __copy;");
            W(writer, "__clock = 0;");
            W(writer, "}");
        }

        static void EmitOwn(StringBuilder writer, Shape shape, KindDecl kind, int ordinal, string tail)
        {
            var mine = "__batch.Substep == 0 && ((__row < 64 ? __own.ULong0 >> __row : __own.ULong1 >> (__row - 64)) & 1) != 0";
            if (!kind.Each)
            {
                W(writer, "var __has = " + mine + ";");
                W(writer, kind.ValueTypeName + " __total = __has ? __sums[__row] : default;");
                return;
            }
            W(writer, "if (" + mine + ")");
            W(writer, "{");
            var walk = "Walk_" + ordinal + "(__playbacks[__row], __kid, __row" + string.Concat(ApplyColumnIndices(shape, kind.ApplyParams).ConvertAll(static c => ", __c" + c)) + ");";
            W(writer, Packs(kind) ? "if (__sums != null) " + kind.TypeName + ".Apply(in __sums[__row]" + tail + "); else " + walk : walk);
            W(writer, "}");
        }
    }
}
