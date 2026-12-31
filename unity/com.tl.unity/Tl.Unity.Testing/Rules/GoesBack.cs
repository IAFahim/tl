#nullable enable annotations

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Tl.Gen.Tlb;

namespace Tl.Testing
{
    public static class GoesBack
    {
        const string EveryClipHasAProof = "every clip has a proof";
        const int MostReported = 3;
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
            var events = proof.Changes.Where(Rehearsal.IsEvent).Distinct().ToArray();
            if (proof.Mode == GoesBackMode.Recorded)
            {
                Rewound(sample, proof, found, events);
                Rewound(sample, proof, found, events, rate: 30, copies: 2);
                return found;
            }
            Backward(sample, proof, found, events, "played backward", isFirst: true);
            Backward(sample, proof, found, events, "played backward at 30 ticks a second", rate: 30);
            Backward(sample, proof, found, events, "played backward in a loop", loops: true);
            Backward(sample, proof, found, events, "played backward with two at once", copies: 2);
            Backward(sample, proof, found, events, "played backward at half speed", speed: 8);
            Backward(sample, proof, found, events, "played backward at 2.5 times the speed", speed: 40);
            Rewound(sample, proof, found, events);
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
                var plays = type.GetInterfaces().Where(IsPlayed).Select(one => one.GenericTypeArguments[one.GenericTypeArguments.Length - 1]).Where(one => !one.IsGenericParameter).ToList();
                needed.UnionWith(plays);
                fed.UnionWith(type.GetMethods(DeclaredStatic).SelectMany(Fed));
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

        internal static bool Runs(Type kind, Stage stage, IEnumerable<Assembly> used, params Type[] systems)
        {
            var near = Users(kind.Assembly);
            var seen = new HashSet<(Module, int)>();
            var next = new Stack<MethodBase>();
            var isFound = false;
            foreach (var track in used.SelectMany(one => one.GetTypes()).Where(type => type.GetInterfaces().Any(one => IsPlayed(one) && stage.Plays(one.GenericTypeArguments[^1]))))
                Add(Methods(track).Where(method => method.Name is "ExecuteActive" or "OnClipStart" or "OnClipEnd" || Fed(method).Any()));
            foreach (var system in systems) Use(system, _ => true);
            while (!isFound && next.Count > 0)
            {
                var method = next.Pop();
                foreach (var fed in Fed(method)) Use(fed, one => one.Name is "Combine" or "Apply" or "Idle");
                var code = method.GetMethodBody()?.GetILAsByteArray() ?? Array.Empty<byte>();
                for (var at = 1; at + 4 <= code.Length; at++)
                {
                    var isUse = code[at - 1] is 0x28 or 0x6F or 0x73 or 0x7E or 0x8C || at > 1 && code[at - 2] == 0xFE && code[at - 1] is 6 or 7;
                    if (isUse && code[at + 3] is 1 or 2 or 4 or 6 or 10 or 27 or 43) Follow(method, BitConverter.ToInt32(code, at));
                }
            }
            return isFound;

            void Follow(MethodBase from, int token)
            {
                MemberInfo member;
                try { member = from.Module.ResolveMember(token, from.DeclaringType!.GetGenericArguments(), from.IsGenericMethod ? from.GetGenericArguments() : null)!; }
                catch (Exception) { return; }
                if ((member as Type ?? member.DeclaringType) is not { } home) return;
                if (home.Name == kind.Name + "Kind" && member.Name == "Pulses" && home.Namespace == (kind.Namespace ?? "TlUnityGenerated")) isFound = true;
                if (Use(home, one => member is Type or ConstructorInfo && one.IsVirtual) && member is MethodBase called) Add(new[] { called });
                if (member is MethodInfo { IsGenericMethod: true } generic) foreach (var one in generic.GetGenericArguments()) Use(one, _ => true);
            }

            bool Use(Type type, Func<MethodBase, bool> runs)
            {
                foreach (var one in type.GenericTypeArguments) Use(one, _ => true);
                if (type.IsConstructedGenericType) type = type.GetGenericTypeDefinition();
                isFound |= type == kind;
                if (!near.Contains(type.Assembly) || type.DeclaringType?.Name == "TimelineJobs") return false;
                Add(Methods(type).Where(method => runs(method) || method == type.TypeInitializer));
                return true;
            }

            void Add(IEnumerable<MethodBase> methods)
            {
                foreach (var method in methods)
                    if (seen.Add((method.Module, method.MetadataToken))) next.Push(method);
            }
        }

        static IEnumerable<MethodBase> Methods(Type type) => type.GetMembers(DeclaredStatic | BindingFlags.Instance).OfType<MethodBase>();

        static HashSet<Assembly> Users(Assembly library)
        {
            var found = new HashSet<Assembly> { library };
            var names = new HashSet<string> { library.GetName().Name! };
            var others = Libraries.All.Where(one => !one.IsDynamic).Select(one => (one, needs: one.GetReferencedAssemblies())).ToList();
            for (var known = 0; known != found.Count;)
            {
                known = found.Count;
                foreach (var (one, needs) in others)
                    if (needs.Any(name => names.Contains(name.Name!)) && found.Add(one)) names.Add(one.GetName().Name!);
            }
            return found;
        }

        static IEnumerable<Type> Fed(MethodBase method)
            => method.GetCustomAttributes<FeedsAttribute>().Select(one => one.Kind).Concat(method.GetCustomAttributes<PulseAttribute>().Select(one => one.Kind));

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

        static void Tally(long[] counts, Rehearsal play)
        {
            for (var i = 0; i < counts.Length; i++) counts[i] += play.Delivered[i];
        }

        static void ProveEvents(Action<Stage> sample, GoesBackAttribute proof, Type[] events, long[] raised, Rehearsal play,
            uint rate, int copies, int steps, List<string> problems)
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

        static void NoEvents(Rehearsal play, Type[] events, string when, List<string> problems)
        {
            for (var i = 0; i < events.Length; i++)
                if (play.Delivered[i] != 0) problems.Add($"{events[i].GenericTypeArguments[0].Name} raised {when}");
        }

        static void Backward(Action<Stage> sample, GoesBackAttribute proof, List<string> found, Type[] events, string how, uint rate = 60, bool loops = false, int copies = 1, int speed = 16, bool isFirst = false)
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
                else ProveEvents(sample, proof, events, raised, play, rate, copies, steps, problems);
                foreach (var type in proof.Changes.Where(type => !Rehearsal.IsEvent(type)))
                    if (!seen.Any(one => one.Differs(seen[0], type))) problems.Add($"{type.Name} never changed, so nothing was proven");
            }
            Walk(play, seen, events, steps, 0, problems);
            if (speed == 16)
            {
                Walk(play, seen, events, 0, steps, problems);
                Walk(play, seen, events, steps, 0, problems);
            }
            for (var turn = 1; isFirst && turn < steps; turn++)
            {
                Walk(play, seen, events, 0, turn, problems);
                Walk(play, seen, events, turn, 0, problems);
            }
            Report(proof, found, how, problems);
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

        static void Walk(Rehearsal play, List<WorldState> seen, Type[] events, int from, int to, List<string> problems)
        {
            var isForward = to > from;
            for (var at = from; at != to;)
            {
                at += isForward ? 1 : -1;
                play.Step(isForward);
                if (!isForward && events.Length != 0) NoEvents(play, events, $"while playing backward to tick {at}", problems);
                if (play.Look().WhatDiffers(seen[at]) is string difference) problems.Add($"{(isForward ? "forward again" : "back")} from tick {from} to {at}: {difference}");
            }
        }

        static void Rewound(Action<Stage> sample, GoesBackAttribute proof, List<string> found, Type[] events, uint rate = 60, int copies = 1)
        {
            using var play = new Rehearsal(sample, rate, false, copies, events);
            var recorded = proof.Mode == GoesBackMode.Recorded;
            var raised = recorded ? new long[events.Length] : Array.Empty<long>();
            var how = recorded ? $"with recorded rewind at {rate} ticks a second" : "with the rewind buffer";
            var problems = new List<string>();
            if (recorded && !play.PlaysClip(proof.Clip))
            {
                problems.Add($"the sample never plays {proof.Clip.Name}, so nothing was proven");
                Report(proof, found, how, problems);
                return;
            }
            var steps = Math.Max(proof.Ticks, play.End + 3);
            play.Record(steps + 10);
            var seen = Capture(play, raised, steps);
            if (recorded)
            {
                ProveEvents(sample, proof, events, raised, play, rate, copies, steps, problems);
                foreach (var type in proof.Changes.Where(type => !Rehearsal.IsEvent(type)))
                    if (!seen.Any(one => one.Differs(seen[0], type) || seen[0].Differs(one, type)))
                        problems.Add($"{type.Name} never changed, so nothing was proven");
            }
            foreach (var at in Enumerable.Range(0, steps + 1).Reverse().Concat(new[] { steps / 2, 0, steps, 1 }))
            {
                if (!play.GoTo(at)) problems.Add($"the buffer could not go to tick {at}");
                else if (play.Look().WhatDiffers(seen[at]) is string difference) problems.Add($"at tick {at}: {difference}");
                if (events.Length != 0) NoEvents(play, events, $"while seeking to tick {at}", problems);
            }
            foreach (var at in new[] { steps / 2, 0 })
            {
                if (recorded && !play.GoTo(at))
                {
                    problems.Add($"the buffer could not branch from tick {at}");
                    continue;
                }
                if (recorded && events.Length != 0) NoEvents(play, events, $"while seeking to tick {at}", problems);
                play.PlayOnFrom(at);
                if (events.Length != 0) NoEvents(play, events, $"while restoring tick {at}", problems);
                if (recorded && play.Look().WhatDiffers(seen[at]) is string restored)
                    problems.Add($"before replay from tick {at}: {restored}");
                for (var i = at + 1; i <= steps; i++)
                {
                    play.Step();
                    if (play.Look().WhatDiffers(seen[i]) is string difference) problems.Add($"played again from tick {at} to {i}: {difference}");
                }
            }
            Report(proof, found, how, problems);
        }

        static void Report(GoesBackAttribute proof, List<string> found, string how, List<string> problems)
        {
            if (problems.Count == 0) return;
            var more = problems.Count > MostReported ? $"\n  and {problems.Count - MostReported} more" : "";
            found.Add($"{proof.Clip.Name} {how}:\n  {string.Join("\n  ", problems.Take(MostReported))}{more}");
        }
    }
}
