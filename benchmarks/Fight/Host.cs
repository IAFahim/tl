using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

#if FIGHT_FUSED
namespace FightFused;
#else
namespace Fight;
#endif

static class Host
{
    const string Info = "/proc/cpuinfo";

    public static string Processor { get; } = Read();
    public static string Runtime => RuntimeInformation.FrameworkDescription;
    public static int VectorBits => Vector512.IsHardwareAccelerated ? 512 : Vector256.IsHardwareAccelerated ? 256 : 128;

    static string Read()
    {
        var name = File.Exists(Info) ? File.ReadLines(Info).FirstOrDefault(static l => l.StartsWith("model name", StringComparison.Ordinal)) : Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER");
        return name == null ? RuntimeInformation.ProcessArchitecture.ToString() : name[(name.IndexOf(':') + 1)..].Trim();
    }
}
