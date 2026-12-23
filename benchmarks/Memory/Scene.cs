using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Tl;

namespace MemoryBench;

public interface IScene : IDisposable
{
    string Name { get; }
    TimelineWorld World { get; }
    PlaybackTable Players { get; }
    KindStore Store { get; }
    IReadOnlyList<Kept> Columns { get; }
    IEnumerable<nint> Blocks { get; }
    IEnumerable<object> Events { get; }
    void Step(long tick);
}

public abstract class Kept(string name)
{
    public string Name { get; } = name;
    public abstract long Bytes { get; }
    public abstract void In(RewindBuffer buffer);
    public abstract void Save(Span<byte> to);
    public abstract void Load(ReadOnlySpan<byte> from);
}

public sealed class Kept<T>(T[] data) : Kept(typeof(T).Name) where T : unmanaged
{
    public override long Bytes => (long)data.Length * Unsafe.SizeOf<T>();
    public override void In(RewindBuffer buffer) => buffer.Keep(data);
    public override void Save(Span<byte> to) => MemoryMarshal.AsBytes(data.AsSpan()).CopyTo(to);
    public override void Load(ReadOnlySpan<byte> from) => from.CopyTo(MemoryMarshal.AsBytes(data.AsSpan()));
}

public sealed unsafe class KeptBlock(string name, nint at, long bytes) : Kept(name)
{
    public override long Bytes => bytes;
    public override void In(RewindBuffer buffer) => buffer.Keep((byte*)at, checked((int)bytes));
    public override void Save(Span<byte> to) => new ReadOnlySpan<byte>((void*)at, (int)bytes).CopyTo(to);
    public override void Load(ReadOnlySpan<byte> from) => from.CopyTo(new Span<byte>((void*)at, (int)bytes));
}
