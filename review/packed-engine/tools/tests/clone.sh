set -x
cd /home/user/rv/tests-clone && git checkout -q 7efbded || exit 1; git log --oneline -1; git clean -xfdq; git status --short | head; cp ../feat/global.json .
dotnet build tl.slnx -c Release -m:2 -p:NuGetAudit=false 2>&1 | tail -5
sh -c 'cd samples/Runner && dotnet run --project ../../tools/Tl.Bake -c Release --no-build -- library timelines --assembly bin/Release/net10.0/Runner.dll --out game.tlib --ids Timelines.g.cs --namespace Runner' 2>&1 | tail -3
dotnet build samples/Runner/Runner.csproj -c Release -p:NuGetAudit=false 2>&1 | tail -4
dotnet run --project samples/Runner -c Release --no-build -- --verify 2>&1 | tail -3; echo verify=$?
git status --short | head
for p in benchmarks/KindFeatures/KindFeatures.csproj prototypes/simd-columns/SimdColumns.csproj benchmarks/KindSystems/KindSystems.csproj; do echo "$p: $(dotnet build $p -c Release -p:NuGetAudit=false 2>&1 | grep -E ' error |Build succ|Warn' | sort -u | head -3)"; done
