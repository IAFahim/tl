import importlib.util
import json
import os
from pathlib import Path
import subprocess
import sys
from xml.parsers import expat

sys.dont_write_bytecode = True
PARENT = "5a2595da04e155e4f32398777b79ef1a7131aa74"
PARENT_TREE = "507c017ec326b7da52584de394c384c2d664067c"
BRANCH = "refs/heads/ci/941-generated-project-comment-proof"
REPO = Path(__file__).resolve().parents[2]
CONTEXT = "eng/unity/picked-route-generated-context.py"
PROOF = "eng/unity/picked-route-generated-proof.py"
MANIFEST = "eng/unity/picked-route-generated-proof-expected.json"
PINS = {CONTEXT: "25d3a8b0412e60b62a82cdb0fc9c231adba2303a",
        PROOF: "93eecdf89da372876f53a24a9fa91da6c17207c9",
        MANIFEST: "4443371832be2afe04185af4dfea5d65c3769fd8"}
PATHS = sorted((".github/workflows/tl942-generated-project-comment-proof.yml",
                "eng/unity/picked-route-generated-comment-proof.py"))
TOKEN = b"__TL_COMMENT_ARM_ROOT__"
PRIOR_CONTEXT_REPORT_SHA = "642af341d3fa7ee82d6fd99c624a6b9b89b9cf3066205a02e56b5072e20f20e1"


def need(condition, reason):
    if not condition:
        raise ValueError(reason)


def git(*args):
    return subprocess.check_output(["git", "-C", str(REPO), *args], text=True, timeout=15).strip()


def guard():
    e = os.environ
    need(e.get("GITHUB_EVENT_NAME") == "push" and e.get("GITHUB_REF") == BRANCH and
         e.get("GITHUB_REPOSITORY") == "IAFahim/tl" and e.get("GITHUB_REPOSITORY_ID") == "1359567809" and
         e.get("GITHUB_ACTOR") == e.get("GITHUB_TRIGGERING_ACTOR") == "IAFahim" and e.get("GITHUB_RUN_ATTEMPT") == "1",
         "unexpected comment-only proof push")
    event = json.loads(Path(e["GITHUB_EVENT_PATH"]).read_text(encoding="utf-8"))
    need(event.get("created") is True and event.get("forced") is False and event.get("deleted") is False and
         event.get("before") == "0" * 40 and event.get("after") == e["GITHUB_SHA"] and event.get("ref") == BRANCH and
         event.get("sender", {}).get("login") == "IAFahim" and event.get("repository", {}).get("id") == 1359567809,
         "wrong exact first-push identity")
    need(git("rev-parse", "HEAD") == e["GITHUB_SHA"] and git("show", "-s", "--format=%P", "HEAD") == PARENT and
         git("rev-parse", PARENT + "^{tree}") == PARENT_TREE, "wrong archived context parent")
    for options in ((), ("--diff-filter=A",)):
        need(sorted(git("diff", *options, "--name-only", PARENT, "HEAD").splitlines()) == PATHS,
             "unexpected comment-only proof paths")
    for rel, sha in PINS.items():
        path = REPO / rel
        need(path.is_file() and not path.is_symlink() and path.resolve(strict=True) == path and
             git("hash-object", rel) == sha, "unchanged archived diagnostic source required")
    need(e.get("TL_PROOF_RUNNER") == "tl-unity-local-linux" and e.get("RUNNER_OS") == "Linux" and
         e.get("RUNNER_ARCH") == "X64" and e.get("HOME") == "/home/i" and os.uname().machine == "x86_64" and
         e.get("ACTIONS_RUNNER_HOOK_JOB_STARTED") == "/home/i/actions-runners/hooks/job-started.sh" and
         e.get("ACTIONS_RUNNER_HOOK_JOB_COMPLETED") == "/home/i/actions-runners/hooks/job-completed.sh",
         "wrong licensed runner or inherited hooks")


def load_exact_context():
    spec = importlib.util.spec_from_file_location("archived_generated_context", REPO / CONTEXT)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def comment_only(data, prefix, base, diag):
    need(prefix.startswith(b"/") and TOKEN not in data, "unexpected exact arm prefix or common token")
    found = data.find(prefix)
    need(found >= 0 and data.count(prefix) == 1, "expected exactly one old arm-root prefix")
    after = found + len(prefix)
    approved = [(a, b) for a, b, _label in base.xml_path_spans(data) if a <= found and after <= b]
    need(not approved, "old arm-root prefix occurred in approved path content")
    matches = [s for s in diag.structural_spans(data, base) if s[0] <= found and after <= s[1]]
    need(len(matches) == 1, "old arm-root prefix not entirely inside one structural span")
    a, b, rank, kind, tag, attr, parent = matches[0]
    need((rank, kind, tag, attr, parent) == (0, "comment-noncontent", "", "", ""),
         "old arm-root prefix is not inside the exact observed XML comment context")
    need(diag.boundaries(data, found, after, a, b) == (False, True),
         "old arm-root prefix boundary differs from actual prior diagnostic")
    normalized = data[:found] + TOKEN + data[after:]
    need(len(normalized) == len(data) - len(prefix) + len(TOKEN) and normalized.count(TOKEN) == 1,
         "unexpected single replacement identity")
    return normalized


def collect(base, diag, expected, report):
    differences, _metadata = base.archived_inputs(expected, base.ROOT)
    rows, directories = report["files"], {}
    total_bytes = 0
    for row in differences:
        record = {"package": row["package"], "relative": row["relative"], "arms": {}}
        rows.append(record)
        normalized = {}
        for arm in base.ARM_NAMES:
            key = arm, row["package"]
            if key not in directories:
                directories[key] = base.package_dir(base.ROOT, *key)
            data = base.read_verified(base.ROOT, directories[key] / row["relative"], row["sha256"][arm])
            total_bytes += len(data)
            need(total_bytes <= base.MAX_GENERATED, "generated input byte bound exceeded")
            entry = {"raw_sha256": base.digest(data), "raw_bytes": len(data)}
            record["arms"][arm] = entry
            try:
                norm = comment_only(data, str(base.ROOT / arm).encode(), base, diag)
                normalized[arm] = norm
                entry.update(normalized_sha256=base.digest(norm), normalized_bytes=len(norm), replacements=1,
                             context="comment-noncontent", left_boundary=False, right_boundary=True)
            except (ValueError, expat.ExpatError) as error:
                entry["hold"] = str(error) if isinstance(error, ValueError) else type(error).__name__
        record["equal"] = len(normalized) == 3 and all(normalized[a] == normalized["stock"] for a in base.ARM_NAMES)
    report["raw_files_verified"] = sum(len(r["arms"]) for r in rows)
    report["raw_bytes_verified"] = total_bytes
    report["single_comment_replacements"] = sum(a.get("replacements", 0) for r in rows for a in r["arms"].values())
    report["normalized_equal_files"] = sum(r["equal"] for r in rows)
    need(len(rows) == 97 and report["raw_files_verified"] == 291 and total_bytes == 900182 and
         report["single_comment_replacements"] == 291 and report["normalized_equal_files"] == 97,
         "one or more exact generated projects differ beyond the single observed XML comment prefix")


def main():
    report = {"status": "HOLD", "scope": "exact old generated XML files; in-memory single comment prefix replacement only; no raw XML, file writes, Editor, or performance claim", "files": [],
              "prior_context_report_sha256": PRIOR_CONTEXT_REPORT_SHA}
    output = Path(os.environ["TL_PROOF_OUT"])
    try:
        guard()
        diag = load_exact_context()
        base = diag.load_exact_proof()
        expected_raw = (REPO / MANIFEST).read_bytes()
        need(base.digest(expected_raw) == base.EXPECTED_SHA, "archived manifest source changed")
        expected = json.loads(expected_raw)
        initial = base.check_identity(expected)
        report["identity_sha256"] = base.IDENTITY_SHA
        report["expected_manifest_sha256"] = base.EXPECTED_SHA
        report["archived_receipts"] = expected["arms"]
        try:
            collect(base, diag, expected, report)
        finally:
            need(base.check_identity(expected) == initial, "old host/root identity changed during reads")
            report["identity_rechecked"] = True
        report["status"] = "SINGLE_COMMENT_PREFIX_ONLY_EQUIVALENT"
    except (ValueError, OSError, KeyError, TypeError, expat.ExpatError, subprocess.SubprocessError) as error:
        report["hold"] = str(error) if isinstance(error, ValueError) else type(error).__name__
    finally:
        with output.open("x", encoding="utf-8") as handle:
            json.dump(report, handle, indent=2, sort_keys=True)
            handle.write("\n")
        print(report["status"], "generated files equal", report.get("normalized_equal_files", 0), "of 97")
    return 0 if report["status"] == "SINGLE_COMMENT_PREFIX_ONLY_EQUIVALENT" else 1


if __name__ == "__main__":
    sys.exit(main())
