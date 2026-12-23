# Runner: the whole pipeline in one console program

Three entities share one library: a hero who runs and jumps, a slider whose button press starts an explosion mid-slide, and a sipper who hops while running. The [main README](../../README.md#run-the-full-thing) explains the code. This page is how to run it.

From this folder:

```sh
dotnet build -c Release
dotnet run --project ../../tools/Tl.Bake -c Release -- library timelines --assembly bin/Release/net10.0/Runner.dll --out game.tlib --ids Timelines.g.cs --namespace Runner
dotnet build -c Release
dotnet run -c Release --no-build
```

With the `tl` command installed, `tl library ...` does the same as the second line. The first build is there because the bake reads the clip types from `Runner.dll`; the second copies `game.tlib` next to the program. Run all four again after you change a timeline.

The run prints footsteps, cues and hits as they happen, and a line every ten ticks:

```
  tick 10: hero y = 0.0 m, slider x = 10.0 m, jumps left = 3
...
  tick 20: hero y = 20.0 m, slider x = 20.0 m, jumps left = 2
...
done: hero y = 0.0 m (run loop carries no lift), slider x = 42.0 m.
```

`dotnet run -c Release --no-build -- --verify` runs the checks instead. It prints three `PASS` lines and exits with 0, or a `FAIL` line and 1.

## Files

- `timelines/*.json`: the timelines a designer writes; `timelines/tl.project.json` lists them.
- `GameLogic.cs`: the data, clips, tracks, kinds and systems.
- `Program.cs`: the host that loads `game.tlib` and steps the entities.
- `Timelines.g.cs`, `Kinds.g.cs`: written by the bake, committed. Do not edit them.
- `game.tlib`: written by the bake, not committed.
