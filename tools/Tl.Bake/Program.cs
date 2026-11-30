using Tl.Gen.Tlb;

namespace Tl.Bake;

public static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            if (args is ["library", ..])
                return LibraryPack.Run(args[1..]);

            if (args is ["bake", ..])
                return BakeCommand(args[1..]);

            if (args is ["run", ..])
                return RunCommand.Run(args[1..]);

            if (args is ["inspect", ..])
                return InspectCommand.Run(args[1..], Console.Out);

            if (args is ["decode", ..])
                return DecodeCommand.Run(args[1..]);

            if (args is ["kinds", ..])
                return KindsPack.Run(args[1..]);

            if (args is ["--json", ..])
                return Json(args);

            if (args is ["--watch", ..])
                return WatchMode.Run(args, Console.Out);

            if (args is ["--strip", ..])
                return Strip(args);

            if (args is ["--report", ..])
                return Report(args);

            if (args is ["--inspect", ..])
                return Inspect(args);

            if (args is ["--help" or "-h" or "help"])
            {
                Console.WriteLine("tl library <dir> --assembly Game.dll --out game.tlib --ids Timelines.g.cs\ntl bake|run|decode|inspect|kinds|--json|--watch|--strip|--report ...\nhttps://github.com/IAFahim/tl#authoring");
                return 0;
            }

            return Bake(args);
        }
        catch (BakeDiagnosticException ex)
        {
            Console.Error.WriteLine($"Diagnostic error: {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static int BakeCommand(string[] args)
    {
        var rest = new List<string>();
        string? output = null, sources = null;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] is "-o" or "--out" && i + 1 < args.Length) output = args[++i];
            else if (args[i] == "--emit-sources" && i + 1 < args.Length) sources = args[++i];
            else rest.Add(args[i]);
        }
        var input = rest.FirstOrDefault(a => !a.StartsWith('-'));
        if (input != null && (Directory.Exists(input) || input.EndsWith("tl.project.json", StringComparison.Ordinal)))
        {
            if (output != null) rest.AddRange(["--out", output]);
            rest.AddRange(sources == null ? ["--no-sources"] : ["--ids", Path.Combine(sources, "Timelines.g.cs")]);
            return LibraryPack.Run([.. rest]);
        }
        if (sources != null) return LibraryPack.Fail("--emit-sources needs a project.", false);
        if (output != null && input != null) rest.Insert(rest.IndexOf(input) + 1, output);
        return Bake([.. rest]);
    }

    private static int Json(string[] args)
    {
        var assemblyPaths = new List<string>();
        for (var i = 1; i < args.Length; i++)
        {
            if (args[i] == "--assembly" || args[i] == "-a")
            {
                if (i + 1 >= args.Length)
                {
                    Console.Error.WriteLine("Error: Missing argument for --assembly");
                    return 1;
                }
                assemblyPaths.Add(args[++i]);
            }
            else
            {
                Console.Error.WriteLine($"Error: Unexpected argument '{args[i]}'");
                return 1;
            }
        }

        if (assemblyPaths.Count == 0)
        {
            Console.Error.WriteLine("Error: --json requires at least one --assembly path");
            return 1;
        }

        var resolver = new BakerAssemblyResolver(assemblyPaths);
        Console.Write(TlbIntrospection.Introspect(resolver.ReferencedAssemblies));
        return 0;
    }

    private static int Bake(string[] args)
    {
        if (args.Length == 0)
        {
            var guessed = Lazy.FindSingleJson(Directory.GetCurrentDirectory());
            if (guessed == null) return 1;
            args = [guessed];
        }

        string? inputPath = null;
        string? outputPath = null;
        string? cacheDir = null;
        var autoNamespace = false;
        var assemblyPaths = new List<string>();

        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--assembly" || args[i] == "-a")
            {
                if (i + 1 >= args.Length)
                {
                    Console.Error.WriteLine("Error: Missing argument for --assembly");
                    return 1;
                }
                assemblyPaths.Add(args[++i]);
            }
            else if (args[i] == "--auto")
            {
                autoNamespace = true;
            }
            else if (args[i] == "--cache")
            {
                if (i + 1 >= args.Length)
                {
                    Console.Error.WriteLine("Error: Missing argument for --cache");
                    return 1;
                }
                cacheDir = args[++i];
            }
            else if (inputPath == null)
            {
                inputPath = args[i];
            }
            else if (outputPath == null)
            {
                outputPath = args[i];
            }
            else
            {
                Console.Error.WriteLine($"Error: Unexpected argument '{args[i]}'");
                return 1;
            }
        }

        if (inputPath == null)
        {
            Console.Error.WriteLine("Usage: tl [input.json [output.tlb]] [--assembly <path>]... [--cache <dir>] [--auto]");
            Console.Error.WriteLine("       tl bake <tl.project.json|dir|input.json> [-o <out>] [--assembly <path>]... [--emit-sources <dir>]");
            Console.Error.WriteLine("       tl decode <input.tlb|game.tlib> [-o <out.json|dir>] --assembly <path>...");
            Console.Error.WriteLine("       " + RunCommand.Usage);
            Console.Error.WriteLine("       tl inspect <game.tlib> <timeline> [--pulses] [--markers]");
            Console.Error.WriteLine("       tl library <dir> [--assembly <path>]... [--out game.tlib] [--ids Timelines.g.cs] [--namespace Game] [--auto] [--diagnostics json]");
            Console.Error.WriteLine("       tl kinds --library <dir> --namespace <ns> [--out Kinds.g.cs] [--assembly <path>]... [--auto] [--diagnostics json]");
            Console.Error.WriteLine("       tl --strip <input.tlb> <output.tlb>");
            Console.Error.WriteLine("       tl --report <input.tlb>");
            Console.Error.WriteLine("       tl --inspect <input.tlb>");
            Console.Error.WriteLine("       tl --json --assembly <path>...");
            Console.Error.WriteLine("       tl --watch <input.json> <output.tlb> [--assembly <path>]... [--debounce <ms>] [--auto]");
            Console.Error.WriteLine("With only an input, output defaults beside it and the assembly is discovered from the JSON's types.");
            return 1;
        }
        outputPath ??= Lazy.DefaultOutput(inputPath);

        if (!File.Exists(inputPath))
        {
            Console.Error.WriteLine($"Error: Input file '{inputPath}' does not exist.");
            return 1;
        }

        if (assemblyPaths.Count == 0)
        {
            var discovered = Lazy.FindAssembly(inputPath, autoNamespace);
            if (discovered == null) return 1;
            assemblyPaths.Add(discovered);
        }

        var jsonBytes = File.ReadAllBytes(inputPath);
        var assemblyBytes = new List<byte[]>(assemblyPaths.Count);
        foreach (var path in assemblyPaths)
        {
            if (!File.Exists(path))
            {
                Console.Error.WriteLine($"Error: Referenced assembly file not found: '{path}'");
                return 1;
            }
            assemblyBytes.Add(File.ReadAllBytes(path));
        }

        byte[]? key = null;
        string? tlbEntry = null;
        if (cacheDir != null)
        {
            key = BakeCacheKey.Compute(jsonBytes, assemblyBytes, strip: false);
            tlbEntry = Path.Combine(cacheDir, Convert.ToHexString(key) + ".tlb");
            if (File.Exists(tlbEntry))
            {
                CopyFresh(tlbEntry, outputPath);
                Console.WriteLine($"cache: hit {BakeCacheKey.Prefix(key)}");
                return 0;
            }
        }

        var resolver = new BakerAssemblyResolver(assemblyPaths);
        var bytes = TimelineBaker.BakeJson(jsonBytes, resolver, autoNamespace);

        WriteOutput(outputPath, bytes);

        if (cacheDir != null)
        {
            Directory.CreateDirectory(cacheDir);
            File.WriteAllBytes(tlbEntry!, bytes);
            Console.WriteLine($"cache: miss {BakeCacheKey.Prefix(key!)}");
        }

        return 0;
    }

    private static int Strip(string[] args)
    {
        if (args.Length != 3)
        {
            Console.Error.WriteLine("Usage: tl --strip <input.tlb> <output.tlb>");
            return 1;
        }

        if (!File.Exists(args[1]))
        {
            Console.Error.WriteLine($"Error: Input file '{args[1]}' does not exist.");
            return 1;
        }

        WriteOutput(args[2], TlbMetadata.Strip(File.ReadAllBytes(args[1])));
        return 0;
    }

    private static int Report(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Usage: tl --report <input.tlb>");
            return 1;
        }

        if (!File.Exists(args[1]))
        {
            Console.Error.WriteLine($"Error: Input file '{args[1]}' does not exist.");
            return 1;
        }

        Console.Write(TlbReport.Report(File.ReadAllBytes(args[1])));
        return 0;
    }

    private static int Inspect(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Usage: tl --inspect <input.tlb>");
            return 2;
        }

        if (!File.Exists(args[1]))
        {
            Console.Error.WriteLine($"Error: Input file '{args[1]}' does not exist.");
            return 2;
        }

        try
        {
            Console.Write(TlbInspection.Inspect(File.ReadAllBytes(args[1])));
            return 0;
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine($"Asset error: {ex.Message}");
            return 3;
        }
    }

    private static void CopyFresh(string cachedPath, string targetPath)
    {
        var bytes = File.ReadAllBytes(cachedPath);
        if (File.Exists(targetPath) && bytes.AsSpan().SequenceEqual(File.ReadAllBytes(targetPath)))
            return;
        WriteOutput(targetPath, bytes);
    }

    private static void WriteOutput(string outputPath, byte[] bytes)
    {
        var dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        File.WriteAllBytes(outputPath, bytes);
    }
}
