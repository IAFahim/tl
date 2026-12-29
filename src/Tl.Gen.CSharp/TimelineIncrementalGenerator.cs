using System.Collections.Immutable;
using Microsoft.CodeAnalysis.Text;
using static Tl.Gen.CSharp.Analysis.SystemReader;

namespace Tl.Gen.CSharp;

#if NETSTANDARD2_0
[Generator(LanguageNames.CSharp)]
#endif
public sealed class TimelineIncrementalGenerator : IIncrementalGenerator
{
    internal const string TypeStep = "Tl.Type";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var types = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is TypeDeclarationSyntax syntax && TypeAnalyzer.IsCandidate(syntax),
                static (syntax, cancellation) => TypeAnalyzer.Analyze(syntax.SemanticModel, (TypeDeclarationSyntax)syntax.Node, cancellation))
            .WithTrackingName(TypeStep);
        var analysis = types.Collect()
            .Select(static (models, cancellation) => Analyze(models, cancellation))
            .WithComparer(AnalysisComparer.Instance)
            .WithTrackingName("Tl.Analysis");
        Register(context, analysis);
        IncrementalValuesProvider<SystemTypeModel?> Marked<TNode>(string name, SystemModelKind kind)
            => context.SyntaxProvider.ForAttributeWithMetadataName(name, static (node, _) => node is TNode, (marked, cancellation) => SystemReader.Marked(marked, kind, cancellation)).WithTrackingName(TypeStep);
        var models = Marked<TypeDeclarationSyntax>("Tl.TlKindAttribute", SystemModelKind.Kind).Collect();
        void Add(IncrementalValuesProvider<SystemTypeModel?> more) => models = models.Combine(more.Collect()).Select(static (pair, _) => pair.Left.AddRange(pair.Right));
        Add(Marked<TypeDeclarationSyntax>("Tl.TimelineKindAttribute", SystemModelKind.Kind));
        Add(Marked<TypeDeclarationSyntax>("Tl.TimelineSystemAttribute", SystemModelKind.System));
        Add(Marked<TypeDeclarationSyntax>("Tl.TlStateAttribute", SystemModelKind.State));
        Add(Marked<MethodDeclarationSyntax>("Tl.FeedsAttribute", SystemModelKind.Feeder));
        Add(Marked<MethodDeclarationSyntax>("Tl.PulseAttribute", SystemModelKind.Feeder));
        Add(context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is TypeDeclarationSyntax syntax && (syntax.Identifier.ValueText.StartsWith("TlCompiled_", StringComparison.Ordinal) || syntax.BaseList is not null && syntax.BaseList.Types.Any(candidate => Base(candidate.Type) is "ITlTrack" or "ITrack" or "IMarker")),
                static (syntax, cancellation) => TrackOf(syntax, cancellation))
            .WithTrackingName(TypeStep));
        var ordered = models.WithTrackingName("Tl.Models").Combine(context.CompilationProvider)
            .Select(static (pair, cancellation) => Order(pair.Left, pair.Right, cancellation))
            .WithComparer(ModelsComparer.Instance)
            .WithTrackingName("Tl.Ordered");
        var systemsOutput = ordered.Select(static (models, cancellation) => AnalyzeModels(models, cancellation))
            .WithComparer(AnalysisComparer.Instance)
            .WithTrackingName("Tl.Systems");
        Register(context, systemsOutput);
        var warnings = context.CompilationProvider.Select(static (compilation, cancellation) =>
            {
                cancellation.ThrowIfCancellationRequested();
                var list = new List<DeclarationDiagnostic>();
                if (compilation is CSharpCompilation csharp) Connections.Warn(csharp, list);
                return new Analysis(list, []);
            })
            .WithComparer(AnalysisComparer.Instance)
            .WithTrackingName("Tl.Warnings");
        Register(context, warnings);
        context.RegisterSourceOutput(context.CompilationProvider.Select(static (compilation, _) => GoesBackEmitter.Of(compilation)), static (production, source) =>
        {
            if (source is not null) production.AddSource(GoesBackEmitter.File, SourceText.From(source, new UTF8Encoding(false)));
        });
    }

    static string Base(TypeSyntax type) => type switch
    {
        IdentifierNameSyntax identifier => identifier.Identifier.Text,
        QualifiedNameSyntax qualified => qualified.Right.Identifier.Text,
        GenericNameSyntax generic => generic.Identifier.Text,
        _ => "",
    };
    static readonly Analysis Empty = new([], []);

    static Analysis AnalyzeModels(ImmutableArray<SystemTypeModel> ordered, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        if (ordered.Length == 0) return Empty;
        if (!ordered.Any(static model => model.Kind == SystemModelKind.Kind || model.Kind == SystemModelKind.Consumer && (model.Events is not null || model.Consumer?.Methods.Any(static method => method.Kind is ConsumerMethodKind.ExecuteActive or ConsumerMethodKind.OnClipStart or ConsumerMethodKind.OnClipEnd) == true || model.Diagnostics is { Count: > 0 }) || model.Derived is { Count: > 0 })) return Empty;
        var assemblyName = ordered[0].AssemblyName;
        var id = string.Concat((assemblyName.Length == 0 ? "Game" : assemblyName).Select(static c => char.IsLetterOrDigit(c) ? c : '_'));
        if (ordered.Any(model => model.Kind == SystemModelKind.Module && model.TypeName == "global::TlSystems.TlCompiled_" + id)) return Empty;
        var read = AssignModels(ordered, id);
        var artifacts = SystemGeneration.ArtifactsFor(read.Assignments, read.Diagnostics, read.AutoSource, assemblyName, id);
        return new Analysis(read.Diagnostics, artifacts);
    }

    static Analysis Analyze(ImmutableArray<TypeAnalysis?> models, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        var model = JobReader.Merge(models.Where(static analysis => analysis is not null).Select(static analysis => analysis!).ToList());
        var artifacts = model.Diagnostics.Count == 0
            ? JobEmitter.Emit(model).OrderBy(static artifact => artifact.RelativePath, StringComparer.Ordinal).ToArray()
            : [];
        return new Analysis(model.Diagnostics, artifacts);
    }

    static void Register(IncrementalGeneratorInitializationContext context, IncrementalValueProvider<Analysis> analysis)
    {
        context.RegisterSourceOutput(analysis, static (production, result) => Produce(production, result));
        context.RegisterSourceOutput(analysis.Combine(context.CompilationProvider), static (production, pair) => Report(production, pair.Left, pair.Right));
    }

    static void Produce(SourceProductionContext context, Analysis analysis)
    {
        foreach (var artifact in analysis.Artifacts)
            context.AddSource(artifact.RelativePath, SourceText.From(JobEmitter.Normalize(artifact.Content), new UTF8Encoding(false)));
    }

    static void Report(SourceProductionContext context, Analysis analysis, Compilation compilation)
    {
        var trees = ((CSharpCompilation)compilation).SyntaxTrees;
        foreach (var diagnostic in analysis.Diagnostics)
        {
            var severity = diagnostic.Severity;
            context.ReportDiagnostic(Diagnostic.Create(
                new DiagnosticDescriptor(diagnostic.Code, "Invalid timeline declaration", "{0}", "Tl.Generation", severity, true,
                    customTags: severity == DiagnosticSeverity.Error ? [WellKnownDiagnosticTags.NotConfigurable] : []),
                Location(diagnostic, trees), diagnostic.Message));
        }
    }

    static Location Location(DeclarationDiagnostic diagnostic, ImmutableArray<SyntaxTree> trees)
    {
        if (diagnostic.SpanStart < 0)
            return Microsoft.CodeAnalysis.Location.None;
        var span = new TextSpan(diagnostic.SpanStart, diagnostic.SpanLength);
        if ((uint)diagnostic.TreeIndex < (uint)trees.Length && span.End <= trees[diagnostic.TreeIndex].Length)
            return Microsoft.CodeAnalysis.Location.Create(trees[diagnostic.TreeIndex], span);
        return Microsoft.CodeAnalysis.Location.Create(
            diagnostic.File,
            span,
            new LinePositionSpan(
                new LinePosition(diagnostic.Line - 1, diagnostic.Column - 1),
                new LinePosition(diagnostic.EndLine - 1, diagnostic.EndColumn - 1)));
    }

    internal sealed record Analysis(
        IReadOnlyList<DeclarationDiagnostic> Diagnostics,
        IReadOnlyList<CompileArtifact> Artifacts)
    {
        internal string Fingerprint { get; } = string.Join("\0", Diagnostics.Select(static d => d.Fingerprint)
            .Concat(Artifacts.Select(static a => a.RelativePath + "\0" + a.Content)));
    }

    internal sealed class ModelsComparer : IEqualityComparer<ImmutableArray<SystemTypeModel>>
    {
        internal static readonly ModelsComparer Instance = new();
        public bool Equals(ImmutableArray<SystemTypeModel> left, ImmutableArray<SystemTypeModel> right) => left.SequenceEqual(right);
        public int GetHashCode(ImmutableArray<SystemTypeModel> value) => value.Length;
    }

    internal sealed class AnalysisComparer : IEqualityComparer<Analysis>
    {
        internal static readonly AnalysisComparer Instance = new();
        public bool Equals(Analysis? left, Analysis? right) => ReferenceEquals(left, right) || left is not null && right is not null && left.Fingerprint == right.Fingerprint;
        public int GetHashCode(Analysis value) => StringComparer.Ordinal.GetHashCode(value.Fingerprint);
    }
}
