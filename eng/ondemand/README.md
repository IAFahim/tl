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
