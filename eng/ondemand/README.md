# On-demand values in a job

Reads the values of tl's [`Tl.OnDemand`](https://github.com/IAFahim/tl/blob/main/docs/on-demand.md) in Burst jobs of a Unity player, and compares every value with plain .NET. It belongs to IAFahim/tl#755.

`prepare.sh` fills an empty Unity project. The rules are the ones of tl's own tests: kinds that replace a value, add to it, do both on one component, depend on each other or write something while nothing plays. .NET bakes four random libraries, plays them with starts, stops, seeks, speeds, turns and rewinds, and writes a hash of all values every 25 steps. The player plays the same games and reads the values with `OnDemandTable.Reader`, first in one Burst job, then in jobs on all workers, then as C# on the main thread.

| Game | What it is for |
|---|---|
| `whole` | whole numbers, 4 timelines for each entity |
| `fractions` | the same with sevenths and ninths |
| `crowd` | 90 timelines for each entity, more than one page of the reader's memory |
| `chains` | 400 timelines that follow each other, and 5,000 steps that nobody reads |

From a clone of tl.unity, with a clone of tl next to it. `prepare.sh` needs a .NET 10 SDK.

```bash
unity=<path to the Unity 7 editor binary>
project=$HOME/tl-ondemand
"$unity" -batchmode -nographics -quit -createProject "$project"
bash eng/ondemand/prepare.sh ../tl "$project"
"$unity" -batchmode -nographics -quit -projectPath "$project" -buildTarget Linux64 -executeMethod BuildOnDemand.Linux -logFile build.log
"$project/Builds/Linux/OnDemand.x86_64" -batchmode -nographics -logFile ondemand.txt
grep ONDEMAND ondemand.txt
```

The build first plays the games in the editor, where Unity checks what a job may hold. `BuildOnDemand.Windows`, `.WindowsCoreClr` and `.Android` build the other players. The last line must be `ONDEMAND RESULT PASS`. The player also fails when Burst did not compile the jobs.

After the check it measures how long reading takes, for `10000x40`, `100000x4` and `1000000x2` entities and timelines. `-shapes 10000x40` picks one, and `-shapes ""` only checks. The same measurement in .NET:

```bash
dotnet run -c Release --project eng/ondemand/Net/OnDemand.csproj -p:Tl=$(realpath ../tl) -p:Kinds="$project/Assets/OnDemand/Kinds" -- measure
```

## Results

A tick and then the read, the middle of seven runs. Ryzen 5 8500G with 6 cores and 12 threads, Unity 7000.0.0a23 IL2CPP with Burst, .NET 10, 26 December 2026. All three hosts pass the check.

| Entities x timelines | Read | .NET, one thread | Unity C#, one thread | Burst, one thread | Burst, 12 threads |
|---|---|---:|---:|---:|---:|
| 10,000 x 40 | `Health` of 1 % | 37.2 µs | 62.9 µs | 27.7 µs | 19.9 µs |
| 10,000 x 40 | `Motion` of 1 % | 92.0 µs | 103 µs | 50.1 µs | 34.3 µs |
| 10,000 x 40 | `Health` of all | 3.71 ms | 6.31 ms | 2.73 ms | 621 µs |
| 10,000 x 40 | `Motion` of all | 9.35 ms | 9.73 ms | 5.27 ms | 1.02 ms |
| 100,000 x 4 | `Health` of 1 % | 54.4 µs | 91.6 µs | 40.5 µs | 19.0 µs |
| 100,000 x 4 | `Motion` of 1 % | 227 µs | 293 µs | 165 µs | 44.2 µs |
| 100,000 x 4 | `Health` of all | 5.42 ms | 9.19 ms | 3.77 ms | 817 µs |
| 100,000 x 4 | `Motion` of all | 25.3 ms | 23.6 ms | 16.7 ms | 2.37 ms |
| 1,000,000 x 2 | `Health` of 1 % | 437 µs | 676 µs | 395 µs | 73.3 µs |
| 1,000,000 x 2 | `Motion` of 1 % | 2.04 ms | 2.67 ms | 1.67 ms | 268 µs |
| 1,000,000 x 2 | `Health` of all | 38.3 ms | 63.3 ms | 24.7 ms | 5.17 ms |
| 1,000,000 x 2 | `Motion` of all | 125.4 ms | 316.1 ms | 146.7 ms | 23.3 ms |

The table takes 588, 102 and 66 bytes for each entity. `Health` is a sum, the cheap case. `Motion` is a speed that the timeline with the highest priority sets, the slowest kind to read.
