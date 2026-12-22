import argparse
import json
from pathlib import Path


def load(paths):
    rows = {}
    for path in paths:
        for line in Path(path).read_text(encoding="utf-8").splitlines():
            if not line.strip():
                continue
            row = json.loads(line)
            key = (row["Shape"], row["Feature"], row["Mix"], row["Workers"], row["Control"])
            memory = row["TodayBytes"] > 0
            kept = rows.setdefault(key, {"order": len(rows), "time": None, "memory": None})
            kept["memory" if memory else "time"] = row
    return rows


def number(value, digits):
    return f"{value:,.{digits}f}"


def per(row, side):
    return row[side + "Ms"] * 1e6 / max(1, row["Playing"])


def times(value):
    return f"{number(value, 2 if value < 9.95 else 1)}x"


def base(rows, key, side):
    row = rows.get((key[0], "calm", 100, 1, key[4]))
    return None if row is None or row["time"] is None else per(row["time"], side)


def relative(rows, key, row, side):
    calm = base(rows, key, side)
    return "" if calm is None else times(per(row, side) / calm)


def table(rows, shape, with_text):
    cells = sorted(((k, v) for k, v in rows.items() if k[0] == shape), key=lambda item: item[1]["order"])
    head = ["Feature", "Mix %", "New ms", "Today ms", "Gain", "New ns/pb", "Today ns/pb", "New vs calm", "Today vs calm", "New B/step", "Today B/step", "Packed %", "Requests/step", "New setup ms", "Today setup ms", "Same bits"]
    bytes_too = any(v["memory"] for _, v in cells)
    if bytes_too:
        head += ["New bytes/pb", "Today bytes/pb"]
    if with_text:
        head.append("What")
    lines = ["| " + " | ".join(head) + " |", "| --- |" + " ---: |" * (len(head) - 2) + (" --- |" if with_text else " ---: |")]
    for key, kept in cells:
        row = kept["time"]
        name = key[1] + (f", {key[3]} workers" if key[3] > 1 else "") + (" (both today)" if key[4] else "")
        cell = [name, f"{key[2]:g}"]
        if row is None:
            cell += [""] * 14
        else:
            steps = max(1, row["Steps"])
            cell += [
                number(row["NewMs"], 3), number(row["TodayMs"], 3), times(row["TodayMs"] / row["NewMs"]),
                number(per(row, "New"), 2), number(per(row, "Today"), 2),
                relative(rows, key, row, "New"), relative(rows, key, row, "Today"),
                number(row["NewAlloc"] / steps, 0), number(row["TodayAlloc"] / steps, 0),
                number(row["Packed"] * 100, 1), number(row["Requests"], 0),
                number(row["NewSetupMs"], 0), number(row["TodaySetupMs"], 0),
                "yes" if row["Diff"] is None else "NO: " + row["Diff"].replace("|", "/"),
            ]
        if bytes_too:
            memory = kept["memory"]
            cell += ["", ""] if memory is None else [number(memory["NewBytes"], 1), number(memory["TodayBytes"], 1)]
        if with_text:
            cell.append((row or kept["memory"])["What"])
        lines.append("| " + " | ".join(cell) + " |")
    return lines


def main():
    parser = argparse.ArgumentParser(description="Turn KindFeatures JSON lines into markdown tables, one per shape.")
    parser.add_argument("files", nargs="+")
    parser.add_argument("--what", action="store_true", help="add the description column")
    options = parser.parse_args()
    rows = load(options.files)
    for shape in dict.fromkeys(key[0] for key in rows):
        print(f"### {shape}\n")
        print("\n".join(table(rows, shape, options.what)))
        print()


if __name__ == "__main__":
    main()
