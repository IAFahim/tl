# The same games in .NET and in Unity

`check.sh` plays random games on both engines at once: on the .NET store, and on the systems of `com.tl.unity`. After every step it compares every playback slot, instance key and return point, every byte of 16 components, every event and the counts of dropped pulses and starts. It stops at the first difference of a game, cuts that game down to the few steps that still show it, and prints it as code.

It runs without Unity, on the [stand-in](../standin/README.md), so it checks results. It doesn't check Burst or speed.

## Use it

```bash
bash eng/unity/standin/src/publish.sh        # after a change in the stand-in
bash eng/unity/cross/check.sh                # 260 games, about half a minute on 4 cores
bash eng/unity/cross/check.sh 1000 40        # 40 games of each kind (1,000 of the short ones), from seed 1000
bash eng/unity/cross/check.sh 7 1 waits      # one game: seed 7 of "waits"
```

The games, their timelines and the kinds are those of `tests/Tl.Systems.Tests/Pack`, where the same games compare two .NET stores. `Gen` takes the declared systems out of that file, so each host runs the system its own generator writes.

## What it leaves out

- Operations that only one host has, or that have tests of their own: save and restore, direct writes to playbacks and components, clip parameters, worker threads.
- What [still differs on purpose](../../../docs/playback-control.md#host-differences) and would hide everything else: disabling one kind of a group, a library without kinds, a pulse to a kind the library doesn't hold, and a library that is replaced while pulses still wait for a system that did not run.
- What a game does after a row holds 65,535 entries. The .NET store stops there with an error and Unity has no such limit, so the game ends early. The summary counts it apart from the games that are the same.
