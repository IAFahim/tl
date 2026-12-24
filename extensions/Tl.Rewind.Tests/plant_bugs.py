import pathlib
import subprocess
import sys

TESTS = pathlib.Path(__file__).resolve().parent
SOURCE = TESTS.parent / "Tl.Rewind"
BUGS = [
    ("RewindBuffer.cs", "            Compare(true);\n        }\n        else", "        }\n        else"),
    ("RewindBuffer.cs", "        _players.Move(at.Time, at.Steps);\n", ""),
    ("RewindBuffer.cs", "        foreach (var column in _columns) column.Land(tick, from, Latest, Fits(column));\n", ""),
    ("RewindBuffer.cs", "        foreach (var column in _params) column?.Land(tick, from, Latest, Fits(column));\n", ""),
    ("RewindBuffer.cs", "table->Kind != k) continue;\n            table->Disabled", "table->Kind != k || true) continue;\n            table->Disabled"),
    ("RewindBuffer.cs", "for (var w = 0; w < h->Count + 63 >> 6; w++) h->Bound += KindStore.Pop(h->Words[w]);", ""),
    ("RewindBuffer.cs", "        _slots.Resume(Now, Latest);\n", ""),
    ("RewindBuffer.cs", "        foreach (var column in _columns) column.Resume(Now, Latest);\n", ""),
    ("RewindBuffer.cs", "        foreach (var column in _params) column?.Resume(Now, Latest);\n", ""),
    ("RewindBuffer.cs", "        _rests.Cut(_frames[Now % _ring].Rest);\n", ""),
    ("RewindBuffer.cs", "        Looking = _late = false;\n        Compare(Latest != Oldest);", "        Looking = _late = false;"),
    ("RewindBuffer.cs", "            _players.Rest(_image);\n            _image.End();\n        }\n        finally", "        }\n        finally"),
    ("RewindBuffer.cs", "        if (_players.Viewed) _players.SettleAll();\n", ""),
    ("RewindBuffer.cs", "Shorten(Latest - RewindTicks);", "Shorten(Latest - RewindTicks + 1);"),
    ("RewindBuffer.cs", "            if (Stale) return tick == Latest;\n", ""),
    ("RewindBuffer.cs", "                kept.Move(live);\n                return;", "                return;"),
    ("RewindBuffer.cs", "        if (Latest != Oldest) Shorten(Latest);\n", ""),
    ("RewindBuffer.cs", "            _players.KeepHandovers = _handovers;\n", ""),
    ("RewindColumn.cs", "            else if (Differs(from + at, _live + at) != 0) Unsafe.CopyBlockUnaligned(_live + at, from + at, Block);\n", ""),
    ("RewindColumn.cs", "        var from = _marks[(frame + 1) % _ring];\n        if (!Looking", "        var from = _marks[frame % _ring];\n        if (!Looking"),
    ("RewindColumn.cs", "            if (looked) Show(_shadow);\n", ""),
    ("RewindColumn.cs", "bool partial)\n    {\n        new Span<ulong>(_done, _blocks).Clear();\n", "bool partial)\n    {\n"),
    ("RewindColumn.cs", "var take = mask & ~done;", "var take = mask;"),
    ("RewindColumn.cs", "        _log.Cut(from);\n", ""),
    ("RewindColumn.cs", "        Walk(_shadow, from, _log.End, false);\n", ""),
    ("RewindColumn.cs", "            Unsafe.CopyBlockUnaligned(to, from, Block);\n        }\n        if (!whole)", "        }\n        if (!whole)"),
    ("RewindColumn.cs", "Buffer.MemoryCopy(room, to, _tail, _tail);", ""),
    ("RewindColumn.cs", "var all = whole || count > Whole;", "var all = false;"),
    ("RewindColumn.cs", "            found[b - first] |= mask;\n", ""),
    ("RewindColumn.cs", "_marks[(oldest + 1) % _ring]);", "_marks[(oldest + 2) % _ring]);"),
    ("RewindSlots.cs", "(moved < 0 == passed.Steps < 0 ? 1 : -1);", "1;"),
    ("RewindSlots.cs", "(flags & Reverse) != 0 ? -passed.Time", "(flags & Reverse) != 0 ? passed.Time"),
    ("RewindSlots.cs", "s.Phase = (byte)(sum & 15);\n", ""),
    ("RewindSlots.cs", " || (s.Phase & PlaybackRules.Owes) != 0)", ")"),
    ("RewindSlots.cs", "            if (timeline->Loop == 0) return ~Word(s);\n", ""),
    ("RewindSlots.cs", "_players.Stirred[w] | playing[w]", "playing[w]"),
    ("RewindSlots.cs", " | playing[w] ^ _played[w]", ""),
    ("RewindSlots.cs", " | (playing[w] | _played[w]) & ~Calm(w)", ""),
    ("RewindSlots.cs", "                _players.Settle(entity);\n                if (Matches", "                if (Matches"),
    ("RewindSlots.cs", "|| (_players.PlayingBits[entity >> 6] >> entity & 1) != held.Playing) return false;", ") return false;"),
    ("RewindSlots.cs", "&& !Same(SideOf(entity, i), _sides.Get(SparseRows.Key(entity, i)))) return false;\n        return true;\n    }\n\n    [MethodImpl(MethodImplOptions.AggressiveOptimization)]\n    void Take", "&& false) return false;\n        return true;\n    }\n\n    [MethodImpl(MethodImplOptions.AggressiveOptimization)]\n    void Take"),
    ("RewindSlots.cs", "                if ((old[i].Flags & HasSideState) != 0) _sides.Remove(SparseRows.Key(entity, i));\n        }\n        var into", "                if ((old[i].Flags & HasSideState) != 0) { }\n        }\n        var into"),
    ("RewindSlots.cs", "            Show(entity, _bases[entity], Run(entity), null, at);\n", ""),
    ("RewindSlots.cs", "                for (var i = 0; i < held.Count; i++) to[i] = Expect(old[i], passed, _timelines, _count);\n", ""),
    ("RewindSlots.cs", "if ((_rated[w] >> entity & 1) != 0) _players.Kinds?.Yield(entity);", ""),
    ("RewindSlots.cs", "        _players.Kinds?.Yield(entity);\n        var old", "        var old"),
    ("RewindSlots.cs", "            _players.SetHistory(entity, i, side.History);\n", ""),
    ("RewindSlots.cs", "            _players.SetKey(entity, i, side.Key);\n", ""),
    ("RewindSlots.cs", "        _players.SetPlaying(entity, held.Playing != 0);\n", ""),
    ("RewindSlots.cs", "if ((_done[entity >> 6] >> entity & 1) == 0) Put(entity, none);", "{ }"),
    ("RewindSlots.cs", "if ((_done[entity >> 6] >> entity & 1) == 0) Keep(entity, none, null, null);", "_ = none;"),
    ("RewindSlots.cs", "        _log.Cut(from);\n", ""),
    ("RewindSlots.cs", "        Play(entity, held.Playing);\n", ""),
    ("RewindSlots.cs", "_marks[(oldest + 1) % _ring]);", "_marks[(oldest + 2) % _ring]);"),
    ("RewindLog.cs", "if (_next != _first && _next - 1 == last) At(last)->Used = (int)(uint)end;", ""),
    ("RewindLog.cs", "_largest = (int)Math.Clamp(limit / 256, FirstPage, LastPage)", "_largest = LastPage"),
    ("RewindSlots.cs", " || calm && StandsWhereThePackMoves(old[i])", ""),
    ("RewindBuffer.cs", "Looking && _slots.Stray(shown, _frames[from % _ring].At);", "false;"),
    ("RewindBuffer.cs", "        if (_late) return;\n", ""),
    ("RewindBuffer.cs", "(tick == Latest ? Newest : tick) % _ring", "tick % _ring"),
    ("RewindBuffer.cs", "        else if (Gone || !Aim() || Stale && tick != Latest) return false;\n", ""),
    ("RewindBuffer.cs", "        if (Stale || !Aim())\n", "        if (_ring < 0)\n"),
    ("RewindBuffer.cs", "_columns.Exists(column => column.Same((byte*)at, bytes))", "_columns.Exists(column => column.Type == type)"),
    ("RewindBuffer.cs", " || swapped && _columns[i].Own", ""),
    ("RewindSlots.cs", "        Learn();\n", "        if (_count == 0) Learn();\n"),
    ("RewindBuffer.cs", "strayed ? Latest : from, Latest", "from, Latest"),
    ("RewindSlots.cs", "        return any;\n", "        return all;\n"),
    ("RewindSlots.cs", "any |= _players.Stirred[w] != 0 || ", "any |= "),
    ("RewindSlots.cs", "moved < 0 == passed.Steps < 0 ? 1 : -1", "Math.Sign(moved)"),
    ("RewindSlots.cs", "Steps = at.Steps - shown.Steps };\n        var now", "Steps = Math.Abs(at.Steps - shown.Steps) };\n        var now"),
    ("RewindSlots.cs", "(0, step ? _away[w] : 0)", "(0, 0)"),
    ("RewindSlots.cs", "rows = _away[w] & ~_done[w]; rows != 0", "rows = _away[w]; rows != 0"),
    ("RewindSlots.cs", "            now[entity >> 6] &= ~(1ul << entity);\n", ""),
    ("RewindSlots.cs", "step ? _marks[(from + 1) % _ring] : _log.End", "step ? _marks[from % _ring] : _log.End"),
    ("RewindSlots.cs", "            if (tick < 0) tick += duration;\n", ""),
    ("RewindSlots.cs", "        if (step) Step(back);\n", ""),
    ("RewindColumn.cs", "_stepped && frame < now", "_stepped"),
    ("RewindColumn.cs", "_stepped && frame < now", "frame < now"),
    ("RewindColumn.cs", "        Show(_shown);\n        _stepped", "        if (!step) Show(_shown);\n        _stepped"),
    ("RewindColumn.cs", "step ? _marks[(now + 1) % _ring] : _log.End, false", "step ? _marks[now % _ring] : _log.End, false"),
    ("RewindColumn.cs", "        _stepped = false;\n        var from", "        var from"),
    ("RewindSlots.cs", "(s->Flags & ~(Reverse | HasSideState)) != 0", "(s->Flags & Paused) != 0"),
    ("RewindSlots.cs", "s->Tick + ((s->Flags & Reverse) != 0 ? -back.Time : back.Time)", "s->Tick + back.Time"),
    ("RewindSlots.cs", "if (s->Rate != 0 || (uint)tick", "if ((uint)tick"),
    ("RewindSlots.cs", " || _players.PlayingBits[w] != _lit[w]", ""),
    ("RewindSlots.cs", "            _lit[w] = _players.PlayingBits[w];\n", ""),
    ("RewindColumn.cs", "!looked || !room)", "!looked)"),
    ("RewindBuffer.cs", "        foreach (var column in _columns) column.Spare();\n", ""),
    ("RewindBuffer.cs", "            if (tick < Oldest) return false;\n", ""),
    ("RewindBuffer.cs", "        _players.Thaw();\n        if (!Looking)", "        if (!Looking)"),
    ("RewindBuffer.cs", "        _players.Thaw();\n        _slots.Resume", "        _slots.Resume"),
]
HARMLESS = {
    34: "Matches compares every expected playback with the live one on every tick, so a wrong guess stores a record and never a value",
    35: "a playback past its end differs from the live one either way, so the same record is stored",
    37: "a playing bit changes only on a stirred row or one outside the pack, and both are looked at anyway",
}


def noticed():
    project = str(TESTS / "Tl.Rewind.Tests.csproj")
    build = subprocess.run(["dotnet", "build", project, "-c", "Release", "-p:NuGetAudit=false", "-v:q", "-nologo"], capture_output=True, text=True)
    if build.returncode != 0:
        sys.exit("planted source does not build\n" + build.stdout[-2000:])
    for part in ["FullyQualifiedName~UseTests", "FullyQualifiedName~SmallGameTests", "FullyQualifiedName~JourneyTests"]:
        try:
            if subprocess.run(["dotnet", "test", project, "-c", "Release", "--no-build", "--filter", part, "--", "xUnit.StopOnFail=true"], capture_output=True, text=True, timeout=400).returncode != 0:
                return True
        except subprocess.TimeoutExpired:
            return True
    return False


def main():
    missed = []
    chosen = {int(number) for number in sys.argv[1:]} or set(range(1, len(BUGS) + 1))
    if noticed():
        sys.exit("the tests fail before any bug is planted")
    for number, (name, right, wrong) in enumerate(BUGS, 1):
        if number not in chosen:
            continue
        path = SOURCE / name
        text = path.read_text(encoding="utf-8")
        if text.count(right) != 1:
            sys.exit(f"{name} holds {text.count(right)} copies of: {right.strip()}")
        path.write_text(text.replace(right, wrong), encoding="utf-8")
        try:
            seen = noticed()
        finally:
            path.write_text(text, encoding="utf-8")
        harmless = not seen and number in HARMLESS
        print(f"{'noticed' if seen else 'harmless' if harmless else 'MISSED'} {number}/{len(BUGS)} {name}: {right.strip().splitlines()[0]}{' (' + HARMLESS[number] + ')' if harmless else ''}", flush=True)
        if not seen and not harmless:
            missed.append(number)
    if missed:
        sys.exit("missed " + " ".join(map(str, missed)))
    print(f"all {len(chosen)} planted bugs were noticed or are harmless")


if __name__ == "__main__":
    main()
