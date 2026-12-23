# KindFeatures

What each playback feature costs on the packed engine, next to the per-slot rules or next to another build of tl. In the output `new` is the packed engine and `today` the per-slot rules of the same build.

One scenario per feature (`Features.cs`): starts and ends, chains, holds, channels, instance keys, pauses, seeks, reverse, world rewinds, speeds, clip events, markers, game pulses, disabled kinds, bound clip values, kinds that read the entity, saves and restores, reload, and all of them together. Each runs on one of the shapes `<entities>x<playbacks>`, where an `L` at the end means 64 timelines of 120 to 599 ticks that end and are started again, instead of 500 loops of 30 to 60 ticks (scenarios that need loops keep them), with a share of the entities that use the feature (`--mixes`). Both arms run the same script and are compared after the run: every column byte, slot and event. A line that starts with `DIFF` is a failure.

```
dotnet run -c Release --project benchmarks/KindFeatures -- --list
dotnet run -c Release --project benchmarks/KindFeatures -- --quick --shapes 10000x4L,10000x40 --features all
dotnet run -c Release --project benchmarks/KindFeatures -- --quick --features speed-2 --mixes all
dotnet run -c Release --project benchmarks/KindFeatures -- --memory --shapes 100000x4 --features calm,pulses
```

- `--time <seconds>` and `--rounds <n>` set how long each row is measured, `--workers <n>` runs it on n workers.
- `--solo` measures only the packed arm, so `today` reads 0. Build another revision in its own worktree and run both at the same time on two cores; that is the only fair way to compare two builds.
- `--control` runs the per-slot rules in both arms, so the ratio shows the noise.
- `--memory` starts one process per arm and prints native and managed bytes per playback.
- `--json <file>` appends one line per row; `report.py` turns such files into a table.
