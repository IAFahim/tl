# Senior review, November 2026 (history)

This folder is evidence of one decision. Nothing in it describes the current code.

In November 2026 an outside developer was asked whether tl 4.0 should be replaced by a rewrite called 5.0 (pull request #592). They saw only pasted source and ran nothing.

| File | What it is |
| --- | --- |
| `ask-senior-dev.md` | The question, with the state of the code and the issues at that time |
| `v5-src-changes.txt` | The source files that 5.0 added or changed |
| `senior-plan.md` | The answer: keep 4.0, and a plan in nine phases |
| `baseline-main.md` | Phase 0: tests, hashes, speed and memory of `main` at `a4d863ac` |
| `TODO.md` | The plan as a checklist. Most of its boxes were never ticked; the table below says what happened |

## What was decided

5.0 did not ship. #592 was closed without a merge, and #591 records why. The plan was carried out on 4.0 under #605, which is closed with all its phases.

| Phase | Result |
| --- | --- |
| 0 Baseline | Done, #595 |
| 1 Close 5.0 | Done, #596. The radix sort, the error codes of the library check, count-based tests and row-range workers were taken over |
| 2 Delete unreachable code | Done, #597 |
| 3 One motion rule, check before allocating | Done, #598 |
| 4 Memory per entity instead of one size for all | Done, #599 |
| 5 Cost follows visits | Done, #600, except 5c, dense dispatch: it was slower and was reverted in #620 |
| 6 Workers | Done, #601. 2.6x to 2.8x with 8 workers; the plan's harder mark, a quarter of the one-worker time, was not reached |
| 7 Generator | 7b and 7c done, #602. 7d, one identity code for both languages, was dropped because the keys did not match. 7a, the kind loop in Core, was not tried |
| 8 Developer experience | Done, #603 |
| Unity questions U1 to U12 | Answered, #604 |

## What replaced the plan's engine

The plan kept the layout of 4.0 and expected 1.6x on the tick at most. Later work went another way: the packed engine (#758, 23 December 2026) stores a playback as two bytes against a shared clock and reads values from tables built per library. The plan also allowed no more than 520,000 bytes of source; the owner has since raised the limit to 715,000 (#747).

- Current speed, memory and slower cases: [Performance and memory](../performance.md)
- Current layout and rules: [Playback control](../playback-control.md)
- One engine for .NET and Unity, which takes up the idea of 7a: #759
