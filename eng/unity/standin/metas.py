import re
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[3]
asset = r"  (unity/com\.tl\.(?:unity|ui|unity\.ui)/.+\.meta)"
header = re.compile(asset)
joined = re.compile(r"    (guid: [0-9a-f]{32})" + asset)


def recover(lines):
    name = None
    body = []
    for line in lines:
        match = header.fullmatch(line)
        if match:
            if name:
                yield name, "\n".join(body) + "\n"
            name = match[1]
            body = []
        elif match := joined.fullmatch(line):
            if name:
                yield name, "\n".join([*body, match[1]])
            name = match[2]
            body = []
        elif line.startswith("    "):
            body.append(line[4:])
        else:
            break
    if name:
        yield name, "\n".join(body) + "\n"


def main(log):
    made = []
    with open(log, encoding="utf-8-sig") as stream:
        lines = (line.rstrip("\n")[29:] for line in stream)
        next(line for line in lines if line.startswith("Unity wrote .meta"))
        for name, content in recover(lines):
            path = root / name
            if ".." in path.parts or not path.resolve().is_relative_to(root) or path.exists():
                continue
            with path.open("x", encoding="utf-8", newline="") as output:
                output.write(content)
            made.append(name)
    print(made)


if __name__ == "__main__":
    main(sys.argv[1])
