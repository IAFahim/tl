# Kernel, layout and lifetime checks (review-kernels.md)

`./all.sh <tl tree> [name]` builds tl there and reruns every finding. Needs .NET 10, gcc, 2 cores.

- `unit/` (`Kinds.dll`): every kernel against a plain loop with buffers against unreadable pages (`kernels <seed> <rounds>`), whole packs of random libraries against a naive sum (`packs <seed> <rounds> [big|fades]`), `cues`, `size`.
- `e2e/` (`Systems.dll`): real worlds with the real generator: `look`, `rise`, `tight`, `cost <ticks> <timelines> [entities]`, `race <entities> <workers> <rounds>`, `crew <entities> <workers> <steps>`.
- `stress/`: the authors' stress game under `fence.c`, an allocator that puts every native block against unreadable pages, fills it with 0xA5 and never reuses it; reports overruns, double frees and leaks.
- `isa.sh`: one program in all instruction sets (AVX-512, AVX2, 128-bit only, scalar). 128-bit only takes the same branches as ARM64.

`KERN_TIMES=1` makes `cost` print times. A tree must not hold `bin` folders of another commit inside `stress/`.
