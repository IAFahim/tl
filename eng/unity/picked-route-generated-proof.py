import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import re
import stat
import subprocess
import sys
from xml.parsers import expat

PRODUCT = "42ce6ecffc23f61229542f9f89cc61e82f81008c"
TREE = "555a516fd1f8b7a0bdbae0d048439f8705e19331"
BRANCH = "refs/heads/ci/941-generated-project-proof"
ROOT = Path("/home/i/.cache/tl942-route-cost-jobs-52866024452-1")
ARM_NAMES = ("stock", "shared", "cached")
EXPECTED_SHA = "f2861a93ea529e138a8196b41a77e512c7f2e5148f59123a6b856bff4999c6a6"
IDENTITY_SHA = "0ffef412e9b4445ea07333b73ec416e0b043e7f8606ad2f107833fa487df8f72"
ORIGINAL_HEAD = "da987295fc1aff5adced2d6cff5a364f926ebf0c"
PATHS = sorted((".github/workflows/tl942-generated-project-proof.yml",
                "eng/unity/picked-route-generated-proof.py",
                "eng/unity/picked-route-generated-proof-expected.json"))
REPO = Path(__file__).resolve().parents[2]
MAX_FILE = 4 * 1024 * 1024
MAX_GENERATED = 64 * 1024 * 1024
TOKEN = b"__TL_ARM_ROOT__"
HASH = re.compile(r"[0-9a-f]{64}\Z")
PACKAGE = re.compile(r"com\.unity\.[a-z0-9._-]+\Z")
ATTR = re.compile(rb"([A-Za-z_:][A-Za-z0-9_.:-]*)\s*=\s*(['\"])(.*?)\2", re.DOTALL)
PATH_ITEMS = frozenset(("Compile", "ProjectReference", "Reference", "ReferencePath", "Analyzer", "AdditionalFiles",
                        "None", "Content", "EmbeddedResource", "Resource", "Page", "ApplicationDefinition"))
PATH_ATTRS = {"Import": {"Project"}, "UsingTask": {"AssemblyFile"}}
PATH_TEXT = frozenset(("HintPath", "OutputPath", "BaseOutputPath", "IntermediateOutputPath", "BaseIntermediateOutputPath",
                       "OutDir", "ProjectDir", "MSBuildProjectDirectory", "MSBuildProjectExtensionsPath", "AssemblySearchPaths",
                       "DocumentationFile", "PdbFile", "TargetPath", "GeneratedFilesOutputPath", "CompilerGeneratedFilesOutputPath",
                       "ReferencePath", "AssemblyOriginatorKeyFile", "ApplicationIcon", "ApplicationManifest", "Win32Resource",
                       "ProjectReference", "FullPath", "RootDir", "SourceRoot", "TargetDir", "Link", "DependentUpon"))


def need(condition, reason):
    if not condition:
        raise ValueError(reason)


def digest(data):
    return hashlib.sha256(data).hexdigest()


def git(*args):
    return subprocess.check_output(["git", "-C", str(REPO), *args], text=True, timeout=15).strip()


def guard():
    e = os.environ
    need(e.get("GITHUB_EVENT_NAME") == "push" and e.get("GITHUB_REF") == BRANCH and
         e.get("GITHUB_REPOSITORY") == "IAFahim/tl" and e.get("GITHUB_REPOSITORY_ID") == "1359567809" and
         e.get("GITHUB_ACTOR") == e.get("GITHUB_TRIGGERING_ACTOR") == "IAFahim" and e.get("GITHUB_RUN_ATTEMPT") == "1",
         "unexpected generated proof push")
    event = json.loads(Path(e["GITHUB_EVENT_PATH"]).read_text(encoding="utf-8"))
    need(event.get("created") is True and event.get("forced") is False and event.get("deleted") is False and
         event.get("before") == "0" * 40 and event.get("after") == e["GITHUB_SHA"] and event.get("ref") == BRANCH and
         event.get("sender", {}).get("login") == "IAFahim" and event.get("repository", {}).get("id") == 1359567809,
         "wrong exact first-push identity")
    need(git("rev-parse", "HEAD") == e["GITHUB_SHA"] and git("show", "-s", "--format=%P", "HEAD") == PRODUCT and
         git("rev-parse", PRODUCT + "^{tree}") == TREE, "wrong generated proof ancestry")
    for options in ((), ("--diff-filter=A",)):
        need(sorted(git("diff", *options, "--name-only", PRODUCT, "HEAD").splitlines()) == PATHS,
             "unexpected generated proof paths")
    need(e.get("TL_PROOF_RUNNER") == "tl-unity-local-linux" and e.get("RUNNER_OS") == "Linux" and
         e.get("RUNNER_ARCH") == "X64" and e.get("HOME") == "/home/i" and os.uname().machine == "x86_64" and
         e.get("ACTIONS_RUNNER_HOOK_JOB_STARTED") == "/home/i/actions-runners/hooks/job-started.sh" and
         e.get("ACTIONS_RUNNER_HOOK_JOB_COMPLETED") == "/home/i/actions-runners/hooks/job-completed.sh",
         "wrong licensed runner or inherited hooks")


def owned_dir(path):
    st = path.lstat()
    need(stat.S_ISDIR(st.st_mode) and st.st_uid == os.getuid() and path.resolve(strict=True) == path,
         "noncanonical or nonowned directory")
    return st


def owned_under(root, path):
    need(path.is_absolute() and path.is_relative_to(root), "path outside original owned root")
    owned_dir(root)
    current = root
    for component in path.relative_to(root).parts:
        need(component not in (".", ".."), "invalid owned path component")
        current = current / component
        owned_dir(current)


def read_verified(root, path, expected, limit=MAX_FILE):
    need(path.is_relative_to(root) and HASH.fullmatch(expected), "invalid expected file identity")
    owned_under(root, path.parent)
    st = path.lstat()
    need(stat.S_ISREG(st.st_mode) and st.st_uid == os.getuid() and st.st_nlink == 1 and 0 <= st.st_size <= limit and
         path.resolve(strict=True) == path, "nonregular, nonowned, linked or oversized file")
    fd = os.open(path, os.O_RDONLY | os.O_NOFOLLOW)
    with os.fdopen(fd, "rb") as handle:
        opened = os.fstat(handle.fileno())
        need((opened.st_dev, opened.st_ino, opened.st_size, opened.st_uid, opened.st_nlink) ==
             (st.st_dev, st.st_ino, st.st_size, st.st_uid, st.st_nlink), "file identity changed while opening")
        data = handle.read(limit + 1)
        final = os.fstat(handle.fileno())
        need(len(data) == st.st_size and final.st_size == st.st_size and final.st_mtime_ns == st.st_mtime_ns and
             final.st_ctime_ns == st.st_ctime_ns and digest(data) == expected, "old receipt or generated file hash changed")
    return data


def check_identity(expected):
    need(expected["root"] == str(ROOT) and expected["original_run_id"] == "52866024452" and
         expected["identity_sha256"] == IDENTITY_SHA and expected["original_attempt"] == 1 and
         expected["original_head"] == ORIGINAL_HEAD and expected["product_head"] == PRODUCT and
         expected["product_tree"] == TREE, "wrong archived manifest identity")
    st = owned_dir(ROOT)
    need(st.st_mode & 0o777 == 0o700, "old run-owned root permissions changed")
    identity = json.loads(read_verified(ROOT, ROOT / "identity.json", IDENTITY_SHA))
    need(identity["head"] == ORIGINAL_HEAD and identity["product"] == PRODUCT and
         identity["run_id"] == "52866024452" and identity["attempt"] == 1, "wrong old run identity")
    h = identity["host"]
    need(h["runner"] == os.environ["TL_PROOF_RUNNER"] and h["hostname"] == os.uname().nodename and
         h["arch"] == os.uname().machine and h["root"] == str(ROOT) and
         h["boot_sha256"] == digest(Path("/proc/sys/kernel/random/boot_id").read_bytes()) and
         (h["root_dev"], h["root_inode"], h["root_uid"]) == (st.st_dev, st.st_ino, st.st_uid) and
         h["affinity"] == sorted(os.sched_getaffinity(0)) and
         h["job_started_hook"] == os.environ["ACTIONS_RUNNER_HOOK_JOB_STARTED"] and
         h["job_completed_hook"] == os.environ["ACTIONS_RUNNER_HOOK_JOB_COMPLETED"], "old host/root custody changed")
    return identity


def archived_inputs(expected, root):
    manifests, normalized_locks = {}, {}
    need(set(expected["arms"]) == set(ARM_NAMES), "wrong archived arms")
    for arm in ARM_NAMES:
        e = expected["arms"][arm]
        seq = {"stock": 2, "shared": 4, "cached": 6}[arm]
        need(e["sequence"] == seq, "wrong import sequence")
        receipt = json.loads(read_verified(root, root / "receipts" / f"{seq:02}.json", e["receipt_sha256"]))
        need((receipt["sequence"], receipt["phase"], receipt["arm"], receipt["status"], receipt["replicate"],
              receipt["identity_sha256"]) == (seq, "import", arm, "complete", 0, IDENTITY_SHA), "wrong archived import receipt")
        for name, key in (("packages-ready.json", "manifest_sha256"), ("packages-lock.json", "lock_sha256")):
            need(receipt["raw_sha256"][arm + "/" + name] == e[key], "import receipt hash binding mismatch")
        raw = root / "raw" / arm
        manifest = json.loads(read_verified(root, raw / "packages-ready.json", e["manifest_sha256"]))
        lock = json.loads(read_verified(root, raw / "packages-lock.json", e["lock_sha256"]))
        deps = lock["dependencies"]
        need(set(deps) == set(manifest) | {"com.tl.unity"} and len(deps) == 31 and len(manifest) == 30,
             "unexpected archived package graph")
        local = deps["com.tl.unity"]
        need(local["version"] == "file:" + str(root / arm / "unity" / "com.tl.unity") and
             local["source"] == "local" and local["depth"] == 0, "wrong archived local TL identity")
        local["version"] = "file:__TL_ARM_ROOT__/unity/com.tl.unity"
        for name, package in manifest.items():
            need(PACKAGE.fullmatch(name) and package["version"] == deps[name]["version"] and
                 package["source"] == deps[name]["source"] and isinstance(package["files"], dict),
                 "archived package lock/manifest mismatch")
        need(sum(len(p["files"]) for p in manifest.values()) == expected["expected_files_per_arm"] == 11504,
             "wrong archived package file count")
        manifests[arm] = manifest
        normalized_locks[arm] = lock
    need(all(normalized_locks[a] == normalized_locks["stock"] for a in ARM_NAMES), "archived full locks diverged")
    stock = manifests["stock"]
    differences = []
    for pkg, p in sorted(stock.items()):
        for arm in ARM_NAMES:
            q = manifests[arm][pkg]
            need((p["version"], p["source"], set(p["files"])) == (q["version"], q["source"], set(q["files"])),
                 "archived package file sets diverged")
        for rel, sha in sorted(p["files"].items()):
            values = {a: manifests[a][pkg]["files"][rel] for a in ARM_NAMES}
            if len(set(values.values())) > 1:
                relative = PurePosixPath(rel)
                need(not relative.is_absolute() and ".." not in relative.parts and str(relative) == rel and
                     relative.name.endswith(".gen.csproj") and all(HASH.fullmatch(v) for v in values.values()),
                     "unexpected non-generated archived difference")
                differences.append({"package": pkg, "relative": rel, "sha256": values})
    need(len(differences) == 97 and differences == expected["expected_differences"], "archived differences not exact 97")
    affected = sorted({r["package"] for r in differences})
    need(len(affected) == 14, "wrong number of affected package identities")
    metadata = {}
    for arm in ARM_NAMES:
        for name in affected:
            package = manifests[arm][name]
            raw_sha = package["files"]["package.json"]
            need(HASH.fullmatch(raw_sha), "invalid archived official package metadata hash")
            metadata[arm, name] = (package["version"], package["source"], raw_sha)
    return differences, metadata


def package_dir(root, arm, name):
    need(arm in ARM_NAMES and PACKAGE.fullmatch(name), "unexpected package or arm")
    cache = root / arm / "project" / "Library" / "PackageCache"
    owned_under(root, cache)
    matches = [p for p in cache.iterdir() if p.name == name or p.name.startswith(name + "@")]
    need(len(matches) == 1, "ambiguous or missing original resolved package directory")
    owned_under(root, matches[0])
    return matches[0]


def xml_path_spans(data):
    parser = expat.ParserCreate(namespace_separator="|")
    stack, spans = [], []
    def reject(*_):
        raise ValueError("unexpected XML document type or external entity")
    def start(name, attrs):
        local = name.split("|")[-1]
        stack.append(local)
        pos = parser.CurrentByteIndex
        quote, end = None, pos
        while end < len(data):
            c = data[end]
            if quote is not None:
                if c == quote:
                    quote = None
            elif c in (34, 39):
                quote = c
            elif c == 62:
                break
            end += 1
        need(end < len(data), "unexpected XML tag boundary")
        allowed = PATH_ATTRS.get(local, set()) | ({"Include", "Remove", "Update"} if local in PATH_ITEMS else set())
        for match in ATTR.finditer(data[pos:end + 1]):
            attr = match[1].decode("ascii")
            if attr in allowed and attr in attrs and match[3] == attrs[attr].encode("utf-8"):
                spans.append((pos + match.start(3), pos + match.end(3), local + "@" + attr))
    def end(_):
        stack.pop()
    def chars(value):
        if stack and stack[-1] in PATH_TEXT:
            i = parser.CurrentByteIndex
            raw = value.encode("utf-8")
            if data[i:i + len(raw)] == raw:
                spans.append((i, i + len(raw), stack[-1]))
    parser.StartDoctypeDeclHandler = reject
    parser.ExternalEntityRefHandler = reject
    parser.EntityDeclHandler = reject
    parser.StartElementHandler = start
    parser.EndElementHandler = end
    parser.CharacterDataHandler = chars
    parser.Parse(data, True)
    need(not stack, "unexpected XML nesting")
    return spans


def normalize(data, prefix):
    need(TOKEN not in data and prefix.startswith(b"/"), "unexpected normalization token/prefix")
    spans = xml_path_spans(data)
    cursor, pieces, contexts = 0, [], {}
    while True:
        found = data.find(prefix, cursor)
        if found < 0:
            pieces.append(data[cursor:])
            break
        after = found + len(prefix)
        eligible = [(a, b, ctx) for a, b, ctx in spans if a <= found and after <= b]
        need(len(eligible) == 1, "arm path outside one understood XML path value")
        a, b, ctx = eligible[0]
        left = found == a or data[found - 1:found] in (b" ", b";", b"\t", b"\r", b"\n") or (
            data[a:found] == b"file://")
        right = after == b or data[after:after + 1] in (b"/", b";", b" ", b"\t", b"\r", b"\n")
        need(left and right, "arm prefix is not an exact path boundary")
        pieces += [data[cursor:found], TOKEN]
        contexts[ctx] = contexts.get(ctx, 0) + 1
        cursor = after
    need(bool(contexts), "generated difference has no understood arm path")
    return b"".join(pieces), contexts


def package_identity(root, path, name, archived):
    version, source, raw_sha = archived
    raw = read_verified(root, path / "package.json", raw_sha)
    document = json.loads(raw)
    need(document["name"] == name and document["version"] == version,
         "actual official package metadata does not match archived lock")
    return {"name": name, "version": version, "source": source, "sha256": digest(raw)}


def prove(expected, root, report):
    differences, metadata = archived_inputs(expected, root)
    rows = report["files"]
    total, directories = 0, {}
    report["package_metadata"] = {arm: {} for arm in ARM_NAMES}
    for row in differences:
        record = {"package": row["package"], "relative": row["relative"], "arms": {}}
        rows.append(record)
        normalized = {}
        for arm in ARM_NAMES:
            key = arm, row["package"]
            if key not in directories:
                directories[key] = package_dir(root, *key)
                report["package_metadata"][arm][row["package"]] = package_identity(
                    root, directories[key], row["package"], metadata[key])
            path = directories[key] / row["relative"]
            original_sha = row["sha256"][arm]
            entry = {"expected_sha256": original_sha}
            record["arms"][arm] = entry
            data = read_verified(root, path, original_sha)
            total += len(data)
            need(total <= MAX_GENERATED, "generated input byte bound exceeded")
            entry.update(raw_sha256=digest(data), raw_bytes=len(data))
            try:
                norm, contexts = normalize(data, str(root / arm).encode())
                normalized[arm] = norm
                entry.update(normalized_sha256=digest(norm), replacements=sum(contexts.values()), contexts=contexts)
            except (ValueError, expat.ExpatError) as error:
                entry["hold"] = str(error)
        record["equal"] = len(normalized) == 3 and all(normalized[a] == normalized["stock"] for a in ARM_NAMES) and all(
            record["arms"][a]["contexts"] == record["arms"]["stock"]["contexts"] for a in ARM_NAMES)
    report["raw_files_verified"] = sum("raw_sha256" in x for r in rows for x in r["arms"].values())
    report["raw_bytes_verified"] = total
    report["normalized_equal_files"] = sum(r["equal"] for r in rows)
    report["package_metadata_verified"] = sum(len(x) for x in report["package_metadata"].values())
    need(len(rows) == 97 and report["raw_files_verified"] == 291 and report["normalized_equal_files"] == 97 and
         report["package_metadata_verified"] == 42, "one or more generated files or package identities remain unexplained")


def main():
    report = {"status": "HOLD", "scope": "old run 52866024452 attempt1; generated-project custody only; no Editor or timings",
              "expected_manifest_sha256": EXPECTED_SHA, "identity_sha256": IDENTITY_SHA, "files": []}
    output = Path(os.environ["TL_PROOF_OUT"])
    try:
        guard()
        source = REPO / "eng/unity/picked-route-generated-proof-expected.json"
        need(source.is_file() and not source.is_symlink() and digest(source.read_bytes()) == EXPECTED_SHA,
             "archived manifest source changed")
        expected = json.loads(source.read_bytes())
        initial = check_identity(expected)
        report["archived_receipts"] = expected["arms"]
        report["custody"] = "same old runner, boot, root device/inode/UID, affinity and inherited hooks; no current Editor or CPU benchmark qualification"
        try:
            prove(expected, ROOT, report)
        finally:
            need(check_identity(expected) == initial, "old host/root identity changed during reads")
            report["identity_rechecked"] = True
        report["status"] = "PATH_ONLY_EQUIVALENT"
    except (ValueError, OSError, KeyError, TypeError, subprocess.SubprocessError) as error:
        report["hold"] = str(error) if isinstance(error, ValueError) else type(error).__name__
    finally:
        with output.open("x", encoding="utf-8") as handle:
            json.dump(report, handle, indent=2, sort_keys=True)
            handle.write("\n")
        print(report["status"], "generated files", report.get("normalized_equal_files", 0), "of 97")
    return 0 if report["status"] == "PATH_ONLY_EQUIVALENT" else 1


if __name__ == "__main__":
    sys.exit(main())
