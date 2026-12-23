using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MemoryBench;

public static class Host
{
    static readonly JsonSerializerOptions Format = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } };

    public static string Cpu => File.Exists("/proc/cpuinfo") ? File.ReadLines("/proc/cpuinfo").FirstOrDefault(static l => l.StartsWith("model name", StringComparison.Ordinal))?.Split(':')[1].Trim() ?? "unknown" : RuntimeInformation.ProcessArchitecture.ToString();

    public static string Commit { get; } = Git("rev-parse", "HEAD") + (Git("status", "--porcelain", "--untracked-files=no", "--", "src", "extensions").Length == 0 ? "" : "-dirty");

    public static string Line => $"engine {Commit[..Math.Min(8, Commit.Length)]}, {Cpu}, {Environment.ProcessorCount} cores, {RuntimeInformation.OSDescription}, .NET {Environment.Version}";

    static string Git(params string[] args)
    {
        var start = new ProcessStartInfo("git", args) { RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = AppContext.BaseDirectory };
        try
        {
            using var git = Process.Start(start)!;
            var text = git.StandardOutput.ReadToEnd().Trim();
            git.WaitForExit();
            return git.ExitCode == 0 ? text : "";
        }
        catch (System.ComponentModel.Win32Exception) { return ""; }
    }

    public static void Write(string path, string mode, string[] args, IReadOnlyList<object> rows)
        => File.WriteAllText(path, JsonSerializer.Serialize(new { Mode = mode, Command = string.Join(' ', args), Commit, Cpu, Cores = Environment.ProcessorCount, Os = RuntimeInformation.OSDescription, Dotnet = Environment.Version.ToString(), Workers = 1, Rows = rows }, Format));
}
