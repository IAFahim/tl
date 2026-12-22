# Review: generator, inferred shapes, generated code

Compared: tl main 3463954 against 7efbded3 / core head e95891e4. The same user source is compiled by each tree's own generator and played with the same library and script; every written byte is compared after every step. Sources: `tools/generator/` (README there).

## G1. (Medium, silent wrong values) Overlapping fields: a column with an explicit layout goes through the vector loop as if its fields were apart
- `src/Tl.Gen.CSharp/Analysis/LaneBody.cs:77` (`Read`) accepts any public field; `KindShapes.cs:47` (`At`) refuses `FieldOffset` fields for Combine, LaneBody does not. Same family as K3.
- Source: `[StructLayout(LayoutKind.Explicit)] struct Out { [FieldOffset(0)] public float X; [FieldOffset(0)] public int I; [FieldOffset(4)] public float Y; }`, a last-wins float kind with `Apply => { o.X = v; o.Y = o.I; }`. Old: Y is the int seen through the new X. New: Y comes from I as it was before the step, because each field is loaded once before the body and stored once after it. `o.X = v; o.I += 1;` and two overlapping floats differ the same way, on every chunk of 64 with more than 7 packed.
- Reproduce: `./all.sh 09` then see `LaneUni_a`, `LaneUni_b`, `LaneUni_c` (21 of 35 runs differ, all with 64 or more entities).
- Fix: refuse a type whose `StructLayout` is not plain sequential with the default Pack in `Read` (that closes K3 too).

## G2. (Low) `Tl.Sum<V>` of a struct with overlapping fields adds up differently
- `src/Tl.Gen.CSharp/Analysis/DerivedKinds.cs:48` shapes a derived kind from its fields without looking at `FieldOffset`. Two int fields at offset 0: old adds both in turn (A = 31 against 27 at step 0 of `Derived_Sum_Union s0 n8`), new joins them as separate lanes.
- Reproduce: `./all.sh 05`. Fix: no lanes for a value with `FieldOffset` fields.

## G3. (Medium, silent wrong values) A feeder that calls an interface method through a type parameter is taken for pure when the interface has a default body
- `src/Tl.Gen.CSharp/Analysis/KindShapes.cs`, `IsPure`: `Calls(o.TargetMethod)` looks at the interface's own body (`float Get() => 1f`), not at what the struct really runs. The value is then worked out once per library and never again.
- Source: `interface ISrc { float Get() => 1f; } struct Src : ISrc { public float A; public float Get() => A * H.Scale; } static float Call<T>(T s) where T : struct, ISrc => s.Get();` with `[Feeds(typeof(K))] static float E(in Frame<Tr, Clip> f) => H.Call(new Src { A = f.Clip.V });` and the game changing the static `H.Scale` between steps. Old: follows the new `Scale` (from step 1 on). New: keeps the first one for ever. Also when `Get` counts calls (`Now++`). Differs for last-wins, float sum and Each kinds, at every entity count, without workers.
- The same holds for a virtual or interface default body of a class instance (`TargetMethod` is virtual or a member of an interface).
- Reproduce: `./all.sh 10`, `Feed_dim_*`, `Feed_dim2_*`, `FeedEach_dim*` (all runs). Fix: an interface, virtual or abstract target is not pure.

## G4. (Low to medium) `Apply` and `Idle` no longer run in entity order, and the order now depends on which entities happen to be packed
- `src/Tl.Gen.CSharp/SystemEmitter.cs`, `Kinds`/`EmitPacked`: `Packed_i` runs over all packed entities first, `Kind_i` over the others afterwards. docs/library-layout.md:200-202 promises that `Idle` runs "in the entity order of the kind table"; for `Apply` of a span kind with a declared `Combine` main also went in entity order.
- Who notices: an `Apply` or `Idle` that touches something shared by all entities (a random generator, a list or counter behind an `in` context or a static). A `ref` context is safe, those kinds don't pack. Because a restored table starts unpacked, a replay after a rollback can make these calls in another order than the first run did.
- Source: `[TimelineKind] struct K { Combine => total += next; Apply(in int v, ref Out o) { o.V = v; } static void Idle(ref Out o) => o.Q = H.Next(); }`, `H.Next()` counts from 1 in every run. Step 2 of seed 0, 72 entities: old e22 = 2, e32 = 3; new e32 = 2, e22 = 3. For `[TimelineKind(Combine = KindCombine.Sum)]` with the counter in `Apply` the order is wrong in every step looked at. Pulse-only kinds were not in entity order on main either.
- Kinds whose `Combine` is only inferred are safe for `Apply` (an impure `Apply` is not inferred), but `Idle` is not looked at.
- Reproduce: `./one.sh 20`. Fix: ask `IsPure` for `Idle` and for a declared kind's `Apply` before packing, or say in the docs that the order is free.

## G5. (Low) Generated systems no longer compile in a netstandard2.1 library
- `src/Tl.Gen.CSharp/SystemEmitter.cs:347` writes `MethodImplOptions.AggressiveOptimization`, which netstandard2.1 does not have: CS0117 in every `Packed_i`. With main's generator the same library compiles for netstandard2.1 at C# 9, 11 and latest (given `System.Runtime.CompilerServices.Unsafe`, which both need). net10.0 is clean with nullable on and warnings as errors at C# 12 and latest; two builds give identical text.
- Reproduce: `lib/` in the tools, `dotnet build lib.csproj -p:Root=<tree> -p:Tfm=netstandard2.1 -p:Lang=latest -p:Unsafe=true -p:Gen=g`. Fix: write `(MethodImplOptions)512`, as the runtime does.
- Size of generated code: a five-kind game grows from 1,676 to 2,892 lines (78 to 141 KB); the repo's own five snapshots from 23,968 to 36,900 lines.

## K2 seen against today's engine
`Feed_dir_fsum s2 n8` step 234, a plain `total += next` float kind over crossfaded clips whose parts join to whole numbers: main -7.9999995, new -8. So K2 is a change against today's engine, not only against the per-slot rules.

## Held
About 20,200 runs and 4.3 million steps over 336 kinds and 40 systems of 3 to 16 kinds, forward and backward, 8 to 200 entities, with and without 4 workers, 90 percent or more packed in most games. Apart from the items above, equal to main bit for bit; one more difference is only the sign of a NaN (`o.X = v - -o.X`). Lane loops also without AVX2 and with no vectors, and with columns that end at an unreadable page.

Note for the docs: the vector loop reads and writes back all 64 rows of a chunk, also rows that got nothing. Workers split at multiples of 64, so tl never races with itself, but a game thread that writes the same column for other entities while `Run` is going would lose its writes. On main only rows with a value were written.


## Fixed in (core thread, 22 Dec 07:45Z)

G1 to G4: 7579d487, with tests that failed before: `PackEdgeTests` (G1 `AColumnWhoseFieldsShareBytes...`, G2 `ASumWhoseFieldsShareBytes...`, G4 `AnApplyOrAnIdleThatCounts...`) and `KindShapesTests` (G3, three interface rows). G1 is a check at run time (offsets apart), so it also holds for types from other assemblies; G2 can only see `FieldOffset` in the game's own source. G4: a kind whose `Apply` or `Idle` could see another call's effect (not pure) stays out of the words and runs in entity order; pulse-only kinds keep packing, since main didn't run those in entity order either.
