using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Tl;
using Tl.Gen.Tlb;
using Tl.Params;

return Cli.Run(args);

static class Cli
{
    const string Usage = "Usage:\n  tl-params library <dir|tl.project.json> --assembly <dll>... [--out game.tlib] [--ids Timelines.g.cs] [--namespace Game]\n  tl-params dump <game.tlib>";

    public static int Run(string[] args)
    {
        try
        {
            if (args.Length >= 2 && args[0] == "library") return Library(args);
            if (args.Length == 2 && args[0] == "dump") { Console.Write(ParamDump.Text(File.ReadAllBytes(args[1]))); return 0; }
            Console.Error.WriteLine(Usage);
            return 1;
        }
        catch (Exception error) when (error is BakeDiagnosticException or InvalidOperationException or ArgumentException or IOException)
        {
            Console.Error.WriteLine("Error: " + error.Message);
            return 1;
        }
    }

    static int Library(string[] args)
    {
        var project = args[1];
        var assemblies = new List<string>();
        string? outPath = null, idsPath = null;
        var ns = "Game";
        for (var i = 2; i < args.Length; i++)
        {
            var value = i + 1 < args.Length ? args[i + 1] : throw new ArgumentException($"Missing argument for {args[i]}");
            switch (args[i])
            {
                case "--assembly" or "-a": assemblies.Add(value); break;
                case "--out": outPath = value; break;
                case "--ids": idsPath = value; break;
                case "--namespace": ns = value; break;
                default: throw new ArgumentException($"Unexpected argument '{args[i]}'.\n{Usage}");
            }
            i++;
        }
        if (assemblies.Count == 0) throw new ArgumentException("tl-params library needs --assembly <game dll>.");
        var library = ParamPack.Pack(project, assemblies);
        var folder = Directory.Exists(project) ? project : Path.GetDirectoryName(Path.GetFullPath(project))!;
        outPath ??= Path.Combine(folder, "game.tlib");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
        File.WriteAllBytes(outPath, library.Bytes);
        var digest = Convert.ToHexString(SHA256.HashData(library.Bytes)).ToLowerInvariant();
        if (idsPath != null)
        {
            var ids = Tl.Bake.LibraryPack.EmitIds(ns, library.Timelines.Select(n => (n, "")).ToList(), digest, library.TickRate);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(idsPath))!);
            File.WriteAllText(idsPath, ids);
        }
        Console.WriteLine($"library: {library.Timelines.Count} timelines, {library.Params.Count} params, {library.Chained.Count} chained fields, {library.Bytes.Length} bytes, digest {digest[..16]} -> {outPath}");
        return 0;
    }
}

public static class ParamDump
{
    public static string Text(byte[] library)
    {
        var text = new StringBuilder();
        var version = BinaryPrimitives.ReadUInt32LittleEndian(library.AsSpan(4));
        if (version != 3) return "params: none\n";
        var section = library.AsSpan((int)BinaryPrimitives.ReadUInt32LittleEndian(library.AsSpan(36)), (int)BinaryPrimitives.ReadUInt32LittleEndian(library.AsSpan(40)));
        var paramCount = (int)BinaryPrimitives.ReadUInt32LittleEndian(section[4..]);
        var entryCount = (int)BinaryPrimitives.ReadUInt32LittleEndian(section[8..]);
        var entryAt = 16 + paramCount * 8;
        var nameAt = entryAt + entryCount * 12;
        var names = new string[paramCount];
        var types = new ParamType[paramCount];
        for (var d = 0; d < paramCount; d++)
        {
            var decl = section.Slice(16 + d * 8);
            names[d] = Encoding.UTF8.GetString(section.Slice(nameAt + (int)BinaryPrimitives.ReadUInt32LittleEndian(decl), BinaryPrimitives.ReadUInt16LittleEndian(decl[4..])));
            types[d] = (ParamType)decl[6];
            text.Append($"param {d} {names[d]} {ParamPack.Spell(types[d])}\n");
        }
        var manifestAt = (int)BinaryPrimitives.ReadUInt32LittleEndian(library.AsSpan(12));
        for (var e = 0; e < entryCount; e++)
        {
            var row = section.Slice(entryAt + e * 12);
            var timeline = BinaryPrimitives.ReadUInt16LittleEndian(row);
            var manifest = library.AsSpan(manifestAt + (timeline - 1) * 32);
            var timelineName = Encoding.UTF8.GetString(library.AsSpan((int)BinaryPrimitives.ReadUInt32LittleEndian(manifest[8..]), (int)BinaryPrimitives.ReadUInt32LittleEndian(manifest[12..])));
            var param = BinaryPrimitives.ReadUInt16LittleEndian(row[10..]);
            text.Append($"timeline {timelineName} track {row[2]} clip at tick {BinaryPrimitives.ReadUInt32LittleEndian(row[4..])} bytes {BinaryPrimitives.ReadUInt16LittleEndian(row[8..])}+{row[3]} <- {names[param]}\n");
        }
        return text.ToString();
    }
}
