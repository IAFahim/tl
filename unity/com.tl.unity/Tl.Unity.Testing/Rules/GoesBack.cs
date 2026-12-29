using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Tl.Testing
{
    public static class GoesBack
    {
        const string EveryClipHasAProof = "every clip has a proof";
        const int MostReported = 3;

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
            if (proof.Mode == GoesBackMode.Recorded)
            {
                Rewound(sample, proof, found);
                Rewound(sample, proof, found, rate: 30, copies: 2);
                return found;
            }
            if (proof.Mode != GoesBackMode.Directional)
            {
                found.Add($"{proof.Clip.Name}: unknown GoesBack mode {proof.Mode}");
                return found;
            }
            Backward(sample, proof, found, "played backward", isFirst: true);
            Backward(sample, proof, found, "played backward at 30 ticks a second", rate: 30);
            Backward(sample, proof, found, "played backward in a loop", loops: true);
            Backward(sample, proof, found, "played backward with two at once", copies: 2);
            Backward(sample, proof, found, "played backward at half speed", speed: 8);
            Backward(sample, proof, found, "played backward at 2.5 times the speed", speed: 40);
            Rewound(sample, proof, found);
            return found;
        }

        public static IReadOnlyList<MethodInfo> Samples(Assembly tests)
            => tests.GetTypes().SelectMany(type => type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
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
                foreach (var method in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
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

        static void Backward(Action<Stage> sample, GoesBackAttribute proof, List<string> found, string how, uint rate = 60, bool loops = false, int copies = 1, int speed = 16, bool isFirst = false)
        {
            using var play = new Rehearsal(sample, rate, loops, copies);
            var steps = loops ? (play.End + 2) * 5 / 2 : Math.Max(proof.Ticks, play.End + 3);
            var seen = new List<WorldState> { play.Look() };
            for (var i = 0; i < steps; i++)
            {
                play.Step();
                seen.Add(play.Look());
                if (i == 0 && speed != 16) play.SetSpeed(speed);
            }
            var problems = new List<string>();
            if (isFirst)
            {
                if (!play.Plays(proof.Clip)) problems.Add($"the sample never plays {proof.Clip.Name}, so nothing was proven");
                foreach (var type in proof.Changes)
                    if (!seen.Any(one => one.Differs(seen[0], type))) problems.Add($"{type.Name} never changed, so nothing was proven");
            }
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
            Report(proof, found, how, problems);
        }

        static void Walk(Rehearsal play, List<WorldState> seen, int from, int to, List<string> problems)
        {
            var isForward = to > from;
            for (var at = from; at != to;)
            {
                at += isForward ? 1 : -1;
                play.Step(isForward);
                if (play.Look().WhatDiffers(seen[at]) is string difference) problems.Add($"{(isForward ? "forward again" : "back")} from tick {from} to {at}: {difference}");
            }
        }

        static void Rewound(Action<Stage> sample, GoesBackAttribute proof, List<string> found, uint rate = 60, int copies = 1)
        {
            using var play = new Rehearsal(sample, rate, false, copies);
            var recorded = proof.Mode == GoesBackMode.Recorded;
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
            var seen = new List<WorldState> { play.Look() };
            for (var i = 0; i < steps; i++)
            {
                play.Step();
                seen.Add(play.Look());
            }
            if (recorded)
            {
                foreach (var type in proof.Changes)
                    if (!seen.Any(one => one.Differs(seen[0], type) || seen[0].Differs(one, type)))
                        problems.Add($"{type.Name} never changed, so nothing was proven");
            }
            foreach (var at in Enumerable.Range(0, steps + 1).Reverse().Concat(new[] { steps / 2, 0, steps, 1 }))
            {
                if (!play.GoTo(at)) problems.Add($"the buffer could not go to tick {at}");
                else if (play.Look().WhatDiffers(seen[at]) is string difference) problems.Add($"at tick {at}: {difference}");
            }
            foreach (var at in new[] { steps / 2, 0 })
            {
                if (recorded && !play.GoTo(at))
                {
                    problems.Add($"the buffer could not branch from tick {at}");
                    continue;
                }
                play.PlayOnFrom(at);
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
