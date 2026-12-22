# Review of the on-demand package (branch claude/project-thread-siuwxb, commit 3fbd0c65)

Independent review, 22 Dec. Engine compared: tl main 3463954. **While this review ran, the package landed on main as #745 (92b8f301, same content), so the open findings are about main now.** O1, O2, O3 were seen again on the new engine's current head cb78270b. Sources: `tools/on-demand/`.

## O1. Medium-high. The build check accepts a kind that changes shared state through a method call, and the values are then wrong without a word

- Where: `extensions/Tl.OnDemand.Gen/Proof.cs:122` (`case IInvocationOperation call`): the called method is followed, but nobody asks what it was called on. `Target` (`:153`) is only asked for assignments, increments and ref arguments. A method that isn't `readonly` changes its struct in place when that struct is an element of a `static readonly` array.
- Smallest input (`cases/l1-rng-in-feeder.txt`), a normal way to keep one random generator per player:
  `static readonly Rng[] Each = new Rng[4];` and `[Feeds(typeof(AKind))] public static int On(in TlFrame<AClip> frame) => frame.Clip.Amount + Dice.Each[0].Next(6);`
- Wanted: TLGEN204 or TLGEN206, as for `Dice.Seed++` or `Table[0]++` (both are refused). The page says "never a wrong value". Seen: it builds, and today's engine gives Value 98 where on demand gives 88 after 10 ticks.
- Same in an `Apply` (`l2`, `l-readonly-array-struct`), and through a property whose getter calls such a method (`p2`).
- Second form of the same gap (`p1`): a getter that calls a changing method on a local struct (`int Up() => ++N; public int Next => Up();`). `shine.Value += total * roll.Next` counts as "total times a number" though the number depends on the total: 521 against 520.
- Reproduce: `dotnet Fuzz.dll <tree> 0 1 60 cases/l1-rng-in-feeder.txt`.
- Fix, one line in `Purity.Walk`: for a call with `Instance: { Type.IsValueType: true } on, TargetMethod.IsReadOnly: false`, call `Target(on)` unless `on` is a `readonly` field (the compiler copies those). `Target` already refuses an array element and `this` inside a getter.

## O2. Medium-high, speed. In a struct where one kind replaces and another adds to the same component, every read is slow, and it can get slower for ever

- Where: `extensions/Tl.OnDemand/Plan.cs:117-119` sets one flag, `Tangled`, for the whole struct. Then `OnDemandTable.cs:208` takes the `Woven` path for every read: all kinds are worked out, not only those of the asked component, with native allocations per read (`Elapsed.cs:87`, `:263`). And `Elapsed.cs:245` keeps a running sum only when `after == 0`, so the stretch after the last replaced value is walked again on every read.
- Smallest input: tl's own packs. A struct of `Health` reads `Health` in 0.49 us; a struct of `Health`, `Pose` and `Tint` reads the same `Health` in 4.3 us, because `MotionPosition` and `MotionStep` share `Pose`.
- Growing cost, one entity read on **every** tick, four playing, two of them feeding a strongest-wins kind, `Clear` replaced a value once at tick 2 (`Costs.cs`):

| Ticks so far | `Purse` (nothing to do with it), mixed struct | `Purse`, struct without such a pair |
|---|---|---|
| 100 | 34 us | 0.3 us |
| 3,600 (a minute) | 135 to 186 us | 0.3 to 0.5 us |
| 36,000 (10 minutes) | 1.0 to 1.4 ms | 0.3 to 0.5 us |
| 216,000 (an hour) | 7 to 10 ms | 0.4 us |

- Wanted, from the page: "a read looks through the ticks since that entity's last read". Seen: since the last replaced value, again on each read, and for components that no such kind touches. The page doesn't mention it, and its benchmark has no such struct.
- Values stay right. Reproduce: `dotnet Game.dll extra costs`.
- Fix: decide `Tangled` per group of kinds that share components and skip the kinds outside the asked group (one mask test in `Woven.Visit`), and keep the running sum from the last replaced value too.

## O3. Medium. After a library reload, `Rewind` to the tick before accepts and gives back the wrong values

- Where: `extensions/Tl.OnDemand/OnDemandTable.cs:574-575` (`Sync`), with `:373` (`_kept` + 1 in `Tick`) and `:514` (the range check in `Rewind`).
- Smallest input: rewindTicks 8. Write Hp = 100, 5 ticks, write Hp = 7, `world.Reload(sameLibrary)`, `Tick()`, `Rewind(5)`, read Hp.
- Wanted: 100 (the page: "Back to how everything stood right after that tick. It undoes every Write"), or an exception (the page: a reload "also forgets the ticks you could rewind to"). Seen: 7, no exception. Without the reload: 100.
- Why: the reload empties the journal of the tick that is running, writes of that tick included, but the tick then counts as one that can be rewound.
- Reproduce: `dotnet Game.dll extra`, first case.
- Fix, one line: `_kept = -1;` in `Sync`, so that nothing before the reload's own tick can be reached.

## O4. Was medium, fixed since on `claude/project-thread-j9i7md`. On top of the new engine it merges without a conflict but does not build

- Where: `extensions/Tl.OnDemand.Gen/OnDemandEmitter.cs:71`, merged onto `claude/project-thread-j9i7md` 7579d487: `error CS7036: no argument given for 'cued' of SystemEmitter.EmitFrameHelper(SystemConsumer, int, bool)`.
- Why: the generator compiles the engine generator's internal sources, so an engine change to a private method breaks it. Whichever branch lands second needs the fix.
- Reproduce: scratch worktree of j9i7md, `git merge --no-commit origin/claude/project-thread-siuwxb`, build `extensions/Tl.OnDemand.Tests`.
- Fix, one line: `EmitFrameHelper(assignment.Consumers[c], c, false);`. With that it builds with 0 warnings.

**Now:** j9i7md at cb78270b has merged main, passes `false` there, and has fixed the generator faults below (acb9d139). Suite there: 175 passed, 0 failed. My differential there: 200 runs, 484,158 entity-steps, 4,112 rewinds, 0 differences.

### On top of the older head 7579d487: two of the package's 175 tests failed (with O4's fix in), and both pointed at the new engine's generator

Merged onto 7579d487: 173 passed, 2 failed. My own differential: 150 runs, 363,556 entity-steps, 3,105 rewinds, 0 differences.

- `ProofTests.EveryAcceptedKindMatchesTodayAndTheRestAreRefused`, case j14 (`[Feeds(typeof(Set<Purse>))]` where `Purse` has a private field): the engine's own `TimelineIncrementalGenerator` throws NullReferenceException at `src/Tl.Gen.CSharp/Analysis/KindShapes.cs:28` (`steps![0]` with `steps` null), so the whole game gets no generated code. Works on main. Fix: `steps is null || steps[0] != ""`.
- Same test, case g7 (a kind whose value is `int?`): the new generated code does not compile (CS8377, `IKindSpanValues<int?>`). Works on main.
- `ProofTests.AProjectReferenceInAnEditorWorksLikeABuiltAssembly`: `src/Tl.Gen.CSharp/Analysis/LaneBody.cs:24` asks for the semantic model of a syntax tree from another project (ArgumentException, CS8785), so in an editor with project references the on-demand struct gets no code. Same class of fault that this branch fixed in `SystemReader.FlagRead`. Fix: return early unless `compilation.ContainsSyntaxTree(tree)`.

## O5. Low. Using a table after `Dispose` kills the process instead of throwing

- Where: `extensions/Tl.OnDemand/OnDemandTable.cs:146` (`Read`), `:226`, `:364`, `:671`: `_disposed` is only looked at by `Dispose`.
- Smallest input: `table.Dispose(); table.Read<Vital>(0);`. Wanted: ObjectDisposedException, as `KindStore` gives. Seen: a read of freed memory, AccessViolationException, process gone (also without guard pages). `PlaybackTable.CountOf` has the same habit today, so it's no step back.
- Reproduce: `dotnet Game.dll extra`, last case, or `extra freed table`.
- Fix, one line: set `_entities` to 0 in `Dispose` (drop its `readonly`), so the range check that every call already has throws.

## O6. Low, wording. "Fractions can differ in their last digits" is too mild for long sessions

- Where: `docs/on-demand.md`, "What differs". 0.1f added on each tick for 216,000 ticks (an hour): today's engine 21553.244, on demand 21600. The third digit differs. It is inside the bound that the next sentence gives (277 here), and on demand is the one that is right. But a player on a PlaybackTable and a server on an OnDemandTable drift apart.
- Reproduce: `dotnet Game.dll extra drift`.
- Fix: give this example instead of "last digits".

## Noticed, not shown to give a wrong value

- The build check trusts every member of `Tl.Core` (`Proof.cs:63`). A feeder that reads `S.Other.CountOf(0)` from a `static readonly PlaybackTable` is accepted (`cases/s1-live-table.txt`), though that count changes between ticks and the value is worked out once, at load.
- A strongest-wins kind on an entity where one timeline has a speed of its own is walked tick by tick on the first read after a gap: 0.6 ms after 600 unread ticks, 8 to 18 ms after 36,000, 50 to 90 ms after 216,000 (without a speed 0.006, 0.23 and 1.4 ms). A start or a `Write` on such an entity pays the same. The page says a read looks through the ticks, but gives no numbers.
- `Rewind(0)` also undoes the `Write` calls that set up the entities before the first tick. That follows the page's rule, but a sentence would help.

## What was covered

- Read: all of `extensions/` and the four changed lines in `src/`.
- Own game, 14 kinds (While, Set and Sum among them) on ten components, against `PlaybackTable` (same `src`, equal to main but for the friend list and two generator lines): 400 runs, 1,212,319 entity-steps, 1,056,832 whole-entity comparisons, 10,264 rewinds, 4,219 replays forward, 12,030 reads ahead, 574 reloads, 0 differences. Fractions used at most 0.64 of the bound on the page.
- With guard pages: 70 runs, 167,310 entity-steps, 0 differences, no fault (blocks against the page above and below).
- 2,147,483,647 real ticks in one table, all values right, the next `Tick` throws, a rewind there works.
- 115,200 reads from four threads at once (with reads ahead), 0 wrong.
- 2,750 random games for the build check: 1,227 accepted and each run 30 times, 0 wrong. 33 more written by hand: five wrong, all of them O1.
- My two harnesses do notice planted bugs: 19 of 40 runs, and 12 of 100 accepted games.
- Its own suite once: 175 passed, 0 failed, 87 s. `plant_bugs.py` not run: 56 rebuilds with a test run each, far over five minutes.

## Measured (shared machine, load about 3, one pinned core, .NET 10, 10,000 entities, medians)

`today` moves all ten components; the lean struct has three (no pair as in O2), the mixed one all ten.

| | 4 playing each | 40 playing each |
|---|---|---|
| Tick, today | 6.2 to 8.2 ms | 48 ms |
| Tick, on demand, nothing read | 20 ns | 20 ns |
| Lean: tick and read the struct of 1%, 10%, 100% | 0.04, 0.56, 4.9 ms | 0.15, 2.1, 17.6 ms |
| Mixed: tick and read the struct of 1%, 10%, 100% | 0.48, 5.0, 66 ms | 2.4, 40, 288 ms |
| Mixed: read one sum component of 1%, 10%, 100% | 0.46, 5.1, 63 ms | 1.5, 31, 291 ms |
| 1% start and stop on each tick, today | 5.4 to 6.2 ms | 37 ms |
| The same, on demand (lean, mixed) | 0.18, 0.35 ms | 0.63, 1.8 ms |
| Memory per entity of the process: today, lean, mixed | 930, 347, 533 B | 1624, 1391, 1659 B |

Managed garbage: 0 B in 3,000 warm ticks with starts, stops, writes, reads, reads ahead and rewinds.

So with a mixed struct on demand is slower than today from about one entity in eight read per tick; with a lean one it wasn't slower even when all were read.

## Rules and merging

- Public API of Tl.Core and pinned values: unchanged. `src` is 562,911 of 563,000 bytes. `extensions/` isn't in that count; the branch adds its own line to `benchmarks/source_budget.py` with a limit of 160,000 that it set itself, 159,907 used.
- The branch merged into its base 3463954 and into today's main 92b8f301 without a conflict (nothing left to merge there: main holds it). New engine: see O4.
