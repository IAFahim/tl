import argparse
import os
import re
import shutil
import statistics
import subprocess
import tempfile
from pathlib import Path

here = Path(__file__).resolve().parent
repo = here.parents[1]
project = '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><InvariantGlobalization>true</InvariantGlobalization>{0}</PropertyGroup>{1}</Project>'
gates = [
    ("            var residentBefore = run == 0", "            Gate.Enter();\n            var residentBefore = run == 0"),
    ("            for (var i = 0; i < warmup; i++) Step();", "            for (var i = 0; i < warmup; i++) Step();\n            Gate.Leave();"),
    ("                var start = Stopwatch.GetTimestamp();\n                Step();", "                if (i % burst == 0) Gate.Enter();\n                var start = Stopwatch.GetTimestamp();\n                Step();"),
    ("                samples[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;\n", "                samples[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;\n                if (i % burst == burst - 1) Gate.Leave();\n"),
    ("            var spent = GC", "            Gate.Enter();\n            var spent = GC"),
    ("            Array.Sort(samples);", "            Console.WriteLine($\"arm{Gate.Me} \" + string.Join(' ', samples.Select(static x => x.ToString(\"F4\", CultureInfo.InvariantCulture))));\n            Array.Sort(samples);"),
    ("            if (split && pure)\n            {", "            Gate.Leave();\n            if (split && pure)\n            {"),
    ("                    var t0 = Stopwatch.GetTimestamp();", "                    if (i % burst == 0) Gate.Enter();\n                    var t0 = Stopwatch.GetTimestamp();"),
    ("                    parts[2][i] = Stopwatch.GetElapsedTime(t2, t3).TotalMilliseconds;\n", "                    parts[2][i] = Stopwatch.GetElapsedTime(t2, t3).TotalMilliseconds;\n                    if (i % burst == burst - 1) Gate.Leave();\n"),
    ("                foreach (var part in parts) Array.Sort(part);", "                Gate.Enter();\n                for (var p = 0; p < 3; p++) Console.WriteLine($\"part{Gate.Me}{p} \" + string.Join(' ', parts[p].Select(static x => x.ToString(\"F4\", CultureInfo.InvariantCulture))));\n                foreach (var part in parts) Array.Sort(part);"),
    ("            kindBytes = 0;\n", "            Gate.Leave();\n            kindBytes = 0;\n"),
    ('    var runs = int.Parse(Arg("--runs"', '    var burst = int.Parse(Arg("--burst", "1"), CultureInfo.InvariantCulture);\n    var runs = int.Parse(Arg("--runs"'),
    ('"cell domain={14}', '"arm" + Gate.Me + "cell domain={14}'),
]


def sh(*command, **options):
    done = subprocess.run([str(part) for part in command], capture_output=True, text=True, **options)
    if done.returncode != 0:
        raise SystemExit(f"{' '.join(map(str, command))}\n{done.stdout[-3000:]}\n{done.stderr[-3000:]}")
    return done.stdout


def build(work, folder, name):
    sh("dotnet", "build", folder, "-c", "Release", "-p:NuGetAudit=false", "-p:UseSharedCompilation=false", "--disable-build-servers", "-o", work / name, cwd=work)
    return work / name


def arm(work, ref, name, gate):
    tree = work / f"{name}-src"
    if ref == "worktree":
        tree.mkdir()
        files = sh("git", "ls-files", "-z", "--cached", "--others", "--exclude-standard", cwd=repo).split("\0")
        for file in filter(None, files):
            if (repo / file).is_file():
                (tree / file).parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(repo / file, tree / file)
    else:
        sh("git", "clone", "-q", "--no-checkout", repo, tree)
        sh("git", "fetch", "-q", "origin", "+refs/*:refs/copied/*", cwd=tree)
        sh("git", "checkout", "-q", sh("git", "rev-parse", ref, cwd=repo).strip(), cwd=tree)
    bench = tree / "benchmarks" / "KindShape"
    program = (bench / "Program.cs").read_text()
    for before, after in gates:
        if before not in program:
            raise SystemExit(f"KindShape of {ref} has no line to gate: {before}")
        program = program.replace(before, after)
    (bench / "Program.cs").write_text(program)
    file = bench / "KindShape.csproj"
    file.write_text(file.read_text().replace("</Project>", f'<ItemGroup><Reference Include="{gate}" Private="false" /></ItemGroup></Project>'))
    return build(work, bench, name) / "KindShape.dll"


def series(text, name):
    return [float(value) for value in re.search(rf"^{name} (.*)$", text, re.M)[1].split()]


def quiet(values):
    return statistics.median(sorted(values)[: max(1, len(values) // 4)])


def main():
    options = argparse.ArgumentParser()
    options.add_argument("base")
    options.add_argument("head", nargs="?", default="worktree")
    options.add_argument("--shapes", default="10000x40x960x32,50000x100x192x8,1000000x2x64,1000000x4x64")
    options.add_argument("--workers", default="1")
    options.add_argument("--rounds", type=int, default=1)
    options.add_argument("--warmup", default="40")
    options.add_argument("--core", default="1")
    options = options.parse_args()
    with tempfile.TemporaryDirectory(prefix="kind-duel-") as folder:
        work = Path(folder)
        for name, extra in (("Gate", ("", "")), ("Run", ("<OutputType>Exe</OutputType><TieredPGO>true</TieredPGO>", f'<ItemGroup><Reference Include="{work}/Gate/Gate.dll" /></ItemGroup>'))):
            (work / f"{name}-src").mkdir()
            shutil.copy(here / f"{name}.cs", work / f"{name}-src")
            (work / f"{name}-src" / f"{name}.csproj").write_text(project.format(*extra))
            build(work, work / f"{name}-src", name)
        arms = [arm(work, options.base, "base", work / "Gate" / "Gate.dll"), arm(work, options.head, "head", work / "Gate" / "Gate.dll")]
        print("shape | workers | median ms | paired | quiet ms | quiet ratio | tick | movement | vitals | setup ms | alloc | state")
        for _ in range(options.rounds):
            for workers in options.workers.split(","):
                for shape in options.shapes.split(","):
                    rows, active, measure, burst = (shape.split("x") + ["1"])[:4]
                    command = ["dotnet", work / "Run" / "Run.dll", *arms, "--domain", "pure", "--runs", "1", "--rows", rows, "--active", active, "--measure", measure, "--burst", burst, "--warmup", options.warmup, "--split"]
                    command = command + ["--workers", workers] if workers != "1" else ["taskset", "-c", options.core, *command]
                    text = sh(*command, cwd=work, env={**os.environ, "DOTNET_TieredCompilation": "1"})
                    cells = {cell[0]: cell[1:] for cell in re.findall(r"arm(\d)cell.*?setupMs=(\d+) alloc=(\d+) hash=(\w+)", text)}
                    steps = [series(text, f"arm{side}") for side in (0, 1)]
                    parts = [" / ".join(f"{quiet(series(text, f'part{side}{part}')):.3f}" for side in (0, 1)) for part in range(3)]
                    pairs = statistics.median(before / after for before, after in zip(*steps))
                    low = [quiet(values) for values in steps]
                    print(f"{rows}x{active} | {workers} | {statistics.median(steps[0]):.3f} / {statistics.median(steps[1]):.3f} | {pairs:.2f}x | {low[0]:.3f} / {low[1]:.3f} | {low[0] / low[1]:.2f}x | {' | '.join(parts)} | {cells['0'][0]} / {cells['1'][0]} | {cells['0'][1]} / {cells['1'][1]} | {'same' if cells['0'][2] == cells['1'][2] else 'DIFFERENT'}", flush=True)


main()
