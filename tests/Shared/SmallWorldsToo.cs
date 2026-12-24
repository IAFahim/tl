using System.Reflection;
using System.Runtime.CompilerServices;
using Tl;

static class SmallWorldsToo
{
    [ModuleInitializer]
    internal static void PackEveryRowAndWakeEveryWorker()
    {
        Set(typeof(KindStore), "Few", 1);
        Set(typeof(KindStore), "Crowd", 1);
        Set(typeof(TlWorkers), "Patience", 0L);
    }

    static void Set(Type type, string name, object value) => type.GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, value);
}
