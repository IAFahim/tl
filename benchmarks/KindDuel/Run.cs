using System.Runtime.Loader;

var threads = new Thread[2];
for (var i = 0; i < 2; i++)
{
    var (me, dll) = (i, args[i]);
    var context = new AssemblyLoadContext("arm" + i);
    context.Resolving += (c, name) =>
    {
        var path = Path.Combine(Path.GetDirectoryName(dll)!, name.Name + ".dll");
        return name.Name != "Gate" && File.Exists(path) ? c.LoadFromAssemblyPath(path) : null;
    };
    var entry = context.LoadFromAssemblyPath(dll).EntryPoint!;
    threads[i] = new Thread(() => { Gate.Me = me; entry.Invoke(null, [args[2..]]); }, 64 << 20);
}
foreach (var thread in threads) thread.Start();
foreach (var thread in threads) thread.Join();
