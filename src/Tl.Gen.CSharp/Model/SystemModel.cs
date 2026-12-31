namespace Tl.Gen.CSharp.Model;

internal enum SystemFieldKind : byte
{
    Column,
    ColumnReadOnly,
    Context,
    Requests,
    Events,
}

internal sealed record SystemField(string Name, string TypeName, SystemFieldKind Kind, string ElementTypeName);

internal sealed record SystemDecl(string TypeName, bool IsRef, ulong SystemKey, IReadOnlyList<SystemField> Fields);

internal enum ConsumerMethodKind : byte
{
    Fold,
    ExecuteActive,
    OnClipStart,
    OnClipEnd,
    Feeder,
}

internal enum ConsumerParamKind : byte
{
    Frame,
    MarkerFrame,
    FoldFeed,
    FoldResult,
    Column,
    ColumnReadOnly,
    Context,
    Requests,
    Events,
}

internal sealed record ConsumerParam(string Name, string TypeName, string Modifier, ConsumerParamKind Kind, int FoldIndex)
{
    public bool ByValue { get; init; }
}

internal sealed record ConsumerMethod(ConsumerMethodKind Kind, IReadOnlyList<ConsumerParam> Params, IReadOnlyList<string> FoldTypes, IReadOnlyList<int> FoldSizes);

internal enum FeederTrigger : byte
{
    Span,
    Start,
    End,
    Marker,
}

internal sealed record FeederDecl(string KindName, FeederTrigger Trigger, string MethodName, string ConsumerMetadata, string ValueTypeName, ConsumerMethod Method)
{
    public string FlagRead { get; init; } = "";
    public bool Pure { get; init; }
}

internal enum DerivedKind : byte { None, Sum, Set, While }

internal enum DerivedFieldKind : byte { Integer, Float, Boolean, Other }

internal sealed record DerivedField(string Name, DerivedFieldKind Kind);

internal sealed record LaneField(string Path, string Type);

internal sealed record LaneRead(int Param, string Path, string Type, bool Write);

internal sealed record LaneCode(IReadOnlyList<LaneRead> Reads, string Code);

internal sealed record KindDecl(
    string Name,
    string TypeName,
    string ValueTypeName,
    bool Each,
    int Accepts,
    int Order,
    string Group,
    IReadOnlyList<ConsumerParam> ApplyParams,
    IReadOnlyList<string> MemberSystems)
{
    public bool Foreign { get; init; }
    public string Id { get; init; } = "";
    public IReadOnlyList<ConsumerParam>? IdleParams { get; init; }
    public DerivedKind Derived { get; init; }
    public IReadOnlyList<DerivedField> DerivedFields { get; init; } = [];
    public bool Sets { get; init; }
    public bool Associative { get; init; }
    public bool Inferred { get; init; }
    public bool Ordered { get; init; }
    public bool Precombined { get; init; }
    public bool PrecombinedPulses { get; init; }
    public bool Listed { get; init; }
    public bool Cued { get; init; }
    public bool ListedPulses { get; init; }
    public bool Pulsed => PrecombinedPulses || ListedPulses;
    public bool TakesRef { get; init; }
    public int Monoid { get; init; }
    public bool Linear { get; init; }
    public bool InTurn { get; init; }
    public bool Steady { get; init; }
    public bool MayBeNull => ValueTypeName.EndsWith("?", StringComparison.Ordinal);
    public bool Adds { get; init; }
    public LaneCode? Lanes { get; init; }
    public IReadOnlyList<LaneField> LaneFields { get; init; } = [];
}

internal sealed record SystemConsumer(
    string ConsumerTypeName,
    string TrackTypeName,
    string ClipTypeName,
    string MarkerTypeName,
    bool IsMarker,
    bool TrackBlendable,
    ulong PairKey,
    IReadOnlyList<string> MemberSystems,
    IReadOnlyList<ConsumerMethod> Methods,
    IReadOnlyList<DeclarationDiagnostic> Diagnostics)
{
    public IReadOnlyList<FeederDecl> Feeders { get; init; } = [];
    public bool ClipBlendable { get; init; }
    public ulong Layout { get; init; }
}

internal sealed record SystemAssignment(
    SystemDecl System,
    IReadOnlyList<SystemConsumer> Consumers,
    IReadOnlyList<DeclarationDiagnostic> Diagnostics)
{
    public IReadOnlyList<KindDecl> Kinds { get; init; } = [];
    public bool Parallel { get; init; } = true;
}
