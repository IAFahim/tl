import pathlib
import subprocess
import sys

TESTS = pathlib.Path(__file__).resolve().parent
SOURCE = TESTS.parent / "Tl.OnDemand"
BUGS = [
    ("Motion.cs", "((ulong*)past)[1] += (ulong)laps;", "((ulong*)past)[1] += (ulong)laps + 1;"),
    ("Motion.cs", "(16 * crossing - s.Phase + s.Rate - 1) / s.Rate", "(16 * crossing - s.Phase) / s.Rate"),
    ("Motion.cs", "if (left <= rest || f.Loop != 0)", "if (left < rest || f.Loop != 0)"),
    ("Motion.cs", "crossed += laps0 * cycle;", "crossed += (laps0 - 1) * cycle;"),
    ("Motion.cs", "left -= laps * f.Duration + 1;", "left -= laps * f.Duration;"),
    ("Motion.cs", "s.Flags |= back ? PlaybackRules.Parked : Ended;", "s.Flags |= Ended;"),
    ("Elapsed.cs", "back = p.To + duration - quiet;", "back = p.To + duration - quiet - 1;"),
    ("Elapsed.cs", "if (p.Laps != 0) code.Add(ref sum, in runs[plan->Blocks[p.Row].First].Prefix, p.Laps);", ""),
    ("Elapsed.cs", "legs[plan->FirstWins ? n : count - 1 - n]", "legs[plan->FirstWins ? count - 1 - n : n]"),
    ("Elapsed.cs", "clean && known.Ticks <= until", "clean"),
    ("Elapsed.cs", "for (var step = Depth(tick) - 1; step >= 0; step--)", "for (var step = 0L; step >= 0; step--)"),
    ("Elapsed.cs", "bits = bits << leg.Late & leg.Mask & open;", "bits = bits & leg.Mask & open;"),
    ("History.cs", "_until = at == 0 ? History.Ticks : at - 1;", "_until = at == 0 ? History.Ticks : at;"),
    ("History.cs", "&& History.Rests<TKind, TValue, TDelta, TSum>(kind, code)) code.Idle(Row);", ") code.Idle(Row);"),
    ("Live.cs", "if ((s.Flags & Paused) != 0) continue;", ""),
    ("Live.cs", "|| (s.Flags & Paused) != 0 ||", "||"),
    ("Live.cs", "synthetic ? FrameFlags.Synthetic : FrameFlags.None", "FrameFlags.None"),
    ("Live.cs", "FrameFlags.Interrupted : FrameFlags.None);", "FrameFlags.None : FrameFlags.None);"),
    ("OnDemandTable.cs", "_due.Push(head->Anchor + due - 1, entity);", "_due.Push(head->Anchor + due, entity);"),
    ("OnDemandTable.cs", "        Forget(entity);\n        var due", "        var due"),
    ("OnDemandTable.cs", "_side.Set(SparseRows.Key(entity, i), *(Side*)from);", ""),
    ("OnDemandTable.cs", "            DroppedStarts = frame.Dropped;\n", "            if (frame.Used == 0 && at == tick) Now = tick + 1;\n"),
    ("OnDemandTable.cs", "if (head->Spill == 0 || count > _slots) return;", "if (head->Spill == 0 || count > _slots + 1) return;"),
    ("OnDemandTable.cs", "PlaybackRules.Rebind(ref slots[i], plan.Rules.Timelines, plan.Motion.Timelines);", ""),
    ("Agenda.cs", "if (child + 1 < Count && Items[child + 1] < Items[child]) child++;", ""),
    ("Plan.cs", "2 * level[value] + (plan->FirstWins ? 1 - kind : kind)", "2 * level[value] + (plan->FirstWins ? kind : 1 - kind)"),
    ("Plan.cs", "code.Add(ref prefix, in slope, until - 1 - run.Start);", "code.Add(ref prefix, in slope, until - run.Start);"),
    ("Elapsed.cs", "var whole = until & ~63L;", "var whole = until;"),
    ("Elapsed.cs", "var any = false;\n        if (known.Ticks < whole)", "var any = true;\n        if (known.Ticks < whole)"),
    ("OnDemandTable.cs", " && DueOf(entity, At(entity)) is not 0 and var due && At(entity)->Anchor + due - 1 <= Now", ""),
    ("OnDemandTable.cs", "            Undo(ref frame, used);\n", ""),
    ("OnDemandTable.cs", "        head->Written = false;\n", ""),
    ("../Tl.OnDemand.Gen/Proof.cs", " || amount is not null && !Keeps(amount.Type, at.Type)", ""),
    ("../Tl.OnDemand.Gen/Proof.cs", "return from == Reads.Scaled && !Keeps(cast.Operand.Type, cast.Type) ? Reads.Total : from;", "return from;"),
    ("../Tl.OnDemand.Gen/Proof.cs", "    void Guard() => _scope.Guard = Now;", "    void Guard() { }"),
    ("../Tl.OnDemand.Gen/Proof.cs", " && folding._pairs.Contains(c.Key)", ""),
    ("../Tl.OnDemand.Gen/Proof.cs", " || !written.SequenceEqual(applied)", ""),
    ("../Tl.OnDemand.Gen/OnDemandEmitter.cs", " && !on.Proof.SumsUp) traits.Add", " && false) traits.Add"),
]


def noticed():
    project = str(TESTS / "Tl.OnDemand.Tests.csproj")
    build = subprocess.run(["dotnet", "build", project, "-c", "Release", "-p:NuGetAudit=false", "-v:q", "-nologo"], capture_output=True, text=True)
    if build.returncode != 0:
        sys.exit("planted source does not build\n" + build.stdout[-2000:])
    return subprocess.run(["timeout", "120", "dotnet", "test", project, "-c", "Release", "--no-build"], capture_output=True, text=True).returncode != 0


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
        try:
            path.write_text(text.replace(right, wrong), encoding="utf-8")
            found = noticed()
        finally:
            path.write_text(text, encoding="utf-8")
        print(f"{number:2} {'noticed' if found else 'MISSED '} {name}: {right.strip()}", flush=True)
        if not found:
            missed.append(number)
    print(f"{len(chosen) - len(missed)} of {len(chosen)} planted bugs noticed")
    return 1 if missed else 0


if __name__ == "__main__":
    sys.exit(main())
