# Library assembly benchmark
Measures the synchronous public `LibraryAssembler.Assemble` call (including allocating
and signing the returned image), not packing source assets, loading, gameplay or RSS.
Fixtures are produced by the real typed baker and the first timeline is loaded. Names,
input arrays, forced collections and checksum verification are outside the timer.
Allocated bytes include the output TLIB and count only managed allocations on this
thread; they are not retained memory. Shared and separate identical buffers represent
two different authoring workloads, not a production workload distribution.

Build this project in Release with the repo's .NET 10 SDK. For the before case, copy
Program.cs and the csproj to the same location in a separate baseline checkout and
build there too. Run `dotnet benchmarks/LibraryAssembly/bin/Release/net10.0/LibraryAssembly.dll`
in each checkout. Optional arguments: one, shared, copies, distinct, patch.
Require exact equality of all resulting SHA-256 hashes across revisions before comparing.

Linux x86-64, SDK 10.0.401, Release, one logical CPU, tiered compilation disabled.
Compared to c39e92ce. Three processes per revision in alternating order, seven samples
per process after three warmups; numbers below are medians of process medians. A
shared cloud host can give noisy timings. Exact allocated bytes were reproducible.

| Fixture | Before ms | After ms | Before allocated B | After allocated B |
|---|---:|---:|---:|---:|
| One small timeline | 0.00172 | 0.00160 | 1,600 | 912 |
| 1,024 names sharing one 2,048-clip buffer | 53.23060 | 0.16790 | 143,203,496 | 195,544 |
| 128 independent copies of the same 2,048-clip buffer | 3.57330 | 1.53840 | 18,023,336 | 147,160 |
| 4,096 distinct small timelines | 119.59500 | 2.15520 | 3,925,232 | 2,311,680 |
| 256 independently patched small timelines | 0.50887 | 0.14940 | 246,124 | 247,132 |

All five before/after output hashes matched. The heavily shared case is a favorable
edge case, not a 317× runtime speedup. Distinct buffers are compared byte-for-byte
on collisions. Patch-heavy unique small objects trade ~0.4% more allocation for
faster lookup.
