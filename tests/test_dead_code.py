import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
DECLARATION = re.compile(
    r"\b(?:public|internal)\s+(?:(?:sealed|abstract|static|partial|readonly|ref|unsafe)\s+)*"
    r"(?:class|struct|interface|enum|record)\s+(\w+)"
)
CORPUS_SUFFIXES = {
    ".cs", ".razor", ".js", ".json", ".md", ".py", ".yml", ".yaml",
    ".targets", ".props", ".csproj", ".slnx", ".txt", ".html",
}
SKIPPED_DIRECTORIES = {".git", "bin", "obj", "node_modules"}
GENERATED_COPIES = ("unity/com.tl.unity/Tl.Core/", "unity/com.tl.unity/Tl.Unity.Bake/Tlb/")
OWNING_PROJECTS = ("src", "tools")
CLASSIFIED = {
    "G0Track": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "G1Track": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "G2Track": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "G3Track": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "G4Track": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "G5Track": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "G6Track": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "G0Clip": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "G1Clip": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "G2Clip": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "G3Clip": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "G4Clip": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "G5Clip": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "G6Clip": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "Tiny0Clip": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "Tiny1Clip": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "Tiny2Clip": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "Tiny0Track": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "Tiny1Track": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "Tiny2Track": "blend-law companion named by the assembled strings in tools/Tl.Bake.Bench/Corpus.cs",
    "IsExternalInit": "compiler polyfill, permanently classified",
    "SkipLocalsInitAttribute": "compiler polyfill, permanently classified",
    "TimelineSlotKeysAttribute": "applied as [TimelineSlotKeys] short name in samples/Runner; text scanner cannot see the use",
    "BurstDiscardAttribute": "applied as [Unity.Burst.BurstDiscard] in src/Tl.Core/Events.cs; the scanner only sees the short attribute name",
    "Tock": "consumer source that tools/Tl.Unity.Fixtures hands to the Unity generator as text",
}


def corpus():
    files = {}
    for path in sorted(ROOT.rglob("*")):
        if not path.is_file() or path.suffix not in CORPUS_SUFFIXES:
            continue
        if any(part in SKIPPED_DIRECTORIES for part in path.relative_to(ROOT).parts):
            continue
        if path.relative_to(ROOT).as_posix().startswith(GENERATED_COPIES):
            continue
        files[path] = path.read_text(encoding="utf-8")
    return files


def declared_types(files):
    declarations = {}
    for path, text in files.items():
        relative = path.relative_to(ROOT)
        if path.suffix != ".cs" or relative.parts[0] not in OWNING_PROJECTS:
            continue
        if any(".Tests" in part for part in relative.parts):
            continue
        for name in DECLARATION.findall(text):
            declarations.setdefault(name, set()).add(path)
    return declarations


def reference_counts(files, names):
    pattern = re.compile(r"\b(" + "|".join(sorted(re.escape(name) for name in names)) + r")\b")
    counts = {name: {} for name in names}
    for path, text in files.items():
        for match in pattern.finditer(text):
            occurrences = counts[match.group(1)]
            occurrences[path] = occurrences.get(path, 0) + 1
    return counts


class DeadCodeTests(unittest.TestCase):
    def test_declared_types_are_referenced_outside_their_declaration(self):
        files = corpus()
        declarations = declared_types(files)
        counts = reference_counts(files, declarations)
        orphaned = []
        for name, defining in sorted(declarations.items()):
            if name in CLASSIFIED:
                continue
            outside = any(path not in defining for path in counts[name])
            inside = sum(counts[name].get(path, 0) for path in defining)
            if not outside and inside <= len(defining):
                locations = ", ".join(sorted(str(path.relative_to(ROOT)) for path in defining))
                orphaned.append(f"{name} ({locations}) has zero references outside its declaration; classify it in CLASSIFIED with a reason or remove it")
        self.assertEqual([], orphaned)

    def test_classified_names_are_still_declared(self):
        self.assertEqual([], sorted(set(CLASSIFIED) - set(declared_types(corpus()))))


if __name__ == "__main__":
    unittest.main()
