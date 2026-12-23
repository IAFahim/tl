# SystemsCompare (retired)

This compared the first generated 4.0 systems before and after their fast path on the NewA/B/C/D shapes, plus netstandard2.1 twins, with the 3.x LiveBatch baselines alongside. All of it is gone from tl. Only the receipts are left: the harness source is in [revision `7c90cde7`](https://github.com/IAFahim/tl/tree/7c90cde7/benchmarks/SystemsCompare), but it does not build there either, because its LiveBatch half needs the removed `TimelineAsset`.

Committed release-machine snapshot (`results/new-fastpath`, i9-14900K, .NET 10.0.12):
NewA 945 μs, NewB 908 μs, NewC 836 μs, NewD 1450 μs medians, ~0 B allocated.
Pre-fast-path and old-baseline receipts sit beside them for the gate comparison.

Receipts: `results/old-baseline`, `results/new-prefast`, `results/new-prefast-21`,
`results/new-fastpath`, `results/new-fastpath-21` (BenchmarkDotNet reports + logs).
