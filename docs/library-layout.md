# game.tlib library layout (versions 1, 2 and 3)

`tl library` compiles a library folder (one `tl.project.json` + many timeline JSON
files) into a deterministic `game.tlib` container plus a `Timelines.g.cs` id table.
This page specifies the byte layout so an out-of-process parser — a browser
viewer, C catalog tooling, Unity-side import — can read the structure without
running this repository's code. The committed libraries under
`tools/Tl.Bake.Tests/golden/kinds/` (version 2) and `tests/Tl.Core.Tests/v1.tlib`
(version 1) are the test corpus for that parser.

The spec describes what the packer emits today, over TLB v6 timelines: version 1
without kinds, version 2 with a kind section, version 3 with a param section.
It promises no stability across future versions: the header version
field is the handshake, parsers reject what they do not know, and any format
change bumps the version and regenerates the fixtures in the same change.

## Conventions

- All integers are unsigned, little-endian. Widths are written `u8`/`u16`/`u32`.
- Offsets are absolute byte positions from the start of the file.
- Reserved fields and alignment padding are written zero and ignored on read.
- Section starts are 8-byte aligned. Timeline blobs are each 8-byte aligned.
- Packing is deterministic: the same library folder against the same assembly
  bytes produces the identical file on every machine and culture. No timestamps,
  no absolute paths, no hash-ordered containers appear anywhere.

## tl.project.json (authoring input, not shipped)

One `tl.project.json` per library folder:

```json
{
  "schema": 1,
  "tickRate": 60,
  "channels": ["locomotion", "combat"],
  "timelines": ["jump.json", "combat/*.json"]
}
```

- `tickRate` (u32, default 60): designer seconds-to-ticks scale. The Unity
  exporter uses it; the runtime counts ticks only. Stored in the header.
- `channels` (string[]): exclusivity lanes in order. Channel order sets channel
  numbers (1-up, 0 = none). Unknown channel in a timeline fails the bake.
- `timelines` (string[]): timeline JSON files or `*`/`?` globs relative to the
  library folder. Expansion is ordinal-sorted. A file named without a glob must
  exist; a glob that matches nothing is ignored.

Each timeline JSON has `name`, `duration`, `loop`, `next`, `hold`, `channel`,
`tracks` and `markers` (`docs/json-format.md`). The timeline name is
the root `name` when present, else the file name without extension. Manifest
order is names sorted ordinally; the manifest id is index+1 (0 = none).
Duplicate names fail the bake.

## Sections in file order

```
offset 0          64-byte header
ManifestOffset    manifest: TimelineCount x 32 bytes
(end of entries)  timeline names (UTF-8, concatenated)
BlobOffset        timeline blobs (TLB v6 bytes, 8-aligned, deduped)
KindOffset        kind section (version 2, and version 3 when a kind is reached)
ParamOffset       param section (version 3)
(total - 32)      32-byte SHA-256 digest
total             end of file
```

The writer places them with: `ManifestOffset = 64`,
`BlobOffset = align8(ManifestOffset + 32*TimelineCount + totalNameBytes)`,
each blob and section start 8-aligned, `total = align8-end + 32`.

## Header (64 bytes)

| Offset | Width | Field | Value |
|---|---|---|---|
| 0 | u32 | Magic | `0x42494C54`; bytes `54 4C 49 42`, ASCII `TLIB` |
| 4 | u32 | Version | `1`, `2` (kinds) or `3` (params) |
| 8 | u32 | TimelineCount | Number of manifest entries |
| 12 | u32 | ManifestOffset | `64`; 8-byte aligned |
| 16 | u32 | BlobOffset | 8-byte aligned |
| 20 | u32 | TotalBytes | Equals the file size |
| 24 | u32 | TickRate | From `tl.project.json` |
| 28 | u32 | KindOffset | Zero without a kind section |
| 32 | u32 | KindLength | Zero without a kind section |
| 36 | u32 | ParamOffset | Zero without a param section |
| 40 | u32 | ParamLength | Zero without a param section |
| 44 | 20 | Reserved | Zero |

## Manifest (TimelineCount x 32 bytes at ManifestOffset)

One entry per timeline in manifest (ordinal-name) order:

| Offset | Width | Field | Meaning |
|---|---|---|---|
| 0 | u32 | Id | `index + 1`; dense, 1-based |
| 4 | u32 | Channel | From the baked TLB header (0 = none, else 1-up) |
| 8 | u32 | NameOffset | Absolute offset of the UTF-8 name |
| 12 | u32 | NameLength | Name byte length (no terminator) |
| 16 | u32 | BlobOffset | Absolute offset of this timeline's TLB bytes |
| 20 | u32 | BlobLength | TLB byte length |
| 24 | u32 | Reserved0 | Zero |
| 28 | u32 | Reserved1 | Zero |

Names are not deduplicated (timeline names are unique by construction).
Content-digest dedup applies to blobs only: byte-identical TLB outputs share
one `(BlobOffset, BlobLength)` pair (first occurrence in manifest order wins).

## Timeline blobs

Each blob is a complete TLB v6 asset (`docs/tlb1-layout.md` v6 section) with
its `NextId`/`Channel`/`Hold`/marker section already resolved against the
manifest. `BlobLength` is the exact TLB file length; each blob start is
8-aligned with zero padding between blobs (padding is not part of any blob).

## Texts

A library has no text section of its own. Each timeline blob carries the
strings its `TlText` fields use (TLB header words 72 and 76, see
`docs/tlb1-layout.md`), so the container layout and version stay the same. At
load the runtime gathers every blob's rows into one table sorted by key,
pointing into the loaded bytes. A row whose string does not hash to its key,
or two different strings with one key, rejects the library.

## Content identity digest

SHA-256 over `[0, TotalBytes - 32)`; the 32 digest bytes are the file tail.
`TimelineWorld` loads only when the stored digest equals the computed digest.

## Rejection contract

The loader validates the structure and fails with a located reason; a
conforming parser rejects at least the following, and rejects unknown magic
or version rather than guessing:

- File shorter than 96 bytes (`64` header + `32` digest) — "game.tlib truncated."
- Magic or version unknown — rebake with the current toolchain.
- `TotalBytes` not the file size; `TimelineCount` above 65,535.
- Offsets not 8-byte aligned; `ManifestOffset` under 64; manifest, names, or blobs
  out of bounds or out of order; blob starts unaligned.
- Manifest ids not dense (`entry id != index + 1`); names not valid UTF-8 or
  not strictly ordinal-sorted; any blob failing `TimelineRef.Validate`
  (reported as `game.tlib timeline '<name>': <cause>`).
- A manifest channel above 65,535 or different from the channel in the blob;
  a `NextId` above `TimelineCount`.
- A text that is not valid UTF-8, does not match its key, or shares its key
  with another text.
- An invalid kind section (version 2 and 3) or param section (version 3).
- Digest mismatch — file is corrupt or truncated.

## Timelines.g.cs (companion output)

`--ids` writes a C# 9 file (namespace from `--namespace`, default `Game`):

```csharp
namespace Game
{
    public static class Timelines
    {
        public const ushort Jump = 1;
        public const ushort Slide = 2;
        public const string LibraryDigest = "<lowercase hex sha256>";
        public const uint TickRate = 60;
    }
}
```

Timeline member names are the PascalCase of manifest names (split on
`_`/`-`/space/`.`, capitalize each part, `_`-prefix a leading digit).
Collisions (two names mapping to one member, or one mapping to the reserved
`LibraryDigest` or `TickRate`) fail the bake. When emitting companion IDs, the containing type name `Timelines` is also reserved; a binary-only bake may still use it. Values are `const` so Burst reads them.

## CLI

```sh
tl library <dir> [--assembly Game.Logic.dll]... [--out game.tlib] [--ids Timelines.g.cs] [--kinds Kinds.g.cs] [--namespace Game] [--auto] [--diagnostics json]
```

`tl bake <project> --emit-sources <dir>` is the same pack, but it writes `Timelines.g.cs` and `Kinds.g.cs` (when a kind is reached) only into `<dir>`, and nothing without the flag. `tl inspect <game.tlib> <timeline> [--pulses] [--markers]` lists, from the library alone and without running it, one tab-separated line per pulse (`tick`, `start`/`end`/`marker`, kind, `Consumer.Method`) and per marker (`tick`, `marker`, type key, payload bytes in hex). A pulse's value is what its consumer method returns at run time, so the library has the tick and the kind but not the value; a marker's payload is stored, so it is exact. A clip's end pulse fires on its last tick (`End - 1`). Libraries without kinds list markers only.

`--out`/`--ids` default beside the library folder (`game.tlib`,
`Timelines.g.cs`). `--auto` infers missing `namespace` fields of tracks and
clips as in single bakes; a marker needs its own. With `--diagnostics json`, success prints one JSON summary line and
failures print `{"errors":[{"message":...}]}` to stderr.

## Kinds (library version 2)

When any timeline reaches a kind, `tl library` appends a kind section, sets the header `Version` to
`2`, and writes `Kinds.g.cs`. A library whose timelines reach no kind is
byte-identical to version 1.

### Discovery

`tl` scans the `--assembly` types for these shapes, matched by full attribute
name, so the attribute types may live in any assembly:

- `[Tl.TimelineKind]` or `[Tl.TlKind]` on a struct. Named arguments: `Accepts` (`0` Spans,
  `1` Pulses, `2` Both), `Mode` (`0` Combine, `1` Each), `Order` (int),
  `Group` (string), `FoldsPulses` (bool; Combine kinds that accept pulses only,
  lets game code fold consecutive pulses to one target), and `Inline` and
  `GamePulses` (int, see "Capacity"). `Associative`, `Combine`, `Priority` and `Sets` change only
  generated code, not the library. The kind needs `public static Apply`; its first parameter
  is the kind's unmanaged value type, and the generator wants it by `in`. Combine mode also
  needs `public static Combine(ref T total, in T next)`.
- Optional `public static void Idle(...)` on the kind (issue #584). Without it a
  column fed by a kind keeps its last value on ticks no clip covers, because
  `Apply` only runs for a row that has entries. `Idle` takes the same columns
  and context an `Apply` takes after its first parameter (for example
  `Idle(ref OnScreen screen) => screen.Caption = 0;`) and runs once per system
  `Run` for every enabled kind row with no entries, in the entity order of the
  kind table. It is code only: it adds nothing to the library or its digest, and a
  kind without `Idle` generates exactly the code it did before. Rules:
  - The kind must accept spans (`Spans` or `Both`) and have no `Group`; the
    generator reports TLGEN102 otherwise. `Idle` takes no `Requests` or `Events`.
  - It runs for every entity that reaches the kind, including entities that
    never started a playback, and after a playback has ended. A paused or
    running playback keeps its entries, so `Idle` does not run under it; a row
    disabled through `KindTable.SetEnabled` skips `Idle` like it skips entries.
  - Rewind: `Idle` runs for the current step when an enabled row has no entries
    at that step. It does not guarantee exact rewind. A kind that takes
    both spans and pulses can also see different entries on a synthetic re-entry
    at tick zero than on the original start at that tick. An `Idle` that assigns
    (`=`) writes its idle value only on steps where it runs. An `Idle` that
    accumulates (`+=`) has no value to rewind to. The rewind buffer
    (`docs/rewind.md`) recovers earlier values.
- `[Tl.Feeds(typeof(K))]` on a public static method of an `ITrack<TTrack, TClip>`
  consumer: a span feeder. `K` must accept spans.
- `[Tl.Pulse(typeof(K), On = …)]` with `On` `0` Start, `1` End (on an `ITrack`
  consumer) or `2` Marker (on an `IMarker<T>` consumer): a pulse feeder. `K`
  must accept pulses. The step on which a playback turns around delivers the pulses of the tick it stands on again, tick zero included, with `frame.Direction` reversed.
- A feeder returns exactly the kind's value type.

Spans are not stored per entity. When a library loads, both hosts build one `KindScore` from this section: for every `(timeline, tick, kind)` it lists the span windows live at that tick (pair order, with the step resolved for that tick). A kind's generated loop walks each entity's playback slots (a rated playback's per-crossing copies by substep) and evaluates the spans listed for the slot's `(timeline, tick)`; playbacks that have not begun, have ended, are stopping, or are waiting to re-enter list nothing, and paused ones list spans without evaluating them. Within one entity the spans combine rated copies first (by source slot, then crossing), then the other slots in slot order, each in authored pair order. A kind's per-entity row holds only what is not a pure function of the playback: timeline pulses (start, end, marker, synthetic and interrupted), game pulses and a foreign feeder's ready values. A kind that accepts spans only keeps no inline entries.

Kinds that share a `Group` share one table per entity in the .NET runtime. A group entry is `12 + align4(largest pulse value)` bytes: the 8-byte entry header, a `u16` kind index and 2 bytes of padding, then the value. Members apply only their own entries.

Kinds are ordered and identified by full type name (namespace and name, `+`
for nested types), the same spelling as pair keys: `Tl.Pack.Stats.StatsDamage`
and a game's `StatsDamage` are two kinds. The kind row's name string is that full
name, and hosts join kinds by it (`KindStore.IndexOf`, `Pulses<T>(name)`, the
Unity registry). Two kinds with one full name fail the bake with both assembly
names; at most 64 kinds. Feeders are ordered by kind, then consumer full
name, then method name; `Ordinal` is the feeder's index within its kind.
Violations fail the bake with the type and method named and the repair stated.

### tl.project.json `kinds`

```json
"kinds": {
  "default": { "maxInlineBytes": 64, "stackDepth": 1 },
  "Game.Damage": { "inline": 4, "gamePulses": 4, "maxInlineBytes": 128 },
  "Poison": { "inline": 0 }
}
```

`default` takes `maxInlineBytes` and `stackDepth`; a kind (by full type name) or group name takes
`inline` (fixed capacity), `gamePulses` and `maxInlineBytes`; `gamePulses` on a
group name fails the bake, so set it on the members. Unknown names
and keys fail the bake. A kind's `[TlKind(Inline = n, GamePulses = n)]` values
apply when `tl.project.json` does not set them.

A positive explicit `gamePulses` reservation for a pulse-capable kind in library settings fails when
supplied kind payloads have no authored kind reach anywhere in the library:
without a kind section the game sender cannot exist. A different reached kind
is sufficient; the reserved kind need not be authored by a timeline. Attribute
defaults and explicit zero do not introduce a kind section. Programmatic
callers pass explicit reservations through `LibrarySettings.Kinds` to
`LibraryAssembler.Assemble` (and `Capacities`). If overrides are supplied only
to `LibraryBake.Kinds`, the intermediate TLKD v1 records effective values without
their origin; an override equal to an attribute default cannot be identified
as explicit later. Pass the reservation in final settings for this validation.

### Capacity

Per kind `K`, over the library's timelines:

- `m(T, K)`: most spans of `K` live on one tick of one playback of `T`. Spans reach a row only as a foreign feeder's ready values, so this bound is conservative for kinds fed by their own system.
- `p(T, K)`: most pulses of `K` raised on one tick of `T`.
- `C(K)`: sum over the library's channels of the largest `m(T, K)` on that channel.
- `S(K)`: largest `m(T, K)` among timelines without a channel, times `stackDepth`.
- Worst case `C(K) + S(K)`; kinds that accept pulses add
  `max p(T, K) x (channelCount + stackDepth) + gamePulses`.
- Capacity: `inline` when set, else `min(worst, floor(maxInlineBytes / entryBytes))`. Unity sizes its buffers with it. The .NET host keeps no room for entries that aren't there and doesn't read it.
- Entry bytes: `8` for span-only kinds, else `8 + align4(sizeof(value))`. A
  kind group's entry is `12 + align4(largest pulse value)`, and its worst case
  is the sum of its members'.

`tl library` prints one line per kind (worst case, capacity, entry bytes,
inline bytes, and the timeline that set it); with `--diagnostics json` the
summary carries a `kinds` array with the same fields.

### Kinds.g.cs

Written beside `--ids` (or at `--kinds <path>`) when any timeline reaches a
kind or `--kinds` is given, and **only when its bytes change**, so a bake that
moves no capacity triggers no recompile:

```csharp
namespace Game
{
    public static class KindCapacity
    {
        public const int Damage = 5;
        public const int Lift = 2;
    }
}
```

One `const int` per kind and per kind group, ordinal by name. The name is the
short type name; kinds that share a short name use the full name with `_`
for `.` and `+`.

### Header fields (version 2)

| Offset | Width | Field | Value |
|---|---|---|---|
| 4 | u32 | Version | `2` |
| 28 | u32 | KindOffset | Absolute, 8-aligned, after the last blob |
| 32 | u32 | KindLength | Section bytes (8-aligned); the digest follows |

### Kind section

All offsets inside the section are relative to `KindOffset`.

| Offset | Width | Field |
|---|---|---|
| 0 | u32 | Magic `0x444E494B` (ASCII `KIND`) |
| 4 | u32 | Version `1` |
| 8 | u32 | KindCount |
| 12 | u32 | FeederCount |
| 16 | u32 | TimelineCount (equals the manifest count, same order) |
| 20 | u32 | KindTable (`KindCount x 40`) |
| 24 | u32 | FeederTable (`FeederCount x 32`) |
| 28 | u32 | TimelineTable (`TimelineCount x 48`) |
| 32 | u32 | StringsOffset |
| 36 | u32 | StringsLength |
| 40 | 24 | Zero |

Kind entry (40 bytes): `NameOffset u32`, `NameLength u32` (into strings),
`ValueBytes u32`, `EntryBytes u32`, `Capacity u32`, `Accepts u8`, `Mode u8`,
`Flags u16` (1 = `FoldsPulses`, 2 = `Sets`, else zero), `Order i32`, `GroupNameOffset u32`, `GroupNameLength u32` (0 when
none), `GroupCapacity u32`.

Feeder entry (32 bytes): `Kind u16`, `Trigger u8` (`0` Span, `1` Start, `2` End,
`3` Marker), `Ordinal u8`, `Layout u32` (the field fingerprint of the marker
struct, see `docs/tlb1-layout.md`; zero for the other triggers), `SourceKey u64`
(the pair key of the consumer's track and clip types, or the marker type key),
`ConsumerOffset u32`, `ConsumerLength u32`, `MethodOffset u32`, `MethodLength u32`.

Timeline entry (48 bytes; all zero when the timeline reaches no kind):

| Offset | Width | Field |
|---|---|---|
| 0 | u64 | KindMask (bit = kind index) |
| 8 | u32 | Windows (offset) |
| 12 | u32 | WindowCount |
| 16 | u32 | EventBits (offset; `Duration` bytes, bit 0 forward, bit 1 backward) |
| 20 | u32 | EventIndex (offset; `2 x Duration + 1` u32, `[2t + dir]` to `[2t + dir + 1]`) |
| 24 | u32 | Events (offset; 8 bytes each) |
| 28 | u32 | EventCount (tick events) |
| 32 | u32 | WrapForward (event index) |
| 36 | u32 | WrapForwardCount |
| 40 | u32 | WrapBackward (event index) |
| 44 | u32 | WrapBackwardCount |

Window (16 bytes): `Track u16`, `Pair u16` (pair index; marker index for a
marker window), `Start u16`, `End u16` (exclusive), `Slot u32` (offset of the
first TLB slot row of the window inside the timeline blob; 0 for markers),
`Flags u32` (bit 0 marker). Slot windows are the distinct
`(TrackIndex, Pair, WindowStart, WindowEnd)` of the slot rows in program-step
order; marker windows follow, one per marker that some feeder handles, with
`End = Start + 1`.

Event (8 bytes): `Window u16`, `Feeder u16` (feeder index), `Op u8` (`0` Remove,
`1` Insert, `2` PulseStart, `3` PulseEnd, `4` PulseMarker), 3 zero bytes. An
entry is the pair `(Window, Feeder)`.

Events at tick `t` in direction `dir` (0 forward, arriving from `t - 1`; 1
backward, arriving from `t + 1`), in this order, each group by entry order:

1. Span ends (`Remove`): forward `End == t`; backward `Start == t + 1`.
2. Span starts (`Insert`): forward `Start == t`; backward `End - 1 == t`.
3. Pulses: Start feeders at `Start == t`, End feeders at `End - 1 == t`,
   Marker feeders at the marker tick, the same in both directions.

`EventBits[t]` has bit `dir` set exactly when that list is non-empty. Looping
timelines also carry wrap lists: forward ends spans with `End == Duration`,
backward ends those with `Start == 0`; the runtime then processes tick `0`
(forward) or `Duration - 1` (backward). The runtime applies only the pulse ops
to entity rows; live spans come from the load-time `KindScore`.

### One assembler, per-timeline kind payloads

`Tl.LibraryAssembler` (Tl.Core) writes every `game.tlib`: `tl library` and the
Unity package both call it. Each timeline arrives as a `LibraryPart` (name, TLB
bytes, optional kind payload, library id of its `next`, timeline-reference
sites to patch); the assembler checks that every payload was baked against the
same kind catalog, computes the capacities above (`LibraryAssembler.Capacities`,
overrides in `LibrarySettings.Kinds` by kind or group name), merges the payloads
into the kind section and emits the file. `Tl.Gen.Tlb.LibraryBake.KindPayload`
writes a payload; `Tl.KindPayload` reads it.

Kind payload (`KindPayload`, one per timeline, little-endian):

| Offset | Width | Field |
|---|---|---|
| 0 | u32 | Magic `0x444B4C54` (ASCII `TLKD`) |
| 4 | u32 | Version `1` |
| 8 | u32 | KindCount |
| 12 | u32 | SectionLength |
| 16 | 16 x KindCount | per kind: `MaxSpans i32`, `MaxPulses i32`, `Inline i32` (-1 none), `GamePulses i32` |
| 16 + 16 x KindCount | SectionLength | a kind section of this one timeline, capacities zero |

The merged section copies the catalog (kind and feeder tables, strings) from the
first payload, writes the capacities, and moves each timeline row and its data,
shifting the row's data offsets. The result equals the section computed over
all timelines at once.

Fixtures: `tools/Tl.Bake.Tests/golden/kinds/` (`tl.project.json`, four timelines,
the committed `game.tlib` and `Kinds.g.cs.txt`). `KindLibraryTests` checks the
event lists against the clip windows in both directions, hand-computed
capacities, determinism and the no-rewrite rule. Regenerate the golden pack
after an intended format change with:

```sh
cd tools/Tl.Bake.Tests/golden/kinds && dotnet ../../../Tl.Bake/bin/Release/net10.0/Tl.Bake.dll library . --assembly ../../bin/Release/net10.0/Tl.Bake.Tests.dll --namespace KindFixture --ids /tmp/Timelines.g.cs --kinds Kinds.g.cs.txt
```

## Params (library version 3)

A param lets one clip field take a different value per entity while every
system reads the clip as before (issue #692). The game fills the values; the
library only names which bytes of which clip each param overwrites.

`tl library` and `tl bake` do not read params: a `params` key in
`tl.project.json` fails them. The separate tool `tl-params` (package `Tl.Params`,
`tl-params library <dir> --assembly Game.dll --out game.tlib`), reads the project and the
chained fields (`docs/json-format.md`, "Params"), bakes the timelines with each
chained field set to its `default` (or left zero), and calls
`LibraryAssembler.Assemble` with `LibraryPart.Params` and
`LibrarySettings.Params` filled. Its `dump <game.tlib>` command lists every
chained field.

Assembly validates each parameter against the baked timeline. Its track and
start tick must select one clip, and its field offset and width must fit that
clip's payload.

A library that chains no field is byte-identical to version 2 (or 1). A
version 3 library sets the header `Version` to `3`; it may or may not carry a
kind section (KindOffset 0 when not).

### Header fields (version 3)

| Offset | Width | Field | Value |
|---|---|---|---|
| 4 | u32 | Version | `3` |
| 28 | u32 | KindOffset | As version 2, or `0` with no kind section |
| 32 | u32 | KindLength | As version 2, or `0` |
| 36 | u32 | ParamOffset | Absolute, 8-aligned, after the kind section (or the last blob) |
| 40 | u32 | ParamLength | Section bytes (8-aligned); the digest follows |

### Param section

Offsets inside the section are relative to `ParamOffset`.

| Offset | Width | Field |
|---|---|---|
| 0 | u32 | Magic `0x4D415250` (ASCII `PRAM`) |
| 4 | u32 | ParamCount (at most 65,535) |
| 8 | u32 | EntryCount |
| 12 | u32 | NameBytes |
| 16 | 8 x ParamCount | declarations, ordinal by name |
| then | 12 x EntryCount | chained fields |
| then | NameBytes | UTF-8 names, then zero padding to 8 |

Declaration (8 bytes): `NameOffset u32` (into the names), `NameLength u16`
(not 0), `Type u8` (`0` float, `1` int, `2` bool), one zero byte. The param id
is the declaration index.

Chained field (12 bytes): `Timeline u16` (manifest id), `Track u8` (authored
track index), `Width u8`, `ClipStart u32` (the clip's start tick, at most
65,535), `FieldOffset u16` (byte offset in the clip value), `Param u16`.
Entries are sorted by `(Timeline, Track, ClipStart, FieldOffset)` with no
duplicates. A clip is found by track and start tick, never by pool index,
because pools are deduplicated. Width must fit the type: float 4, bool 1,
int 1, 2 or 4 (enums use their underlying width).

### Load and run

The loader validates the section (bounds, magic, counts, names, order, ids,
widths) and rejects it with "game.tlib params section invalid". For each
timeline with chained fields it builds `LibraryTimeline.Binds`, a `u16` table:
index 0 unused, then lists of `count, (param, offset, width) x count`. Each
step whose first clip (track, `WindowStart`) or second clip (track,
`FactorStart`) is chained gets `FirstBind`/`SecondBind`, the list index (0 =
none), and its `FoldLane` is set to null.

`PlaybackTable.Params` holds a `ParamRows`, one pointer to the
`ParamHeader` of the game's `ParamTable`, so it stays valid when the table
adds layouts or resizes later. Per entity the table holds a layout id (0 = no
params) and a row of 32-bit values (float bits, int, or 0/1); a layout maps a
param id to a slot in the row. `ParamRows.Bound` counts entities with a
layout, and `ParamHeader.Words` has bit `e` set when entity `e` has one. An
entity without params, or a param its layout does not hold, sees the baked
`default`.

Set layouts only through `ParamTable.SetLayout`: it keeps `Layouts`, `Bound`
and `Words` in step, and `Resize` keeps `Words`. A host that writes
`Header->Layouts` directly gets wrong values (packed kinds read baked tables
for that entity, or skip it). Checked builds (`TL_CHECKED`) throw on the next
tick when `Words` and `Layouts` disagree.

`TimelineWorld.Chains(pairKey)` tells whether any chained step has that pair.
A kind fed by such a step is "fed by params" (`KindStore.FedByParams`). It
keeps its span and pulse tables, so an entity without params runs every fast
path as before. An entity with params stays exact:

- While any entity has params, `Tick` sends the pulses of fed kinds as entries
  (through the entry-pulse mask), so the bound copy patches each clip.
- An entity with a layout stays packed. A packed run applies the kinds that read
  no bound clip from the shared words, stops after each fed kind
  (`KindStore.Splits`), and that kind reads the entity's own clips from a list of
  ready frames, so `Apply` order per entity does not change.
- The bound copy reads the tables for every other row.
- An entity whose layout changes is packed again at its next tick; its values stay
  exact.

A layout set between `Tick` and the systems' `Run` applies to pulses from the
next tick: that tick's pulses for the entity were already taken from the
baked tables.

Every generated kind method and event loop comes in two copies: the plain one,
the same code as before params, and a bound one. Once per kind (or per event
system) and run, the system takes the bound copy only when
`players.Params.Bound != 0` and the kind is fed by params (or one of the
system's event pairs is chained). In the bound copy a chained step copies its
clip (and the blend's second clip) to the stack, `ParamRows.Copy` writes the
entity's values over the chained fields, and the frame runs as before. Steps,
kinds and systems that nothing chains run the plain code, so they cost what
they cost before.

## Self-contained `tl`

`dotnet publish` of `tools/Tl.Bake` can emit a self-contained single file, named
`Tl.Bake` (`Tl.Bake.exe` on Windows):

```sh
dotnet publish tools/Tl.Bake/Tl.Bake.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true
dotnet publish tools/Tl.Bake/Tl.Bake.csproj -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=true
dotnet publish tools/Tl.Bake/Tl.Bake.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## Fixtures

`tools/Tl.Bake.Tests/golden/library/` holds `tl.project.json` plus `jump.json`
(channel, enum fields, a marker) and `slide.json` (`next: "jump"`, a `TimelineId`
field). `LibraryV2Tests` packs them into a temporary folder, loads the result
into `TimelineWorld` and checks ids, channels, `next`, event ticks and steps,
and that corrupt copies are rejected.
