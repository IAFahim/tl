# Unity review tools
Everything runs in the authors' plain .NET stand-in (`.task-notes/cmsg_...FFFRhWJigXeAeSMoBLLLyQ/patches/standin-scratch`), no Unity needed. It shows results, native memory, leaks and out-of-bounds writes; it does not show real chunk layout, the job safety system or Burst code.

1. Build the stand-in (`src/publish.sh`), put it in `<work>/standin`, and copy `com.tl.unity` + `external` of the commit to check into `<work>/bnew` (new) and `<work>/bold` (main).
2. Copy `RvBench.cs` and `RvProbe.cs` into `com.tl.unity/Tests/KindsPure/Bench/` of both.
3. `standin/build.sh <work>/bnew Tl.Unity.KindsPure.Bench --define=FUZZ_NEW` and the same for `bold` without the define. Change the root path in the two scripts.
4. `probe.sh <bnew|bold> leak|peak|worlds|long|raw [name=value]` and `bench.sh <bnew|bold> shape=1 rows=2000 active=2,20 [restart=20] [groups=1] [rev=1] [lines=100 ticks=3000] [loops=0]`.
5. `scene-2046.txt` is a scene for the authors' fuzzer (`patches/fuzz-scratch/Fuzz.cs`, `go.sh <tree> replay <absolute path>`); add a bounds check after `Starts(...)` in `KindPackKernels.Straight` to see the bad row.
