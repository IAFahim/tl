import pathlib
import subprocess
import sys

TESTS = pathlib.Path(__file__).resolve().parent
SOURCE = TESTS.parent / "Tl.OnDemand"
BUGS = [
    ("Motion.cs", "((ulong*)past)[1] += (ulong)laps;", "((ulong*)past)[1] += (ulong)laps + 1;"),
    ("Motion.cs", "(16 * crossing - (s.Phase & 15) + s.Rate - 1) / s.Rate", "(16 * crossing - (s.Phase & 15)) / s.Rate"),
    ("Motion.cs", "if (left <= rest || f.Loop != 0)", "if (left < rest || f.Loop != 0)"),
    ("Motion.cs", "crossed += laps0 * cycle;", "crossed += (laps0 - 1) * cycle;"),
    ("Motion.cs", "left -= laps * f.Duration + 1;", "left -= laps * f.Duration;"),
    ("Motion.cs", "s.Flags |= back ? PlaybackRules.Parked : Ended;", "s.Flags |= Ended;"),
    ("Elapsed.cs", "back = p->To + duration - quiet;", "back = p->To + duration - quiet - 1;"),
    ("Elapsed.cs", "if (p->Laps != 0) Code.Add(ref sum, in runs[Plan->Blocks[p->Row].First].Prefix, p->Laps);", ""),
    ("Elapsed.cs", "legs[Plan->FirstWins ? n : count - 1 - n]", "legs[Plan->FirstWins ? count - 1 - n : n]"),
    ("Elapsed.cs", "fits &= clean && known.Ticks <= until;", "fits &= clean;"),
    ("Elapsed.cs", "for (var step = In->Depth(tick) - 1; step >= 0; step--)", "for (var step = 0L; step >= 0; step--)"),
    ("Elapsed.cs", "bits = bits << leg.Late & leg.Mask & open;", "bits = bits & leg.Mask & open;"),
    ("History.cs", "_until = at == 0 ? History->Ticks : at - 1;", "_until = at == 0 ? History->Ticks : at;"),
    ("Elapsed.cs", "(Code.Traits & Idle) != 0 && In->Rests(Plan);", "(Code.Traits & Idle) != 0;"),
    ("Live.cs", "if ((s.Flags & Paused) != 0) continue;", ""),
    ("Live.cs", "synthetic ? FrameFlags.Synthetic : FrameFlags.None", "FrameFlags.None"),
    ("Live.cs", "FrameFlags.Interrupted : FrameFlags.None);", "FrameFlags.None : FrameFlags.None);"),
    ("OnDemandTable.cs", "_due.Push(head->Anchor + due - 1, entity);", "_due.Push(head->Anchor + due, entity);"),
    ("OnDemandTable.cs", "        Forget(entity);\n        var due", "        var due"),
    ("OnDemandTable.cs", "_side.Set(Key(entity, i), *(Side*)from);", ""),
    ("OnDemandTable.cs", "            DroppedStarts = frame.Dropped;\n", "            if (frame.Used == 0 && at == tick) Now = tick + 1;\n"),
    ("OnDemandTable.cs", "if (head->Spill == 0 || count > _slots) return;", "if (head->Spill == 0 || count > _slots + 1) return;"),
    ("OnDemandTable.cs", "PlaybackRules.Rebind(ref slots[i], plan.Rules.Timelines, plan.Motion.Timelines);", ""),
    ("Agenda.cs", "if (child + 1 < Count && Items[child + 1] < Items[child]) child++;", ""),
    ("Plan.cs", "2 * level[value] + (plan->FirstWins ? 1 - kind : kind)", "2 * level[value] + (plan->FirstWins ? kind : 1 - kind)"),
    ("Plan.cs", "(n + 1 < end ? _runs[n + 1].Start : duration) - 1 - run.Start", "(n + 1 < end ? _runs[n + 1].Start : duration) - run.Start"),
    ("Elapsed.cs", "var whole = until & ~63L;", "var whole = until;"),
    ("Elapsed.cs", "var any = start < whole && Compete(", "var any = start >= whole || Compete("),
    ("OnDemandTable.cs", " && DueOf(entity, At(entity)) is not 0 and var due && At(entity)->Anchor + due - 1 <= Now", ""),
    ("OnDemandTable.cs", "            Undo(ref frame, used);\n", ""),
    ("OnDemandTable.cs", "        head->Written = false;\n        Trim(head);", "        Trim(head);"),
    ("OnDemandTable.cs", "                At(entity)->Written = false;\n", ""),
    ("../Tl.OnDemand.Gen/Proof.cs", "from == Reads.Scaled && !Keeps(cast.Operand.Type, cast.Type) ?", "from == Reads.Scaled && false ?"),
    ("../Tl.OnDemand.Gen/Proof.cs", "                _body.Guard = Now;\n", ""),
    ("../Tl.OnDemand.Gen/Proof.cs", "        inner.Guard = Now;\n", ""),
    ("../Tl.OnDemand.Gen/Proof.cs", "after is null ? _settled : Meet(after, _settled);", "_settled;"),
    ("../Tl.OnDemand.Gen/Proof.cs", "        foreach (var written in _body.Written) if (_body.Values.ContainsKey(written)) _body.Values[written] = Reads.Total;\n", ""),
    ("../Tl.OnDemand.Gen/Proof.cs", " && reads.All(r => sums.Any(s => Covers(s, r)))", ""),
    ("../Tl.OnDemand.Gen/Proof.cs", "adds || _sometimes || rest._sometimes", "adds"),
    ("../Tl.OnDemand.Gen/Proof.cs", "\n            && Bytes(cast.Type!) >= Bytes(field!) && Bytes(cast.Operand.Type!) >= Bytes(field!))", ")"),
    ("../Tl.OnDemand.Gen/Proof.cs", "(field.IsStatic || field.ContainingType.IsReferenceType)", "field.IsStatic"),
    ("../Tl.OnDemand.Gen/Proof.cs", " && Integral(to) && Bytes(to!) <= Bytes(from!);", " && Integral(to);"),
    ("../Tl.OnDemand.Gen/Proof.cs", "                if (Changes(whole)) Write(whole.Syntax, place, Change.Put);\n", ""),
    ("../Tl.OnDemand.Gen/Proof.cs", "inner is IInvocationOperation { TargetMethod: { MethodKind: MethodKind.LocalFunction, IsStatic: false } }", "false"),
    ("../Tl.OnDemand.Gen/Proof.cs", "            if (Self(target)) _body.Own = Reads.Total;\n", ""),
    ("../Tl.OnDemand.Gen/OnDemandReader.cs", "lanes.Except(sums).ToList()", "lanes"),
    ("../Tl.OnDemand.Gen/OnDemandReader.cs", "mine.Change == Change.Or && other.Change == Change.Add || ", ""),
    ("Motion.cs", "if (!back) ((ulong*)past)[1]", "((ulong*)past)[1]"),
    ("Elapsed.cs", "(Plan->Rough || In->Shared(Plan))", "In->Shared(Plan)"),
    ("Elapsed.cs", " && In->LastBefore(Plan, until) <= after) return;", " && false) return;"),
    ("OnDemandTable.cs", "*_view.RowOf<TRow>(head) = _view.Read<TRow, TRow>(entity, until, ulong.MaxValue, 0, false);", "_view.Evaluate(entity, head, ticks, ulong.MaxValue, _view.RowOf<TRow>(head), false);"),
    ("OnDemandTable.cs", "                other->Anchor = ~other->Anchor;\n                _due.Items[kept++] = item;\n            }\n            for (var i = 0; i < kept; i++) At((int)(uint)_due.Items[i])->Anchor ^= -1;\n", "                _due.Items[kept++] = item;\n            }\n"),
    ("Plan.cs", "for (var n = 0; count > 1 && n < count; n++) Known(_values[first + n]);", ""),
    ("Plan.cs", "            Recognize();\n", ""),
    ("../Tl.OnDemand.Gen/OnDemandReader.cs", "Changes(p) && Overlap(", "Changes(p) && false && Overlap("),
    ("../Tl.OnDemand.Gen/OnDemandEmitter.cs", " && !on.Proof.SumsUp, ", " && false, "),
    ("OnDemandTable.cs", "        _kept = -1;\n", "        _kept = 0;\n"),
    ("OnDemandTable.cs", "        _view.Entities = 0;\n", ""),
    ("Elapsed.cs", "until - after > 1 && In->Memos != null", "In->Memos != null"),
    ("Elapsed.cs", "from == null ? after == 0 : *from == after;", "true;"),
    ("Elapsed.cs", "                if (from != null) *from = after;\n", ""),
    ("Elapsed.cs", "if (start < until) any |= Compete(start, until, ref sum);", "if (whole < until) any |= Compete(whole, until, ref sum);"),
    ("History.cs", "            History->Segment++;\n", ""),
    ("Plan.cs", "if (found == known) break;", "if (found > 1) break;"),
    ("../Tl.OnDemand.Gen/Proof.cs", "Writes(call.TargetMethod, [])) Lend(held);", "false) Lend(held);"),
    ("../Tl.OnDemand.Gen/Proof.cs", "return method.ReturnsVoid;", "return false;"),
    ("../Tl.OnDemand.Gen/Proof.cs", " && (o is not IInvocationOperation call || Writes(call.TargetMethod, known))", ""),
    ("../Tl.OnDemand.Gen/Proof.cs", "a.Parameter?.Type is { Name: \"Span\" } || ", ""),
    ("../Tl.OnDemand.Gen/Proof.cs", "            if (picked.Instance is { } self) Target(self);\n", ""),
    ("../Tl.OnDemand.Gen/Proof.cs", "is IMethodSymbol { ReturnsByRef: true }: Target(given); break;", "is IMethodSymbol { ReturnsByRef: true }: break;"),
    ("../Tl.OnDemand.Gen/Proof.cs", "Target(set.IsRef && set.Target is not ILocalReferenceOperation { Local.RefKind: RefKind.RefReadOnly } ? set.Value : set.Target);", "Target(set.Target);"),
    ("../Tl.OnDemand.Gen/Proof.cs", "else if (State(target) && target", "else if (target is IInstanceReferenceOperation && target"),
    ("Motion.cs", "(s.Phase & 64 | ", "("),
    ("Motion.cs", "TickOf(in s, owes ? 1 : s.Tick + 1L)", "TickOf(in s, s.Tick + 1L)"),
    ("Motion.cs", "Moves(s.Flags) && (owes || returns", "Moves(s.Flags) && (returns"),
    ("Motion.cs", "if (past != null) s.Flags |= HasSideState;", "s.Flags |= HasSideState;"),
    ("OnDemandTable.cs", "new Plan<TRow>(_world, KeepHandovers);", "new Plan<TRow>(_world, false);"),
    ("Elapsed.cs", "pieces.First + pieces.Room >= pieces.Count ? null", "true ? null"),
    ("Elapsed.cs", "pieces.First == 0 ? pieces.Items", "true ? pieces.Items"),
    ("Elapsed.cs", "(pieces.First, pieces.Count) = (first, pieces.Before);", "(pieces.First, pieces.Count) = (first, 0);"),
    ("OnDemandReader.cs", "(uint)entity < (uint)_view.Entities ? ", "entity < _view.Entities ? "),
    ("Elapsed.cs", "fits &= clean && known.Ticks <= until;", "fits &= known.Ticks <= until;"),
]


def noticed(name=""):
    project = str(TESTS / "Tl.OnDemand.Tests.csproj")
    build = subprocess.run(["dotnet", "build", project, "-c", "Release", "-p:NuGetAudit=false", "-v:q", "-nologo"], capture_output=True, text=True)
    if build.returncode != 0:
        sys.exit("planted source does not build\n" + build.stdout[-2000:])
    parts = ["FullyQualifiedName~ProofTests", "FullyQualifiedName!~ProofTests"]
    for part in parts if "Gen/" in name else reversed(parts):
        if subprocess.run(["timeout", "300", "dotnet", "test", project, "-c", "Release", "--no-build", "--filter", part, "--", "xUnit.StopOnFail=true"], capture_output=True, text=True).returncode != 0:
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
        try:
            path.write_text(text.replace(right, wrong), encoding="utf-8")
            found = noticed(name)
        finally:
            path.write_text(text, encoding="utf-8")
        print(f"{number:2} {'noticed' if found else 'MISSED '} {name}: {right.strip()}", flush=True)
        if not found:
            missed.append(number)
    print(f"{len(chosen) - len(missed)} of {len(chosen)} planted bugs noticed")
    return 1 if missed else 0


if __name__ == "__main__":
    sys.exit(main())
