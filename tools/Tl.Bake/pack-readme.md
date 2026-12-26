# Tl.Bake

The `tl` command (package `Tl.Bake`) compiles designer-authored timeline JSON into a `game.tlib` library for the [tl](https://github.com/IAFahim/tl) runtime. For `bake`, `decode`, `run` and `inspect` see [JSON format](https://github.com/IAFahim/tl/blob/main/docs/json-format.md).

```sh
dotnet tool install --global Tl.Bake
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
- `--assembly` names the assemblies containing the track/clip structs and skips
  discovery. Pair keys hash the full type names (namespace and name, no
  assembly name), so the types may ship in any assembly at runtime; two types
  with one full name in one bake fail with both assembly names.
- Lazy forms: `tl boss.json` defaults the output to `boss.tlb` beside the
  input and discovers the assembly by sweeping DLLs under the launch
  directory for one defining every `(namespace, type)` pair the JSON
  references; bare `tl` requires exactly one `*.json` in the directory.
  For a track without settings, `TlNoSettings<Game.HitClip>`, it looks for the
  clip. A type outside any namespace needs `--assembly`. `tl.db` in the launch directory caches the last resolution per JSON; it
  holds local paths, so do not commit it.
- `--json` prints the authorable `(track, clip)` pairs the assemblies expose,
  with their number and bool members, for authoring tools. It leaves out enum,
  nested struct and `TlCurve` members.
- A `.tlb` stores each pair's unique track and clip values once, at most 65,535
  of each. `--report` prints the counts and bytes of every part, such as
  `pool/unique-count` and `pool/value-bytes`.
- `--watch` re-bakes on save: it bakes every input once at start, then
  rebuilds only files whose content hash changed, printing JSON events
  (`ready`, `rebuild`, `skip`, `diagnostic`). A directory input watches every
  `*.json` in it; `--debounce <ms>` (default 100) coalesces editor saves.
- `--cache <dir>`: content-keyed cache; hits preserve timestamps, failures are
  never cached.
- Install the matching `Tl.CSharp` package for the runtime and the build-time
  consumer binding. Unity uses the `com.tl.unity` package from this
  repository ([its course](https://github.com/IAFahim/tl/tree/main/unity)).
