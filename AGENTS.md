# Repository rules

These rules apply to every human and automated contributor. More specific `AGENTS.md` files may strengthen them for a subtree but may not weaken the invariants below.

## Start here

- Before any work, pull the skill repo (`git -C <clone of https://github.com/IAFahim/unity-cli-skill> pull --ff-only`, clone it if missing) and read `skills/unity-cli-field-notes/SKILL.md`. Before you finish, push what you learned back to its `main`. Every agent brief starts with this.
- Use only the newest Unity 7 editor. Install a newer one by name with the Unity CLI (`unity install 7 --yes --accept-eula`); never test, pin or mention older versions.
- Finish and test locally first. CI is not a priority.
- Direct pushes to `main` are authorized by the owner: `git pull --rebase origin main`, then `git push origin HEAD:main`, never `--force`.
- Never hand-write or hand-edit Unity-serialized files (`.asset`, `.unity`, `.prefab`, `.mat`, `.meta`, ProjectSettings). Create them through Unity itself; the skill has the recipe.
- Unity ECS: `ISystem`, `IJobEntity`/`IJobChunk`, Burst, unmanaged data only; never `SystemBase`, managed components or GameObject lookups. A needed workaround means a lib is missing something: stop and `gh issue create` in that repo.
- Designers wire references in the Inspector; no `AssetDatabase.Load*`, `Resources.Load` or Find-by-name in runtime or authoring flow.
- No code comments.
- `packs/Motion` is the submodule [IAFahim/tl.motion](https://github.com/IAFahim/tl.motion). Clone with `--recurse-submodules` or run `git submodule update --init`. It holds the whole pack: the plain assembly, the Unity adapters, their tests and the Motion demo. The adapters use internals of `com.tl.unity` through `InternalsVisibleTo` by assembly name, so keep those grants. Change the pack in its own repository, then move the pin here. Its .NET project is `packs/Motion.DotNet`, outside the submodule, because Unity's build reads project files inside a package.

## Work coordination

GitHub Issues and the repository Project are the source of truth for all non-trivial work. The repository README defines the shipped architecture and release gates; it is not a shared mutable task queue.

Agent chats and local worktrees are disposable. A machine must be able to lose power after any published checkpoint without losing the task, its reasoning, or its recovery path.

- Put the complete task specification on GitHub before delegating it. The issue or a workstream comment contains the problem, invariants, owned files, dependencies, acceptance receipts, current checkpoint, material risks, and exact next atom.
- A private agent prompt contains only the issue URL or number and the instruction to read and claim its recorded workstream. Do not place unique requirements, design reasoning, or handoff state only in chat.
- Before acting, read this file, the README, the issue and its comments, linked issues and pull requests, Project 6 fields, and the remote atomic claim. If those sources do not define the work completely, update the issue before editing.
- Post a changed decision, scope, dependency, or next atom to the issue before dependent work begins. An agent's final response links the durable issue comment and remote commit; it is never the only report.
- Decide, do not ask. The owner is not a relay or a tie-breaker for what a developer would simply do. A decision that is reversible, in scope, and keeps public API and pinned hashes unchanged belongs to the agent: choose the safer option, record one line on the issue, continue. Ask only for tags, releases, visibility, deleting data the agent did not create, force pushes, public API or pinned-hash changes, source-budget waivers, and licence.

- Keep atoms short. Validate, commit, push, and record one atom before starting another. Prefer green checkpoints. If an atom cannot become green in the current session, push a clearly labeled recoverable checkpoint and record every known failing command; do not start the next atom from an unpublished or unexplained state.

- Create or select an issue before editing. The issue contains the problem, constraints, acceptance receipts, affected boundaries, and dependencies.
- Apply the `ai` label to AI-executed work plus one `area:*` and one `kind:*` label. Add the issue to the active GitHub Project.
- Claim a bounded workstream by posting its machine, agent, branch, worktree, owned files, and owned receipts. One issue may contain several independent workstreams and pull requests. Every workstream has its own atomic claim, branch, worktree, and non-overlapping ownership. Split work into a child issue when it has an independent outcome, acceptance criteria, or release decision.
- Branches use `<kind>/<issue>-<scope>`, where kind is `feat`, `fix`, `perf`, `refactor`, `docs`, `test`, `build`, `ci`, `chore`, or `release`. Names describe the shipped change and never contain agent names, model names, machine names, or orchestration terms. Issue titles state an observable outcome as a short imperative phrase. Avoid release codenames, implementation diaries, and vague buckets.
- Several agents may work on one issue through separate claimed branches. Only one active owner may push a workstream branch. A handoff or compare-and-set takeover transfers that ownership; multiple PCs never push concurrently to the same branch. The integration manager reviews overlap and orders or combines the pull requests.
- Workstream claim creation, Project updates, and issue-comment transitions are serialized by `refs/heads/issue-transactions/<issue>`. Every Project update writes Agent, Machine, Branch, and Checkpoint as one coherent latest-activity projection; scoped claim refs remain authoritative for concurrent ownership. Never recover a live transaction. After confirmed process or machine loss, use `eng/agent-work recover-lock <issue> <exact-transaction> <reason>` before resuming or taking over work. If recovery audit publication fails, retry with the exact retained recovery lock printed by the failed command.
- Rebase or merge the current default branch before final validation. Resolve semantic conflicts using the issue invariants, not by mechanically choosing one side.
- Post concise progress only when evidence or scope changes. Record commands, receipts, measurements, generated-size changes, and blockers in the issue.
- Push every green material checkpoint and before every handoff, delegated wait, shutdown, machine change, or switch to another atom. The issue comment names the last pushed commit, validation state, and any uncommitted work. Never leave another PC dependent on an unpushed checkout or private chat context.
- Open a linked pull request with `Refs #<issue>` when it completes one workstream and `Closes #<issue>` only when it satisfies every remaining acceptance criterion. The PR is the reviewable result; the issue remains the execution record.
- Pass the intended target branch to `eng/agent-work pr` for a stacked review. A workstream PR merged into that branch is complete and releases its claim; this does not imply that the integration branch reached `main`, that the parent issue is complete, or that a release is ready.
- Project issue states mean Backlog for work without settled acceptance, Ready for resumable unclaimed work, In progress while any workstream is active, In review when the only active workstream has an open PR, and Done only for a closed issue with no active claim. Pull-request cards move to In review when opened and Done after their exact merged head is verified.
- Another agent reviews correctness, architecture boundaries, source budget, and benchmark validity. The implementer does not self-approve.
- Merge only after required checks and review pass. Remove the worktree and branch after merge. Close abandoned experiments with their measurements and reason.
- On startup, every agent fetches origin and reads this file, the issue, linked dependencies, active claims, and open pull requests touching the same paths. On shutdown, it pushes its branch and leaves the issue sufficient for another machine to resume without private context.

Use `eng/agent-work` for issue creation, claims, checkpoints, handoffs, pull requests, and completion. Set `TL_AGENT` and `TL_MACHINE` to stable public team identifiers. The helper updates Project 6 and the issue while it pushes the branch. If GitHub is unavailable, keep working only within the claimed scope, then run the missing helper operation before handing off or starting another issue.

Start a stacked workstream with the optional explicit base, such as `eng/agent-work start 16 feat runtime-state "runtime state ABI" origin/feat/15-typed-playback`. The helper resolves and records the exact base commit before publishing its atomic claim. Omit the base only when `origin/main` is correct or when resuming an existing claim.

The cold-start entry point is the repository README. It links the release issue and canonical Project view. Live status belongs in GitHub; the README carries recovery procedure, architecture, gates, and links rather than a second mutable status board.

Small typo-only documentation fixes may share their parent issue. Emergency release repairs still receive an issue immediately after containment. No agent creates an untracked private task list as an alternative authority.

## Agent orientation

Do not rediscover the project: the README is the shipped contract and this file is the process contract. Fast facts: build the solution with `dotnet build tl.slnx`; core gate commands live in "Required validation" below. The figures in `docs/performance.md` and in the README come from `benchmarks/report`: `measure.py` writes the receipts, `render.py` writes the blocks between the `measured` markers — never hand-edit those. That page is the only one with current figures. No workflow deploys the public page; coverage receipts use dotnet-coverage (issue #211); the `tl` CLI has lazy argument forms and opt-in `--auto` namespace inference (see the README Authoring section). When an agent attempts a task and discovers a better approach, a blocker, or a shortcut the next agent should know, it records the suggestion on the owning issue before ending — the next agent starts from evidence, not rediscovery.

Launch delegated sub-agents in the background so an incoming session message cannot cancel a run mid-flight. When a delegating session dies, check its claimed worktree and branch for pushed atoms before treating the task as undone — salvage what already shipped instead of relaunching from scratch.

## Product contract

`tl` compiles immutable, heterogeneous timelines into deterministic execution. The shipped production contract is the data-authored surface owned by issue #56 and the README's authoring-contract sections: pure timeline selection, ordered typed operation jobs over borrowed component storage, and total signed `Tick`. Default state is ready; finite timelines clamp independently; every available crossed frame executes. One baked `game.tlib` holds every timeline. `new TimelineWorld(bytes)` loads it, and code names a timeline by its dense `ushort` id in the sorted manifest or by `Find`. The 3.x intern table behind `TimelineAsset.Load`, the pair-typed `Timeline<TTrack, TClip>` bank and the `Timeline.Bake`/`IBake` walk are gone; issue #597 deleted the last of them. .NET and Unity share domain operation signatures while retaining host-specific scheduling and storage adapters; the Unity host package lives in `unity/com.tl.unity`, its test and benchmark scripts in `eng/unity`. `src` is the only copy of the engine you edit: `tools/sync-unity.sh` copies it into the package. C catalog work remains deferred in the extracted local tl.c repository. Authoring/import validates definitions before execution; reflection, hidden allocation, and implicit runtime compilation are outside the generated path. Issue #27 remains the design and evidence record of the removed alpha.3 surface.

Production source plus UTF-8 relative paths must remain at or below 735,000 bytes under `benchmarks/source_budget.py`. Every public abstraction must justify its runtime, generated-code, and maintenance cost. Extensions belong in separate packages when they do not strengthen the irreducible runtime.

The data-authored timeline contract (README, "Data" through "Generated reports") is the shipped authoring contract, tracked by [issue #56](https://github.com/IAFahim/tl/issues/56). Read that contract before API work. Assets require no name, per-asset job binding, handwritten timeline class, catalog or schema marker. Typed frame queries are read-only stage views; the coordinator owns movement, consumer order, dependency completion and commit. Changes to the generator boundary, consumer identity, missing-component policy or loaded-asset lifetime must be proven before treating them as solved. Document changes through the issue protocol rather than silently reverting to the previous authoring model.

The consumer surface bounds are settled contract (owner amendment on [issue #356](https://github.com/IAFahim/tl/issues/356), 2026-09-22): up to 10 `Fold` results per consumer with element widths 1/2/4/8 bytes (8-byte results fold into adjacent 4-byte lane pairs), up to 30 live `ExecuteActive` columns per consumer (memo feeds included) bound by `TypeKey` through the caller-assembled `ColumnSet` with the warm read on the direct pointer row, a 40-slot consumer slot row, and the same-type duplicate-column rejection (TLGEN81). In the current generator TLGEN96 checks the `Fold` results and TLGEN90 the live columns and their unique types; `ColumnSet` and the slot row went with 3.x. This cap surface is closed: future agents do not re-file limitation issues against it; bound changes go through the #356 record only.

The owner resumed implementation on 2026-09-12 through [issue #56](https://github.com/IAFahim/tl/issues/56) (workstream `feat/56-data-authored-api`, tracked by its claim and pull request). The replacement shipped in 1.0.0-alpha.5 on nuget.org; the superseded alpha.3 authored surface was removed under [issue #65](https://github.com/IAFahim/tl/issues/65). Read #56's latest state and the project board before API work.

## Architecture boundaries

- `Tl.Runtime` owns the stable state, movement, frame, flags, and declaration ABI. It contains no registry.
- `Tl.Compiler` owns the language-neutral immutable plan and versioned extension contract.
- A frontend translates one language into the neutral plan plus a language binding.
- A backend consumes the neutral plan and its binding. It must not introduce assumptions into `Tl.Runtime` for its own convenience.
- `Tl.Gen.CSharp`, `Tl.Gen.C`, Unity/Burst, analyzers, editor tools, visualization, networking, banking, and other integrations are independently versioned packages.
- Language-specific type names, expressions, syntax nodes, and compiler objects never enter the neutral plan.
- Arbitrary behavior is represented by stable operation IDs. Each language binding supplies its implementation. No backend pretends to translate arbitrary code from another language.

## Code rules

- Production code contains no explanatory comments. Names, types, file boundaries, and tests carry the design.
- Prefer immutable values, pure transformations, total functions, explicit ownership, and deterministic order.
- Keep data separate from behavior. Validate once before emission; emit code whose legal states are already constrained.
- Do not add reflection, `dynamic`, boxing, delegates, LINQ, exceptions, managed allocation, locks, or indirect calls to a warm playback path without measured proof and explicit review.
- Unsafe code requires a stated lifetime, aliasing, alignment, and concurrency proof in the README's architecture and performance sections.
- Do not retain a managed reference, span, ref struct, generated input/output context, or callback frame beyond its call.
- Do not change ordered effects or floating-point evaluation to win a benchmark.
- Generated files must be deterministic, content-stable, and culture-independent. A cache hit preserves timestamps.
- Diagnostics identify the source location, invariant, and repair. Unsupported input fails compilation; it never silently selects a slower runtime.

## Performance rules

- Correctness receipts precede timing. Every benchmark consumes success, playback, and output state.
- Warm scalar playback must allocate 0 B. Batch results are labeled throughput and never presented as scalar latency.
- Compare one-variable baseline and candidate builds on the same machine. Retain raw BenchmarkDotNet JSON, Tier-1 or NativeAOT assembly, and PMU counters when available.
- Locate hot spots with the host PMU profiler (`perf stat`, `perf record` on Linux) before optimizing a measured path; record the counters with the receipts.
- Record cycles, instructions, branches, branch misses, code bytes, generated bytes, static data, per-row state, and managed allocation as distinct quantities.
- Do not use constant folding, dead output, unchecked failure, different fixtures, best-sample selection, timer subtraction, or hidden setup to improve a result.
- Keep a change only when exact receipts pass and evidence supports it. Record meaningful dead ends so they are not repeated blindly.

## Replacing an implementation

A new implementation becomes viable through small developer fixes, then passes a gate. The tl 5.0 rewrite started 1.3x to 3.7x slower than the code it replaces; profiling found bounds checks in the inner loop (1.1 to 2.2 ns per visit), per-tick whole-array copies, a per-tick allocation from parallel dispatch, run descriptors rebuilt every tick, indirect loads through an order array, managed arrays on the runtime path, and a quadratic start scan. Detail: `references/new-implementation-viability.md` in the unity-cli-skill repo.

- Profile before changing code and record where the time goes. Fix the small things before redesigning.
- Hot loops read sequentially by row with checks hoisted out. A tick costs active visits, not playbacks or capacity. Warm paths allocate 0 B including with workers. Runtime buffers are native, per the memory rules above; managed arrays at millions of entities cost setup time and large-object GC pressure.
- An A/B uses the same shape, machine and worker count on both arms with hash-exact output, the median of at least 5 runs on a quiet machine, and reports the old engine both as its lean loop and as its full generated path. An outlier is explained by a rerun.
- Measure at the owner's scale: millions of entities with 1 to 4 active timelines each, and up to 1000 timelines per player with 40 to 150 active. Report ms per tick and ns per active visit in the host the owner ships, Unity with Burst, as well as on .NET. Hash parity is not speed; a kernel micro-benchmark is not a system result.
- The new implementation replaces the old only when it is at least 2x faster at those shapes in Unity and on .NET, setup and memory are no worse, warm allocation is 0 B, hashes and pinned goldens are bit-exact, every suite is green with no test loosened (replace a timing threshold with a count-based assertion), a fresh clone of the pushed branch compiles, and a second agent reran the headline numbers. Until then it is a branch.
- A change may land without the 2x speed gate if it gives at least 2x less memory in a named shape with speed within 3 percent; the shape, the before/after byte arithmetic, and the worker count and run count of both measurements go on the issue.
- The source budget does not grow for a second live engine. The change that makes the new path the only path deletes the old one in the same change; a waiver is the owner's decision and is never assumed.
- If the gate is still missed after the profile-driven fixes, stop and report it; port only the parts that won onto the old layout.
- Report failed goals as failed. A todo whose result is "does not hold" is not done; label every number measured or projected with machine, shape, worker count and run count.
- A feature one host ignores must warn on that host; every documented example runs on every host before it is published.

## Memory and concurrency rules

- Generated definitions are immutable static data with process lifetime. Their exact bytes remain bounded and reported.
- The runtime data path is unmanaged. No managed arrays, registries, caches, or other GC-visible state on or reachable from playback, query, or asset storage; native blocks, value types, and function pointers only. Borrows of caller-owned columns for the ref-struct lifetime are the sole exception. The single owner handle of a native block may be a managed object holding only the pointer. This keeps the runtime loadable by ECS/Burst job compilation. Baking, import, and generator tooling may use managed types freely; their output must be unmanaged.
- The playback path defines no managed error surface: it throws no exceptions and returns no managed types; programmer misuse fails fast. Error classes are prevented structurally at authoring or bind time, where diagnostics live.
- Query state and component columns are caller-owned; generated queries borrow them only for the ref-struct lifetime.
- Any future runtime-loaded definition storage requires explicit publication, ownership, identity, and safe-reclamation proofs.
- Runtime and generated data layouts use explicit widths where they cross an ABI. Each native ABI defines size, alignment, version, ownership, failure behavior, and endianness scope.
- Add stress receipts for allocation, retained memory, compacting GC, aliasing, concurrent publication, maximum capacity, and NativeAOT whenever the affected boundary changes.

## Required validation

Run the smallest relevant checks during development and this core gate before pushing. It is a subset of the complete gate: the Release gate adds the release-artifact verification (`python3 -m unittest discover -s tests -p test_release_artifacts.py`, `eng/release-artifacts --candidate`) and the performance-page check (`python3 -m unittest discover -s tests -p test_performance_page.py`; `benchmarks/report/measure.py` and then `render.py` measure it again), and CI adds the NativeAOT isolation, package-only consumer, quick-start, and helper-script checks in `.github/workflows/ci.yml`. No workflow deploys the public page: `eng/deploy-playground` puts the timeline viewer from `tools/Tl.Playground/Playground/wwwroot/viewer` there by hand. The Blazor playground it replaced is commit `e3619bb6` on `gh-pages`; `git restore --source e3619bb6 --staged --worktree . ':!dev'` on that branch and a commit bring it back.

```sh
git submodule update --init
python3 benchmarks/source_budget.py
python3 -m unittest discover -s benchmarks -p test_collect.py
tools/sync-unity.sh --check
dotnet build tl.slnx -c Release -m:1 -p:NuGetAudit=false
dotnet test tl.slnx -c Release --no-build -p:NuGetAudit=false
sh -c 'cd samples/Runner && dotnet run --project ../../tools/Tl.Bake -c Release --no-build -- library timelines --assembly bin/Release/net10.0/Runner.dll --out game.tlib --ids Timelines.g.cs --namespace Runner'
dotnet build samples/Runner/Runner.csproj -c Release -p:NuGetAudit=false
dotnet run --project samples/Runner -c Release --no-build -- --verify
dotnet test tests/Tl.Core.Tests/Tl.Core.Tests.csproj -c Release -p:TlChecked=true -p:NuGetAudit=false
```

After a change under `src`, `tools/Tl.Gen.Tlb` or `unity`, run the package's tests too: `bash eng/unity/test-com-tl-unity.sh` with Unity, or `bash eng/unity/standin/src/publish.sh` and `bash eng/unity/standin/run.sh unity --all` without it. `bash eng/unity/cross/check.sh` then plays the same random games on the .NET store and on the Unity package and compares every value.

Run JetBrains Inspect Code when available. Classify remaining findings explicitly; do not suppress a real defect or add configuration solely to make a count zero.

## Public API and release rules

- Public API changes require approval-file updates, migration documentation, package version review, and package-only consumer validation.
- Before 1.0, public API changes ship without compatibility shims or obsolete aliases — rename or remove directly and record the migration in the release notes.
- A release tag points to the exact validated commit. Package versions, tag, release title, generated checksums, and repository commit metadata agree.
- Never move a published tag. Use the next prerelease identifier.
- NuGet publishing is automatic: pushing a `v*` tag runs `.github/workflows/publish-nuget.yml` (release gate, artifact verification, then trusted-publishing OIDC push through the `nuget-production` environment; no API keys). Never publish by hand.
- Do not choose a license or make legal compatibility claims without the repository owner's explicit decision.
- Do not commit credentials, machine-local settings, generated benchmark scratch, or unreviewed binary artifacts.
- Release readiness is tracked by one milestone and one release issue whose checklist links every blocking issue and exact artifact workflow run.
