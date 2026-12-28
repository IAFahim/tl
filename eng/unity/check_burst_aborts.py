import re
import subprocess
import sys
import tempfile
import zipfile
from pathlib import Path

LIBRARY = "lib/arm64-v8a/lib_burst_generated.so"
SILENT = ("System.InvalidOperationException", "")


def text_at(library, address):
    return library[address:library.index(b"\0", address)].decode("utf-8", "replace")


def silent_aborts(library, lines):
    function, block, found = "", [], []
    for line in lines:
        if header := re.match(r"[0-9a-f]+ <(.*)>:$", line):
            function, block = header[1], []
            continue
        if "brk\t#0xf000" in line and block and "blr\t" in block[-1]:
            pages = {}
            for earlier in block[-16:]:
                if page := re.search(r"\badrp\t(x\d+), 0x([0-9a-f]+)", earlier):
                    pages[page[1]] = int(page[2], 16)
                elif offset := re.search(r"\badd\t(x\d+), (x\d+), #0x([0-9a-f]+)", earlier):
                    pages[offset[1]] = pages.get(offset[2], 0) + int(offset[3], 16)
            if "x0" in pages and "x1" in pages and (text_at(library, pages["x0"]), text_at(library, pages["x1"])) == SILENT:
                found.append((line.split(":")[0].strip(), function))
        block.append(line)
    return found


def check(objdump, app):
    with tempfile.TemporaryDirectory() as folder, zipfile.ZipFile(app) as files:
        path = Path(files.extract(LIBRARY, folder))
        run = subprocess.run([objdump, "-d", "--no-show-raw-insn", str(path)], capture_output=True, text=True, check=True)
        lines = run.stdout.splitlines()
        if not any("Tl.Unity" in line for line in lines if line.endswith(">:")):
            raise ValueError(f"{app} names no job of Tl")
        return silent_aborts(path.read_bytes(), lines)


if __name__ == "__main__":
    found = check(*sys.argv[1:])
    for address, function in found:
        print(f"{address} {re.sub(r', (Version|Culture|PublicKeyToken)=[^],>)]*', '', function)[:200]}")
    if found:
        sys.exit(f"Burst compiled {len(found)} places to an abort without a message. Ask for a processor feature once, before the loop that uses it.")
    print("no abort without a message")
