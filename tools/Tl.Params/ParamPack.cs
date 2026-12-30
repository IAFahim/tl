using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Tl.Gen.Tlb;

namespace Tl.Params;

public sealed record ChainedField(string Timeline, int Track, int Clip, uint ClipStart, string ClipNamespace, string ClipType, string FieldPath, string Param);

public sealed record ParamLibrary(byte[] Bytes, IReadOnlyList<LibraryParamDecl> Params, IReadOnlyList<ChainedField> Chained, IReadOnlyList<string> Timelines, uint TickRate);

public static class ParamPack
{
    public static ParamLibrary Pack(string project, IReadOnlyList<string> assemblies, IReadOnlyDictionary<string, JsonNode?>? valueOfParam = null)
    {
        var projectFile = Path.GetFullPath(Directory.Exists(project) ? Path.Combine(project, "tl.project.json") : project);
        if (!File.Exists(projectFile)) throw new BakeDiagnosticException($"tl.project.json not found at '{projectFile}'.");
        var projectDir = Path.GetDirectoryName(projectFile)!;
        var scratch = Directory.CreateTempSubdirectory("tl-params-").FullName;
        try
        {
            var projectJson = JsonNode.Parse(File.ReadAllBytes(projectFile)) as JsonObject ?? throw new BakeDiagnosticException("tl.project.json root must be an object.");
            var declared = Declarations(projectJson);
            projectJson.Remove("params");
            File.WriteAllText(Path.Combine(scratch, "tl.project.json"), projectJson.ToJsonString());
            var chained = new List<ChainedField>();
            foreach (var file in TimelineFiles(projectDir, projectJson, scratch))
            {
                var target = Path.Combine(scratch, Path.GetRelativePath(projectDir, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                if (JsonNode.Parse(File.ReadAllBytes(file)) is JsonObject timeline && timeline["tracks"] is JsonArray)
                {
                    Unchain(timeline, TimelineName(timeline, file), declared, valueOfParam, chained);
                    File.WriteAllText(target, timeline.ToJsonString());
                }
                else File.Copy(file, target);
            }
            var input = Tl.Bake.LibraryPack.LoadKindInputs(scratch, assemblies.ToList(), false);
            var resolver = new BakerAssemblyResolver(assemblies);
            var parts = input.Parts.ToArray();
            for (var i = 0; i < parts.Length; i++)
            {
                var name = parts[i].Name;
                parts[i].Params = chained.Where(c => c.Timeline == name).Select(c => Locate(c, declared, resolver)).ToArray();
            }
            var settings = input.Settings;
            settings.Params = declared;
            return new ParamLibrary(LibraryAssembler.Assemble(parts, input.TickRate, settings), declared, chained, input.Names.Select(n => n.Name).ToList(), input.TickRate);
        }
        finally
        {
            Directory.Delete(scratch, true);
        }
    }

    static List<LibraryParamDecl> Declarations(JsonObject project)
    {
        var declared = new List<LibraryParamDecl>();
        if (project["params"] is not { } list) return declared;
        if (list is not JsonArray rows) throw new BakeDiagnosticException("tl.project.json 'params' must be an array of {\"name\", \"type\"}.");
        foreach (var row in rows)
        {
            if (row is not JsonObject param || param["name"]?.GetValueKind() != JsonValueKind.String || param["type"]?.GetValueKind() != JsonValueKind.String || param.Count != 2)
                throw new BakeDiagnosticException("tl.project.json params entries need exactly a string 'name' and a 'type' of float, int or bool.");
            var name = param["name"]!.GetValue<string>();
            var type = param["type"]!.GetValue<string>() switch
            {
                "float" => ParamType.Float,
                "int" => ParamType.Int,
                "bool" => ParamType.Bool,
                var other => throw new BakeDiagnosticException($"tl.project.json param '{name}': type '{other}' is not float, int or bool."),
            };
            if (name.Length == 0 || declared.Any(d => d.Name == name)) throw new BakeDiagnosticException($"tl.project.json param '{name}' is empty or declared twice.");
            declared.Add(new LibraryParamDecl { Name = name, Type = type });
        }
        declared.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
        return declared;
    }

    static IEnumerable<string> TimelineFiles(string projectDir, JsonObject project, string scratch)
    {
        var files = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var entry in project["timelines"] as JsonArray ?? new JsonArray())
        {
            var pattern = entry?.GetValue<string>().Replace('\\', '/') ?? "";
            if (pattern.IndexOfAny(['*', '?']) < 0)
            {
                files.Add(Path.GetFullPath(Path.Combine(projectDir, pattern)));
                continue;
            }
            var slash = pattern.LastIndexOf('/');
            var folder = slash < 0 ? projectDir : Path.GetFullPath(Path.Combine(projectDir, pattern[..slash]));
            if (!Directory.Exists(folder)) continue;
            var relative = Path.GetRelativePath(projectDir, folder);
            if (!Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                Directory.CreateDirectory(Path.Combine(scratch, relative));
            foreach (var file in Directory.GetFiles(folder, slash < 0 ? pattern : pattern[(slash + 1)..]))
                if (!string.Equals(Path.GetFileName(file), "tl.project.json", StringComparison.OrdinalIgnoreCase)) files.Add(Path.GetFullPath(file));
        }
        return files.Where(File.Exists);
    }

    static string TimelineName(JsonObject timeline, string file)
        => timeline["name"] is JsonValue name && name.GetValueKind() == JsonValueKind.String && name.GetValue<string>().Length > 0 ? name.GetValue<string>() : Path.GetFileNameWithoutExtension(file);

    static void Unchain(JsonObject timeline, string name, List<LibraryParamDecl> declared, IReadOnlyDictionary<string, JsonNode?>? valueOfParam, List<ChainedField> chained)
    {
        var tracks = (JsonArray)timeline["tracks"]!;
        for (var track = 0; track < tracks.Count; track++)
        {
            if (tracks[track]?["clips"] is not JsonArray clips) continue;
            for (var clip = 0; clip < clips.Count; clip++)
            {
                if (clips[clip] is not JsonObject row || row["data"] is not JsonObject data) continue;
                var start = row["start"]?.GetValue<uint>() ?? 0u;
                var where = new ChainedField(name, track, clip, start, row["namespace"]?.GetValue<string>() ?? "", row["type"]?.GetValue<string>() ?? "", "", "");
                var prior = chained.Count;
                UnchainFields(data, "", where, declared, valueOfParam, chained);
                if (chained.Count == prior) continue;
                for (var other = 0; other < clips.Count; other++)
                    if (other != clip && clips[other] is JsonObject candidate && (candidate["start"]?.GetValue<uint>() ?? 0u) == start)
                        throw new BakeDiagnosticException($"timeline '{name}' track {track}: param binding at tick {start} is ambiguous between clip {clip} ({where.ClipType}) and clip {other} ({candidate["type"]}); give the clips distinct starts or tracks.");
            }
        }
    }

    static void UnchainFields(JsonObject data, string prefix, ChainedField where, List<LibraryParamDecl> declared, IReadOnlyDictionary<string, JsonNode?>? valueOfParam, List<ChainedField> chained)
    {
        foreach (var key in data.Select(p => p.Key).ToList())
        {
            if (data[key] is not JsonObject value) continue;
            var path = prefix + key;
            if (!IsChain(value, out var param))
            {
                UnchainFields(value, path + ".", where, declared, valueOfParam, chained);
                continue;
            }
            if (!declared.Any(d => d.Name == param))
                throw new BakeDiagnosticException($"timeline '{where.Timeline}' track {where.Track} clip {where.Clip} field '{path}': param '{param}' is not declared; add {{\"name\": \"{param}\", \"type\": ...}} to tl.project.json params.");
            var fallback = valueOfParam != null && valueOfParam.TryGetValue(param, out var fixedValue) ? fixedValue?.DeepClone() : value["default"]?.DeepClone();
            if (fallback == null) data.Remove(key);
            else data[key] = fallback;
            if (valueOfParam == null) chained.Add(where with { FieldPath = path, Param = param });
        }
    }

    static bool IsChain(JsonObject value, out string param)
    {
        param = value["param"] is JsonValue p && p.GetValueKind() == JsonValueKind.String ? p.GetValue<string>() : "";
        return param.Length > 0 && value.All(e => e.Key == "param" || e.Key == "default");
    }

    static LibraryParam Locate(ChainedField field, List<LibraryParamDecl> declared, BakerAssemblyResolver resolver)
    {
        var where = $"timeline '{field.Timeline}' track {field.Track} clip {field.Clip} field '{field.FieldPath}'";
        var clipType = resolver.ResolveType(field.ClipNamespace, field.ClipType, null, where);
        var chain = new List<FieldInfo>();
        var owner = clipType;
        foreach (var name in field.FieldPath.Split('.'))
        {
            var info = owner.GetField(name, BindingFlags.Public | BindingFlags.Instance) ?? throw new BakeDiagnosticException($"{where}: '{owner.Name}' has no public field '{name}'.");
            chain.Add(info);
            owner = info.FieldType;
        }
        var leaf = chain[^1].FieldType;
        var kind = ParamKindOf(leaf) ?? throw new BakeDiagnosticException($"{where}: a {leaf.Name} field cannot be chained; chain a float, int, bool or enum field.");
        var decl = declared.First(d => d.Name == field.Param);
        if (decl.Type != kind) throw new BakeDiagnosticException($"{where}: param '{field.Param}' is {Spell(decl.Type)} but the field is {Spell(kind)}; declare the param as {Spell(kind)} or chain another field.");
        var (offset, width) = Measure(clipType, chain);
        return new LibraryParam { Name = field.Param, Track = checked((byte)field.Track), ClipStart = field.ClipStart, FieldOffset = checked((ushort)offset), Width = (byte)width };
    }

    internal static string Spell(ParamType type) => type switch { ParamType.Float => "float", ParamType.Bool => "bool", _ => "int" };

    internal static ParamType? ParamKindOf(Type leaf)
    {
        if (leaf == typeof(float)) return ParamType.Float;
        if (leaf == typeof(bool)) return ParamType.Bool;
        var integer = leaf.IsEnum ? Enum.GetUnderlyingType(leaf) : leaf;
        return integer == typeof(int) || integer == typeof(uint) || integer == typeof(short) || integer == typeof(ushort) || integer == typeof(byte) || integer == typeof(sbyte) ? ParamType.Int : null;
    }

    internal static (int Offset, int Width) Measure(Type clipType, IReadOnlyList<FieldInfo> chain)
    {
        var root = Array.CreateInstance(clipType, 1).GetValue(0)!;
        Set(root, chain, 0, AllOnes(chain[^1].FieldType));
        var bytes = (byte[])typeof(ParamPack).GetMethod(nameof(Raw), BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(clipType).Invoke(null, [root])!;
        var first = Array.FindIndex(bytes, b => b != 0);
        var last = Array.FindLastIndex(bytes, b => b != 0);
        return (first, last - first + 1);
    }

    static void Set(object box, IReadOnlyList<FieldInfo> chain, int depth, object value)
    {
        if (depth == chain.Count - 1)
        {
            chain[depth].SetValue(box, value);
            return;
        }
        var inner = chain[depth].GetValue(box)!;
        Set(inner, chain, depth + 1, value);
        chain[depth].SetValue(box, inner);
    }

    static object AllOnes(Type leaf)
    {
        if (leaf == typeof(float)) return BitConverter.Int32BitsToSingle(-1);
        if (leaf == typeof(bool)) return true;
        var integer = leaf.IsEnum ? Enum.GetUnderlyingType(leaf) : leaf;
        object ones = integer == typeof(byte) ? byte.MaxValue : integer == typeof(sbyte) ? (sbyte)-1 : integer == typeof(short) ? (short)-1 : integer == typeof(ushort) ? ushort.MaxValue : integer == typeof(uint) ? uint.MaxValue : -1;
        return leaf.IsEnum ? Enum.ToObject(leaf, ones) : ones;
    }

    static byte[] Raw<T>(object box) where T : unmanaged
    {
        var value = (T)box;
        return MemoryMarshal.AsBytes(new ReadOnlySpan<T>(ref value)).ToArray();
    }
}
