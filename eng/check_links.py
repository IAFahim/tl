import re
import urllib.error
import urllib.request
from pathlib import Path


LINK = re.compile(r"\[[^\]]*\]\(\s*([^)\s]+)(?:\s+\"[^\"]*\")?\s*\)")
HEADING = re.compile(r"^#{1,6}\s+(.+?)\s*#*\s*$", re.MULTILINE)
EXTERNAL = re.compile(r"^https?://")
OWN_FILE = re.compile(r"^https://github\.com/IAFahim/tl/(?:blob|tree)/main/")
ALLOWED_PREFIXES = (
    "https://github.com/IAFahim/",
    "https://api.nuget.org/",
    "https://www.nuget.org/",
    "https://nuget.org/",
    "https://iafahim.github.io/",
)
WAIVED_EXTERNAL = {}


def markdown_files(root):
    root = Path(root)
    candidates = [
        root / "README.md",
        root / "AGENTS.md",
        root / "SECURITY.md",
        root / "docs" / "on-demand.md",
        root / "docs" / "performance.md",
        root / "docs" / "rewind.md",
        root / "docs" / "using-dotnet.md",
        root / "unity" / "README.md",
        root / "unity" / "com.tl.ui" / "README.md",
        root / "unity" / "com.tl.unity.ui" / "README.md",
        *sorted((root / "unity" / "ui").rglob("*.md")),
        *sorted((root / "unity" / "docs").glob("*.md")),
        *sorted((root / "eng" / "unity").glob("*/README.md")),
        root / "benchmarks" / "README.md",
        *sorted((root / "benchmarks").glob("*/README.md")),
        *sorted((root / "tools").glob("*/README.md")),
        *sorted((root / "tools").glob("*/pack-readme.md")),
        *sorted((root / ".github").rglob("*.md")),
    ]
    return [path for path in candidates if path.is_file() and "results" not in path.parts]


def github_slug(text):
    text = re.sub(r"[^\w\- ]", "", text.strip().lower())
    return text.replace(" ", "-")


def anchors(text):
    return {github_slug(heading) for heading in HEADING.findall(text)}


def external_targets(root):
    targets = set()
    for path in markdown_files(root):
        for link in LINK.findall(path.read_text(encoding="utf-8")):
            if EXTERNAL.match(link) and link not in WAIVED_EXTERNAL:
                targets.add(link)
    return sorted(targets)


def broken_links(root):
    root = Path(root)
    problems = []
    for path in markdown_files(root):
        text = path.read_text(encoding="utf-8")
        page_anchors = anchors(text)
        for link in LINK.findall(text):
            location = f"{path.relative_to(root)}: {link}"
            if link.startswith("#"):
                if github_slug(link[1:]) not in page_anchors:
                    problems.append(f"{location} (anchor does not resolve)")
                continue
            if link.startswith("mailto:"):
                continue
            own = OWN_FILE.sub("", link)
            if own == link and EXTERNAL.match(link):
                if link in WAIVED_EXTERNAL:
                    continue
                if not any(link.startswith(prefix) for prefix in ALLOWED_PREFIXES):
                    problems.append(f"{location} (unclassified external host)")
                continue
            fragment = ""
            target = own
            if "#" in own:
                target, _, fragment = own.partition("#")
            resolved = ((root if own != link else path.parent) / target).resolve()
            if not resolved.exists():
                problems.append(f"{location} (missing relative target)")
            elif fragment and resolved.suffix == ".md":
                if github_slug(fragment) not in anchors(resolved.read_text(encoding="utf-8")):
                    problems.append(f"{location} (anchor does not resolve)")
    return problems


def dead_external_targets(targets, timeout=20):
    dead = []
    for url in targets:
        request = urllib.request.Request(url, method="HEAD", headers={"User-Agent": "tl-link-check"})
        try:
            with urllib.request.urlopen(request, timeout=timeout) as response:
                status = response.status
        except urllib.error.HTTPError as error:
            status = error.code
        except urllib.error.URLError:
            dead.append(f"{url} unreachable")
            continue
        if status in (404, 410):
            dead.append(f"{url} returned {status}")
    return dead
