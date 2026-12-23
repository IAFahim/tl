import re
import shlex
import sys
from pathlib import Path


FENCE = re.compile(r"(?:`(?P<name>[\w./-]+)`:\n\n)?^```(?P<language>\w*)\n(?P<body>.*?)^```$", re.DOTALL | re.MULTILINE)


def section(text, title):
    if not title:
        return text
    start = text.index(f"\n## {title}\n") + 1
    end = text.find("\n## ", start)
    return text[start:] if end < 0 else text[start:end]


def project(text, folder):
    files, commands, expected = {}, [], []
    for block in FENCE.finditer(text):
        name, language, body = block["name"], block["language"], block["body"]
        if name:
            files[name] = f"{files[name]}\n{body}" if name in files else body
        elif language == "sh":
            commands.append(body.replace("dotnet tool install --global Tl.Bake --prerelease\n", ""))
        elif not language:
            expected.append(body)
    script = [commands[0]]
    for name, body in files.items():
        script.append(f"mkdir -p {shlex.quote(str(Path(name).parent))}\nprintf %s {shlex.quote(body)} > {shlex.quote(name)}\n")
    return "".join([script[0], f'[[ "${{PWD##*/}}" == {shlex.quote(folder)} ]]\n', *script[1:], *commands[1:]]), "".join(expected)


def main():
    page, title, folder, script_path, expected_path = sys.argv[1:]
    script, expected = project(section(Path(page).read_text(encoding="utf-8"), title), folder)
    Path(script_path).write_text(script, encoding="utf-8")
    Path(expected_path).write_text(expected, encoding="utf-8")


if __name__ == "__main__":
    main()
