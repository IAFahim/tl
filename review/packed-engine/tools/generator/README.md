# Generator and inference: one source, two trees

`base/Rv.csproj` and `feat/Rv.csproj` build the same game sources (`src/Host.cs` + `src/parts/PNN.cs`) against `../gen-base` (tl 3463954) and `../gen-feat`; each uses its own tree's generator. `src/Host.cs` bakes seven random timelines per seed, sends random requests and prints a hash of every written byte per step.

- `./all.sh 01 02 ... 11 21 22 23 26` builds, runs (5 sizes, 7 seeds, 4 workers at 200 entities) and compares. Parts 00-11 come from `cases.py` (336 kinds), 21-23 from `fused.py` (40 systems of 3 to 16 kinds), 20 = call order and checked arithmetic, 24 = K2, 25 = purity and constants, 26 = columns that end at an unreadable page.
- `./one.sh NN [n72]` compares each game of a part on its own without workers (use it for 10, 20, 25: their statics race with workers).
- Look at one step: `dotnet out/feat/09/Rv.dll /tmp/x.txt LaneUni_a 0 1 n64`.
- `lib/`: compile check for netstandard2.1, C# versions, nullable, identical output.

Another commit: `git -C ../gen-feat checkout --detach <commit>`, then the same commands. Expected today: 05 Derived_Sum_Union (G2), 07 LaneF_negx (sign of NaN only), 09 LaneMis (K3), LaneUni (G1), Feed_dir_fsum (K2), 10 Feed_dim* (G3; bump and rng only by worker races), 20 Order* (G4), 25 StaticVirtual (G3).
