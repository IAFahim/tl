using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Threading;

using static Tl.LibraryError;
using static Tl.LibraryLayout;

namespace Tl;

internal enum LibraryError : byte
{
    None = 0,
    Truncated = 1,
    BadMagic = 2,
    BadVersion = 3,
    SizeMismatch = 4,
    BadOffsets = 5,
    SectionsOutOfBounds = 6,
    TooManyTimelines = 7,
    KindSectionOutOfBounds = 8,
    DigestFailure = 9,
    DigestMismatch = 10,
    ManifestIdNotDense = 11,
    ManifestNameOutOfBounds = 12,
    ManifestNameNotUtf8 = 13,
    ManifestNameOrder = 14,
    ManifestBlobOutOfBounds = 15,
    ManifestChannelOutOfRange = 16,
    TimelineInvalid = 17,
    ChannelMismatch = 18,
    UnknownNext = 19,
    KindSection = 20,
    Text = 21,
    ParamSection = 22,
}

public sealed unsafe partial class TimelineWorld : IDisposable
{
    internal LibraryView _view;
    internal bool _ownsView;
    byte* _base;
    readonly List<nint> _arenas = new();
    internal static long NativeBlockCount;
    static long _playbackEpoch;
    internal static ulong NextPlaybackEpoch() => (ulong)Interlocked.Increment(ref _playbackEpoch);
    internal ulong PlaybackEpoch { get; private set; }
    internal ulong ClipEpoch;
    uint _manifestOff;
    int _manifestCount;
    uint _paramOff;
    ulong* _chained;
    int _chainedCount;
    readonly Dictionary<ulong, (ulong Layout, long Track, long Clip)> _baked = new();
    (ulong, ulong, int, int, string, string)[][] _fits = [];

    [EditorBrowsable(EditorBrowsableState.Never)]
    public void Expect((ulong Key, ulong Layout, int Track, int Clip, string TrackName, string ClipName)[] shapes)
    {
        foreach (var seen in _fits) if (seen == shapes) return;
        foreach (var s in shapes)
        {
            if (!_baked.TryGetValue(s.Key, out var b)) continue;
            var track = b.Track != s.Track || b.Layout != 0 && (uint)b.Layout != (uint)s.Layout;
            if (track || b.Clip != s.Clip || b.Layout != 0 && b.Layout != s.Layout)
                throw new InvalidOperationException($"The fields of '{(track ? s.TrackName : s.ClipName)}' changed since the library was baked; bake it again with tl.");
        }
        _fits = [.. _fits, shapes];
    }

    void Record(ulong key, (ulong, long, long) shape)
    {
        if (!_baked.TryAdd(key, shape) && _baked[key] != shape) _baked[key] = (0, -1, 0);
    }

    static uint U32(ReadOnlySpan<byte> s, int o = 0) => LibraryLayout.U32(s, o);
    static uint U32(byte* p, int o = 0) => U32(new ReadOnlySpan<byte>(p + o, 4));
    static ushort U16(ReadOnlySpan<byte> s, int o) => BinaryPrimitives.ReadUInt16LittleEndian(s.Slice(o));

    public string NameOf(ushort timeline)
    {
        if (timeline == 0 || timeline > _manifestCount) return "";
        var at = _base + _manifestOff + (timeline - 1) * 32;
        return Encoding.UTF8.GetString(_base + U32(at, 8), (int)U32(at, 12));
    }

    public ushort Find(string name)
    {
        var lo = 0;
        var hi = _manifestCount - 1;
        while (name != null && lo <= hi)
        {
            var mid = (lo + hi) >> 1;
            var order = string.CompareOrdinal(NameOf((ushort)(mid + 1)), name);
            if (order == 0) return (ushort)(mid + 1);
            if (order < 0) lo = mid + 1;
            else hi = mid - 1;
        }
        return 0;
    }

    struct MarkerTable
    {
        public void* Values;
        public int Stride, Count;
    }

    MarkerTable* _markers;
    int _markersCapacity;

    internal int MarkerEpoch;

    internal void RegisterMarkers(ushort timeline, void* values, int stride, int count)
    {
        if (values == null) throw new ArgumentNullException(nameof(values));
        if (stride <= 0 || count < 0) throw new ArgumentOutOfRangeException(nameof(stride));
        if (timeline >= _markersCapacity)
        {
            var capacity = Math.Max(timeline + 1, Math.Max(64, _markersCapacity * 2));
            var next = (MarkerTable*)TrackZero((nuint)capacity * (nuint)sizeof(MarkerTable));
            new Span<MarkerTable>(_markers, _markersCapacity).CopyTo(new Span<MarkerTable>(next, capacity));
            TrackFree(_markers);
            _markers = next;
            _markersCapacity = capacity;
        }
        MarkerEpoch++;
        _markers[timeline] = new MarkerTable { Values = values, Stride = stride, Count = count };
    }

    internal bool TryResolveMarker(ushort timeline, uint marker, int size, out byte* value)
    {
        value = null;
        if (timeline >= _markersCapacity) return false;
        var table = _markers[timeline];
        if (marker >= (uint)table.Count || size > table.Stride) return false;
        value = (byte*)table.Values + (nuint)marker * (nuint)table.Stride;
        return true;
    }

    internal void ClearMarkers()
    {
        if (_markers == null) return;
        TrackFree(_markers);
        _markers = null;
        _markersCapacity = 0;
    }

    static void* TrackAlloc(nuint size)
    {
        var p = NativeMemory.AlignedAlloc(size, 64);
        Interlocked.Increment(ref NativeBlockCount);
        return p;
    }

    static void* TrackZero(nuint size)
    {
        var p = TrackAlloc(size);
        NativeMemory.Clear(p, size);
        return p;
    }

    static void TrackFree(void* p)
    {
        if (p == null) return;
        NativeMemory.AlignedFree(p);
        Interlocked.Decrement(ref NativeBlockCount);
    }
    public TimelineWorld(ReadOnlySpan<byte> library) => LoadLibrary(library);

    public LibraryView View
    {
        get
        {
            _glideViewEscaped = true;
            return _view;
        }
    }
    public LibraryView SystemView => _view;

    internal void AdoptView(LibraryView view)
    {
        _glideViewEscaped = true;
        Free();
        _view = view;
        _view.NoNext = true;
        for (var i = 0; i < view.TimelineCount && _view.NoNext; i++) _view.NoNext = view.Timelines[i].Next == 0;
    }

    public void Reload(ReadOnlySpan<byte> library)
    {
        Validate(library);
        var same = _base != null && library[^32..].SequenceEqual(new(_base + _view.ByteCount - 32, 32));
        var epoch = ClipEpoch;
        Free();
        LoadLibrary(library, false);
        if (same) ClipEpoch = epoch;
    }

    public void Dispose()
    {
        Free();
        GC.SuppressFinalize(this);
    }

    ~TimelineWorld() => Free();

    void Free()
    {
        ClearMarkers();
        if (_ownsView)
        {
            if (_view.Timelines != null)
            {
                for (var i = 0; i < _view.TimelineCount; i++)
                {
                    var tl = _view.Timelines + i;
                    if (tl->Stages != null)
                    {
                        for (var s = 0; s < tl->StageCount; s++)
                            if (tl->Stages[s].Steps != null) { TrackFree(tl->Stages[s].Steps); break; }
                        TrackFree(tl->Stages);
                    }
                    TrackFree(tl->Events);
                    TrackFree(tl->EventTickBits);
                    TrackFree(tl->Binds);
                }
                TrackFree(_view.Timelines);
            }
            TrackFree(_view.Texts);
            TrackFree(_base);
            foreach (var arena in _arenas) TrackFree((void*)arena);
            _arenas.Clear();
            _ownsView = false;
        }
        _view = new() { Version = _view.Version, NoNext = _view.NoNext };
        _base = null;
        _paramOff = 0;
        TrackFree(_chained);
        _chained = null;
        _chainedCount = _manifestCount = 0;
        _baked.Clear();
        _fits = [];
        PlaybackEpoch = NextPlaybackEpoch();
        ClipEpoch = PlaybackEpoch;
    }

    internal static LibraryError Check(ReadOnlySpan<byte> library, out int offset) => Check(library, out offset, out _);

    internal static LibraryError Check(ReadOnlySpan<byte> library, out int offset, out string message)
    {
        (var e, offset, message) = CheckCore(library);
        return e;
    }

    static (LibraryError, int, string) CheckCore(ReadOnlySpan<byte> library)
    {
        if (library.Length < 96) return (Truncated, 0, "game.tlib truncated.");
        if (U32(library) != LibraryMagic) return (BadMagic, 0, "game.tlib magic invalid; rebake with current tl.");
        var version = U32(library, 4);
        if (version - 1u > 2u) return (BadVersion, 4, "game.tlib version invalid; rebake with current tl.");
        var count = U32(library, 8);
        var manifestOff = U32(library, 12);
        var blobOff = U32(library, 16);
        var total = U32(library, 20);
        if (total != (uint)library.Length) return (SizeMismatch, 20, "game.tlib size mismatch.");
        if (total < 32) return (Truncated, 20, "game.tlib truncated.");
        if (manifestOff < 64 || manifestOff % 8 != 0 || blobOff % 8 != 0) return (BadOffsets, 12, "game.tlib offsets must be 8-aligned.");
        if (manifestOff + count * 32u > blobOff || blobOff > total - 32u) return (SectionsOutOfBounds, 12, "game.tlib sections out of bounds.");
        if (count > 65535) return (TooManyTimelines, 8, "game.tlib declares more than 65535 timelines.");
        uint kindOff = version > 1u ? U32(library, 28) : 0u, kindLen = U32(library, 32);
        var kinds = version == 2u || kindOff != 0;
        if (kinds && (kindOff % 8 != 0 || kindOff < blobOff || kindLen < 64 || (ulong)kindOff + kindLen > total - 32u))
            return (KindSectionOutOfBounds, 28, "game.tlib kind section out of bounds; rebake with current tl.");
        var digestAt = (int)(total - 32u);
        Span<byte> calc = stackalloc byte[32];
        HashSha256(library.Slice(0, digestAt), calc);
        if (!library.Slice(digestAt).SequenceEqual(calc)) return (DigestMismatch, digestAt, "game.tlib digest mismatch; file is corrupt or truncated.");
        if (count == 0) return (None, -1, "");
        var durations = new LibraryTimeline[count];
        Dictionary<ulong, string>? texts = null;
        var utf8Names = new UTF8Encoding(false, true);
        string? prev = null;
        var nextNameAt = (ulong)manifestOff + count * 32ul;
        for (uint i = 0; i < count; i++)
        {
            var at = (int)(manifestOff + i * 32u);
            var id = U32(library, at);
            var channel = U32(library, at + 4);
            var nameOff = U32(library, at + 8);
            var nameLen = U32(library, at + 12);
            var tlbOff = U32(library, at + 16);
            var tlbLen = U32(library, at + 20);
            if (id != i + 1) return (ManifestIdNotDense, at, $"game.tlib manifest entry {i} id {id} is not dense manifest order (expected {i + 1}).");
            var nameEnd = (ulong)nameOff + nameLen;
            if (nameOff < nextNameAt || nameEnd > blobOff) return (ManifestNameOutOfBounds, at, $"game.tlib manifest entry {i} name out of bounds or out of order.");
            nextNameAt = nameEnd;
            string name;
            try { name = utf8Names.GetString(library.Slice((int)nameOff, (int)nameLen)); }
            catch { return (ManifestNameNotUtf8, at, $"game.tlib manifest entry {i} name is not valid UTF-8."); }
            if (prev != null && string.CompareOrdinal(prev, name) >= 0) return (ManifestNameOrder, at, $"game.tlib manifest names must sort ordinally (entry {i} '{name}' breaks order).");
            prev = name;
            if (tlbOff % 8 != 0 || tlbOff < blobOff || (ulong)tlbOff + tlbLen > total - 32u)
                return (ManifestBlobOutOfBounds, at, $"game.tlib manifest entry {i} '{name}' blob out of bounds.");
            if (channel > 65535) return (ManifestChannelOutOfRange, at, $"game.tlib manifest entry {i} channel out of range.");
            var blob = library.Slice((int)tlbOff, (int)tlbLen);
            try { TimelineRef.Validate(blob); }
            catch (ArgumentException ex) { return (TimelineInvalid, (int)tlbOff, $"game.tlib timeline '{name}': {ex.Message}"); }
            catch { return (TimelineInvalid, (int)tlbOff, $"game.tlib timeline '{name}' is invalid."); }
            durations[i].Duration = U32(blob, 12);
            var blobVersion = U32(blob, 4);
            var blobChannel = blobVersion == 6 ? U32(blob, 56) : 0u;
            var blobNext = blobVersion == 6 ? U32(blob, 52) : 0u;
            if (channel != blobChannel) return (ChannelMismatch, (int)tlbOff, $"game.tlib manifest entry '{name}' channel {channel} does not match timeline channel {blobChannel}.");
            if (blobNext > count) return (UnknownNext, (int)tlbOff, "game.tlib timeline has unknown next id; file is corrupt or truncated.");
            var textCount = TimelineRef.TextCount(blob, out var textAt);
            for (var t = 0; t < textCount; t++)
            {
                var row = textAt + t * TimelineRef.TextRowBytes;
                var key = BinaryPrimitives.ReadUInt64LittleEndian(blob.Slice(row));
                var utf8 = blob.Slice((int)U32(blob, row + 8), (int)U32(blob, row + 12));
                string text;
                try { text = utf8Names.GetString(utf8); }
                catch { return (LibraryError.Text, (int)tlbOff + row, $"game.tlib timeline '{name}' text is not valid UTF-8."); }
                if (Keying.Of(text) != key) return (LibraryError.Text, (int)tlbOff + row, $"game.tlib timeline '{name}' text '{text}' does not match its key; rebake it.");
                texts ??= new Dictionary<ulong, string>();
                if (texts.TryGetValue(key, out var known) && known != text) return (LibraryError.Text, (int)tlbOff + row, $"game.tlib texts '{known}' and '{text}' share one key; reword one of them.");
                texts[key] = text;
            }
        }
        if (version == 3u && ParamsInvalid(library, blobOff, total, count, utf8Names) is { } bad) return (ParamSection, 36, bad);
        if (kinds)
        {
            try
            {
                fixed (byte* libPtr = library)
                fixed (LibraryTimeline* tlsPtr = durations)
                    KindSectionReader.Create(libPtr + kindOff, kindLen, (int)count, tlsPtr);
            }
            catch (ArgumentException ex) { return (KindSection, (int)kindOff, ex.Message); }
            catch { return (KindSection, (int)kindOff, "game.tlib kind section invalid; rebake with current tl."); }
        }
        return (None, -1, "");
    }

    static void Validate(ReadOnlySpan<byte> library)
    {
        if (Check(library, out _, out var msg) != None) throw new ArgumentException(msg);
    }

    void LoadLibrary(ReadOnlySpan<byte> library, bool validate = true)
    {
        if (validate) Validate(library);
        PlaybackEpoch = NextPlaybackEpoch();
        var version = U32(library, 4);
        var count = U32(library, 8);
        var manifestOff = U32(library, 12);
        var total = U32(library, 20);
        var kindOff = version > 1u ? U32(library, 28) : 0u;
        _base = (byte*)TrackAlloc((nuint)library.Length);
        _ownsView = true;
        fixed (byte* src = library) Buffer.MemoryCopy(src, _base, library.Length, library.Length);
        _view.Version = version;
        _view.TimelineCount = (int)count;
        _view.ByteCount = total;
        _view.Kinds = default;
        _manifestOff = manifestOff;
        _manifestCount = (int)count;
        _view.NoNext = true;
        if (count == 0) { _view.Timelines = null; return; }
        var timelines = (LibraryTimeline*)TrackZero((nuint)(count * (uint)sizeof(LibraryTimeline)));
        _view.Timelines = timelines;
        for (uint i = 0; i < count; i++)
        {
            var at = (int)(manifestOff + i * 32u);
            var id = U32(library, at);
            var tlbOff = U32(library, at + 16);
            BuildTimeline(timelines + i, (ushort)id, _base + tlbOff);
            _view.NoNext &= timelines[i].Next == 0;
        }
        if (version == 3u) StampParams(timelines, count, _paramOff = U32(library, 36));
        if (kindOff != 0) _view.Kinds = KindSectionReader.CreateView(_base + kindOff, U32(library, 32), (int)count);
        for (uint i = 0; i < count; i++) MarkSetLoop(in _view.Kinds, timelines + i, _view.Kinds.Timelines + i);
        for (var f = 0; f < _view.Kinds.FeederCount; f++)
            if (_view.Kinds.Feeders[f].Layout != 0) Record(_view.Kinds.Feeders[f].SourceKey, (_view.Kinds.Feeders[f].Layout, 0, 0));
        LoadTexts(manifestOff, count);
    }

    static void MarkSetLoop(in KindSectionView kinds, LibraryTimeline* tl, LibraryKindTimeline* on)
    {
        for (var e = 0; !kinds.IsEmpty && tl->Loop == 1 && on->KindMask != 0 && e < on->EventCount; e++)
        {
            var ev = kinds.Events(on)[e];
            var feeder = kinds.Feeders[ev.Feeder];
            var kind = kinds.Kinds[feeder.Kind];
            if (feeder.Trigger == 0 && kind.Accepts == 0 && kind.GroupNameLength == 0 && kinds.Windows(on)[ev.Window].End == tl->Duration) tl->Loop = 2;
        }
    }

    void LoadTexts(uint manifestOff, uint count)
    {
        var rows = new List<LibraryText>();
        for (uint i = 0; i < count; i++)
        {
            var at = (int)(manifestOff + i * 32u);
            var tlbOff = U32(_base, at + 16);
            var blob = new ReadOnlySpan<byte>(_base + tlbOff, (int)U32(_base, at + 20));
            var textCount = TimelineRef.TextCount(blob, out var textAt);
            for (var t = 0; t < textCount; t++)
            {
                var row = textAt + t * TimelineRef.TextRowBytes;
                rows.Add(new LibraryText { Key = BinaryPrimitives.ReadUInt64LittleEndian(blob.Slice(row)), Length = (int)U32(blob, row + 12), Utf8 = _base + tlbOff + U32(blob, row + 8) });
            }
        }
        if (rows.Count == 0) return;
        rows.Sort((a, b) => a.Key.CompareTo(b.Key));
        var texts = (LibraryText*)TrackAlloc((nuint)(rows.Count * sizeof(LibraryText)));
        var n = 0;
        foreach (var row in rows)
            if (n == 0 || texts[n - 1].Key != row.Key)
                texts[n++] = row;
        _view.Texts = texts;
        _view.TextCount = n;
    }

    public string Text(TlText text)
    {
        var utf8 = LibraryViewReader.Text(in _view, text);
        return utf8.IsEmpty ? "" : Encoding.UTF8.GetString(utf8);
    }

    void BuildTimeline(LibraryTimeline* tl, ushort id, byte* blob)
    {
        var header = (NativeHeader*)blob;
        uint markerOff = 0, markerCount = 0;
        if (header->Version == 6)
        {
            tl->Next = (ushort)U32(blob, 52);
            tl->Channel = (ushort)U32(blob, 56);
            tl->Hold = (byte)(U32(blob, 60) & 1u);
            markerOff = U32(blob, 64);
            markerCount = U32(blob, 68);
        }
        tl->Id = id;
        tl->Loop = (byte)(header->Loops != 0 ? 1 : 0);
        tl->Duration = header->Duration;
        var stageCount = header->StageCount;
        tl->StageCount = (int)stageCount;
        if (stageCount == 0) return;
        var stages = (LibraryStage*)TrackZero((nuint)(stageCount * (uint)sizeof(LibraryStage)));
        tl->Stages = stages;
        var pairs = (NativePair*)(blob + header->PairOffset);
        for (uint p = 0; p < header->PairCount; p++) Record(pairs[p].Key, (pairs[p].Layout, pairs[p].TrackValueBytes, pairs[p].ClipValueBytes));
        var source = (NativeStage*)(blob + header->StageOffset);
        var totalSteps = 0;
        for (uint s = 0; s < stageCount; s++)
        {
            stages[s].Start = source[s].Start;
            stages[s].End = source[s].End;
            totalSteps += stages[s].StepCount = (int)source[s].ProgramCount;
        }
        var flat = totalSteps > 0 ? (LibraryStep*)TrackZero((nuint)(totalSteps * (uint)sizeof(LibraryStep))) : null;
        var cursor = 0;
        for (uint s = 0; s < stageCount; s++)
        {
            var program = (NativeStep*)(blob + source[s].ProgramOffset);
            var progCount = source[s].ProgramCount;
            stages[s].Steps = progCount > 0 ? flat + cursor : null;
            for (uint k = 0; k < progCount; k++)
            {
                var pair = program[k].Pair;
                var row = (SlotRow*)(blob + program[k].Slot);
                flat[cursor++] = new()
                {
                    Pair = pair,
                    PairKey = pairs[pair].Key,
                    TrackIndex = row->TrackIndex,
                    WindowStart = row->WindowStart,
                    WindowEnd = row->WindowEnd,
                    FactorStart = row->FactorStart,
                    FactorSpan = row->FactorSpan,
                    TrackValueIndex = row->TrackValueIndex,
                    FirstValueIndex = row->FirstValueIndex,
                    SecondValueIndex = row->SecondValueIndex,
                    FrameRow = row,
                };
            }
        }
        var markers = blob + markerOff;
        BuildEvents(tl, markers, markerCount, totalSteps, flat);
        MaterializeSteps(tl, markers, pairs, header->PairCount, flat, totalSteps, markerCount);
    }
    static nuint Align16(nuint v) => (v + 15u) & ~(nuint)15u;

    const string Bad = "game.tlib params section invalid; rebake with current tl.";

    static string? ParamsInvalid(ReadOnlySpan<byte> library, uint blobOff, uint total, uint timelines, UTF8Encoding utf8Names)
    {
        var off = U32(library, 36);
        var len = U32(library, 40);
        if (off % 8 != 0 || off < blobOff || len < ParamHead || (ulong)off + len > total - 32u) return Bad;
        var s = library.Slice((int)off, (int)len);
        var paramCount = U32(s, 4);
        var entryCount = U32(s, 8);
        var nameBytes = U32(s, 12);
        var entryAt = ParamHead + (ulong)paramCount * ParamDecl;
        var nameAt = entryAt + (ulong)entryCount * ParamRow;
        if (U32(s) != ParamMagic || paramCount > 65535 || nameAt + nameBytes > len) return Bad;
        for (var d = 0; d < (int)paramCount; d++)
        {
            var at = ParamHead + d * ParamDecl;
            if (s[at + 6] > (byte)ParamType.Bool || U16(s, at + 4) == 0 || (ulong)U32(s, at) + U16(s, at + 4) > nameBytes) return Bad;
            try { utf8Names.GetCharCount(s.Slice((int)nameAt + (int)U32(s, at), U16(s, at + 4))); }
            catch (DecoderFallbackException) { return Bad; }
        }
        var previous = 0ul;
        for (var e = 0; e < (int)entryCount; e++)
        {
            var at = (int)entryAt + e * ParamRow;
            var timeline = U16(s, at);
            var param = U16(s, at + 10);
            var key = (ulong)timeline << 40 | (ulong)s[at + 2] << 32 | (ulong)U32(s, at + 4) << 16 | U16(s, at + 8);
            if (timeline == 0 || timeline > timelines || param >= paramCount || U32(s, at + 4) > 65535 || (e > 0 && key <= previous)) return Bad;
            if (!LibraryAssembler.ParamFits((ParamType)s[ParamHead + param * ParamDecl + 6], s[at + 3])) return Bad;
            previous = key;
        }
        return null;
    }

    void StampParams(LibraryTimeline* timelines, uint count, uint off)
    {
        var section = _base + off;
        var entryAt = ParamHead + (int)U32(section, 4) * ParamDecl;
        var entryCount = (int)U32(section, 8);
        var lo = 0;
        var binds = new List<ushort>();
        var chained = new SortedSet<ulong>();
        for (var i = 0; i < (int)count; i++)
        {
            var hi = lo;
            while (hi < entryCount && *(ushort*)(section + entryAt + hi * ParamRow) == i + 1) hi++;
            if (hi == lo) continue;
            var tl = timelines + i;
            binds.Clear();
            binds.Add(0);
            for (var s = 0; s < tl->StageCount; s++)
                for (var k = 0; k < tl->Stages[s].StepCount; k++)
                {
                    var step = tl->Stages[s].Steps + k;
                    step->FirstBind = BindList(binds, section + entryAt, lo, hi, (byte)step->TrackIndex, step->WindowStart);
                    if (step->FactorSpan != 0 && step->FactorStart != step->WindowStart)
                        step->SecondBind = BindList(binds, section + entryAt, lo, hi, (byte)step->TrackIndex, step->FactorStart);
                    if ((step->FirstBind | step->SecondBind) == 0) continue;
                    step->FoldLane = null;
                    chained.Add(step->PairKey);
                }
            if (binds.Count > 65535) throw new ArgumentException($"game.tlib timeline {i + 1} chains too many fields.");
            tl->Binds = (ushort*)TrackAlloc((nuint)binds.Count * 2);
            for (var b = 0; b < binds.Count; b++) tl->Binds[b] = binds[b];
            lo = hi;
        }
        if (chained.Count == 0) return;
        _chained = (ulong*)TrackAlloc((nuint)chained.Count * 8);
        foreach (var key in chained) _chained[_chainedCount++] = key;
    }

    static ushort BindList(List<ushort> binds, byte* entries, int lo, int hi, byte track, uint clipStart)
    {
        var head = binds.Count;
        binds.Add(0);
        for (var e = lo; e < hi; e++)
        {
            var row = entries + e * ParamRow;
            if (row[2] != track || *(uint*)(row + 4) != clipStart) continue;
            binds[head]++;
            binds.Add(*(ushort*)(row + 10));
            binds.Add(*(ushort*)(row + 8));
            binds.Add(row[3]);
        }
        if (binds[head] != 0) return (ushort)head;
        binds.RemoveAt(head);
        return 0;
    }

    public bool Chains(ulong pairKey)
    {
        for (var i = 0; i < _chainedCount; i++)
            if (_chained[i] == pairKey) return true;
        return false;
    }

    public int ParamCount => _paramOff == 0 ? 0 : (int)U32(_base + _paramOff, 4);

    public int ParamOf(string name)
    {
        for (var d = 0; d < ParamCount; d++)
            if (ParamName(d) == name) return d;
        return -1;
    }

    byte* Decl(int param) => _base + _paramOff + ParamHead + param * ParamDecl;

    public string ParamName(int param) => (uint)param < (uint)ParamCount ? Encoding.UTF8.GetString(Decl(ParamCount) + U32(_base + _paramOff, 8) * ParamRow + U32(Decl(param)), *(ushort*)(Decl(param) + 4)) : "";

    public ParamType ParamTypeOf(int param) => (uint)param < (uint)ParamCount ? (ParamType)Decl(param)[6] : ParamType.Float;

    static byte* NextMarker(byte* row) => row + 16 + ((U32(row, 4) + 3u) & ~3u);

    void MaterializeSteps(LibraryTimeline* tl, byte* markers, NativePair* pairs, uint pairCount, LibraryStep* flat, int totalSteps, uint markerCount)
    {
        var duration = (ushort)tl->Duration;
        var registry = _systems ??= new SystemRegistry();
        registry.RefreshModules();
        uint width = 0;
        var row = markers;
        for (uint m = 0; m < markerCount; m++, row = NextMarker(row)) width = Math.Max(width, U32(row, 4));
        var stride = Math.Max(8u, width + 7u & ~7u);
        var total = Layout(null) + Align16((nuint)markerCount * stride);
        if (total == 0) return;
        var arena = (byte*)TrackZero(total);
        _arenas.Add((nint)arena);
        var table = arena + Layout(arena);
        row = markers;
        for (uint m = 0; m < markerCount; m++, row = NextMarker(row))
            Copy(row + 16, table + m * stride, U32(row, 4));
        if (markerCount != 0) MarkerTableRegistry.Register(this, tl->Id, table, (int)stride, (int)markerCount);

        nuint Layout(byte* block)
        {
            nuint offset = 0;
            for (var i = 0; i < totalSteps; i++)
            {
                var step = flat + i;
                if (block != null) step->FrameRow = step->FoldLane = null;
                if (step->Pair >= pairCount) continue;
                var pair = pairs + step->Pair;
                var track = pair->TrackValueBytes;
                var clip = pair->ClipValueBytes;
                var second = step->FactorSpan != 0 ? clip : 0u;
                var frame = block + offset;
                var first = frame + track;
                var next = second != 0 ? first + clip : first;
                offset += Align16(track + clip + second);
                if (block != null)
                {
                    step->FrameRow = frame;
                    var clips = (byte*)pair + pair->ClipPoolOffset;
                    Copy((byte*)pair + pair->TrackPoolOffset + (nuint)step->TrackValueIndex * track, frame, track);
                    Copy(clips + (nuint)step->FirstValueIndex * clip, first, clip);
                    if (second != 0) Copy(clips + (nuint)step->SecondValueIndex * clip, next, clip);
                }
                var window = step->WindowEnd > step->WindowStart ? step->WindowEnd - step->WindowStart : 0u;
                if (window == 0 || !registry.TryGet(step->PairKey, out var entry)) continue;
                var lane = entry.Module.FoldLaneBytes(entry.Index);
                if (lane <= 0) continue;
                var lanes = block + offset;
                offset += Align16((nuint)window * 2u * (uint)lane);
                if (block == null) continue;
                step->FoldLane = lanes;
                for (uint w = 0; w < window; w++)
                {
                    var tick = step->WindowStart + w;
                    float blend = step->FactorSpan == 0 ? 0f : step->FactorSpan <= 1 ? 0.5f : unchecked(tick - step->FactorStart) / (float)unchecked(step->FactorSpan - 1);
                    var at = lanes + (nuint)w * 2u * (uint)lane;
                    for (var side = 0; side < 2; side++)
                        entry.Module.FoldStep(entry.Index, frame, first, next, blend, (ushort)tick, (ushort)window, (ushort)w, (ushort)step->TrackIndex, duration, (sbyte)(1 - 2 * side), at + (nuint)side * (uint)lane);
                }
            }
            return offset;
        }
    }

    static void Copy(byte* from, byte* to, uint size) => new ReadOnlySpan<byte>(from, (int)size).CopyTo(new Span<byte>(to, (int)size));

    void BuildEvents(LibraryTimeline* tl, byte* markers, uint markerCount, int totalSteps, LibraryStep* flat)
    {
        if (tl->Duration == 0) return;
        tl->EventTickBits = (ulong*)TrackZero(((tl->Duration + 63u) >> 6) * 8u);
        var cap = totalSteps * 2 + (int)markerCount;
        if (cap == 0) return;
        var events = new List<LibraryEvent>(cap);
        for (var i = 0; i < totalSteps; i++)
        {
            var step = flat + i;
            events.Add(new() { Tick = step->WindowStart, StepIndex = i, Marker = uint.MaxValue });
            var end = step->WindowEnd > 0 ? step->WindowEnd - 1u : 0u;
            if (end != step->WindowStart) events.Add(new() { Tick = end, Kind = 1, StepIndex = i, Marker = uint.MaxValue });
        }
        for (uint m = 0; m < markerCount; m++, markers = NextMarker(markers))
            events.Add(new() { Tick = U32(markers), Kind = 2, StepIndex = -1, Marker = m });
        events.Sort(CompareEvents);
        if (events.Count == 0) return;
        tl->Events = (LibraryEvent*)TrackAlloc((nuint)events.Count * (nuint)sizeof(LibraryEvent));
        foreach (var entry in events)
        {
            if (tl->EventCount != 0 && CompareEvents(tl->Events[tl->EventCount - 1], entry) == 0) continue;
            tl->Events[tl->EventCount++] = entry;
            if (entry.Tick < tl->Duration) tl->EventTickBits[entry.Tick >> 6] |= 1ul << (int)entry.Tick;
        }
    }

    static int CompareEvents(LibraryEvent a, LibraryEvent b)
        => (a.Tick, a.Kind, a.StepIndex, a.Marker).CompareTo((b.Tick, b.Kind, b.StepIndex, b.Marker));

    internal static void HashSha256(ReadOnlySpan<byte> src, Span<byte> dst){Span<uint> s=stackalloc uint[8],k=stackalloc uint[64],w=stackalloc uint[64];for(int n=2,i=0;i<64;n++){bool p=true;for(int d=2;d*d<=n;d++)if(n%d==0){p=false;break;}if(p){if(i<8){var q=Math.Sqrt(n);s[i]=(uint)((q-Math.Floor(q))*4294967296.0);}var r=Math.Pow(n,1.0/3.0);k[i++]=(uint)((r-Math.Floor(r))*4294967296.0);}}Span<byte> t=stackalloc byte[128];t.Clear();int full=src.Length&~63,rem=src.Length-full,pad=rem<56?64:128;src.Slice(full).CopyTo(t);t[rem]=0x80;for(int i=0;i<8;i++)t[pad-8+i]=(byte)(((ulong)src.Length<<3)>>(56-i*8));uint R(uint v,int n)=>(v>>n)|(v<<(32-n));for(int o=0;o<full+pad;o+=64){var b=o<full?src.Slice(o,64):t.Slice(o-full,64);for(int i=0;i<16;i++)w[i]=((uint)b[i*4]<<24)|((uint)b[i*4+1]<<16)|((uint)b[i*4+2]<<8)|b[i*4+3];for(int i=16;i<64;i++){uint p=w[i-15],q=w[i-2];w[i]=w[i-16]+(R(p,7)^R(p,18)^(p>>3))+w[i-7]+(R(q,17)^R(q,19)^(q>>10));}uint A=s[0],B=s[1],C=s[2],D=s[3],E=s[4],F=s[5],G=s[6],H=s[7];for(int i=0;i<64;i++){uint t1=H+(R(E,6)^R(E,11)^R(E,25))+((E&F)^(~E&G))+k[i]+w[i],t2=(R(A,2)^R(A,13)^R(A,22))+((A&B)^(A&C)^(B&C));H=G;G=F;F=E;E=D+t1;D=C;C=B;B=A;A=t1+t2;}s[0]+=A;s[1]+=B;s[2]+=C;s[3]+=D;s[4]+=E;s[5]+=F;s[6]+=G;s[7]+=H;}for(int i=0;i<32;i++)dst[i]=(byte)(s[i>>2]>>(24-(i&3)*8));}
}
