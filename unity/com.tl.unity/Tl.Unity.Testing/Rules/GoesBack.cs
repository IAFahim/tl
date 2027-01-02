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
        const BindingFlags DeclaredStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public static IReadOnlyList<string> Cases(Assembly tests)
            => Samples(tests).Select(NameOf).Distinct().Prepend(EveryClipHasAProof).ToList();

        public static void Prove(Assembly tests, string name, params string[] libraries)
        {
            var found = name == EveryClipHasAProof
                ? Missing(Libraries.Of(tests, libraries), Libraries.WithSamples(tests).SelectMany(Samples))
                : Check(Samples(tests).Single(sample => NameOf(sample) == name));
            if (found.Count > 0) throw new DoesNotGoBackException(string.Join("\n", found));
        }

        public static IReadOnlyList<string> Check(MethodInfo sample)
            => Check((Action<Stage>)Delegate.CreateDelegate(typeof(Action<Stage>), sample), sample.GetCustomAttribute<GoesBackAttribute>() ?? throw new ArgumentException($"{sample.Name} has no [GoesBack]."));

        public static IReadOnlyList<string> Check(Action<Stage> sample, GoesBackAttribute proof)
        {
            if (proof.Mode is not (GoesBackMode.Directional or GoesBackMode.Recorded))
                return new List<string> { $"{proof.Clip.Name}: unknown GoesBack mode {proof.Mode}" };
            var run = new ProofRun(sample, proof);
            if (!run.Recorded)
            {
                run.Backward("", isFirst: true);
                run.Backward(" at 30 ticks a second", rate: 30);
                run.Backward(" in a loop", loops: true);
                run.Backward(" with two at once", copies: 2);
                run.Backward(" at half speed", speed: 8);
                run.Backward(" at 2.5 times the speed", speed: 40);
            }
            run.Rewound();
            if (run.Recorded) run.Rewound(rate: 30, copies: 2);
            return run.Found;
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
            var seen = new HashSet<string>();
            var next = new Stack<MethodBase>();
            var isFound = false;
            foreach (var track in used.SelectMany(one => one.GetTypes()).Where(type => type.GetInterfaces().Any(one => IsPlayed(one) && stage.HasClip(one.GenericTypeArguments[^1]))))
                Add(Methods(track).Where(method => method.Name is "ExecuteActive" or "OnClipStart" or "OnClipEnd" || Fed(method).Any()));
            Add(systems.Where(IsNear).SelectMany(Methods));
            while (!isFound && next.Count > 0)
            {
                var method = next.Pop();
                isFound |= Fed(method).Contains(kind);
                Add(Fed(method).SelectMany(Methods).Where(IsEntry));
                var code = method.GetMethodBody()?.GetILAsByteArray() ?? Array.Empty<byte>();
                for (var at = 1; at + 4 <= code.Length; at++)
                {
                    var isUse = code[at - 1] is 0x28 or 0x6F or 0x73 or 0x7E or 0x8C || at > 1 && code[at - 2] == 0xFE && code[at - 1] is 6 or 7;
                    if (isUse && code[at + 3] is 1 or 2 or 4 or 6 or 10 or 27 or 43)
                        try { Follow(method, code, at); }
                        catch { }
                }
            }
            return isFound;

            void Follow(MethodBase from, byte[] code, int at)
            {
                var member = Read(at);
                if ((member as Type ?? member.DeclaringType) is not { } home) return;
                isFound |= home.Name == kind.Name + "Kind" && member.Name == "Pulses" && home.Namespace == (kind.Namespace ?? "TlUnityGenerated");
                var called = member as MethodBase;
                if (IsNear(home)) Add(new[] { home.TypeInitializer, called });
                else if (called?.IsStatic == false || called?.GetParameters().Length > 0) Create(home.GetGenericArguments().Concat(Given(member)));
                if (member is Type or ConstructorInfo) Create(new[] { home });
                if (!home.IsInterface || at < 7 || code[at - 7] != 0xFE || code[at - 6] != 0x16) return;
                var map = ((Type)Read(at - 5)).GetInterfaceMap(home);
                Add(map.TargetMethods.Where((_, index) => map.InterfaceMethods[index].MetadataToken == member.MetadataToken));

                MemberInfo Read(int token) => from.Module.ResolveMember(BitConverter.ToInt32(code, token), from.DeclaringType!.GetGenericArguments(), Given(from))!;
            }

            bool IsNear(Type type) => near.Contains(type.Assembly.GetName().Name!) && type.DeclaringType?.Name != "TimelineJobs";

            void Create(IEnumerable<Type> types) => Add(types.Where(IsNear).SelectMany(Methods).Where(one => one.IsVirtual));

            void Add(IEnumerable<MethodBase?> methods)
            {
                foreach (var method in methods.OfType<MethodBase>())
                {
                    isFound |= method.DeclaringType == kind && IsEntry(method);
                    if ($"{method.Module} {method.DeclaringType} {method}" is { Length: < 9999 } name && seen.Add(name)) next.Push(method);
                }
            }
        }

        static bool IsEntry(MethodBase method) => method.Name is "Combine" or "Apply" or "Idle";

        static Type[] Given(MemberInfo member) => member is MethodInfo method ? method.GetGenericArguments() : Type.EmptyTypes;

        static IEnumerable<MethodBase> Methods(Type type) => type.GetMembers(DeclaredStatic | BindingFlags.Instance).OfType<MethodBase>();

        static HashSet<string> Users(Assembly library)
        {
            var found = new HashSet<string> { library.GetName().Name! };
            var others = Libraries.All.Where(one => !one.IsDynamic).Select(one => (name: one.GetName().Name!, needs: one.GetReferencedAssemblies())).ToList();
            while (others.Any(one => one.needs.Any(need => found.Contains(need.Name!)) && found.Add(one.name))) { }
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

    }

    sealed class ProofRun
    {
        const int MostReported = 3;
        readonly Action<Stage> sample;
        readonly GoesBackAttribute proof;
        readonly Type[] events;
        readonly List<string> problems = new();
        public readonly List<string> Found = new();
        public readonly bool Recorded;

        public ProofRun(Action<Stage> sample, GoesBackAttribute proof)
            => (this.sample, this.proof, events, Recorded) = (sample, proof, proof.Changes.Where(Rehearsal.IsEvent).Distinct().ToArray(), proof.Mode == GoesBackMode.Recorded);

        static void Tally(long[] counts, Rehearsal play)
        {
            for (var i = 0; i < counts.Length; i++) counts[i] += play.Delivered[i];
        }

        void ProveEvents(long[] raised, Rehearsal play, uint rate, int copies, int steps)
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

        void ProveValues(Rehearsal play, List<WorldState> seen, uint rate, int copies, int insert)
        {
            var named = play.PlaysClip(proof.Clip);
            var changed = proof.Changes.Where(type => !Rehearsal.IsEvent(type)).Distinct().ToList();
            changed.RemoveAll(type => !seen.Any(one => named ? one.AttributionDiffers(seen[0], type)
                : one.Differs(seen[0], type) || Recorded && seen[0].Differs(one, type)) && Fail(type, "never changed"));
            if (named && changed.Count > 0)
            {
                using var omitted = new Rehearsal(sample, rate, false, copies, events, type => type != proof.Clip, preserveSetup: true);
                if (Recorded) omitted.Record(seen.Count + 9);
                for (var at = 0; at < seen.Count && changed.Count > 0; at++)
                {
                    if (at != 0) omitted.Step();
                    var state = omitted.Look();
                    changed.RemoveAll(type => seen[at].AttributionDiffers(state, type) && (at != 0 || Fail(type, "differed before playback without the named clip")));
                }
                foreach (var type in changed) Fail(type, "changed equally without the named clip");
            }
            bool Fail(Type type, string why)
            {
                problems.Insert(insert++, $"{type.Name} {why}, so nothing was proven");
                return true;
            }
        }

        bool Require(bool plays)
        {
            if (!plays) problems.Add($"the sample never plays {proof.Clip.Name}, so nothing was proven");
            return plays;
        }

        void NoEvents(Rehearsal play, string when)
        {
            for (var i = 0; i < events.Length; i++)
                if (play.Delivered[i] != 0) problems.Add($"{events[i].GenericTypeArguments[0].Name} raised {when}");
        }

        public void Backward(string how, uint rate = 60, bool loops = false, int copies = 1, int speed = 16, bool isFirst = false)
        {
            using var play = new Rehearsal(sample, rate, loops, copies, events);
            var steps = loops ? (play.End + 2) * 5 / 2 : Math.Max(proof.Ticks, play.End + 3);
            var (seen, raised) = Capture(play, steps, isFirst, speed);
            if (isFirst && Require(events.Length == 0 ? play.Plays(proof.Clip) : play.PlaysClip(proof.Clip)))
                ProveEvents(raised, play, rate, copies, steps);
            var checkedBeforeWalk = problems.Count;
            Walk(play, seen, steps, 0);
            if (speed == 16)
            {
                Walk(play, seen, 0, steps);
                Walk(play, seen, steps, 0);
            }
            for (var turn = 1; isFirst && turn < steps; turn++)
            {
                Walk(play, seen, 0, turn);
                Walk(play, seen, turn, 0);
            }
            if (isFirst) ProveValues(play, seen, rate, copies, checkedBeforeWalk);
            Report("played backward" + how);
        }

        (List<WorldState>, long[]) Capture(Rehearsal play, int steps, bool count, int speed = 16)
        {
            var raised = count ? new long[events.Length] : Array.Empty<long>();
            var seen = new List<WorldState> { play.Look() };
            for (var i = 0; i < steps; i++)
            {
                play.Step();
                Tally(raised, play);
                seen.Add(play.Look());
                if (i == 0 && speed != 16) play.SetSpeed(speed);
            }
            return (seen, raised);
        }

        void Walk(Rehearsal play, List<WorldState> seen, int from, int to, string? how = null)
        {
            var isForward = to > from;
            for (var at = from; at != to;)
            {
                at += isForward ? 1 : -1;
                play.Step(isForward);
                if (!isForward) NoEvents(play, $"while playing backward to tick {at}");
                if (play.Look().WhatDiffers(seen[at]) is string difference) problems.Add($"{how ?? (isForward ? "forward again" : "back")} from tick {from} to {at}: {difference}");
            }
        }

        public void Rewound(uint rate = 60, int copies = 1)
        {
            using var play = new Rehearsal(sample, rate, false, copies, events);
            var how = Recorded ? $"with recorded rewind at {rate} ticks a second" : "with the rewind buffer";
            if (Recorded && !Require(play.PlaysClip(proof.Clip)))
            {
                Report(how);
                return;
            }
            var steps = Math.Max(proof.Ticks, play.End + 3);
            play.Record(steps + 10);
            var (seen, raised) = Capture(play, steps, Recorded);
            if (Recorded)
            {
                ProveEvents(raised, play, rate, copies, steps);
            }
            var checkedBeforeReplay = problems.Count;
            foreach (var at in Enumerable.Range(0, steps + 1).Reverse().Concat(new[] { steps / 2, 0, steps, 1 }))
            {
                if (!play.GoTo(at)) problems.Add($"the buffer could not go to tick {at}");
                else if (play.Look().WhatDiffers(seen[at]) is string difference) problems.Add($"at tick {at}: {difference}");
                NoEvents(play, $"while seeking to tick {at}");
            }
            foreach (var at in new[] { steps / 2, 0 })
            {
                if (Recorded && !play.GoTo(at))
                {
                    problems.Add($"the buffer could not branch from tick {at}");
                    continue;
                }
                if (Recorded) NoEvents(play, $"while seeking to tick {at}");
                play.PlayOnFrom(at);
                NoEvents(play, $"while restoring tick {at}");
                if (Recorded && play.Look().WhatDiffers(seen[at]) is string restored)
                    problems.Add($"before replay from tick {at}: {restored}");
                Walk(play, seen, at, steps, "played again");
            }
            if (Recorded) ProveValues(play, seen, rate, copies, checkedBeforeReplay);
            Report(how);
        }

        void Report(string how)
        {
            if (problems.Count == 0) return;
            var more = problems.Count > MostReported ? $"\n  and {problems.Count - MostReported} more" : "";
            Found.Add($"{proof.Clip.Name} {how}:\n  {string.Join("\n  ", problems.Take(MostReported))}{more}");
            problems.Clear();
        }
    }
}
