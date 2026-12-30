#nullable enable annotations

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Tl.Gen.Tlb;

namespace Tl.Testing;

public static class GoesBack
{
    const string EveryClipHasAProof = "every clip has a proof";
    const BindingFlags DeclaredStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    public static IReadOnlyList<string> Cases(Assembly tests)
        => new[] { EveryClipHasAProof }.Concat(Samples(tests).Select(NameOf)).ToList();

    public static void Prove(Assembly tests, string name, params string[] libraries)
    {
        var found = name == EveryClipHasAProof
            ? Missing(Libraries.Of(tests, libraries), Libraries.WithSamples(tests).SelectMany(Samples))
            : Check(Samples(tests).First(sample => NameOf(sample) == name));
        if (found.Count > 0) throw new DoesNotGoBackException(string.Join("\n", found));
    }

    public static IReadOnlyList<string> Check(MethodInfo sample)
        => Check((Action<Stage>)Delegate.CreateDelegate(typeof(Action<Stage>), sample), sample.GetCustomAttribute<GoesBackAttribute>() ?? throw new ArgumentException($"{sample.Name} has no [GoesBack]."));

    public static IReadOnlyList<string> Check(Action<Stage> sample, GoesBackAttribute proof)
    {
        var found = new List<string>();
        if (proof.Mode is not (GoesBackMode.Directional or GoesBackMode.Recorded))
        {
            found.Add($"{proof.Clip.Name}: unknown GoesBack mode {proof.Mode}");
            return found;
        }
        var run = new ProofRun(sample, proof, found, proof.Changes.Where(Rehearsal.IsEvent).Distinct().ToArray());
        if (proof.Mode == GoesBackMode.Recorded)
        {
            run.Rewound();
            run.Rewound(rate: 30, copies: 2);
            return found;
        }
        run.Backward("", isFirst: true);
        run.Backward(" at 30 ticks a second", rate: 30);
        run.Backward(" in a loop", loops: true);
        run.Backward(" with two at once", copies: 2);
        run.Backward(" at half speed", speed: 8);
        run.Backward(" at 2.5 times the speed", speed: 40);
        run.Rewound();
        return found;
    }

    public static IReadOnlyList<MethodInfo> Samples(Assembly tests)
        => tests.GetTypes().SelectMany(type => type.GetMethods(DeclaredStatic))
            .Where(method => method.IsDefined(typeof(GoesBackAttribute))).ToList();

    public static IReadOnlyList<Type> NeedsProof(Assembly library)
    {
        var needed = new HashSet<Type>();
        var fed = new HashSet<Type>();
        var types = library.GetTypes().Where(type => !type.Name.StartsWith("TlCompiled_", StringComparison.Ordinal)).ToList();
        foreach (var type in types)
        {
            needed.UnionWith(type.GetInterfaces().Where(IsPlayed).Select(one => one.GenericTypeArguments[^1]).Where(one => !one.IsGenericParameter));
            foreach (var method in type.GetMethods(DeclaredStatic))
            {
                foreach (var feeds in method.GetCustomAttributes<FeedsAttribute>()) fed.Add(feeds.Kind);
                foreach (var pulse in method.GetCustomAttributes<PulseAttribute>()) fed.Add(pulse.Kind);
            }
        }
        needed.UnionWith(types.Where(type => type.IsDefined(typeof(TlKindAttribute)) && !type.IsGenericTypeDefinition && !fed.Contains(type)));
        return needed.OrderBy(type => type.FullName, StringComparer.Ordinal).ToList();
    }

    public static IReadOnlyList<string> Missing(IEnumerable<Assembly> libraries, IEnumerable<MethodInfo> samples)
    {
        var proven = new HashSet<Type>(samples.Select(sample => sample.GetCustomAttribute<GoesBackAttribute>()!.Clip));
        return libraries.SelectMany(NeedsProof).Where(type => !proven.Contains(type))
            .Select(type => $"Nothing proves that {type.Name} goes back. Add this to a test class that can see {typeof(GoesBack).Assembly.GetName().Name}, and name what the clip changes:\n  [GoesBack(typeof({type.Name}), typeof(...))]\n  static void {type.Name}GoesBack(Stage stage) => stage.Play(new {type.Name} {{ ... }});").ToList();
    }

    static string NameOf(MethodInfo sample)
    {
        var proof = sample.GetCustomAttribute<GoesBackAttribute>()!;
        var mode = proof.Mode == GoesBackMode.Recorded ? " [recorded]" : "";
        return $"{proof.Clip.Name} in {sample.DeclaringType!.Name}.{sample.Name}{mode}";
    }

    static bool IsPlayed(Type one) => one.IsGenericType && (one.GetGenericTypeDefinition() == typeof(ITrack<,>) || one.GetGenericTypeDefinition() == typeof(IMarker<>));

    internal static void Fill(TypedTimeline timeline, Stage stage, Func<Type, bool>? keep)
    {
        foreach (var track in stage.Tracks)
        {
            var clip = track.Clips[0];
            if (keep == null || keep(clip.Type)) timeline.Tracks.Add(track);
            else timeline.Tracks.Add(new TypedTrack
            {
                Type = typeof(TlNoSettings<Silent>),
                Clips = { new() { Type = typeof(Silent), Start = clip.Start, End = clip.End } }
            });
        }
        timeline.Markers.AddRange(stage.Markers.Where(marker => keep == null || keep(marker.Type)));
    }

    struct Silent { }
}

sealed class ProofRun(Action<Stage> sample, GoesBackAttribute proof, List<string> found, Type[] events)
{
    const int MostReported = 3;

    static void Tally(long[] counts, Rehearsal play)
    {
        for (var i = 0; i < counts.Length; i++) counts[i] += play.Delivered[i];
    }

    void ProveEvents(long[] raised, Rehearsal play, uint rate, int copies, int steps, List<string> problems)
    {
        if (events.Length == 0) return;
        if (play.UsesCustomTick)
        {
            problems.Add("an additional forward event cannot be observed through Stage.EachTick");
            return;
        }
        var other = Count(type => type != proof.Clip);
        var alone = Count(type => type == proof.Clip);
        for (var i = 0; i < events.Length; i++)
        {
            var name = events[i].GenericTypeArguments[0].Name;
            if (raised[i] <= other[i]) problems.Add($"{name} did not raise an additional forward event");
            else if (alone[i] == 0) problems.Add($"{name} was raised only alongside other timeline types");
        }

        long[] Count(Func<Type, bool> keep)
        {
            using var run = new Rehearsal(sample, rate, false, copies, events, keep);
            var counts = new long[events.Length];
            for (var step = 0; step < steps; step++)
            {
                run.Step();
                Tally(counts, run);
            }
            return counts;
        }
    }

    void ProveValues(Rehearsal play, List<WorldState> seen, uint rate, int copies, List<string> problems, int insert)
    {
        var named = play.PlaysClip(proof.Clip);
        var recorded = proof.Mode == GoesBackMode.Recorded;
        var changed = new List<Type>();
        var issues = new List<string>();
        foreach (var type in proof.Changes.Where(type => !Rehearsal.IsEvent(type)).Distinct())
            if (seen.Any(one => named ? one.AttributionDiffers(seen[0], type)
                : one.Differs(seen[0], type) || recorded && seen[0].Differs(one, type))) changed.Add(type);
            else Fail(type, "never changed");
        if (named && changed.Count > 0)
        {
            using var omitted = new Rehearsal(sample, rate, false, copies, events, type => type != proof.Clip, preserveSetup: true);
            if (recorded) omitted.Record(seen.Count + 9);
            var initial = omitted.Look();
            changed.RemoveAll(type =>
            {
                if (!seen[0].AttributionDiffers(initial, type)) return false;
                Fail(type, "differed before playback without the named clip");
                return true;
            });
            for (var at = 1; at < seen.Count && changed.Count > 0; at++)
            {
                omitted.Step();
                var state = omitted.Look();
                changed.RemoveAll(type => seen[at].AttributionDiffers(state, type));
            }
            foreach (var type in changed) Fail(type, "changed equally without the named clip");
        }
        problems.InsertRange(insert, issues);

        void Fail(Type type, string why) => issues.Add($"{type.Name} {why}, so nothing was proven");
    }

    void NoEvents(Rehearsal play, string when, List<string> problems)
    {
        for (var i = 0; i < events.Length; i++)
            if (play.Delivered[i] != 0) problems.Add($"{events[i].GenericTypeArguments[0].Name} raised {when}");
    }

    public void Backward(string how, uint rate = 60, bool loops = false, int copies = 1, int speed = 16, bool isFirst = false)
    {
        using var play = new Rehearsal(sample, rate, loops, copies, events);
        var raised = isFirst ? new long[events.Length] : Array.Empty<long>();
        var steps = loops ? (play.End + 2) * 5 / 2 : Math.Max(proof.Ticks, play.End + 3);
        var seen = Capture(play, raised, steps, speed);
        var problems = new List<string>();
        if (isFirst)
        {
            var plays = events.Length == 0 ? play.Plays(proof.Clip) : play.PlaysClip(proof.Clip);
            if (!plays) problems.Add($"the sample never plays {proof.Clip.Name}, so nothing was proven");
            else ProveEvents(raised, play, rate, copies, steps, problems);
        }
        var checkedBeforeWalk = problems.Count;
        Walk(play, seen, steps, 0, problems);
        if (speed == 16)
        {
            Walk(play, seen, 0, steps, problems);
            Walk(play, seen, steps, 0, problems);
        }
        for (var turn = 1; isFirst && turn < steps; turn++)
        {
            Walk(play, seen, 0, turn, problems);
            Walk(play, seen, turn, 0, problems);
        }
        if (isFirst) ProveValues(play, seen, rate, copies, problems, checkedBeforeWalk);
        Report("played backward" + how, problems);
    }

    static List<WorldState> Capture(Rehearsal play, long[] raised, int steps, int speed = 16)
    {
        var seen = new List<WorldState> { play.Look() };
        for (var i = 0; i < steps; i++)
        {
            play.Step();
            Tally(raised, play);
            seen.Add(play.Look());
            if (i == 0 && speed != 16) play.SetSpeed(speed);
        }
        return seen;
    }

    void Walk(Rehearsal play, List<WorldState> seen, int from, int to, List<string> problems)
    {
        var isForward = to > from;
        for (var at = from; at != to;)
        {
            at += isForward ? 1 : -1;
            play.Step(isForward);
            if (!isForward && events.Length != 0) NoEvents(play, $"while playing backward to tick {at}", problems);
            if (play.Look().WhatDiffers(seen[at]) is string difference) problems.Add($"{(isForward ? "forward again" : "back")} from tick {from} to {at}: {difference}");
        }
    }

    public void Rewound(uint rate = 60, int copies = 1)
    {
        using var play = new Rehearsal(sample, rate, false, copies, events);
        var recorded = proof.Mode == GoesBackMode.Recorded;
        var raised = recorded ? new long[events.Length] : Array.Empty<long>();
        var how = recorded ? $"with recorded rewind at {rate} ticks a second" : "with the rewind buffer";
        var problems = new List<string>();
        if (recorded && !play.PlaysClip(proof.Clip))
        {
            problems.Add($"the sample never plays {proof.Clip.Name}, so nothing was proven");
            Report(how, problems);
            return;
        }
        var steps = Math.Max(proof.Ticks, play.End + 3);
        play.Record(steps + 10);
        var seen = Capture(play, raised, steps);
        if (recorded)
        {
            ProveEvents(raised, play, rate, copies, steps, problems);
        }
        var checkedBeforeReplay = problems.Count;
        foreach (var at in Enumerable.Range(0, steps + 1).Reverse().Concat(new[] { steps / 2, 0, steps, 1 }))
        {
            if (!play.GoTo(at)) problems.Add($"the buffer could not go to tick {at}");
            else if (play.Look().WhatDiffers(seen[at]) is string difference) problems.Add($"at tick {at}: {difference}");
            if (events.Length != 0) NoEvents(play, $"while seeking to tick {at}", problems);
        }
        foreach (var at in new[] { steps / 2, 0 })
        {
            if (recorded && !play.GoTo(at))
            {
                problems.Add($"the buffer could not branch from tick {at}");
                continue;
            }
            if (recorded && events.Length != 0) NoEvents(play, $"while seeking to tick {at}", problems);
            play.PlayOnFrom(at);
            if (events.Length != 0) NoEvents(play, $"while restoring tick {at}", problems);
            if (recorded && play.Look().WhatDiffers(seen[at]) is string restored)
                problems.Add($"before replay from tick {at}: {restored}");
            for (var i = at + 1; i <= steps; i++)
            {
                play.Step();
                if (play.Look().WhatDiffers(seen[i]) is string difference) problems.Add($"played again from tick {at} to {i}: {difference}");
            }
        }
        if (recorded) ProveValues(play, seen, rate, copies, problems, checkedBeforeReplay);
        Report(how, problems);
    }

    void Report(string how, List<string> problems)
    {
        if (problems.Count == 0) return;
        var more = problems.Count > MostReported ? $"\n  and {problems.Count - MostReported} more" : "";
        found.Add($"{proof.Clip.Name} {how}:\n  {string.Join("\n  ", problems.Take(MostReported))}{more}");
    }
}
