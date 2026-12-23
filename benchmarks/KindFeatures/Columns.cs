using System.Runtime.InteropServices;

namespace KindFeatures;

interface IColumn
{
    string? Diff(IColumn other);
    void Save(int frame);
    void Restore(int frame);
}

sealed class Column<T> : IColumn where T : unmanaged
{
    public readonly T[] Data;
    readonly T[][] _frames;

    public Column(int rows, int frames, T first = default)
    {
        Data = new T[rows];
        Array.Fill(Data, first);
        _frames = new T[frames][];
        for (var i = 0; i < frames; i++) _frames[i] = (T[])Data.Clone();
    }

    public string? Diff(IColumn other)
    {
        var mine = MemoryMarshal.AsBytes<T>(Data);
        var its = MemoryMarshal.AsBytes<T>(((Column<T>)other).Data);
        if (mine.SequenceEqual(its)) return null;
        var row = mine.CommonPrefixLength(its) / System.Runtime.CompilerServices.Unsafe.SizeOf<T>();
        return $"{typeof(T).Name}[{row}] new {Show(Data[row])} today {Show(((Column<T>)other).Data[row])}";
    }

    static string Show(T value) => string.Join(" ", typeof(T).GetFields().Select(f => f.Name + "=" + FormattableString.Invariant($"{f.GetValue(value)}")));

    public void Save(int frame) => Data.AsSpan().CopyTo(_frames[frame]);

    public void Restore(int frame) => _frames[frame].AsSpan().CopyTo(Data);
}
