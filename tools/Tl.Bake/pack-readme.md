# Tl.Bake

The `tl` command (package `Tl.Bake`) compiles designer-authored timeline JSON into a `game.tlib` library for the [tl](https://github.com/IAFahim/tl) runtime. `tl --help` lists the commands. [Portable JSON](https://github.com/IAFahim/tl/blob/main/docs/json-format.md) describes the JSON files and the `bake`, `decode`, `run` and `inspect` commands.

```sh
dotnet tool install --global Tl.Bake --prerelease
tl library timelines --assembly MyGame.dll --out game.tlib --ids Timelines.g.cs
tl boss.json boss.tlb --assembly MyGame.Domain.dll
tl boss.json              # output defaults to boss.tlb; assembly discovered from the JSON's types
tl                        # exactly one *.json in the directory
tl --json --assembly MyGame.Domain.dll
tl --watch boss.json boss.tlb --assembly MyGame.Domain.dll
tl --strip boss.tlb boss.ship.tlb
tl --report boss.tlb
```

- Deterministic: identical inputs produce byte-identical assets.
- `--assembly` names the assemblies containing the track/clip structs. Pair
  keys hash the full type names (namespace and name, no assembly name), so
  the types may ship in any assembly at runtime; two types with one full name
  in one bake fail with both assembly names. Explicit `--assembly` always
  wins and skips discovery.
- Lazy forms: `tl boss.json` defaults the output to `boss.tlb` beside the
  input and discovers the assembly by sweeping DLLs under the launch
  directory for one defining every `(namespace, type)` pair the JSON
  references; bare `tl` requires exactly one `*.json` in the directory.
  Discovery does not find a generic track type such as
  `TlNoSettings<Game.HitClip>`, so pass `--assembly` for such a timeline.
  `tl.db` in the launch directory caches the last resolution per JSON and is
  rewritten whenever it goes stale. It holds local paths, so add it to your
  `.gitignore`.
- `--json` prints the authorable `(track, clip)` pairs the assemblies expose,
  with the names of their number and bool members, so authoring tools can fill
  type lists automatically. It leaves out enum, nested struct and `TlCurve`
  members, and prints `TlNoSettings` without its clip type.
- A `.tlb` (TLB1 version 6) stores each pair's unique track and clip values once in per-pair
  value pools and references them from frame slots by fixed-width `ushort`
  index in 24 B, 8-aligned slot rows (at most 65,535 unique values per pool).
  `--report` audits the split, including `pool/<pair>/track-unique-count`,
  `pool/<pair>/clip-unique-count`, and the totals `pool/unique-count` and
  `pool/value-bytes`.
- `--watch` re-bakes on save: it bakes every input once at start, then
  rebuilds only files whose content hash changed, printing JSON events
  (`ready`, `rebuild`, `skip`, `diagnostic`). A directory input watches every
  `*.json` in it; `--debounce <ms>` (default 100) coalesces editor saves.
- `--cache <dir>`: content-keyed cache; hits preserve timestamps, failures are
  never cached.
- Install the matching `Tl.CSharp` package for the runtime and the build-time
  consumer binding. Unity uses the `com.tl.unity` package from the
  [tl.unity](https://github.com/IAFahim/tl.unity) repository.
