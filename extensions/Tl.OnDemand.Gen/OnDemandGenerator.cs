using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Tl.Gen.CSharp.Analysis;

namespace Tl.Gen.CSharp;

[Generator(LanguageNames.CSharp)]
public sealed class OnDemandGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var rows = context.SyntaxProvider.ForAttributeWithMetadataName("Tl.OnDemandAttribute", static (node, _) => node is TypeDeclarationSyntax, static (syntax, _) => syntax.TargetSymbol.ToDisplayString()).Collect();
        var sources = rows.Combine(context.CompilationProvider).Select(static (pair, cancellation) => Read(pair.Left, pair.Right, cancellation)).WithComparer(Comparer.Instance);
        context.RegisterSourceOutput(sources, static (production, result) =>
        {
            foreach (var (name, text) in result.Sources) production.AddSource(name, SourceText.From(text, new UTF8Encoding(false)));
        });
        context.RegisterSourceOutput(sources.Combine(context.CompilationProvider), static (production, pair) =>
        {
            foreach (var diagnostic in pair.Left.Diagnostics)
                production.ReportDiagnostic(Diagnostic.Create(new DiagnosticDescriptor(diagnostic.Code, "Can't be read on demand", "{0}", "Tl.Generation", DiagnosticSeverity.Error, true, customTags: [WellKnownDiagnosticTags.NotConfigurable]),
                    Location.Create(((CSharpCompilation)pair.Right).SyntaxTrees[diagnostic.TreeIndex], new TextSpan(diagnostic.SpanStart, diagnostic.SpanLength)), diagnostic.Message));
        });
    }

    static Result Read(ImmutableArray<string> names, Compilation compilation, CancellationToken cancellation)
    {
        var rows = new List<OnDemandRow>();
        foreach (var name in names.Distinct().OrderBy(static n => n, StringComparer.Ordinal))
        {
            cancellation.ThrowIfCancellationRequested();
            var type = compilation.GetSymbolsWithName(name.Substring(name.LastIndexOf('.') + 1).Split('<')[0], SymbolFilter.Type, cancellation).OfType<INamedTypeSymbol>().FirstOrDefault(t => t.ToDisplayString() == name);
            if (type is not null && SystemReader.ReadOnDemand((CSharpCompilation)compilation, type, type.DeclaringSyntaxReferences[0].GetSyntax(cancellation)) is { } row) rows.Add(row);
        }
        var sources = rows.Where(static r => r.Diagnostics.Count == 0).Select(static r => ($"TlOnDemand.{r.Id}.g.cs", SystemEmitter.EmitOnDemand(r))).ToList();
        if (SystemEmitter.EmitOnDemandDerived(rows) is { Length: > 0 } derived) sources.Add(("TlOnDemand.Derived.g.cs", derived));
        return new(sources, [.. rows.SelectMany(static r => r.Diagnostics)]);
    }

    sealed record Result(IReadOnlyList<(string Name, string Text)> Sources, IReadOnlyList<DeclarationDiagnostic> Diagnostics);

    sealed class Comparer : IEqualityComparer<Result>
    {
        internal static readonly Comparer Instance = new();
        public bool Equals(Result? left, Result? right) => left is not null && right is not null && left.Sources.SequenceEqual(right.Sources) && left.Diagnostics.Select(static d => d.Fingerprint).SequenceEqual(right.Diagnostics.Select(static d => d.Fingerprint));
        public int GetHashCode(Result result) => result.Sources.Count;
    }
}
