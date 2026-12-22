# Old engine against new: differential harness

One game source (`game/src`, 9 systems, about 60 kinds of my own in two sets, `KindSet=A` and `B`) is compiled against the old and the new tl tree. `driver` loads both builds into one process, plays the same random script in both and compares, bit for bit, every component column and event after each system run, and every slot, playing bit, state hash and counter at each `View`. A difference is shrunk and saved to `faults/`.

Everything against another commit, one PASS or FAIL line per part, about 10 minutes on two cores:

    git worktree add --detach /some/tree <commit>       # then relax global.json there if the SDK is older
    ./check.sh /some/tree                                # LONG=1 adds 65,535-tick timelines and the clock wrap (10 minutes more)

The old tree is `/home/user/rv/diff-base` (3463954); give another as third argument. Set `SEEDS=50000000` for other random scripts.

Single steps: `build.sh <arm> <tree>` builds an arm into `out/<arm>`; `run.sh --arms base,<arm> --seconds 60 --seeds 1-9999 --profiles calm,busy` soaks; `--replay faults/x.json --dump` shows every step; `guard.sh` is `run.sh` with each native block of tl between unreadable pages, filled with 0xA5 (`GUARD_LEFT=1` guards the front); `patch.py <scratch tree>` puts my trial fixes in, so that known faults do not hide new ones.

`faults/*.json` and `faults/more` must all say "no difference" on a fixed engine. `faults/old-engine` are races the old engine has too (see 6 in review-behaviour.md). `DIFF_KNOWN=1` lets the writer make the cases of 5, 6 and 7 again; use it once those are fixed.
