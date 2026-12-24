 # TLB1 container byte layout (versions 5 and 6)

`tl` compiles authored timeline JSON into TLB1, a deterministic binary container. This page specifies the byte layout so an out-of-process parser — a browser viewer over `.tlb` files, C catalog tooling, Unity-side import — can read the structure without running this repository's code. The committed fixtures under `tools/Tl.Bake.Tests/golden/fixtures/` are the test corpus for that parser.

The spec describes what the baker emits today (TLB1 version 6). The committed `.tlb` fixtures are version 5, which the loader still reads. It promises no stability across future versions: the header version field is the handshake, parsers reject what they do not know, and any format change bumps the version and regenerates the fixtures in the same change.

## Conventions

- All integers are unsigned, little-endian. Widths are written `u8`/`u16`/`u32`/`u64`.
- Offsets are absolute byte positions from the start of the file unless a field is explicitly marked relative.
- The file splits into a hot section `[0, HotLength)` — the bytes playback loads — and an optional cold metadata tail `[HotLength, Bytes)`. `tl --strip` removes the tail and rewrites `HotLength` and `Bytes` so the hot section stands alone.
- Reserved fields and alignment padding are written zero and ignored on read.
- Section starts (`PairOffset`, `StageOffset`, program offsets, slot addresses, `SlotStride`) are 8-byte aligned. Value pools are 16-byte aligned.
- Baking is deterministic: the same authored JSON against the same assembly bytes produces the identical file on every machine and culture.

## Sections in file order

```
offset 0          64-byte header
PairOffset        pair table: PairCount x 48 bytes
StageOffset       stage table: StageCount x 16 bytes
(end of stages)   program steps: total steps x 8 bytes, stages in order
PoolOffset        value pools, per pair in pair order (see below)
FrameOffset       slot rows: one 24-byte row per program step
HotLength         cold metadata tail (optional)
Bytes             end of file
```

The writer places them with: `PairOffset = 64`, `StageOffset = PairOffset + 48*PairCount`, program steps immediately after the stage table, `PoolOffset` = that end rounded up to 16, each pool region rounded up to 16, and `FrameOffset` = the pool end rounded up to 16. A parser must not assume the rounding, only the order and the alignment rules the header invariants below state.

## Header (64 bytes)

| Offset | Width | Field | Value in v5 |
|---|---|---|---|
| 0 | u32 | Magic | `0x31424C54`; bytes `54 4C 42 31`, ASCII `TLB1` |
| 4 | u32 | Version | `5` |
| 8 | u32 | Loops | `1` when the authored timeline loops, else `0` |
| 12 | u32 | Duration | Timeline length in ticks; at most 65,535 |
| 16 | u32 | TrackCount | Number of authored tracks |
| 20 | u32 | StageCount | Number of stage-table entries |
| 24 | u32 | PairCount | Number of pair-table entries; at most 256 |
| 28 | u32 | PairOffset | At least 64; 8-byte aligned |
| 32 | u32 | StageOffset | 8-byte aligned |
| 36 | u32 | PoolOffset | 8-byte aligned |
| 40 | u32 | FrameOffset | 8-byte aligned |
| 44 | u32 | HotLength | Greater than 0, at most `Bytes` |
| 48 | u32 | Bytes | Equals the file size |
| 52 | u32 | Reserved0 | Zero |
| 56 | u32 | Reserved1 | Zero |
| 60 | u32 | Reserved2 | Zero |

## Pair table (`PairCount` x 48 bytes at `PairOffset`)

One entry per distinct `(track type, clip type)` pair used by the timeline, sorted by strictly ascending `Key`. The key is the 64-bit runtime identity of the type pair; a parser treats it as an opaque ordering token. It is FNV-1a 64 over UTF-16 code units (low bit set) of `<track full name>`, one NUL (U+0000) separator, then `<clip full name>`, where a full name is the namespace and name (`+` for nested types, generic arguments as `<A,B,`), without the assembly name; two different types with one full name in one bake or library fail the bake with both assembly names. The version 5 fixtures were baked before this rule, so their keys do not follow it.

| Offset | Width | Field | Meaning |
|---|---|---|---|
| 0 | u64 | Key | Pair identity; strictly ascending across entries |
| 8 | u32 | SlotStride | `24` in v5; at least 24 and 8-byte aligned |
| 12 | u32 | TrackPoolOffset | Track value pool start, **relative to this pair entry's own file offset** |
| 16 | u32 | TrackPoolCount | Unique track values in the pool; at most 65,535 |
| 20 | u32 | TrackValueBytes | `sizeof` of the track struct |
| 24 | u32 | ClipPoolOffset | Clip value pool start, **relative to this pair entry's own file offset** |
| 28 | u32 | ClipPoolCount | Unique clip values in the pool; at most 65,535 |
| 32 | u32 | ClipValueBytes | `sizeof` of the clip struct |
| 36 | 4 | — | Zero padding |
| 40 | u64 | Layout | Fingerprint of the fields of the track struct (low 32 bits) and the clip struct (high 32 bits), see below; `0` when the baker recorded none |

The fingerprint tells the runtime that a struct was edited after the bake. It hashes the text of the struct: `{`, then `<name> <type> <n>;` for each instance field in declaration order, then `}`. `<type>` is the full name for a type under `System`, `<full name>:<full name of the underlying type>` for an enum, and the text of the struct itself for every other struct. A fixed-size buffer has the type `{FixedElementField <element type> 0;}` and its length as `<n>`; `<n>` is `0` for every other field. The hash is FNV-1a 64 as for `Key`; its two halves are combined with xor and the low bit is set.

Pool addressing: the absolute pool address of pair `i` is `PairOffset + 48*i + TrackPoolOffset` (or `ClipPoolOffset`). Pools therefore move with their pair entry, and the two pools of one pair need not be adjacent (each is rounded up to a 16-byte boundary after the previous region).

## Stage table (`StageCount` x 16 bytes at `StageOffset`)

Stages partition `[0, Duration)` into half-open tick ranges with constant program content. Boundaries are the sorted, deduplicated set `{0, Duration}` plus every clip's `Start` and `End`. A timeline with `Duration = 0` has zero stages.

| Offset | Width | Field | Meaning |
|---|---|---|---|
| 0 | u32 | Start | Stage start tick; first stage starts at 0 |
| 4 | u32 | End | Stage end tick; equals the next stage's `Start`; the last ends at `Duration` |
| 8 | u32 | ProgramOffset | Absolute offset of this stage's program steps; 8-byte aligned |
| 12 | u32 | ProgramCount | Number of steps in this stage |

## Program steps (8 bytes each)

Each stage's steps are contiguous at its `ProgramOffset`; stages are laid out in order immediately after the stage table. Steps within a stage are ordered by track ordinal, then by the earliest authored index of the clips covering that track in the stage.

| Offset | Width | Field | Meaning |
|---|---|---|---|
| 0 | u32 | Slot | Absolute offset of this step's slot row; 8-byte aligned, inside the hot section |
| 4 | u32 | Pair | Index into the pair table |

## Value pools

For each pair in pair order, first the track pool then the clip pool: `Count` consecutive values of `ValueBytes` each, with byte-identical values deduplicated to one slot within the pair. Two pools of different pairs never share bytes. Slot-row value indices (below) index into these pools.

Pool content is raw struct bytes — little-endian fields at their C# layout offsets, including any layout padding the struct type defines. A parser that does not know the struct type can carry the bytes opaquely; the metadata tail names the types.

## Slot rows (24 bytes each at `FrameOffset`, in program-step order)

One row per program step, at the `Slot` address the step names.

| Offset | Width | Field | Meaning |
|---|---|---|---|
| 0 | u16 | TrackValueIndex | Index into the pair's track pool |
| 2 | u16 | FirstValueIndex | Index into the pair's clip pool |
| 4 | u16 | SecondValueIndex | Second clip value for a blend, or `0xFFFF` (`NoClipIndex`) when the step has no second clip |
| 6 | u8 | TrackIndex | Authored track ordinal |
| 7 | 1 | — | Zero padding |
| 8 | u32 | WindowStart | First clip's `Start` |
| 12 | u32 | WindowEnd | `max(First.End, Second.End)`; the exclusive end of the step's active window |
| 16 | u32 | FactorStart | `max(First.Start, Second.Start)`; `0` without a second clip |
| 20 | u32 | FactorSpan | `min(First.End, Second.End) - FactorStart`; `0` without a second clip |

At playback tick `t` inside the window, the blend factor is `0.5` when `FactorSpan <= 1`, else `(t - FactorStart) / (FactorSpan - 1)`; a row without a second clip uses `FirstValueIndex` directly. A blend row (non-zero `FactorSpan`) always carries a `SecondValueIndex` different from `0xFFFF`.

## Cold metadata tail (optional, at `HotLength`)

Authoring metadata the runtime never reads: string pool, type identities, pair types, labels, and the authored track and clip rows that make `tl decode` lossless. Playback loads only `[0, HotLength)`; the tail adds no hot bytes and no per-frame work. Header (64 bytes):

| Offset | Width | Field | Meaning |
|---|---|---|---|
| 0 | u32 | Magic | `0x4D42544C`; bytes `4C 54 42 4D`, ASCII `LTBM` |
| 4 | u32 | Version | `2` (version 1 tails are rejected; rebake) |
| 8 | u32 | StringCount | Number of strings |
| 12 | u32 | StringIndexOffset | `64` |
| 16 | u32 | StringBlobOffset | `64 + 4*StringCount` |
| 20 | u32 | StringBlobLen | UTF-8 blob length in bytes |
| 24 | u32 | TypeCount | Number of type rows |
| 28 | u32 | TypeTableOffset | Absolute offset within the tail |
| 32 | u32 | PairTypeCount | Equals the container's `PairCount` |
| 36 | u32 | PairTypeTableOffset | Absolute offset within the tail |
| 40 | u32 | LabelCount | Number of label rows |
| 44 | u32 | LabelTableOffset | Absolute offset within the tail |
| 48 | u32 | TrackCount | Equals the container's `TrackCount` |
| 52 | u32 | TrackTableOffset | Absolute offset within the tail |
| 56 | u32 | ClipCount | Number of authored clips |
| 60 | u32 | ClipTableOffset | Absolute offset within the tail |

- String index: `StringCount` u32 offsets into the blob. Strings are UTF-8, deduplicated, ordinal-sorted; the last string runs to the end of the blob.
- Type table rows (12 bytes): u32 namespace, u32 name, u32 assembly — string indices. Rows are ordinal-sorted by (namespace, name, assembly). The name is the JSON spelling: a constructed generic type keeps its arguments (`IndependentTrack<System.Int32>`), so a decoder never guesses type arguments. Every track, clip and marker type of the timeline has a row, including the type of an empty track.
- Pair-type table rows (8 bytes): u32 track-type index, u32 clip-type index — type-table indices, in pair-table order.
- Label table rows (12 bytes): u32 track entry, u32 clip index, u32 name string index. Track entry `0xFFFFFFFF` with clip index `0xFFFFFFFF` is the timeline name, `0xFFFFFFFE` the channel name, `0xFFFFFFFD` the `next` timeline name; a clip label's clip index is the authored index within its track, which the clip table binds to one window.
- Track table rows (16 bytes), one per authored track in order: u32 type index, u32 pair index of the pool that holds the track value (`0xFFFFFFFF` for a track without clips), u32 track value index in that pool, u32 clip count.
- Clip table rows (16 bytes), every authored clip in authored order, grouped by track in track order (the track rows' clip counts split it): u32 pair index, u32 clip value index, u32 start, u32 end.

`tl decode` rebuilds the authored timeline from these rows alone (no inference from slot rows), writes every value through its fields, and fails by name when a value does not survive the field round trip (for example nonzero struct padding) or when a re-bake of the decoded JSON is not byte-identical to the input.

## Rejection contract

The runtime's loader validates the structure and fails with a located reason; a conforming parser rejects at least the following, and rejects unknown magic or version rather than guessing:

- File shorter than 64 bytes — "TLB truncated."
- Magic or version unknown — "TLB magic or version invalid; rebake the asset with the current toolchain."
- `Duration` above 65,535; `PairCount` above 256; `Bytes` not the file size; `HotLength` outside `[1, Bytes]`.
- Section offsets not 8-byte aligned; pair table, stage table, pools, or slots out of bounds or out of order.
- Pair keys not strictly ascending; slot stride under 24 or not 8-byte aligned; pool counts above 65,535.
- Value pool base addresses not 16-byte aligned.
- Stages not monotonic and contiguous from 0 to `Duration`, or a stage range empty or running backwards (`End <= Start`); program offsets out of bounds; a step naming a pair or slot out of bounds.
- Slot rows with value indices beyond the pool counts, a blend window without a second value index, or a second index set without one.
- Slot rows whose `TrackIndex` reaches `TrackCount`, whose window `[WindowStart, WindowEnd)` does not contain the referencing stage, or whose blend range `[FactorStart, FactorStart + FactorSpan)` does not contain the referencing stage.

## Content identity digest

A TLB1 asset carries no digest of its own. Content identity lives one level up, in the `game.tlib` container that holds the assets (`docs/library-layout.md`, "Content identity digest"): byte-identical TLB outputs share one blob, and the last 32 bytes of the library are SHA-256 (FIPS 180-4) over every byte before them. `TimelineWorld` loads a library only when the stored digest equals the computed one.

Golden vector (FIPS 180-4 example): SHA-256 of the 3 bytes `61 62 63` (`"abc"`) is `ba7816bf 8f01cfea 414140de 5dae2223 b00361a3 96177a9c b410ff61 f20015ad`. The repository receipts are `LibraryDigestTests.TheKnownAnswerForAbcIsTheFipsDigest` and the length sweeps beside it, which check the runtime's digest against the BCL `SHA256` at every length up to three blocks and beside each padding boundary.

## Worked example: `minimal.tlb` decoded in full

The minimal fixture (375 bytes, sha256 `679a442cfe1640cffdd8597bf67ca6d00b46f9edd716d821a1205977d848b436`) is one track, one clip, four ticks, no loop. Every byte:

```
0000  54 4c 42 31 05 00 00 00  TLB1, version 5
0008  00 00 00 00 04 00 00 00  Loops=0, Duration=4
0010  01 00 00 00 01 00 00 00  TrackCount=1, StageCount=1
0018  01 00 00 00 40 00 00 00  PairCount=1, PairOffset=64
0020  70 00 00 00 90 00 00 00  StageOffset=112, PoolOffset=144
0028  b0 00 00 00 c8 00 00 00  FrameOffset=176, HotLength=200
0030  77 01 00 00              Bytes=375
0034  00 00 00 00 00 00 00 00 00 00 00 00  Reserved0..2 = 0
0040  51 0e 53 cf 39 6d 56 51  pair 0 Key=0x51566D39CF530E51
0048  18 00 00 00              SlotStride=24
004c  50 00 00 00 01 00 00 00  TrackPoolOffset=80 (abs 64+80=144), TrackPoolCount=1
0054  04 00 00 00              TrackValueBytes=4
0058  60 00 00 00 01 00 00 00  ClipPoolOffset=96 (abs 160), ClipPoolCount=1
0060  08 00 00 00              ClipValueBytes=8
0064  00 00 00 00              padding
0068  00 00 00 00 00 00 00 00  Layout=0
0070  00 00 00 00 04 00 00 00  stage 0: Start=0, End=4
0078  80 00 00 00 01 00 00 00  ProgramOffset=128, ProgramCount=1
0080  b0 00 00 00 00 00 00 00  step: Slot=176, Pair=0
0088  00 00 00 00 00 00 00 00  pool-section padding to 16
0090  00 00 80 3f              track pool: float 1.0 (Multiplier)
0094  00 00 00 00 00 00 00 00 00 00 00 00  padding (clip pool at 160)
00a0  00 00 00 40 01 00 00 00  clip pool: float 2.0 (Amount), int 1 (Steps)
00a8  00 00 00 00 00 00 00 00  padding (slot rows at 176)
00b0  00 00 00 00 ff ff 00 00  slot row: TrackValueIndex=0, FirstValueIndex=0,
                               SecondValueIndex=0xFFFF, TrackIndex=0, padding
00b8  00 00 00 00 04 00 00 00  WindowStart=0, WindowEnd=4
00c0  00 00 00 00 00 00 00 00  FactorStart=0, FactorSpan=0  -> hot section ends at 200
00c8  4c 54 42 4d 02 00 00 00   LTBM, tail version 2
00d0  04 00 00 00 40 00 00 00   StringCount=4, StringIndexOffset=64
00d8  50 00 00 00 1f 00 00 00   StringBlobOffset=80, StringBlobLen=31
00e0  02 00 00 00 6f 00 00 00   TypeCount=2, TypeTableOffset=111
00e8  01 00 00 00 87 00 00 00   PairTypeCount=1, PairTypeTableOffset=135
00f0  00 00 00 00 8f 00 00 00   LabelCount=0, LabelTableOffset=143
00f8  01 00 00 00 8f 00 00 00   TrackCount=1, TrackTableOffset=143
0100  01 00 00 00 9f 00 00 00   ClipCount=1, ClipTableOffset=159
0108  00 00 00 00 07 00 00 00   string offsets: 0, 7, 15, 28
0110  0f 00 00 00 1c 00 00 00     -> "JobClip", "JobTrack", "Tl.Bake.Tests", "Tlb"
0118  4a 6f 62 43 6c 69 70 4a 6f 62 54 72 61 63 6b 54  blob: "JobClipJobTrackTl.Bake.TestsTlb"
0128  6c 2e 42 61 6b 65 2e 54 65 73 74 73 54 6c 62
0137  03 00 00 00 00 00 00 00  type 0: (3,0,2) = Tlb/JobClip/Tl.Bake.Tests
013f  02 00 00 00
0143  03 00 00 00 01 00 00 00  type 1: (3,1,2) = Tlb/JobTrack/Tl.Bake.Tests
014b  02 00 00 00
014f  01 00 00 00 00 00 00 00   pair type 0: (track=1, clip=0)
0157  01 00 00 00 00 00 00 00   track 0: type=1, pair=0
015f  00 00 00 00 01 00 00 00     track value=0, clips=1
0167  00 00 00 00 00 00 00 00   clip 0: pair=0, clip value=0
016f  00 00 00 00 04 00 00 00     window [0, 4)
0177  (end of file at 375)
```

 ## Version 6 (JSON v2 timelines)

 Version 6 keeps every v5 section and order, extends the header to 80 bytes,
 and appends a marker section between the slot rows and the cold tail.
 `PairOffset >= 80` in v6 (`>= 64` in v5). Runtimes accept 5 and 6; the baker
 emits 6; `tl --inspect` renders `schemaVersion: 2` for v6.

 ### JSON v2 keys (authoring)

 Everything v1 keeps its meaning. New root keys: `next` (string timeline name;
 incompatible with `loop:true`), `hold` (bool, default false; incompatible with
 `loop:true`; a finite timeline without `next` stays at the end with `Ended`
 instead of removal), `channel` (string; exclusivity lane, resolved via
 `tl.project.json` order; no channel stacks), `markers` (array of
 `{type, namespace?, assembly?, tick, data}` unmanaged marker structs).
 Track/clip `data` additionally accepts enum member names (case-sensitive) and
 `TimelineId` fields accept timeline names resolved against the manifest
 (unknown names fail the bake; `TimelineId`/enum payloads without a manifest
 direct authors to `tl library`). Unknown keys are still rejected.

 ### Header delta (80 bytes in v6)

 First 64 bytes keep the v5 offsets and meanings, except:

 | Offset | Width | Field in v6 | Meaning |
 |---|---|---|---|
 | 4 | u32 | Version | `6` |
 | 28 | u32 | PairOffset | At least 80; 8-byte aligned |
 | 52 | u32 | NextId | Resolved timeline id, 0 = none |
 | 56 | u32 | Channel | Resolved channel number, 0 = none |
 | 60 | u32 | Flags | Bit 0 = Hold; other bits zero |
 | 64 | u32 | MarkerOffset | 0 when `MarkerCount` is 0, else 8-aligned `>= FrameOffset` |
 | 68 | u32 | MarkerCount | Number of marker entries |
 | 72 | u32 | TextOffset | 0 when `TextCount` is 0, else 8-aligned `>= FrameOffset` |
 | 76 | u32 | TextCount | Number of `TlText` strings (zero in TLBs baked before texts) |

 ### Text section (at TextOffset, inside the hot region)

 `TextCount` rows of `[Key u64][Offset u32][Length u32]`, keys nonzero and
 strictly ascending, then the UTF-8 bytes. `Offset` is from the start of the
 TLB and `Length` is nonzero. `Key` is `TlText.Of(text)`: FNV-1a 64 over the
 string's UTF-16 code units with bit 0 set, the same hash as `TypeKey`. A
 `TlText` field in any payload holds that key. The library checks at load that
 each key matches its string and that no two strings share a key.

 ### Marker section (packed entries at MarkerOffset)

 `MarkerCount` entries, authored tick order (baker sorts by tick, then key):
 `[Tick u32][PayloadSize u32][TypeKey u64][Payload bytes padded to 4]`.
 `TypeKey` is the 64-bit runtime identity of the marker struct type.
 `PayloadSize` is `sizeof` the marker struct (1..4096). Ticks must satisfy
 `tick < Duration` (when `Duration != 0`).

 ### v6 rejection additions

 Beyond the v5 contract: `Version` 5 or 6 only (unknown rejected);
 `PairOffset < 80` in v6 rejected; `Flags & ~1u != 0` rejected;
 `NextId != 0` with `Loops != 0` and `Hold` with `Loops != 0` rejected;
 `NextId`/`Channel` above 65,535 rejected; marker entries out of bounds,
 zero keys, oversize payloads, or ticks outside duration rejected; slot rows
 at or past `MarkerOffset` rejected; a text section out of bounds, with a
 zero key, keys not strictly ascending or an empty string rejected.

 ## Fixtures

 | File | Bytes | sha256 | Exercises |
 |---|---|---|---|
 | `minimal.tlb` | 375 | `679a442cfe1640cffdd8597bf67ca6d00b46f9edd716d821a1205977d848b436` | v5 carryover: single pair, single stage, no blend, no labels, empty label table |
 | `blended.tlb` | 1149 | `b463b5e6fc222c9518ac4e94216ded8d12c3aa14059fdcc49335d43e682e97d9` | v5 carryover: two pairs with ascending keys, six stages, a blend window (`SecondValueIndex != 0xFFFF`, `FactorSpan = 2`), loop flag, named tracks and clips, duplicate clip payloads deduplicated in the pool |

 Each fixture's `.json` beside it is its authored source, and its `.inspect.json` is what `tl --inspect` prints (`schemaVersion: 1` for v5, `2` for v6). There is no committed v6 `.tlb`: the tests bake `v2_hold_markers.json` (hold flag and markers) and `../library/` (enum and `TimelineId` payloads). Bake and inspect one yourself with:

 ```sh
 tl v2_hold_markers.json out.tlb --assembly <assembly-defining-the-types>
 tl --inspect out.tlb
 ```

 Do not bake over the two v5 files: the baker writes v6. `TlbLayoutFixtureTests` (in `tools/Tl.Bake.Tests`) pins the hash of each committed `.tlb` and pins `TlbInspection.Inspect` to the committed rendering byte for byte.
