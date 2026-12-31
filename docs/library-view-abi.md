# LibraryView ABI (v5)

`LibraryView` is the unmanaged, versioned pointer struct a loaded `game.tlib`
publishes to every system kernel. Kernels switch on `PairKey`, iterate `Steps` in authored order (reversed when
running backward), filter per system via `PairKey`, and tolerate
`FoldLane == null`. This page pins the C# 9 shape, the
widths, the ownership, and the reader contract so .NET and Burst hosts (and
the Unity `tl.unity` port) read identical bytes.

## Versioning

`LibraryView.AbiVersion == 5` (v2 appends `Kinds`, v3 appends `TextCount`/`Texts`, v4 adds `LibraryTimeline.Binds` and `LibraryStep.FirstBind`/`SecondBind`, and v5 appends `NoNext`; `sizeof(LibraryStep)` stays 64). Additive fields arrive only after the documented
fields with a version bump. `AbiVersion` is a compile-time constant, not a field: `Version` holds the version of the `game.tlib` header, so compile every reader against the same Tl.Core as the host. Field order,
widths, and alignment below are the ABI. The structs use sequential layout
with the natural C# pointer width (64-bit hosts: `LibraryView` is 112 bytes, `LibraryTimeline` 56, `LibraryStage` 24, `LibraryStep` 64, `LibraryEvent` 16); the file format
(`docs/library-layout.md`, `docs/tlb1-layout.md`) stays 32-bit explicit-width
and the loader widens it into these pointers.

## Structs (C# 9, unmanaged, Burst-readable)

```csharp
public readonly struct TimelineId { public readonly ushort Value; } // 0 = none
public unsafe struct LibraryView   // AbiVersion == 5 (a const)
{
    public uint Version;           // game.tlib header version
    public int TimelineCount;
    public LibraryTimeline* Timelines; // manifest order, id = index + 1
    public uint ByteCount;         // game.tlib total bytes
    public KindSectionView Kinds;
    public int TextCount;
    public LibraryText* Texts;
    public bool NoNext;            // true if the loaded timelines have no Next handovers
}
public unsafe struct LibraryText   // sorted by Key
{
    public ulong Key;              // TlText.Value
    public int Length;             // UTF-8 bytes
    public byte* Utf8;             // into the loaded library bytes
}
public unsafe struct LibraryTimeline
{
    public ushort Id;              // 1-based, manifest order
    public ushort Channel;         // 0 = none, else 1-up per tl.project.json order
    public ushort Next;            // TimelineId value, 0 = none
    public byte Loop;              // 0 = no, 1 = loops, 2 = loops and a set value holds on the last tick
    public byte Hold;              // 0/1
    public uint Duration;
    public int StageCount;
    public LibraryStage* Stages;
    public int EventCount;
    public LibraryEvent* Events;   // sorted (tick, kind, step, marker)
    public ulong* EventTickBits;   // 1 bit per tick, (Duration+63)/64 words
    public ushort* Binds;          // param bind lists, null when no field is chained
}
public unsafe struct LibraryStage
{
    public uint Start; public uint End;
    public int StepCount;
    public LibraryStep* Steps;     // authored track order
}
public unsafe struct LibraryStep
{
    public uint Pair;              // pair index within this timeline TLB
    public ulong PairKey;          // runtime pair identity
    public int TrackIndex;
    public uint WindowStart; public uint WindowEnd;
    public uint FactorStart; public uint FactorSpan;
    public ushort TrackValueIndex; public ushort FirstValueIndex; public ushort SecondValueIndex;
    public ushort FirstBind; public ushort SecondBind; // index into Binds, 0 = no chained field in that clip
    public void* FoldLane;         // per-step fold lane; lane blocks per (tick, direction) filled at load via ITlModule; null when no Fold is registered for the pair. The .NET generator registers none
    public void* FrameRow;         // materialized [track][first][second] payload base for this step, copied from the pool values at load (never the baked index row)
}
public struct LibraryEvent
{
    public uint Tick;
    public byte Kind;              // 0 = ClipStart, 1 = ClipEnd, 2 = Marker
    public byte _pad0; public ushort _pad1;
    public int StepIndex;          // flat step ordinal, -1 for marker-only
    public uint Marker;            // marker section index, uint.MaxValue when not a marker
}
```

`Kind` values are stable: clip-start (window open), clip-end (last active tick
`WindowEnd - 1`), marker (marker tick). A clip of one tick has a clip-start
entry and no clip-end entry. The index has one entry per step, so a clip whose
window spans several stages appears once for each of them. `EventTickBits[tick >> 6] & (1UL <<
(tick & 63))` is set for every tick carrying at least one event.

## Ownership and lifetime

- `new TimelineWorld(bytes)` copies the library into native memory, validates
  (magic, version, offsets, size, manifest order, every TLB, digest), and builds
  one `LibraryTimeline` per manifest entry with its own `Stages` (one flat
  `Steps` block per timeline), `Events`, and `EventTickBits`. It then
  materializes derived tables in one arena per timeline: per-step `FrameRow`
  payload rows resolved from the pool indices, per-step `FoldLane` blocks
  evaluated per (tick, direction) through the registered `ITlModule`
  (`FoldLane` stays null where no Fold is registered), and one marker table
  per timeline published to `MarkerTableRegistry`.
- `View` returns the struct by value; the pointers stay valid until `Dispose`
  or `Reload`. `Reload` validates the new bytes, then frees the old tables.
- Content dedup stays inside a world: identical TLB blobs may share file bytes,
  but each timeline owns its derived tables.

## Reader surface

```csharp
LibraryViewReader.GetTimeline(in view, id) -> LibraryTimeline*
LibraryViewReader.Text(in view, text)      -> ReadOnlySpan<byte> // UTF-8, empty when unknown
LibraryViewReader.StageAt(timeline, tick)  -> LibraryStage*   // binary search, >4 stages
LibraryViewReader.StepsFor(timeline, stage) -> Span<LibraryStep> // authored order
LibraryViewReader.FoldLane(step, lane)      -> void*          // lane 0 today, null-safe
LibraryViewReader.Events(timeline)          -> Span<LibraryEvent>
LibraryViewReader.HasEvent(timeline, tick)  -> bool            // tick-bit test
LibraryViewReader.FrameAt(timeline, tick, stepIndex) -> LibraryStep* // window check
```

Forward iteration walks `Steps` in order; backward iteration walks them in
reverse. Per-(system, timeline, stage) dispatch is the caller's filter over
`PairKey`: the view exposes all steps, systems select their pairs. Event
methods run after `ExecuteActive` of the same playback and tick.

## Proofs

`LibraryV2Tests` (in `tools/Tl.Bake.Tests`) packs a library, reads its
timelines, steps and event ticks through this view, and checks that a library
with a flipped header byte, a bad digest or a bad manifest is rejected.

## Params

A version 3 `game.tlib` names chained clip fields (`docs/library-layout.md`,
"Params"). `Binds[FirstBind]` is a count followed by `(param, offset, width)`
triples for the first clip; `SecondBind` does the same for the blend's second
clip. A reader that patches values copies the clip from `FrameRow`, writes the
entity's value at each offset with the given width, and evaluates the copy;
`ParamRows.Copy` does both. A step with a bind has `FoldLane == null`, so
a host that folds lanes takes its frame path for it. `FrameRow` itself is
never written.

## Kind section

A version 2 `game.tlib` carries a kind section, and a version 3 one may (`docs/library-layout.md`,
"Kinds"). The loader validates it and publishes `LibraryView.Kinds`, a
`KindSectionView` of pointers into the loaded library bytes (no copy):

```csharp
public unsafe struct KindSectionView
{
    public byte* Base; public uint Bytes;
    public int KindCount, FeederCount, TimelineCount;
    public LibraryKind* Kinds;                 // 40-byte rows
    public LibraryFeeder* Feeders;             // 32-byte rows
    public LibraryKindTimeline* Timelines;     // 48-byte rows, manifest order
    public byte* Strings; public uint StringsLength;
    // NameOf, GroupOf, IndexOf, TimelineOf(id), Windows(t), Events(t),
    // EventBitsAt(t, tick), EventStart/EventEnd(t, tick, direction)
}
```

`Kinds.IsEmpty` is true for a library without a kind section. The row structs mirror the
file layout byte for byte; `LibraryWindow` and `LibraryKindEvent` are the
16- and 8-byte window and event rows. The loader rejects, with a located
message, a section whose magic, version, counts, table offsets, strings,
entry sizes, per-timeline offsets (8-aligned, in bounds), event index
(ascending, covering the events), wrap lists, event fields or kind masks are
invalid.
