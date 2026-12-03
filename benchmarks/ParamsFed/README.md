# Kinds fed by params

This measures what a chained clip field costs the kinds it feeds (#692, gates G1b and G2). It runs the `Tl.Params.Tests` game (`tests/Tl.Params.Tests/Game.cs` and its `Timelines`) with every entity on one timeline. Each tick runs `ApplyRequests`, the `Posing` event system with its events drained, `Tick` and the generated kind systems.

- `loop`: every entity plays `loop` (50 ticks, looping), where each visit is a chained clip.
- `act`: every entity plays `act` (160 ticks); entities restart in turn so every tick of `act` is always in play. Chained and plain clips mix.

Configs:

| Config | Library | Params |
|---|---|---|
| `rebaked` | defaults baked in, no params section | none |
| `rebaked-off` | as `rebaked`, span and pulse tables switched off | none |
| `rebaked-row` | the params row below baked in | none |
| `chained` | chained fields | no `ParamTable` |
| `chained-empty` | chained fields | a `ParamTable` with no bound entity |
| `chained-few` | chained fields | one entity in 1,000 holds the row |
| `chained-half` | chained fields | every second entity holds the row |
| `chained-all` | chained fields | every entity holds the row |
| `mixed-few`, `mixed-half` | reference only, not timed: runs `rebaked` and `rebaked-row` side by side and takes each entity's state and events from `rebaked-row` when it holds the row in `chained-few` / `chained-half` | none |

Entity `e` holds the row when `e % every == e / every % every` (`every` is 1,000, 2 or 1), so the entities with params spread over every start phase.

The row is jump_height 7, can_come_back false, chime_count 3, chime_tone High, lean_angle 6.5. The run prints a state hash over every `Body` and every drained event. `rebaked`, `rebaked-off`, `chained` and `chained-empty` must print the same hash, `chained-all` must print the hash of `rebaked-row`, and `chained-few` / `chained-half` must print the hash of `mixed-few` / `mixed-half`.

## Reproduction

```sh
dotnet build benchmarks/ParamsFed -c Release -p:NuGetAudit=false
DOTNET_TieredCompilation=0 perf stat -e instructions:u -- dotnet benchmarks/ParamsFed/bin/Release/net10.0/ParamsFed.dll act chained-empty 1000000 96
```

Arguments: timeline, config, entities, ticks. Instructions per tick are the difference of a 96-tick and a 32-tick run divided by 64, which cancels the bake and the start of every entity. Build the same project against the base commit for the other arm, with the same `Game.cs`. The bench compiles the test game, so every edit to `Game.cs` moves every baseline: compare numbers only within one game.
