using Microsoft.CodeAnalysis;

namespace Tl.Gen.CSharp.Analysis;

public sealed record DeclarationDiagnostic(
    string File,
    int Line,
    int Column,
    string Code,
    string Message)
{
    internal int TreeIndex { get; init; } = -1;
    internal int SpanStart { get; init; } = -1;
    internal int SpanLength { get; init; }
    internal int EndLine { get; init; }
    internal int EndColumn { get; init; }

    internal DiagnosticSeverity Severity => Code switch
    {
        "TLGEN115" => DiagnosticSeverity.Info,
        "TLGEN98" or "TLGEN107" or "TLGEN113" or "TLGEN114" or "TLGEN117" => DiagnosticSeverity.Warning,
        _ => DiagnosticSeverity.Error,
    };

    internal string Fingerprint => $"{File}\0{TreeIndex}\0{Line}\0{Column}\0{Code}\0{Message}\0{SpanStart}\0{SpanLength}\0{EndLine}\0{EndColumn}";

    public override string ToString() => $"{File}({Line},{Column}): error {Code}: {Message}";
}
