using System.ComponentModel;

namespace Tl;

[AttributeUsage(AttributeTargets.Struct)]
public sealed class OnDemandAttribute(params string[] unrelatedKinds) : Attribute
{
    public string[] UnrelatedKinds { get; } = unrelatedKinds;
}

[Flags]
[EditorBrowsable(EditorBrowsableState.Never)]
public enum OnDemandTraits : byte
{
    None = 0,
    Each = 1,
    Idle = 2,
    Adds = 4,
    Folds = 8,
    Marks = 16,
    Reads = 32,
    Sets = 64,
}

[EditorBrowsable(EditorBrowsableState.Never)]
public unsafe interface IOnDemandRow
{
    int KindCount { get; }
    string Known { get; }
    (ulong, ulong, int, int, string, string)[] Shapes { get; }
    void Kinds<TVisitor>(ref TVisitor visitor) where TVisitor : struct, IOnDemandVisitor;
    ulong Column<T>(out int offset) where T : unmanaged;
}

[EditorBrowsable(EditorBrowsableState.Never)]
public interface IOnDemandVisitor
{
    void Visit<TKind, TValue, TDelta, TSum>(int kind, ulong columns, TKind code)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum>
        where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged;
}

[EditorBrowsable(EditorBrowsableState.Never)]
public unsafe interface IOnDemandKind<TValue, TDelta, TSum>
    where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
{
    string Id { get; }
    string Feeders { get; }
    OnDemandTraits Traits { get; }
    bool Evaluate(int feeder, LibraryStep* step, LibraryTimeline* timeline, ushort tick, bool backward, FrameFlags extra, void* marker, out TValue value);
    int MarkerBytes(int feeder);
    void Combine(ref TValue total, in TValue next);
    void Apply(in TValue total, void* row);
    void Idle(void* row);
    void Delta(in TValue value, out TDelta delta);
    void Merge(in TDelta delta, void* sample, void* row);
    void Add(ref TSum sum, in TDelta delta, long times);
    void Add(ref TSum sum, in TSum other, long times);
    TDelta Total(in TSum sum);
    bool Rough(in TSum sum);
}
