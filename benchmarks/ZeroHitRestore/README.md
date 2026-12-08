# Zero-hit restore

Run from the candidate checkout with a separate baseline checkout. The comparison builds the same harness and baked fixture against both copies of `Tl.Core`.

```sh
git worktree add --detach ../tl-restore-main 5ef231497e212ea76d58dd3f71b7b8f0cf1a3c18
python3 benchmarks/ZeroHitRestore/compare.py ../tl-restore-main
```

Each process uses one thread to restore a snapshot of one million active entities. Each has four inline slots, one Stomp at tick zero, and reach to Damage only. The snapshot has zero pending hits or kind entries. Setup, save, and correctness checks are outside the timed loop.

The script alternates the order of the two builds over five fresh processes per revision with tiered compilation off. Each process warms up seven times and records 13 restores. The output includes the median of all timed restores, the raw timings, the image length, and warm managed allocation. Both revisions must produce the same playback hash.
