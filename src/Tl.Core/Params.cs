namespace Tl;

public enum ParamType : byte { Float, Int, Bool }

public struct LibraryParamDecl
{
    public string Name;
    public ParamType Type;
}

public struct LibraryParam
{
    public string Name;
    public byte Track;
    public uint ClipStart;
    public ushort FieldOffset;
    public byte Width;
}

public unsafe struct ParamRows
{
    public int* Layouts;
    public int* Values;
    public byte* Slots;
    public int Stride;
    public int ParamCount;
    public int Count;

    public void Patch(byte* clip, ushort* binds, int entity)
    {
        if ((uint)entity >= (uint)Count) return;
        var layout = Layouts[entity];
        if (layout == 0) return;
        var slotOfParam = Slots + (nint)layout * ParamCount;
        var values = Values + (nint)entity * Stride;
        for (int i = 0, n = binds[0]; i < n; i++)
        {
            var bind = binds + 1 + i * 3;
            if (bind[0] >= ParamCount) continue;
            var slot = slotOfParam[bind[0]];
            if (slot == 0xFF) continue;
            var value = values[slot];
            var field = clip + bind[1];
            if (bind[2] == 1) *field = (byte)value;
            else if (bind[2] == 2) *(short*)field = (short)value;
            else *(int*)field = value;
        }
    }
}

public sealed unsafe class ParamTable : IDisposable
{
    ParamRows _rows;
    int _layoutCount = 1;

    public ParamTable(int paramCount, int slotsPerEntity, int entities)
    {
        if (paramCount < 0 || paramCount > 65535) throw new ArgumentOutOfRangeException(nameof(paramCount));
        if (slotsPerEntity < 1 || slotsPerEntity > 255) throw new ArgumentOutOfRangeException(nameof(slotsPerEntity));
        _rows.ParamCount = paramCount;
        _rows.Stride = slotsPerEntity;
        _rows.Slots = (byte*)NativeMemory.Alloc((nuint)Math.Max(1, paramCount));
        new Span<byte>(_rows.Slots, Math.Max(1, paramCount)).Fill(0xFF);
        Resize(entities);
    }

    public ParamRows Rows => _rows;

    public int AddLayout(ReadOnlySpan<ushort> paramOfSlot)
    {
        if (paramOfSlot.Length > _rows.Stride) throw new ArgumentException("Tl: a layout has more params than the table has slots per entity.");
        var count = _rows.ParamCount;
        var grown = (byte*)NativeMemory.Alloc((nuint)Math.Max(1, (_layoutCount + 1) * count));
        new Span<byte>(_rows.Slots, _layoutCount * count).CopyTo(new Span<byte>(grown, _layoutCount * count));
        var slotOfParam = new Span<byte>(grown + _layoutCount * count, count);
        slotOfParam.Fill(0xFF);
        for (var slot = 0; slot < paramOfSlot.Length; slot++)
        {
            if (paramOfSlot[slot] >= count) { NativeMemory.Free(grown); throw new ArgumentException("Tl: param id " + paramOfSlot[slot] + " is outside the library's params."); }
            slotOfParam[paramOfSlot[slot]] = (byte)slot;
        }
        NativeMemory.Free(_rows.Slots);
        _rows.Slots = grown;
        return _layoutCount++;
    }

    public void SetLayout(int entity, int layout)
    {
        if ((uint)entity >= (uint)_rows.Count) throw new ArgumentOutOfRangeException(nameof(entity));
        if ((uint)layout >= (uint)_layoutCount) throw new ArgumentOutOfRangeException(nameof(layout));
        _rows.Layouts[entity] = layout;
    }

    public int* ValuesOf(int entity) => (uint)entity < (uint)_rows.Count ? _rows.Values + (nint)entity * _rows.Stride : null;

    public void Resize(int entities)
    {
        if (entities < _rows.Count) throw new ArgumentOutOfRangeException(nameof(entities));
        var layouts = (int*)NativeMemory.AllocZeroed((nuint)Math.Max(1, entities) * 4);
        var values = (int*)NativeMemory.AllocZeroed((nuint)Math.Max(1, entities) * (nuint)_rows.Stride * 4);
        if (_rows.Count > 0)
        {
            Buffer.MemoryCopy(_rows.Layouts, layouts, (long)entities * 4, (long)_rows.Count * 4);
            Buffer.MemoryCopy(_rows.Values, values, (long)entities * _rows.Stride * 4, (long)_rows.Count * _rows.Stride * 4);
        }
        NativeMemory.Free(_rows.Layouts);
        NativeMemory.Free(_rows.Values);
        _rows.Layouts = layouts;
        _rows.Values = values;
        _rows.Count = entities;
    }

    public void Dispose()
    {
        NativeMemory.Free(_rows.Layouts);
        NativeMemory.Free(_rows.Values);
        NativeMemory.Free(_rows.Slots);
        _rows = default;
    }
}
