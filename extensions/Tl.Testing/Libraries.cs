using System.Reflection;
using System.Text.Json;

namespace Tl.Testing;

static class Libraries
{
    public static Assembly[] All => AppDomain.CurrentDomain.GetAssemblies();

    public static IEnumerable<Assembly> Of(Assembly tests, string[] referenced)
    {
        var packages = FromPackages();
        return Behind([tests, .. referenced.Select(Assembly.Load)]).Where(library => library == tests || !packages.Contains(library.GetName().Name!));
    }

    public static IEnumerable<Assembly> WithSamples(Assembly tests)
        => All.Append(tests).Distinct().Where(one => one == tests || !one.IsDynamic && one.GetReferencedAssemblies().Any(name => name.Name == typeof(GoesBack).Assembly.GetName().Name));

    public static Assembly[] Behind(IEnumerable<Assembly> used)
    {
        var found = new HashSet<Assembly>();
        var next = new Queue<Assembly>(used);
        while (next.Count > 0)
        {
            var one = next.Dequeue();
            if (!UsesTl(one) || !found.Add(one)) continue;
            foreach (var name in one.GetReferencedAssemblies())
                if (!name.Name!.StartsWith("System", StringComparison.Ordinal)) next.Enqueue(Assembly.Load(name));
        }
        return [.. found];
    }

    static bool UsesTl(Assembly one) => one != typeof(GoesBack).Assembly && one != typeof(RewindBuffer).Assembly && one != typeof(Tl.Gen.Tlb.LibraryBake).Assembly
        && one.GetReferencedAssemblies().Any(name => name.Name == typeof(TimelineWorld).Assembly.GetName().Name);

    static HashSet<string> FromPackages()
    {
        var found = new HashSet<string>();
        foreach (var path in ((string?)AppContext.GetData("APP_CONTEXT_DEPS_FILES") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!File.Exists(path)) continue;
            using var deps = JsonDocument.Parse(File.ReadAllBytes(path));
            foreach (var library in deps.RootElement.GetProperty("libraries").EnumerateObject())
                if (library.Value.GetProperty("type").GetString() == "package") Add(deps.RootElement, library.Name, found);
        }
        return found;
    }

    static void Add(JsonElement deps, string library, HashSet<string> found)
    {
        foreach (var target in deps.GetProperty("targets").EnumerateObject())
            if (target.Value.TryGetProperty(library, out var one) && one.TryGetProperty("runtime", out var files))
                foreach (var file in files.EnumerateObject()) found.Add(Path.GetFileNameWithoutExtension(file.Name));
    }
}
