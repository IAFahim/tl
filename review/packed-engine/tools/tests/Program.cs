using System; using System.Linq; using System.Reflection; using System.Runtime.CompilerServices;
var a = Assembly.LoadFrom(args[0]);
var m = typeof(Unsafe).GetMethod("SizeOf");
foreach (var t in a.GetExportedTypes().Where(t => t.IsValueType && !t.IsEnum && !t.IsGenericTypeDefinition && !t.IsByRefLike).OrderBy(t => t.FullName, StringComparer.Ordinal)) Console.WriteLine($"{t.FullName} {m.MakeGenericMethod(t).Invoke(null, null)}");
