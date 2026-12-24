using Tl.Gen.CSharp.Analysis;
using Tl.Gen.CSharp.Model;

namespace Tl.Gen.CSharp;

internal static class JobEmitter
{
    internal static string Normalize(string content) => content.Replace("\r\n", "\n").Replace('\r', '\n');

    internal static IReadOnlyList<CompileArtifact> Emit(JobReadResult model, string id = "")
        => model.Consumers.Count == 0 ? [] : [new CompileArtifact($"TlConsumerBinding{id}.g.cs", $"internal static class TlConsumerBinding{id}\n{{\n}}\n")];
}
