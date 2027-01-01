using Tl.Systems.Tests;

namespace Tl.Rewind.Tests;

public enum TripKind : byte { Look, Cut, Wrong, Early, EarlyCut }

public readonly record struct Trip(int At, TripKind Kind, int Back, int Length, int Seed);

public sealed record Journey(PackScript Script, int Ticks, long MaxBytes, bool Keys, IReadOnlyList<Trip> Trips)
{
    public static Journey Make(string profile, int seed, int ticks, int steps)
    {
        var script = PackScript.Make(profile, seed);
#if TL_CHECKED
        script = script.With(reach: 0);
#endif
        if (steps > script.Steps) script = Longer(script, profile, seed, steps);
        var random = new Random(seed * 7919 + profile.Length);
        var keep = ticks != 0 ? ticks : new[] { 1, 2, 7, 40, 200, 5000 }[random.Next(6)];
        var trips = new List<Trip>();
        for (var at = random.Next(1, 9); at < script.Steps; at += random.Next(1, Math.Max(12, script.Steps / 12)))
        {
            var kind = (TripKind)random.Next(5);
            var back = random.Next(4) switch { 0 => random.Next(4), 1 => random.Next(45), 2 => random.Next(keep + 2), _ => random.Next(script.Steps) };
            trips.Add(new(at, kind, back, random.Next(1, random.Next(3) == 0 ? 60 : 12), random.Next()));
        }
        return new(script, keep, random.Next(5) == 0 ? random.Next(1, 40) * 50_000L : 0, random.Next(3) != 0, trips);
    }

    public RewindBuffer Open(PlaybackTable players) => new(players, Ticks, MaxBytes) { KeyCopies = Keys };

    static PackScript Longer(PackScript script, string profile, int seed, int steps)
    {
        var acts = new List<PackAct>();
        for (int at = 0, n = 0; at < steps; at += script.Steps, n++)
        {
            var next = n == 0 ? script : PackScript.Make(profile, seed);
            foreach (var act in next.Acts) if (act.Step + at < steps) acts.Add(act with { Step = act.Step + at });
        }
        return new() { Profile = script.Profile, Seed = script.Seed, Flavor = script.Flavor, Library = script.Library, Rows = script.Rows, Slots = script.Slots, Steps = steps, Workers = script.Workers, Limit = script.Limit, Watch = script.Watch, Reach = script.Reach, Slow = false, Acts = acts };
    }

    public string Print() => $"Ticks = {Ticks}, MaxBytes = {MaxBytes}, Keys = {Keys}, Trips = [{string.Join(", ", Trips.Select(static t => $"new({t.At}, TripKind.{t.Kind}, {t.Back}, {t.Length}, {t.Seed})"))}]";
}

public sealed class JourneyTally
{
    public long Steps, Landings, Looks, Resumes, Wrong, Restarts, Farthest, Packed, Entities, Bytes, Keys, Alone;

    public override string ToString() => $"steps {Steps}, landings {Landings}, returns {Looks}, resumes {Resumes}, wrong ticks undone {Wrong}, restarts {Restarts}, farthest back {Farthest}, packed {100.0 * Packed / Math.Max(1, Entities):0.0}%, most bytes {Bytes}, played on without a kind store {Alone}";
}
