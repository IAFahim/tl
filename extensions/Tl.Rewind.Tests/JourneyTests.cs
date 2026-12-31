using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Tl.Gen.Tlb;
using Tl.Systems.Tests;
using Xunit;
using Xunit.Abstractions;

namespace Tl.Rewind.Tests;

using PackOp = Tl.Systems.Tests.PackOp;

public sealed class JourneyTests(ITestOutputHelper output)
{
    sealed class Built
    {
        public Assembly Domain = null!;
        public BakeKinds Kinds = null!;
        public Func<Journey, byte[][], JourneyTally, PackFault?> Run = null!, Late = null!;
        public readonly Dictionary<string, byte[]> Baked = new();
    }

    static readonly Lazy<Built> Game = new(Build);

    static Built Build()
    {
        var systems = typeof(PackScript).Assembly;
        var references = EmissionTests.References().ToList();
        foreach (var file in new[] { systems.Location, typeof(RewindBuffer).Assembly.Location, typeof(Journey).Assembly.Location })
            if (!references.Any(r => r.Display == file)) references.Add(MetadataReference.CreateFromFile(file));
        using var reader = new StreamReader(typeof(Journey).Assembly.GetManifestResourceStream("Tl.Rewind.Tests.RewindHost.cs")!);
        var host = reader.ReadToEnd();
        var domain = PackStressTests.Compile("PackGame", references, true);
        var game = PackStressTests.Compile("PackStressHost", references.Append(MetadataReference.CreateFromImage(domain)), false, host);
        var context = new AssemblyLoadContext("PackGame");
        var loaded = context.LoadFromStream(new MemoryStream(domain));
        var stress = context.LoadFromStream(new MemoryStream(game)).GetType("PackStressHost", true)!;
        return new Built
        {
            Domain = loaded, Kinds = LibraryBake.Kinds([loaded]),
            Run = stress.GetMethod("Rewind")!.CreateDelegate<Func<Journey, byte[][], JourneyTally, PackFault?>>(),
            Late = stress.GetMethod("Rollback")!.CreateDelegate<Func<Journey, byte[][], JourneyTally, PackFault?>>(),
        };
    }

    static byte[] Library(PackScript script, int variant)
    {
        var game = Game.Value;
        var key = $"{script.Flavor} {script.Library} {variant} {string.Join(" ", script.Without)}";
        if (game.Baked.TryGetValue(key, out var bytes)) return bytes;
        if (game.Baked.Count > 200) game.Baked.Clear();
        return game.Baked[key] = PackLibrary.Make(script.Flavor, script.Library, variant, script.Without).Bake(game.Domain, game.Kinds);
    }

    static PackFault? Play(Journey journey, JourneyTally tally, bool late = false)
    {
        var script = journey.Script;
        var first = Library(script, 0);
        return (late ? Game.Value.Late : Game.Value.Run)(journey, [first, script.Acts.Any(static a => a.Op == PackOp.Reload && a.A == 1) ? Library(script, 1) : first], tally);
    }

    internal static void Same(Journey journey)
    {
        if (Play(journey, new JourneyTally()) is { } fault) Assert.Fail($"{fault.Where}: {fault.New}\n{fault.Old}");
    }

    static string? Check(Journey journey, JourneyTally tally, double seconds)
    {
        if (Play(journey, tally) is not { } fault) return null;
        var watch = Stopwatch.StartNew();
        var trips = journey.Trips.ToList();
        for (var size = trips.Count / 2; size > 0 && watch.Elapsed.TotalSeconds < seconds / 2; size /= 2)
            for (var i = trips.Count - size; i >= 0; i -= size)
            {
                var fewer = trips.ToList();
                fewer.RemoveRange(i, size);
                if (Play(journey with { Trips = fewer }, new JourneyTally()) is not { } still) continue;
                (trips, fault) = (fewer, still);
                i = Math.Min(i, trips.Count - size + size);
            }
        journey = journey with { Trips = trips };
        if (Play(journey with { MaxBytes = 0 }, new JourneyTally()) != null) journey = journey with { MaxBytes = 0 };
        if (Play(journey with { Keys = false }, new JourneyTally()) != null) journey = journey with { Keys = false };
        var (small, last) = new PackShrinker(script => Play(journey with { Script = script }, new JourneyTally()), seconds).Shrink(journey.Script, fault);
        return $"{(journey with { Script = small }).Print()}\n{small.Print(last, PackLibrary.Make(small.Flavor, small.Library, 0, small.Without))}";
    }

    public static IEnumerable<object[]> Profiles => PackProfile.All.Where(static p => p.Name != "wrap").Select(static p => new object[] { p.Name });

    [Theory]
    [MemberData(nameof(Profiles))]
    public void AWorldThatGoesBackMatchesOneThatNeverDid(string profile)
    {
        var tally = new JourneyTally();
        for (var seed = 0; seed < 6; seed++)
            if (Check(Journey.Make(profile, seed, 0, 0), tally, 20) is { } report) Assert.Fail($"seed {seed} profile {profile}\n{report}");
        output.WriteLine($"{profile}: {tally}");
    }

    [Theory]
    [InlineData("everything", 1000)]
    [InlineData("churn", 1000)]
    [InlineData("chains", 2000)]
    [InlineData("calm", 2000)]
    public void AThousandTicksAndMoreComeBackExactly(string profile, int ticks)
    {
        var tally = new JourneyTally();
        for (var seed = 0; seed < 2; seed++)
            if (Check(Journey.Make(profile, seed, ticks, ticks + 300) with { MaxBytes = 0 }, tally, 20) is { } report) Assert.Fail($"seed {seed} profile {profile}\n{report}");
        output.WriteLine($"{profile}: {tally}");
    }

    [Theory]
    [MemberData(nameof(Profiles))]
    public void ALateInputPlayedAgainFromItsOwnTickMatchesOneThatArrivedOnTime(string profile)
    {
        var tally = new JourneyTally();
        for (var seed = 0; seed < 6; seed++)
        {
            var journey = Journey.Make(profile, seed, 41, 0) with { MaxBytes = 0 };
            if (Play(journey, tally, true) is { } fault) Assert.Fail($"seed {seed} profile {profile}\n{fault.Where}: {fault.New}\n{fault.Old}");
        }
        output.WriteLine($"{profile}: rollbacks {tally.Landings}, ticks played again {tally.Wrong}, farthest back {tally.Farthest}, compared {tally.Looks}, packed {100.0 * tally.Packed / Math.Max(1, tally.Entities):0.0}%");
    }

    [Fact]
    public void AClockThatJumpedWhileTheTableWasSavedAndRestoredIsNotMistakenForAStandingPlayback()
        => Same(new(new PackScript
        {
            Seed = 1, Flavor = "chains", Library = 28, Rows = 1, Slots = 1, Steps = 32,
            Acts =
            [
                new(PackOp.Flip) { Step = 0 }, new(PackOp.Flip) { Step = 1 }, new(PackOp.Start) { Step = 2, A = 3 }, new(PackOp.Reverse) { Step = 2, A = 3, B = 1 },
                new(PackOp.Flip) { Step = 3 }, new(PackOp.Flip) { Step = 4 }, new(PackOp.Reverse) { Step = 6, A = 3 }, new(PackOp.Flip) { Step = 27 }, new(PackOp.Detour) { Step = 31, A = 6 },
            ],
        }, 1, 0, false, []));

    [Fact]
    public void ASlotTheGameWroteItselfAfterTheLastRecordIsKeptWhenTheWorldLooksBack()
        => Same(new(new PackScript
        {
            Seed = 5058, Flavor = "once", Library = 12, Rows = 136, Slots = 1, Steps = 76,
            Acts = [new(PackOp.Start) { Step = 18, Entity = 135, A = 2 }, new(PackOp.Poke) { Step = 75, Entity = 135 }],
        }, 40, 0, false, [new(75, TripKind.Early, 0, 5, 2116805725)]));

    [Fact]
    public void ALoopCountedAgainAfterACutKeepsItsMotionHistory()
        => Same(new(new PackScript
        {
            Flavor = "taps", Library = 10, Rows = 1, Slots = 1, Steps = 38, Soil = 1,
            Acts = [new(PackOp.Start) { Step = 7, A = 9, Key = 1 }, new(PackOp.Detour) { Step = 35, A = 5 }],
        }, 2, 0, false, [new(37, TripKind.EarlyCut, 3, 40, 331245140)]));

    [Fact]
    public void APlaybackSentToItsFirstTickTwiceInARowIsFoundThereAgain()
        => Same(new(new PackScript
        {
            Flavor = "once", Library = 59, Rows = 1, Slots = 2, Steps = 21,
            Acts = [new(PackOp.Start) { Step = 3, A = 7, B = 2 }, new(PackOp.Seek) { Step = 18, A = 7 }, new(PackOp.Seek) { Step = 19, A = 7 }],
        }, 7, 0, false, [new(20, TripKind.Look, 1, 0, 1)]));

    [Theory]
    [InlineData(1)]
    [InlineData(6)]
    public void APlaybackSentToItsFirstTickTwiceBesideOneAtAnotherSpeedIsFoundThereAgain(int beside)
        => Same(new(new PackScript
        {
            Flavor = "once", Library = 59, Rows = 1, Slots = 2, Steps = 21,
            Acts =
            [
                new(PackOp.Start) { Step = 3, A = beside }, new(PackOp.Speed) { Step = 3, A = beside, B = 24 }, new(PackOp.Start) { Step = 3, A = 7, B = 2 },
                new(PackOp.Seek) { Step = 18, A = 7 }, new(PackOp.Seek) { Step = 19, A = 7 },
            ],
        }, 7, 0, false, [new(20, TripKind.Look, 1, 0, 1)]));

    [Fact]
    public void ALongRunIsAskedForWithTheEnvironment()
    {
        if (!double.TryParse(Environment.GetEnvironmentVariable("TL_REWIND_SECONDS"), out var seconds)) return;
        var from = int.TryParse(Environment.GetEnvironmentVariable("TL_REWIND_FROM"), out var start) ? start : 100;
        var only = Environment.GetEnvironmentVariable("TL_REWIND_PROFILE");
        var faults = int.TryParse(Environment.GetEnvironmentVariable("TL_REWIND_FAULTS"), out var most) ? most : 5;
        var profiles = PackProfile.All.Where(p => only is null ? p.Name != "wrap" : p.Name == only).ToList();
        var reports = new List<string>();
        var tally = new JourneyTally();
        _ = Game.Value;
        var watch = Stopwatch.StartNew();
        var played = 0;
        for (var seed = from; reports.Count < faults && watch.Elapsed.TotalSeconds < seconds; seed++)
            foreach (var profile in profiles)
            {
                if (watch.Elapsed.TotalSeconds >= seconds || reports.Count == faults) break;
                played++;
                if (Check(Journey.Make(profile.Name, seed, 0, 0), tally, 15) is { } report) reports.Add($"seed {seed} profile {profile.Name}\n{report}");
            }
        output.WriteLine($"{played} journeys in {watch.Elapsed.TotalSeconds:0} s: {tally}");
        Assert.True(reports.Count == 0, string.Join("\n\n", reports));
    }

    [Fact]
    public void AFirstLapThatPushesOutTheOldestHandoverComesBackExactly()
        => Same(new(new PackScript
        {
            Flavor = "chains", Library = 35, Rows = 1, Slots = 1, Steps = 58, Soil = 1,
            Without = [(0, 2), (0, 1), (0, 0), (0, -1), (1, 2), (1, 1), (1, 0), (1, -1), (2, 3), (2, 2), (2, 1), (2, 0), (2, -1), (3, 1), (3, 0), (3, -1), (4, 2), (4, 1), (4, 0), (4, -1), (5, 2), (5, 1), (5, 0), (5, -1), (6, 1), (6, 0), (6, -1), (7, 3), (7, 2), (7, 1), (7, 0), (7, -1), (8, 0)],
            Acts = [new(PackOp.Start) { Step = 0, A = 9 }],
        }, 200, 0, false, [new(83, TripKind.Early, 0, 1, 339043504)]));

    [Fact]
    public void AReloadBesideAKeyForgetsTheLapsBeforeIt()
        => Same(new(new PackScript
        {
            Flavor = "long", Library = 3, Rows = 1, Slots = 1, Steps = 12, Place = 65536,
            Without = [(0, 0), (0, -1), (1, 0), (1, -1), (2, 1), (2, 0), (2, -1), (3, 0), (3, -1), (4, 1), (4, 0), (4, -1), (5, 0), (5, -1), (6, 1), (6, -1)],
            Acts = [new(PackOp.Start) { Step = 0, A = 5, Key = 1 }, new(PackOp.Reload) { Step = 6, A = 1 }, new(PackOp.Reload) { Step = 11, At = 13 }],
        }, 1, 0, false, []));
}
