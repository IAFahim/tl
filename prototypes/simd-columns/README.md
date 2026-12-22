# SIMD columns prototype

A clean-sheet layout for tl's pure kinds, built the way Unity ECS and Burst work: packed columns, no per-playback writes, plain loads and adds. It is a prototype beside the engine; nothing in `src` uses it.

- `Tables.cs`: the shared tables, built once per library from today's generated evaluators, and the shared clock.
- `Columns.cs`: 2-byte playbacks in 64-entity chunks, requests, and the look-ahead totals.
- `Kernels.cs`: the SIMD loops. `Look` adds along time, `Mixed` gathers across entities, `Packed` shuffles when 64 neighbours share a timeline. `Apply` stands for what the generator would emit.
- `Worlds.cs`, `Shape.cs`, `Bench.cs`, `Check.cs`, `Plain.cs`: today's engine on the same data, KindShape's library, the timed cells, the differential check and the plain ECS loops.
- `results.txt`: raw output of every reported run.

50,000 entities x 100 playbacks goes from about 26 ms to 0.5 ms per step on one core, and output is bit-identical. At 1M entities x 4 the gain is 6x to 17x, held back by the game's own component columns.

Build from outside the repository, so the pinned SDK is not required:

```sh
dotnet build -c Release tl/prototypes/simd-columns/SimdColumns.csproj -o /tmp/sc
dotnet /tmp/sc/SimdColumns.dll check --first 1 --seeds 4 --steps 300
taskset -c 1 dotnet /tmp/sc/SimdColumns.dll plain
taskset -c 1 dotnet /tmp/sc/SimdColumns.dll bench --rows 50000 --active 100
```
