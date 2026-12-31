using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.PackageManager;
using UnityEngine.Assemblies;

namespace Tl.Testing
{
    static class Libraries
    {
        const string Core = "Tl.Core";

        public static IEnumerable<Assembly> All => CurrentAssemblies.GetLoadedAssemblies();

        public static IEnumerable<Assembly> Of(Assembly tests, string[] referenced)
            => Loaded(References(tests).Concat(referenced).Append(tests.GetName().Name)).Where(library => library == tests || UsesTl(library) && IsProvenHere(library, tests));

        public static IEnumerable<Assembly> WithSamples(Assembly tests)
            => All.Where(one => one == tests || References(one).Contains(typeof(GoesBack).Assembly.GetName().Name));

        public static Assembly[] Behind(IEnumerable<Assembly> used)
        {
            var found = new HashSet<Assembly>();
            var next = new Queue<Assembly>(used);
            while (next.Count > 0)
            {
                var one = next.Dequeue();
                if (!UsesTl(one) || !found.Add(one)) continue;
                foreach (var library in Loaded(References(one))) next.Enqueue(library);
            }
            return found.ToArray();
        }

        static IEnumerable<string> References(Assembly one) => one.IsDynamic ? Array.Empty<string>() : one.GetReferencedAssemblies().Select(name => name.Name);

        static IEnumerable<Assembly> Loaded(IEnumerable<string> names)
        {
            var wanted = new HashSet<string>(names);
            return All.Where(one => wanted.Contains(one.GetName().Name));
        }

        static bool UsesTl(Assembly one) => References(one).Contains(Core) && !one.GetName().Name.StartsWith("Tl.Unity.Bake", StringComparison.Ordinal) && one != typeof(Tl.Unity.TlLibrary).Assembly && one != typeof(GoesBack).Assembly;

        static bool IsProvenHere(Assembly library, Assembly tests)
        {
            var package = PackageInfo.FindForAssembly(library);
            if (package == null || package.name == PackageInfo.FindForAssembly(tests)?.name) return true;
            return package.source is PackageSource.Embedded or PackageSource.Local && !ProvesItself(package);
        }

        static bool ProvesItself(PackageInfo package)
            => Directory.EnumerateFiles(package.resolvedPath, "*.asmdef", SearchOption.AllDirectories).Any(file => File.ReadAllText(file).Contains("\"Tl.Unity.Testing\"", StringComparison.Ordinal));
    }
}
