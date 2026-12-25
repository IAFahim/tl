# Run the Unity tests without Unity

This tool compiles com.tl.unity and runs its EditMode tests with only the .NET SDK. Use it on a computer without Unity, such as a cloud machine, or for a quick answer before a real run.

**It doesn't replace a real Unity run.** It is a small copy, written for these tests, of the parts of Unity ECS that the package uses. It checks results. It doesn't check Burst, speed, jobs that break Unity's safety rules, or whether Unity itself accepts the code. A change is tested only after `eng/test-com-tl-unity.sh` passes in Unity.

It is not part of the package.

## Use it

It needs the .NET 10 SDK, bash, and tl in `external/tl-kinds` (`git submodule update --init external/tl-kinds`).

1. Build the tool once, and again after a change in `src`: `bash eng/standin/src/publish.sh`
2. Run every test: `bash eng/standin/run.sh . --all`. On main `8931979` this gave 1211 passed, 0 failed and 11 skipped in about a minute and a half. Ten of the skipped tests need Burst; `src/Runner/needs-burst.txt` lists them. The eleventh needs more component types than this copy has.
3. Run some tests of the main suite: `bash eng/standin/run.sh . Rewind`

The first argument is the tl.unity checkout to test, so one build of the tool can test several.

## Settings

| Variable | What it does |
|---|---|
| `STANDIN_SHUFFLE=<seed>` | shuffles chunks and jobs |
| `STANDIN_NOSIMD=1` | takes the scalar paths |
| `STANDIN_LEAKS=1` | lists memory that was not freed |
| `TL_REWIND_SEEDS=<n>` | plays more random rewind games |

## When it is wrong

- If a test uses a Unity API that is missing here, add the API in `src/Unity` and build again.
- If a test fails here and passes in Unity, the fault is in this copy. Fix `src/Unity`, not the package.

`python3 eng/standin/metas.py <log of a Unity run>` writes the `.meta` files exactly as Unity printed them.
