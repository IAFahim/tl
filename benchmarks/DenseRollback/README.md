# Dense multiplayer rollback
Runs 8,192 configured entities, either 128 or all 8,192 active, with four looping
timeline slots per active entity. The typed baker creates 12 timelines for the
existing pure-kind domain. Each frame runs generated movement and vitals over
locomotion, lift, damage and stamina, with staggered seek inputs and damage pulses.

- `step`: ordinary playback and systems, no snapshots.
- `save+step`: save every gameplay frame before the same step.
- `rollback`: save every frame; every 12th frame, simulate four intentionally
  divergent frames, restore the frame image and application-owned columns, then
  resume the authoritative input. Cost is reported per authoritative frame.

The harness verifies an exact digest of logical playback slots, application
columns, kind payloads/masks, playing bits and drop counters against the no-save
run. Snapshot storage is reported separately from total process memory:
`imageB` is the logical image length and `nativeImageB` is the allocated buffer's
capacity, read by reflection for measurement only. `managedB` counts allocations
on the benchmark thread over a warm 120-frame run. It was 0 in every cell.

Build with `dotnet build benchmarks/DenseRollback -c Release`. To compare another
revision, copy the project to the same location and build it there too. Run
`dotnet benchmarks/DenseRollback/bin/Release/net10.0/DenseRollback.dll` in each
checkout. The table uses SDK 10.0.401, Linux x64, Release, one pinned logical CPU
and `DOTNET_TieredCompilation=0`: three interleaved processes per revision,
each reporting the median of five runs after warmup. These are model workloads,
not network-latency, Unity, or deployment-hardware measurements.

Compared with `1b3179c`; times are ms:

| Active entities | Mode | Frame before → after | Save before → after | Restore before → after |
|---:|---|---:|---:|---:|
| 128/8192 | step | 0.00871 → 0.00974 | — | — |
| 128/8192 | save+step | 0.04364 → 0.05496 | 0.03017 → 0.03753 | — |
| 128/8192 | rollback | 0.05286 → 0.04901 | 0.03071 → 0.03123 | 0.03498 → 0.03556 |
| 8192/8192 | step | 0.12236 → 0.11924 | — | — |
| 8192/8192 | save+step | 0.65241 → 0.23204 | 0.11536 → 0.10886 | — |
| 8192/8192 | rollback | 0.72995 → 0.31252 | 0.11607 → 0.11020 | 0.11441 → 0.11918 |

The 449,706-byte logical image used 655,424 native bytes of retained capacity
in both implementations and at both occupancies. The speedup is primarily in
playback immediately after every Save, not in a faster image copy or a reduction
in image storage. The image does not store the dense cache; restore still
invalidates it before applying the snapshot.

## Round 3: destination cache during Restore

The image itself is unchanged. Restore can discard the destination's dense
bitmap rather than computing ticks that the snapshot will immediately overwrite.
This does not remove the source image's settled ticks or change event replay.
The DenseOracle regression verifies the digest immediately after restoring,
before running or settling the first replay frame.

Run `DenseRollback.dll --deep` to predict 24 divergent frames every sixth
authoritative frame before restore and replay. The default remains four
divergent frames every twelfth frame. The no-save controls are the same in
both modes. This compares with `c72a7d4`, the round-2 patch, not the original
pre-optimization timeline implementation.

## Measured comparison

AMD EPYC 9V74, Linux x86-64, SDK 10.0.401 Release, process pinned to logical CPU 2, tiering off, serialized A/B with shared lock. The deep table reports medians of three interleaved processes per revision. Times are milliseconds.

| Active slots | Mode | Frame before → after | Save before → after | Restore before → after |
|---:|---|---:|---:|---:|
| 128/8192 | step | 0.00901 → 0.00896 | — | — |
| 128/8192 | save+step | 0.04177 → 0.03997 | 0.03146 → 0.03036 | — |
| 128/8192 | rollback | 0.08633 → 0.08523 | 0.03136 → 0.03167 | 0.03334 → 0.03229 |
| 8192/8192 | step | 0.13142 → 0.12284 | — | — |
| 8192/8192 | save+step | 0.25743 → 0.24348 | 0.12063 → 0.11584 | — |
| 8192/8192 | rollback | 0.81795 → 0.79114 | 0.11075 → 0.11851 | 0.11972 → 0.03640 |

All replay digests, logical image lengths, retained image capacities, and zero warm managed allocations matched. The dense Restore call is the direct win; normal stepping and whole correction-frame results should not be interpreted as a similarly large speedup.
