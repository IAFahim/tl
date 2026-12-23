from pathlib import Path
import subprocess


root = Path(__file__).resolve().parent.parent


def budget(label, *scopes, limit):
    paths = subprocess.check_output(
        ["git", "ls-files", "-z", "--cached", "--others", "--exclude-standard", "--", *scopes],
        cwd=root,
    ).decode().split("\0")
    paths = sorted({path for path in paths if path and (root / path).is_file()})
    contents = sum((root / path).stat().st_size for path in paths)
    names = sum(len(path.encode()) + 1 for path in paths)
    total = contents + names
    print(f"{label}: {len(paths)} files; {contents} content bytes + {names} path bytes = {total}/{limit} bytes")
    return total <= limit


ok = budget("src", "src", limit=715_000)
ok &= budget("samples", "samples", limit=66_000)
portable_json = ["tools/Tl.Gen.Tlb/TimelineJson.cs", "tools/Tl.Gen.Tlb/TlJson.cs", "tools/Tl.Gen.Tlb/ValueJson.cs", "tools/Tl.Bake/DecodeCommand.cs"]
ok &= budget("shipped-tools", "tools/Tl.Gen.Tlb", "tools/Tl.Bake", *[":(exclude)" + path for path in portable_json], limit=347_000)
ok &= budget("portable-json-tools", *portable_json, limit=36_500)
ok &= budget("params", "tools/Tl.Params", limit=24_000)
ok &= budget("analyzers", "tools/Tl.Analyzers", "tools/Tl.Analyzers.Tests", limit=24_000)
ok &= budget("on-demand", "extensions/Tl.OnDemand", "extensions/Tl.OnDemand.Gen", limit=160_000)
ok &= budget("rewind", "extensions/Tl.Rewind", limit=50_000)
raise SystemExit(0 if ok else 1)
