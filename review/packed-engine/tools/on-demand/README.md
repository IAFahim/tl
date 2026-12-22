# Tools of the on-demand review

Both projects take `-p:Tree=<tl worktree with the on-demand branch>` (default /home/user/rv/od-feat). Build the tree's `extensions/Tl.OnDemand.Tests` first, then `dotnet build -c Release -p:Tree=...`.

- `Game/`: 14 kinds (derived ones included) on ten components, the random comparison with today's PlaybackTable. `Game.dll <first seed> <runs> <ticks>`; with guard pages put `LD_PRELOAD=<guard.so>` in front (`GUARD_LEFT=1` for the page below).
- `Game.dll extra`: edge cases (reload and rewind, use after Dispose, garbage). `extra long` (2,147,483,647 ticks, about 70 s), `extra threads 15`, `extra drift`, `extra costs`, `extra freed table|tick|reload|world`.
- `Game.dll time <entities> <playing> today|lean|mixed`: timings, pin to one core.
- `Fuzz/`: writes random kinds, keeps the ones the build check accepts and runs them against today's engine. `Fuzz.dll <tree> <first seed> <count> <seconds> [file]`; with a file it judges that one game.
- `cases/`: games written by hand. Wrong today: `l-`, `l1-`, `l2-`, `p1-`, `p2-`.
