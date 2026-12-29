import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "eng" / "unity"))
from check_burst_aborts import silent_aborts

FEATURE = re.compile(r"\bIs[A-Z]\w*Supported\b")
LITERAL = re.compile(r'//[^\n]*|/\*.*?\*/|"(?:\\.|[^"\\\n])*"|\'(?:\\.|[^\'\\\n])*\'', re.S)
PAIRS = {"(": ")", "{": "}"}


def close(code, start):
    depth = 0
    for at in range(start, len(code)):
        depth += (code[at] == code[start]) - (code[at] == PAIRS[code[start]])
        if depth == 0:
            return at + 1
    return len(code)


def statement(code, start):
    at = start
    while at < len(code):
        if code[at] == "(":
            at = close(code, at)
            continue
        if code[at] in "{;":
            at = close(code, at) if code[at] == "{" else at + 1
            if not re.match(r"\s*else\b", code[at:]):
                return at
        at += 1
    return at


def features_in_loops(source):
    code = LITERAL.sub(lambda match: re.sub(r"[^\n]", " ", match[0]), source)
    lines = set()
    for loop in re.finditer(r"\b(?:for|foreach|while)\s*(?=\()|\bdo\b", code):
        body = loop.end() if loop[0] == "do" else close(code, loop.end())
        lines.update(code.count("\n", 0, found.start()) + 1 for found in FEATURE.finditer(code, body, statement(code, body)))
    return sorted(lines)


class UnityBurstTests(unittest.TestCase):
    def test_the_package_asks_for_processor_features_before_its_loops(self):
        files = [file for file in ROOT.glob("unity/com.tl.unity/**/*.cs") if "Tools~" not in file.parts and not any(part.endswith(".Tests") or part.startswith("Tl.Unity.Tests") for part in file.parts)]
        asked = [file for file in files if FEATURE.search(file.read_text(encoding="utf-8"))]
        self.assertIn(ROOT / "unity/com.tl.unity/Tl.Unity/KindPacked.cs", asked)
        found = [f"{file.relative_to(ROOT)}:{line}" for file in asked for line in features_in_loops(file.read_text(encoding="utf-8"))]
        self.assertEqual([], found, "Burst can compile this to an abort where the feature is missing (#864)")

    def test_a_feature_in_a_loop_is_found(self):
        self.assertEqual([4], features_in_loops("for (var at = 0; at < count; at += 8)\n{\n    var bits = at;\n    if (Avx2.IsAvx2Supported) Wide();\n    else for (var i = 0; i < 8; i++) One();\n}"))
        self.assertEqual([2], features_in_loops("for (;;)\n    if (Sse2.IsSse2Supported) Wide();\n    else One();"))
        self.assertEqual([3], features_in_loops("for (;;)\n    if (wide) Wide();\n    else if (Neon.IsNeonSupported) One();"))
        self.assertEqual([2], features_in_loops("do\n{ if (Avx2.IsAvx2Supported) Wide(); } while (more);"))

    def test_a_check_of_dotnet_passes(self):
        self.assertEqual([], features_in_loops("for (;;)\n    if (Avx2.IsSupported) Wide();\n    else for (;;) One();"))

    def test_a_feature_before_or_after_a_loop_passes(self):
        self.assertEqual([], features_in_loops("if (Avx2.IsAvx2Supported)\n{\n    for (;;) Wide();\n    return;\n}\nfor (;;) One();"))
        self.assertEqual([], features_in_loops("for (;;) { One(); }\nif (Avx2.IsAvx2Supported) Wide();"))
        self.assertEqual([], features_in_loops('for (;;) { Say("IsAvx2Supported"); }'))

    def test_only_an_abort_without_a_message_is_reported(self):
        library = b"\0" * 16 + b"\0System.InvalidOperationException\0Tl: too large\0"
        words = library.index(b"System")
        said = library.index(b"Tl: ")

        def abort(function, message):
            return [f"0000000000001000 <{function}>:", "    1000:      \tadrp\tx0, 0x0 <a+0x0>", f"    1004:      \tadd\tx0, x0, #0x{words:x}", "    1008:      \tadrp\tx1, 0x0 <a+0x0>", f"    100c:      \tadd\tx1, x1, #0x{message:x}", "    1010:      \tblr\tx8", "    1014:      \tbrk\t#0xf000"]

        self.assertEqual([("1014", "Silent")], silent_aborts(library, abort("Said", said) + abort("Silent", words - 1)))


if __name__ == "__main__":
    unittest.main()
