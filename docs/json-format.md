# Portable JSON, schema 1

Tl data lives in three JSON documents. `tl bake` turns them into binary (`.tlb` per timeline, `game.tlib` per project); `tl decode` turns the binary back into the same JSON. Unity's `Tl > Export` writes the same timeline JSON through the same packer (`TimelineJson.Export` in `Tl.Gen.Tlb`).

Every document starts with `"schema": 1`. Any other value fails. An unknown key or a duplicate key fails with a message that names it, and a missing required key fails too.

## Export from the Unity Editor

Select Timeline assets in the Project window and choose **Tl > Export**. Tl writes `tl.project.json` and a file named after each Timeline, following Play Next, clip and marker links. Keep the files together. A timeline name is a key within this project. Tracks carry their settings and clips carry the actual typed payload, tick interval and parameter links. Muted tracks and Unity-only tracks do not play in Tl.

For initial state, select Hierarchy roots and choose **Tl > Export Scene JSON**. This includes child directors, timelines from Also Plays and the additional `export.scene.json`. Clear the selection to export open authoring scenes together. Open any needed SubScenes for editing first. Tl bakes the selected objects in a temporary world and exports the playback entities, their named state columns and ordered starting timelines, including a director’s initial tick. Scene requests use the zero-based entity order in that file. Keep empty or duplicate director names out of authoring when the host identifies entities by name.

Use a fresh output folder. The menu asks before replacing changed files. Cancelling leaves them alone. Missing clip or marker data, invalid chains and conflicting file names stop the JSON export. Restore the indicated fields or rename the conflicting timelines and export again.

Tl reserves `export.ui.json` for optional screen bindings. Rename any Timeline called `export.ui` before exporting JSON. If the folder contains previous bindings and the scene supplies none, scene export stops before writing any files. Choose a fresh folder for that scene.

An optional Studio Editor installation exposes the same writers as `com.tl.unity.timeline`. Its `Tl.Unity.Editor.TlExport.CanExport` and `Write(directory)` use the current selection in Edit mode. Choose Timeline assets or scene objects together by category. An unrelated or mixed selection is rejected. The tool supplies an empty absolute directory. Writing rechecks the selection and throws on error without opening a dialog. Both Tl menus also work in a standalone checkout.

### Read the Inventory example

The [Editor fixture](../tests/Tl.Packs.Tests/EditorExport/) has a Play On Awake director called `Backpack`, with an Inventory Bag that starts with two Stone. The `Gift` timeline runs at 60 ticks per second. Its `Supplies` track carries a `Reward` clip with `Item` set to `Wood` and `Count` set to 7, starting at tick 60 and ending before tick 120. From the repository root:

```bash
dotnet build packs/Inventory/Tl.Pack.Inventory.csproj -c Release
dotnet run --project tools/Tl.Bake -c Release -- run tests/Tl.Packs.Tests/EditorExport/export.scene.json --assembly packs/Inventory/bin~/Release/net10.0/Tl.Pack.Inventory.dll --steps 120 --checkpoints 30 --show
```

At the checkpoints after 30 and 60 steps the bag contains 0 Wood. After 90 and 120 it contains 7 Wood. All four keep the two Stone. The .NET host supplies the same pack or game assembly for the types and systems named by the export. The baker rebuilds the kind tables from it. The host supplies external parameters and game logic.

### Optional screen bindings

With both UI packages installed, include the Tl UI Timelines directors and their panels in **Export Scene JSON**. Open each referenced Screen Timelines SubScene for editing first. `export.ui.json` accompanies that scene when it contains UI authoring. It has `schema: 1` and a `screens` array keyed by unique director name. Each screen’s `slots` uses timeline names, with the main Timeline at 0 and Also Plays in order. Empty slots stay null. `targets` maps numeric target IDs to element names by array position. Preserve blank entries.

Each screen’s `panels` holds the panel name, layout and data source names, target selectors, indexed classes, templates and texts, commands, signals and list bindings. Command and signal actions resolve explicit timeline references to slots. Invalid timeline assignments fail before publication. External asset names are logical keys. The host supplies matching layouts, textures, rows, templates, input actions and event handlers. The callback counts identify authored hooks. Unity event listeners, scene objects, UXML contents and live game state remain in the authoring project. The .NET scene runner consumes the project and scene directly. A UI host can separately map the screen tables to its own controls.

## Timeline (`<name>.json`)

```json
{
  "schema": 1,
  "name": "push",
  "duration": 180,
  "channel": "body",
  "next": "rest",
  "tracks": [
    {
      "name": "force",
      "namespace": "Tl", "type": "TlNoSettings<Tl.Pack.Force.ForceClip>", "data": {},
      "clips": [
        { "name": "shove", "namespace": "Tl.Pack.Force", "type": "ForceClip", "start": 0, "end": 60,
          "data": { "Direction": { "x": 1, "y": 0, "z": 0 }, "Strength": 2, "Falloff": [1,0.9,0.8,0.7,0.6,0.5,0.4,0.3,0.2,0.1,0,0,0,0,0,0] } }
      ]
    }
  ],
  "markers": [ { "namespace": "Game", "type": "Hit", "tick": 30, "data": { "Amount": 5 } } ]
}
```

- `schema` is optional in a timeline (a timeline without it bakes the same bytes); when present it must be `1`.
- Root keys: `name`, `duration` (ticks, at most 65,535), `loop`, `hold`, `next` (timeline name), `channel` (channel name), `tracks`, `markers`.
- Types are `namespace` (dotted, may be empty) plus `type`. A track of a clip type without settings of its own is `TlNoSettings<ClipType>`. A generic type spells its arguments with their namespaces, as in `TlNoSettings<Game.Hit>`. No assembly name is needed: pair keys use the full type name only.
- `data` sets struct fields by name. Numbers must fit the field and be finite; `bool` is `true`/`false`; enums are member names; `TimelineId` fields are timeline names; `TlText` fields are strings (`""` is none), kept once per timeline and looked up with `world.Text(...)`; nested structs are objects; `TlCurve` is an array of exactly 16 numbers; a `fixed` buffer is an array of exactly its length. Fields left out are zero.

## Project (`tl.project.json`)

```json
{
  "schema": 1,
  "tickRate": 60,
  "channels": ["body", "voice"],
  "timelines": ["push.json", "moves/*.json"],
  "kinds": { "Game.Damage": { "gamePulses": 4 } },
  "packs": [ { "name": "Tl.Force", "assembly": "Tl.Pack.Force", "version": "0.1.0", "layout": "<digest>" } ]
}
```

`schema` and `timelines` are required. A `params` array (`[{"name": "jump_height", "type": "float"}]`, types `float`, `int`, `bool`) is read only by `tl-params`; see "Params". `kinds` keys are kind full type names (or group names). Channel order sets channel numbers (1-up). Timeline globs are relative to the project file and never match the project file itself. Layout of the packed result: `docs/library-layout.md`.

## Params

Any float, int, bool or enum field of a clip's `data` can be chained to a param
instead of holding a number:

```json
"data": { "Height": { "param": "jump_height", "default": 5 }, "ComeBack": { "param": "can_come_back" } }
```

The param must be declared in `tl.project.json` `params` with a type that fits
the field (enum fields take `int`). `default` is the value an entity without
that param sees; leaving it out means zero. Fields inside nested structs chain
the same way. Bake with the tool of the `Tl.Params` package:

```sh
dotnet tool install --global Tl.Params
tl-params library <dir> --assembly Game.dll --out game.tlib
```

`tl library` and `tl bake` reject the object form. At run time the game fills a
`ParamTable` and sets `PlaybackTable.Params = table.Rows`. A whole game that does
it is in the [readme of `Tl.Params`](../tools/Tl.Params/pack-readme.md).

## Scene (`*.scene.json`)

```json
{
  "schema": 1,
  "project": "tl.project.json",
  "entities": [ { "name": "cube", "states": [ { "namespace": "Game", "type": "Health", "data": { "Value": 10 } } ], "play": [ { "timeline": "push" } ] } ],
  "requests": [ { "step": 40, "entity": 0, "op": "Pause", "timeline": "push" } ],
  "direction": [ { "step": 100, "forward": false } ]
}
```

`op` is `Start`, `Stop`, `Pause`, `Resume`, `Seek`, `SetSpeed` or `SetReverse`, the same with `Channel` at the end (except `Start`), or `StopAll`. Each request names the fields its operation needs (`timeline` for timeline operations, `channel` for channel operations, `tick` for `Seek` and `SeekChannel`, `speed` for `SetSpeed*`, `reverse` for `SetReverse*`) and nothing else; a `play` entry and a `Start` may also have a `tick` to begin at. `direction` (optional) flips the whole world: `[{ "step": 450, "forward": false }, { "step": 900, "forward": true }]`.

`tl run <scene.json> --steps N --assembly <pack or game dll>...` executes a scene in the plain .NET host (`--library game.tlib` to skip baking `project`). Step `s` (0-based) applies the world direction set for `s`, the `play` entries (step 0 only, in entity order), then that step's requests in file order, then ticks once and runs the `[TimelineSystem]` structs of the given assemblies in full-name order. It runs only systems whose fields are all `Span<T>` (at most 16); it skips any other, such as one with an `Events<T>` field, and names it in a warning. It prints `hash=<H> steps=<N> entities=<E>`; `--checkpoints K` prints the running hash every K steps (`--show` adds every state value). `--export states.json` writes the state after every step (`--export-every N`: every N-th step) as a JSON array with one object per entity and step: `step` (1-based, the same count as a checkpoint), `entity`, `playback` (each playback slot as `timeline:tick`, space separated, in slot order, free slots as `0:0`) and one `Type.Field` key per field of every column in the scene, read after the systems ran, the same bytes the hash covers. Floats are JSON numbers (`NaN` and infinities are strings), enums are their numbers. The export does not change the printed lines or the hash. `SetSpeed` and `SetSpeedChannel` take `speed` as a multiple of 1/16 from 0.0625 to 15.9375; any other value is refused.

The state hash (`Tl.TlStateHash`, FNV-1a 64 over little-endian 32-bit words, a short tail zero-padded) is updated after every step: for each entity in scene order, its playback slot count and each slot’s packed 8 bytes (timeline id, tick, channel, flags, rate and phase), then the number of nonzero instance keys and each key after its slot index, then each slot's handover history, then the raw bytes of every state type any entity lists, types in full-name order (an entity without that state hashes zeros). Timeline ids are manifest ids (names in ordinal order), so any host that loads the same timelines prints the same hash.

## Commands

```sh
tl bake tl.project.json -o game.tlib --assembly Game.dll     # whole project (also: a folder)
tl bake push.json -o push.tlb --assembly Game.dll            # one timeline without channel or next
tl bake tl.project.json -o game.tlib --emit-sources Generated # also write Timelines.g.cs and Kinds.g.cs into Generated/
tl decode push.tlb -o push.json --assembly Game.dll          # one timeline; stdout without -o
tl decode game.tlib -o decoded/ --assembly Game.dll          # every timeline plus tl.project.json
tl run demo.scene.json --steps 600 --assembly Game.dll        # run a scene, print its state hash
tl run demo.scene.json --steps 600 --assembly Game.dll --export states.json --export-every 10   # every column field every 10 steps
tl inspect game.tlib jump --pulses --markers                  # tick, trigger, kind and method of each pulse; tick, type key and payload of each marker
```

Decode of a timeline is exact or it fails. It rebuilds each timeline from the TLB cold metadata (`docs/tlb1-layout.md`, "Cold metadata tail"): authored track and clip order, each clip label bound to its window, track and clip type arguments, channel and next names. It writes every value through its fields, refuses a value whose bytes do not survive that (for example a struct with nonzero padding bytes, named with the byte offset), and re-bakes the JSON it wrote, failing unless the bytes are identical. A stripped TLB (`tl --strip`) has no metadata and cannot be decoded.

What `game.tlib` does not store, so `tl decode game.tlib` cannot give back: the project's `kinds` and `packs` entries (copy them from the authoring project; decode prints a reminder for `kinds`), channel names no timeline uses (an unused name at the end of the list is dropped; one before a used name makes decode fail rather than renumber), the `params` of a library built by `tl-params` (each chained field comes back as its default number, and decode prints the names of the params), and the original timeline file names (each timeline is written as `<name>.json`).

## Migration from the earlier format

No compatibility layer is kept.

- `library.json` is now `tl.project.json` and needs `"schema": 1`. Rename the file; the old name is not read.
- The TLB cold metadata tail is version 2 (64-byte header, track and clip tables, generic type names, channel and next labels). Tails of version 1 are rejected by every metadata reader (`tl --report`, `tl decode`, `Tl.Tlb`); playback never reads the tail, so old files still play, but rebake them to inspect or decode them. Every TLB and `game.tlib` byte fixture was re-pinned; hot sections and all state hashes are unchanged (15725445039105234513, 6607956939547305625, 17113213892149364975).
- `TlbMetadataView` gained `Tracks` and `Clips`; type rows of generic types now carry their arguments in `Name`.
- Kinds are identified by full type name everywhere (library kind rows, `tl.project.json` `kinds` keys, `KindStore.IndexOf`/`Pulses<T>`, generated systems, the Unity registry and kind ids), so a pack's `Tl.Pack.Force.ForceKind` and a game's `ForceKind` coexist (IAFahim/tl#582). Write `"Game.Damage"` where you wrote `"Damage"`. The generated `KindCapacity` constants keep the short name unless two kinds share it.
