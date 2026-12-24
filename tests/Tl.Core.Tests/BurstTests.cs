using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using Xunit;

namespace Tl.Core.Tests;

public sealed class BurstTests
{
    static readonly string[] Roots = ["KindBlocks.", "KindPack.Gather", "KindPack.Has", "KindPack.Read", "KindPack.Spread", "KindPack.Turn", "KindPack.Return", "KindPack.Start", "KindPack.PlaceOf", "KindRules.TickEntity", "KindRules.Speak", "KindRules.Close", "PlaybackRules."];
    static readonly string[] Known = ["Math.", "Interlocked.", "Volatile.", "IntPtr.", "ValueTuple`", "Object..ctor"];
    static readonly HashSet<ILOpCode> Managed = [ILOpCode.Ldstr, ILOpCode.Box, ILOpCode.Throw, ILOpCode.Newarr, ILOpCode.Ldsfld, ILOpCode.Ldsflda, ILOpCode.Stsfld, ILOpCode.Ldftn, ILOpCode.Castclass, ILOpCode.Isinst];

    [Fact]
    public void ThePackedEngineUsesOnlyWhatBurstCompiles()
    {
        var folder = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(folder, "tl.slnx"))) folder = Path.GetDirectoryName(folder)!;
        var configuration = AppContext.BaseDirectory.Contains($"{Path.DirectorySeparatorChar}Debug{Path.DirectorySeparatorChar}") ? "Debug" : "Release";
        using var pe = new PEReader(File.ReadAllBytes(Path.Combine(folder, "src", "Tl.Core", "bin", configuration, "netstandard2.1", "Tl.Core.dll")).ToImmutableArray());
        var walk = new Walk(pe);
        foreach (var handle in walk.Meta.MethodDefinitions)
            if (Roots.Any(walk.NameOf(handle).StartsWith)) walk.Visit(handle, "");
        Assert.True(walk.Seen.Count > 100, $"only {walk.Seen.Count} methods were found");
        Assert.True(walk.Found.Count == 0, string.Join("\n", walk.Found));
    }

    [Fact]
    public void TheVectorCodeStaysClearOfTwoBurstFaults()
    {
        var folder = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(folder, "tl.slnx"))) folder = Path.GetDirectoryName(folder)!;
        var configuration = AppContext.BaseDirectory.Contains($"{Path.DirectorySeparatorChar}Debug{Path.DirectorySeparatorChar}") ? "Debug" : "Release";
        using var pe = new PEReader(File.ReadAllBytes(Path.Combine(folder, "src", "Tl.Core", "bin", configuration, "net10.0", "Tl.Core.dll")).ToImmutableArray());
        var meta = pe.GetMetadataReader();
        Assert.DoesNotContain("op_OnesComplement", meta.MemberReferences.Select(handle => meta.GetString(meta.GetMemberReference(handle).Name)));

        var calls = 0;
        foreach (var file in Directory.GetFiles(Path.Combine(folder, "src", "Tl.Core"), "*.cs"))
        {
            var text = File.ReadAllText(file);
            foreach (Match call in Regex.Matches(text, @"\bAvx2?\.(?!IsSupported)\w+(\((?>[^()]+|(?<open>\()|(?<-open>\)))*(?(open)(?!))\))"))
            {
                calls++;
                var after = text[(call.Index + call.Length)..].TrimStart();
                var before = text[..call.Index].TrimEnd();
                Assert.True(after[0] == '.' || !"|&^+-*<>=!".Contains(after[0]) && !"|&^+-*~".Contains(before[^1]), $"{Path.GetFileName(file)}: {call.Value}");
            }
        }
        Assert.True(calls > 20, $"only {calls} calls were found");
    }

    sealed class Walk(PEReader pe)
    {
        static readonly Dictionary<int, OpCode> Codes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Select(static f => (OpCode)f.GetValue(null)!).ToDictionary(static c => (int)(ushort)c.Value);
        public readonly MetadataReader Meta = pe.GetMetadataReader();
        public readonly HashSet<MethodDefinitionHandle> Seen = [];
        public readonly SortedSet<string> Found = [];

        public string NameOf(MethodDefinitionHandle handle)
        {
            var method = Meta.GetMethodDefinition(handle);
            var type = Meta.GetTypeDefinition(method.GetDeclaringType());
            var name = Meta.GetString(type.Name);
            for (var outer = type.GetDeclaringType(); !outer.IsNil; outer = Meta.GetTypeDefinition(outer).GetDeclaringType()) name = Meta.GetString(Meta.GetTypeDefinition(outer).Name) + "." + name;
            return name + "." + Meta.GetString(method.Name);
        }

        public void Visit(MethodDefinitionHandle handle, string from)
        {
            if (!Seen.Add(handle)) return;
            var method = Meta.GetMethodDefinition(handle);
            var name = NameOf(handle);
            var clears = method.GetCustomAttributes().Any(a => Meta.GetCustomAttribute(a).Constructor is { Kind: HandleKind.MethodDefinition } c && NameOf((MethodDefinitionHandle)c).StartsWith("BurstDiscard", StringComparison.Ordinal));
            if (method.RelativeVirtualAddress == 0 || clears) return;
            var il = pe.GetMethodBody(method.RelativeVirtualAddress).GetILReader();
            while (il.RemainingBytes > 0)
            {
                int code = il.ReadByte();
                if (code == 0xFE) code = 0xFE00 | il.ReadByte();
                var at = (ILOpCode)code;
                if (Managed.Contains(at)) Found.Add($"{name}: {at}  ({from})");
                switch (Codes[code].OperandType)
                {
                    case OperandType.InlineSwitch: il.Offset += 4 * il.ReadInt32(); break;
                    case OperandType.InlineNone: break;
                    case OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar: il.Offset++; break;
                    case OperandType.InlineVar: il.Offset += 2; break;
                    case OperandType.InlineI8 or OperandType.InlineR: il.Offset += 8; break;
                    case OperandType.InlineMethod: Call(MetadataTokens.EntityHandle(il.ReadInt32()), name); break;
                    default: il.Offset += 4; break;
                }
            }
        }

        void Call(EntityHandle to, string from)
        {
            if (to.Kind == HandleKind.MethodSpecification) to = Meta.GetMethodSpecification((MethodSpecificationHandle)to).Method;
            if (to.Kind == HandleKind.MethodDefinition)
            {
                Visit((MethodDefinitionHandle)to, from);
                return;
            }
            var member = Meta.GetMemberReference((MemberReferenceHandle)to);
            var parent = member.Parent;
            var name = Meta.GetString(member.Name);
            if (parent.Kind == HandleKind.TypeSpecification)
            {
                var signature = Meta.GetBlobReader(Meta.GetTypeSpecification((TypeSpecificationHandle)parent).Signature);
                if (signature.ReadSignatureTypeCode() is not SignatureTypeCode.GenericTypeInstance) return;
                signature.ReadByte();
                parent = signature.ReadTypeHandle();
            }
            if (parent.Kind == HandleKind.TypeDefinition)
            {
                foreach (var own in Meta.GetTypeDefinition((TypeDefinitionHandle)parent).GetMethods())
                    if (Meta.GetString(Meta.GetMethodDefinition(own).Name) == name) Visit(own, from);
                return;
            }
            if (parent.Kind != HandleKind.TypeReference) return;
            var full = Meta.GetString(Meta.GetTypeReference((TypeReferenceHandle)parent).Name) + "." + name;
            if (!Known.Any(full.StartsWith)) Found.Add($"{from}: {full}");
        }
    }
}
