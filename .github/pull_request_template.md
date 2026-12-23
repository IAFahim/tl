## Result

Describe the concrete trigger and resulting behavior.

Refs #

Use `Closes #` only when this finishes the whole issue.

## Boundaries

Name affected packages, public or generated APIs, ABI changes, and explicit exclusions.

## Evidence

- [ ] Exact semantic receipts pass
- [ ] Release build and tests pass with zero compiler warnings
- [ ] Source budget passes
- [ ] Warm allocation remains 0 B when playback changes
- [ ] Generated and retained memory deltas are reported
- [ ] JIT, NativeAOT, or native target checks pass where applicable
- [ ] Baseline/candidate evidence is attached for performance changes
- [ ] Documentation, migration, and package identity are updated

## Agent handoff

Record machine, agent, branch, worktree, reviewer, and remaining limitations.
