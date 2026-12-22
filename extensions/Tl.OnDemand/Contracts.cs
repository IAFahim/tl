using System.ComponentModel;

namespace Tl;

[AttributeUsage(AttributeTargets.Struct)]
public sealed class OnDemandAttribute : Attribute
{
}

[Flags]
[EditorBrowsable(EditorBrowsableState.Never)]
public enum OnDemandTraits : byte
{
    None = 0,
    Each = 1,
    Idle = 2,
    Adds = 4,
}

[EditorBrowsable(EditorBrowsableState.Never)]
public unsafe interface IOnDemandRow
{
    int KindCount { get; }
    void Kinds<TVisitor>(ref TVisitor visitor) where TVisitor : struct, IOnDemandVisitor;
    void Lanes(ref OnDemandLanes lanes);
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
    void Merge(in TDelta delta, void* row);
    void Add(ref TSum sum, in TDelta delta, long times);
    void Add(ref TSum sum, in TSum other, long times);
    TDelta Total(in TSum sum);
}

[EditorBrowsable(EditorBrowsableState.Never)]
public unsafe struct OnDemandLanes
{
    internal enum Shape : byte { I8, U8, I16, U16, I32, U32, I64, U64, F32, F64, Bool, Enum8, Enum16, Enum32, Enum64 }

    internal List<(int Offset, Shape Shape)> Items;

    byte* _row;

    public void Of(void* row) => _row = (byte*)row;
    void At(void* lane, Shape shape) => Items.Add(((int)((byte*)lane - _row), shape));
    public void Add(sbyte* at) => At(at, Shape.I8);
    public void Add(byte* at) => At(at, Shape.U8);
    public void Add(short* at) => At(at, Shape.I16);
    public void Add(ushort* at) => At(at, Shape.U16);
    public void Add(int* at) => At(at, Shape.I32);
    public void Add(uint* at) => At(at, Shape.U32);
    public void Add(long* at) => At(at, Shape.I64);
    public void Add(ulong* at) => At(at, Shape.U64);
    public void Add(float* at) => At(at, Shape.F32);
    public void Add(double* at) => At(at, Shape.F64);
    public void Add(bool* at) => At(at, Shape.Bool);
    public void Choice(void* at, int bytes) => At(at, bytes switch { 1 => Shape.Enum8, 2 => Shape.Enum16, 4 => Shape.Enum32, _ => Shape.Enum64 });
}
