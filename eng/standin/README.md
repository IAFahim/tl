# Run the Unity tests without Unity

WIP, a tool for whoever continues the rewind buffer. It is not part of the package. Drop this folder before the merge if you don't want to keep it.

It is a small stand-in for the parts of Unity ECS that com.tl.unity uses, written for these tests. It compiles the package with the .NET SDK and runs its EditMode tests. It checks results, not Burst and not speed, and real Unity can still refuse what it accepts.

- Build it first: `bash eng/standin/src/publish.sh`
- Run every test: `bash eng/standin/run.sh . --all`. The last full run gave 539 passed, 0 failed, 10 skipped (they need Burst).
- Run some: `bash eng/standin/run.sh . Rewind`
- `STANDIN_SHUFFLE=<seed>` shuffles chunks and jobs, `STANDIN_NOSIMD=1` takes the scalar paths, `STANDIN_LEAKS=1` lists memory that was not freed, `TL_REWIND_SEEDS=<n>` plays more random rewind games.
- A missing Unity API goes in `src/Unity`, then publish again.
- `python3 eng/standin/metas.py <log of a Unity run>` writes the `.meta` files exactly as Unity printed them.
