import collections
import importlib.util
import json
import os
from pathlib import Path
import re
import subprocess
import sys
from xml.parsers import expat

sys.dont_write_bytecode = True
PARENT = "8957f4002573977c35e0cf296cf5d1a69712cd44"
PARENT_TREE = "c40b7b0acc8909933bdd8b245c2adc5de840a2ab"
BRANCH = "refs/heads/ci/941-generated-project-context"
PROOF_BLOB = "93eecdf89da372876f53a24a9fa91da6c17207c9"
MANIFEST_BLOB = "4443371832be2afe04185af4dfea5d65c3769fd8"
REPO = Path(__file__).resolve().parents[2]
PROOF = "eng/unity/picked-route-generated-proof.py"
MANIFEST = "eng/unity/picked-route-generated-proof-expected.json"
PATHS = sorted((".github/workflows/tl942-generated-project-context.yml", "eng/unity/picked-route-generated-context.py"))
SAFE_NAME = re.compile(r"[A-Za-z_][A-Za-z0-9_.:-]{0,127}\Z")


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
         "unexpected XML context diagnostic push")
    event = json.loads(Path(e["GITHUB_EVENT_PATH"]).read_text(encoding="utf-8"))
    need(event.get("created") is True and event.get("forced") is False and event.get("deleted") is False and
         event.get("before") == "0" * 40 and event.get("after") == e["GITHUB_SHA"] and event.get("ref") == BRANCH and
         event.get("sender", {}).get("login") == "IAFahim" and event.get("repository", {}).get("id") == 1359567809,
         "wrong exact first-push identity")
    need(git("rev-parse", "HEAD") == e["GITHUB_SHA"] and git("show", "-s", "--format=%P", "HEAD") == PARENT and
         git("rev-parse", PARENT + "^{tree}") == PARENT_TREE, "wrong archived diagnostic parent")
    for options in ((), ("--diff-filter=A",)):
        need(sorted(git("diff", *options, "--name-only", PARENT, "HEAD").splitlines()) == PATHS,
             "unexpected context diagnostic source paths")
    for rel, sha in ((PROOF, PROOF_BLOB), (MANIFEST, MANIFEST_BLOB)):
        path = REPO / rel
        need(path.is_file() and not path.is_symlink() and path.resolve(strict=True) == path and
             git("hash-object", rel) == sha, "unchanged archived collector source required")
    need(e.get("TL_PROOF_RUNNER") == "tl-unity-local-linux" and e.get("RUNNER_OS") == "Linux" and
         e.get("RUNNER_ARCH") == "X64" and e.get("HOME") == "/home/i" and os.uname().machine == "x86_64" and
         e.get("ACTIONS_RUNNER_HOOK_JOB_STARTED") == "/home/i/actions-runners/hooks/job-started.sh" and
         e.get("ACTIONS_RUNNER_HOOK_JOB_COMPLETED") == "/home/i/actions-runners/hooks/job-completed.sh",
         "wrong licensed runner or inherited hooks")


def load_exact_proof():
    spec = importlib.util.spec_from_file_location("archived_generated_proof", REPO / PROOF)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def safe_name(value):
    name = value.split("|")[-1]
    return name if SAFE_NAME.fullmatch(name) else "OTHER_XML_NAME"


def structural_spans(data, base):
    parser = expat.ParserCreate(namespace_separator="|")
    spans, stack, sections = [], [], []

    def record(a, b, rank, kind, tag="", attr="", parent=""):
        need(0 <= a <= b <= len(data), "unexpected XML structural span")
        spans.append((a, b, rank, kind, safe_name(tag) if tag else "", safe_name(attr) if attr else "",
                      safe_name(parent) if parent else ""))

    def reject(*_):
        raise ValueError("unexpected XML document type or external entity")

    def start(name, _attrs):
        parent = stack[-1] if stack else ""
        stack.append(name)
        pos, quote, end = parser.CurrentByteIndex, None, parser.CurrentByteIndex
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
        record(pos, end + 1, 3, "open-tag-nonvalue", name, parent=parent)
        for match in base.ATTR.finditer(data[pos:end + 1]):
            attr = match[1].decode("ascii")
            record(pos + match.start(3), pos + match.end(3), 0, "attribute-value", name, attr, parent)

    def end(_):
        stack.pop()

    def text(value):
        start = parser.CurrentByteIndex
        raw = value.encode("utf-8")
        if not stack:
            return
        name, parent = stack[-1], stack[-2] if len(stack) > 1 else ""
        kind = "cdata-text" if sections else "element-text"
        if data[start:start + len(raw)] == raw:
            record(start, start + len(raw), 0, kind, name, parent=parent)
        elif not sections and start < len(data) and data[start:start+1] not in (b"<", b"&"):
            delimiters = [i for i in (data.find(b"<", start), data.find(b"&", start)) if i >= 0]
            raw_end = min(delimiters) if delimiters else len(data)
            record(start, raw_end, 1, "element-text-raw-segment", name, parent=parent)

    def comment(_value):
        start = parser.CurrentByteIndex
        end = data.find(b"-->", start + 4)
        need(data[start:start+4] == b"<!--" and end >= 0, "unexpected XML comment span")
        record(start + 4, end, 0, "comment-noncontent", stack[-1] if stack else "")

    def processing_instruction(target, _value):
        start = parser.CurrentByteIndex
        end = data.find(b"?>", start + 2)
        need(data[start:start+2] == b"<?" and end >= 0, "unexpected XML processing-instruction span")
        record(start + 2, end, 0, "processing-instruction-noncontent", target)

    def cdata_start():
        start = parser.CurrentByteIndex
        need(data[start:start+9] == b"<![CDATA[", "unexpected XML CDATA start")
        sections.append(start+9)

    def cdata_end():
        start = sections.pop()
        end = parser.CurrentByteIndex
        need(data[end:end+3] == b"]]>", "unexpected XML CDATA end")
        record(start, end, 2, "cdata-raw-segment", stack[-1] if stack else "")

    parser.StartDoctypeDeclHandler = reject
    parser.ExternalEntityRefHandler = reject
    parser.EntityDeclHandler = reject
    parser.StartElementHandler = start
    parser.EndElementHandler = end
    parser.CharacterDataHandler = text
    parser.CommentHandler = comment
    parser.ProcessingInstructionHandler = processing_instruction
    parser.StartCdataSectionHandler = cdata_start
    parser.EndCdataSectionHandler = cdata_end
    parser.Parse(data, True)
    need(not stack and not sections, "unexpected XML nesting")
    return spans


def boundaries(data, found, after, a, b):
    left = found == a or data[found-1:found] in (b" ", b";", b"\t", b"\r", b"\n") or data[a:found] == b"file://"
    right = after == b or data[after:after+1] in (b"/", b";", b" ", b"\t", b"\r", b"\n")
    return bool(left), bool(right)


def contexts(data, prefix, base):
    need(prefix.startswith(b"/"), "unexpected arm prefix")
    approved_spans = base.xml_path_spans(data)
    spans = structural_spans(data, base)
    output = collections.Counter()
    cursor, total = 0, 0
    while True:
        found = data.find(prefix, cursor)
        if found < 0:
            break
        after = found + len(prefix)
        total += 1
        need(total <= 10000, "generated prefix occurrence bound exceeded")
        approved = [(a, b, label) for a, b, label in approved_spans if a <= found and after <= b]
        matches = [s for s in spans if s[0] <= found and after <= s[1]]
        if len(approved) == 1:
            a, b, _label = approved[0]
            left, right = boundaries(data, found, after, a, b)
            classification = "approved-path-context" if left and right else "approved-context-boundary-rejected"
        elif approved:
            left = right = None
            classification = "ambiguous-approved-spans"
        else:
            left = right = None
            classification = "outside-approved-path-context"
        if matches:
            rank = min(s[2] for s in matches)
            specific = [s for s in matches if s[2] == rank]
            if len({s[3:] for s in specific}) == 1:
                a, b, _r, kind, tag, attr, parent = min(specific, key=lambda s: (s[1]-s[0], s[0]))
                if not approved:
                    left, right = boundaries(data, found, after, a, b)
            else:
                kind, tag, attr, parent = "ambiguous-structural-spans", "", "", ""
        else:
            kind, tag, attr, parent = "unattributed-noncontent", "", "", ""
        output[(classification, kind, tag, attr, parent, left, right)] += 1
        cursor = after
    need(total > 0, "expected original arm path absent")
    return output


def entries(counter):
    keys = ("classification", "kind", "tag", "attribute", "parent", "left_boundary", "right_boundary")
    return [dict(zip(keys, key), count=value) for key, value in sorted(counter.items(), key=lambda item: str(item[0]))]


def collect(base, expected, report):
    differences, _metadata = base.archived_inputs(expected, base.ROOT)
    rows, directories, totals = report["files"], {}, {a: collections.Counter() for a in base.ARM_NAMES}
    total_bytes = 0
    for row in differences:
        record = {"package": row["package"], "relative": row["relative"], "arms": {}}
        rows.append(record)
        for arm in base.ARM_NAMES:
            key = arm, row["package"]
            if key not in directories:
                directories[key] = base.package_dir(base.ROOT, *key)
            data = base.read_verified(base.ROOT, directories[key] / row["relative"], row["sha256"][arm])
            total_bytes += len(data)
            need(total_bytes <= base.MAX_GENERATED, "generated input byte bound exceeded")
            entry = {"raw_sha256": base.digest(data), "raw_bytes": len(data)}
            record["arms"][arm] = entry
            observed = contexts(data, str(base.ROOT / arm).encode(), base)
            entry["contexts"] = entries(observed)
            entry["occurrences"] = sum(observed.values())
            totals[arm].update(observed)
    report["raw_files_verified"] = sum(len(r["arms"]) for r in rows)
    report["raw_bytes_verified"] = total_bytes
    report["contexts_by_arm"] = {arm: entries(totals[arm]) for arm in base.ARM_NAMES}
    report["occurrences_by_arm"] = {arm: sum(totals[arm].values()) for arm in base.ARM_NAMES}
    need(len(rows) == 97 and report["raw_files_verified"] == 291 and total_bytes == 900182,
         "old generated byte count/identity differs from original custody proof")


def main():
    report = {"status": "HOLD", "scope": "prior generated project path-context counts only; no raw XML or normalization; no Editor, timing, or semantic-equivalence claim", "files": []}
    output = Path(os.environ["TL_PROOF_OUT"])
    try:
        guard()
        base = load_exact_proof()
        expected_raw = (REPO / MANIFEST).read_bytes()
        need(base.digest(expected_raw) == base.EXPECTED_SHA, "archived manifest source changed")
        expected = json.loads(expected_raw)
        initial = base.check_identity(expected)
        report["identity_sha256"] = base.IDENTITY_SHA
        report["expected_manifest_sha256"] = base.EXPECTED_SHA
        report["archived_receipts"] = expected["arms"]
        try:
            collect(base, expected, report)
        finally:
            need(base.check_identity(expected) == initial, "old host/root identity changed during reads")
            report["identity_rechecked"] = True
        report["status"] = "CONTEXTS_RECORDED"
    except (ValueError, OSError, KeyError, TypeError, expat.ExpatError, subprocess.SubprocessError) as error:
        report["hold"] = str(error) if isinstance(error, ValueError) else type(error).__name__
    finally:
        with output.open("x", encoding="utf-8") as handle:
            json.dump(report, handle, indent=2, sort_keys=True)
            handle.write("\n")
        print(report["status"], "generated files verified", report.get("raw_files_verified", 0), "of 291")
    return 0 if report["status"] == "CONTEXTS_RECORDED" else 1


if __name__ == "__main__":
    sys.exit(main())
