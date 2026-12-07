using System.Reflection;
using System.Reflection.Emit;
using KindGame;
using Tl;
using Xunit;

namespace Tl.Systems.Tests;

public sealed unsafe class KindRunTests : IDisposable
{
    const ushort Jump = 1, PotionHop = 2, Run = 3, SpeedBoost = 5, Stomp = 6;
    const int N = 4;

    readonly TimelineWorld _world;
    readonly PlaybackTable _players = new(N);
    readonly KindStore _store;
    readonly Motion[] _motion = new Motion[N];
    readonly WalkStat[] _stat = new WalkStat[N];
    readonly JumpPower[] _power = new JumpPower[N];
    readonly Stamina[] _stamina = new Stamina[N];
    readonly Heat[] _heat = new Heat[N];
    readonly Health[] _health = new Health[N];

    static string Path(string name)
    {
        var dir = AppContext.BaseDirectory;
        for (var i = 0; i < 8 && !File.Exists(System.IO.Path.Combine(dir, "tl.slnx")); i++) dir = System.IO.Path.GetDirectoryName(dir)!;
        var file = System.IO.Path.Combine(dir, "tests", "Tl.Systems.Tests", "KindLibrary", name);
        Assert.True(File.Exists(file), $"Kind library golden missing; bake it with: tl library tests/Tl.Systems.Tests/KindLibrary --assembly <Tl.Systems.Tests.dll> --namespace KindGame --ids <scratch>/Timelines.g.cs --kinds <scratch>/Kinds.g.cs ({name}).");
        return file;
    }

    public KindRunTests() : this("game.tlib") { }

    KindRunTests(string library)
    {
        _world = new TimelineWorld(File.ReadAllBytes(Path(library)));
        _store = new KindStore(_world, _players);
        for (var i = 0; i < N; i++)
        {
            _stat[i] = new WalkStat { Value = 1f };
            _power[i] = new JumpPower { Value = 2f };
            _health[i] = new Health { Value = 1000 };
        }
    }

    public void Dispose()
    {
        _players.Dispose();
        _world.Dispose();
    }

    void Step(bool forward = true)
    {
        _world.Tick(_players, forward);
        new Movement { Motion = _motion, WalkStat = _stat, JumpPower = _power, Stamina = _stamina, Heat = _heat }.Run(_world, _players, forward);
        new Vitals { Health = _health }.Run(_world, _players, forward);
    }

    [Fact]
    public void SpeedBoostOverridesTheNormalWalkByPriorityThenRunTakesOver()
    {
        _players.Start(0, Run);
        Step();
        Assert.Equal(2f, _motion[0].X);
        _players.Start(0, SpeedBoost);
        Step();
        Assert.Equal(7f, _motion[0].X);
        for (var s = 2; s <= 20; s++) Step();
        Assert.Equal(102f, _motion[0].X);
        Step();
        Assert.Equal(104f, _motion[0].X);
        Assert.Equal(0, _store.GetStats(_store.IndexOf("KindGame.Locomotion")).MaxLength);
    }

    [Fact]
    public void LiftsAddUpAndStatChangePulsesFromClipsAndMarkersApplyEachOnce()
    {
        _players.Start(0, Jump);
        for (var s = 0; s < 2; s++) Step();
        _players.Start(0, PotionHop);
        for (var s = 2; s <= 5; s++) Step();
        Assert.Equal(44f, _motion[0].Y);
        Assert.Equal(-1, _stamina[0].Value);
        Step();
        Assert.Equal(9, _stamina[0].Value);
        for (var s = 6; s < 14; s++) Step();
        Assert.Equal(84f, _motion[0].Y);
        Assert.Equal(12f, _motion[0].X);
        Assert.Equal(9, _stamina[0].Value);
        Assert.False(_players.IsPlaying(0, Jump));
    }

    [Fact]
    public void AQueuedHitKeepsItsFiringTickUntilVitalsRun()
    {
        _players.Start(0, Stomp);
        Step();
        Step();
        _world.Tick(_players, true);
        Assert.Equal(1000, _health[0].Value);
        _players.Seek(1, Jump, 0);
        _world.Tick(_players, true);

        new Vitals { Health = _health }.Run(_world, _players, true);
        Assert.Equal(975, _health[0].Value);
        Assert.Equal(1000, _health[1].Value);
        Step();
        Assert.Equal(975, _health[0].Value);
    }

    [Fact]
    public void BulletsAndTimelineHitsSumIntoOneHealthWritePerStep()
    {
        var bullets = _store.Pulses<int>("KindGame.Damage");
        _players.Start(0, Stomp);
        Step();
        bullets.To(1, 7);
        Step();
        Assert.Equal(993, _health[1].Value);
        bullets.To(0, 10);
        bullets.To(0, 10);
        Step();
        Assert.Equal(955, _health[0].Value);
        Step();
        Step();
        Assert.Equal(955, _health[0].Value);
        Step();
        Assert.Equal(945, _health[0].Value);
        Assert.Equal(1000, _health[2].Value);
        Assert.Equal(0, _store.DroppedPulses);
    }

    [Fact]
    public void ADisabledKindRowSkipsItsEntriesUntilEnabledAgain()
    {
        _players.Start(0, Run);
        Step();
        var kind = _store.IndexOf("KindGame.Locomotion");
        var row = _store.RowOf(0, kind);
        _store.Table(kind)->SetEnabled(row, false);
        for (var s = 0; s < 3; s++) Step();
        Assert.Equal(2f, _motion[0].X);
        _store.Table(kind)->SetEnabled(row, true);
        Step();
        Assert.Equal(4f, _motion[0].X);
    }

    [Fact]
    public void DisabledGamePulsesDoNotAccumulateOrReplay()
    {
        var kind = _store.IndexOf("KindGame.Damage");
        var table = _store.Table(kind);
        var row = _store.RowOf(0, kind);
        var damage = _store.Pulses<int>("KindGame.Damage");
        damage.To(0, 23);
        _world.Tick(_players);
        table->SetEnabled(row, false);
        for (var i = 0; i < 64; i++)
        {
            damage.To(0, 17);
            Step();
            Assert.Equal(1, table->Length[row]);
        }
        Assert.Equal(1000, _health[0].Value);
        table->SetEnabled(row, true);
        Step();
        Assert.Equal(977, _health[0].Value);
        Assert.Equal(0, table->Length[row]);
        Assert.Equal(0, _store.DroppedPulses);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyAuthoredPulsesAdmittedWhileEnabledCanBeDeferred(bool fast)
    {
        _store.PulseHitsEnabled = fast;
        Step();
        Step();
        var kind = _store.IndexOf("KindGame.Damage");
        var table = _store.Table(kind);
        var row = _store.RowOf(0, kind);
        _players.Start(0, Stomp);
        Step();
        Step();
        _world.Tick(_players);
        Assert.Equal(fast ? 1 : 0, _store.PulseHitsOf(kind)->Count);
        table->SetEnabled(row, false);
        var arrivingRow = _store.RowOf(1, kind);
        table->SetEnabled(arrivingRow, false);
        new Vitals { Health = _health }.Run(_world, _players, true);
        for (var i = 0; i < 12; i++)
        {
            _players.Start(1, Stomp);
            Step();
            Step();
            Step();
            Assert.Equal(1, table->Length[row]);
            Assert.Equal(0, table->Length[arrivingRow]);
        }
        Assert.Equal(1000, _health[0].Value);
        table->SetEnabled(row, true);
        table->SetEnabled(arrivingRow, true);
        Step();
        Assert.Equal(1000, _health[1].Value);
        Assert.Equal(975, _health[0].Value);
        Assert.Equal(0, table->Length[row]);
    }

    [Fact]
    public void ADisabledFastRecipientCannotConsumeTheHitEvenIfEnabledBeforeVitals()
    {
        Step();
        Step();
        _players.Start(0, Stomp);
        _players.Start(1, Stomp);
        Step();
        Step();
        var kind = _store.IndexOf("KindGame.Damage");
        var table = _store.Table(kind);
        var row = _store.RowOf(0, kind);
        table->SetEnabled(row, false);

        _world.Tick(_players);
        Assert.Equal(1, _store.PulseHitsOf(kind)->Count);
        Assert.Equal(1, _store.PulseHitsOf(kind)->Items[0].Entity);
        table->SetEnabled(row, true);
        new Vitals { Health = _health }.Run(_world, _players, true);
        Assert.Equal(1000, _health[0].Value);
        Assert.Equal(975, _health[1].Value);
        Assert.Equal(0, table->Length[row]);
    }

    [Theory]
    [InlineData(3, 2u, 3, 0, false, false, 3)]
    [InlineData(0, 10u, 5, 1, false, false, 0)]
    [InlineData(3, 10u, 3, 0, true, false, 3)]
    [InlineData(3, 10u, 5, 0, false, false, 3)]
    [InlineData(3, 10u, 3, 0, false, true, 0)]
    public void ReloadKeepsNextHistoryOnlyForAnUnchangedPredecessorAndCatalog(
        int pulse, uint duration, int replacementPulse, uint pulseAt, bool shiftCatalog, bool changeTarget, int rewoundStamina)
    {
        using var world = new TimelineWorld(HandoverLibrary(10, pulse, 0, 12, false));
        using var players = new PlaybackTable(1);
        using var store = new KindStore(world, players, ["KindGame.StatChange"], [pulse == 0 ? 0ul : 1ul]);
        var stamina = new Stamina[1];
        void Step(bool forward)
        {
            world.Tick(players, forward);
            var movement = new Movement { Motion = new Motion[1], WalkStat = new WalkStat[1], JumpPower = new JumpPower[1], Stamina = stamina, Heat = new Heat[1] };
            movement.Run(world, players, forward);
        }

        players.Start(0, 1);
        for (var i = 0; i <= 10; i++) Step(true);
        Assert.Equal(2, players.View.SlotOf(0, 0)->Timeline);
        Assert.Equal(0, players.View.SlotOf(0, 0)->Tick);
        Assert.Equal(pulse, stamina[0].Value);
        Assert.False(players.HistoryOf(0, 0).Empty);

        var ordinal = store.IndexOf("KindGame.StatChange");
        world.Reload(HandoverLibrary(duration, replacementPulse, pulseAt, changeTarget ? 13u : 12u, shiftCatalog));
        Step(false);
        Assert.Equal(2, players.View.SlotOf(0, 0)->Timeline);
        Assert.Equal(!changeTarget, players.HistoryOf(0, 0).Empty);
        if (shiftCatalog) Assert.Equal(ordinal + 1, store.IndexOf("KindGame.StatChange"));

        Step(false);
        if (changeTarget)
        {
            Assert.Equal(1, players.View.SlotOf(0, 0)->Timeline);
            Assert.Equal(9, players.View.SlotOf(0, 0)->Tick);
            Assert.Equal(3, stamina[0].Value);
            for (var i = 0; i < 9; i++) Step(false);
            Assert.Equal(0, players.View.SlotOf(0, 0)->Tick);
        }
        else
        {
            for (var i = 0; i < 10; i++) Step(false);
            Assert.False(players.IsPlaying(0, 1));
        }
        Assert.Equal(rewoundStamina, stamina[0].Value);
    }

    static byte[] HandoverLibrary(uint duration, int delta, uint pulseAt, uint targetDuration, bool shiftCatalog)
    {
        var source = new Gen.Tlb.TypedTimeline { Name = "source", Duration = duration, Next = "target" };
        var target = new Gen.Tlb.TypedTimeline { Name = "target", Duration = targetDuration };
        var witness = new Gen.Tlb.TypedTimeline { Name = "witness", Duration = 2 };
        if (delta != 0) source.Tracks.Add(StatPulse(delta, pulseAt));
        witness.Tracks.Add(StatPulse(1, 0));
        var manifest = Gen.Tlb.LibraryBake.Manifest(["source", "target", "witness"], [], 60);
        var catalog = Gen.Tlb.LibraryBake.Kinds(shiftCatalog ? [typeof(HitTrack).Assembly, EarlierKind()] : [typeof(HitTrack).Assembly]);
        var tlb = Gen.Tlb.LibraryBake.BakeTyped(source, manifest);
        var witnessTlb = Gen.Tlb.LibraryBake.BakeTyped(witness, manifest);
        return LibraryAssembler.Assemble([
            new LibraryPart { Name = "source", Tlb = tlb, Next = 2, Kinds = Gen.Tlb.LibraryBake.KindPayload("source", tlb, catalog) },
            new LibraryPart { Name = "target", Tlb = Gen.Tlb.LibraryBake.BakeTyped(target, manifest) },
            new LibraryPart { Name = "witness", Tlb = witnessTlb, Kinds = Gen.Tlb.LibraryBake.KindPayload("witness", witnessTlb, catalog) }
        ], 60, LibrarySettings.Default);
    }

    static Gen.Tlb.TypedTrack StatPulse(int delta, uint tick)
    {
        var track = new Gen.Tlb.TypedTrack { Type = typeof(StatTrack) };
        track.Clips.Add(new Gen.Tlb.TypedClip { Type = typeof(StatClip), Start = tick, End = tick + 1, Data = BitConverter.GetBytes(delta) });
        return track;
    }

    static Assembly EarlierKind()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("EarlierKind"), AssemblyBuilderAccess.Run);
        var kind = assembly.DefineDynamicModule("Kinds").DefineType("Aardvark", TypeAttributes.Public | TypeAttributes.Sealed, typeof(ValueType));
        var attribute = typeof(TimelineKindAttribute);
        kind.SetCustomAttribute(new CustomAttributeBuilder(attribute.GetConstructor(Type.EmptyTypes)!, [],
            [attribute.GetProperty(nameof(TimelineKindAttribute.Mode))!], [KindMode.Each]));
        kind.DefineMethod("Apply", MethodAttributes.Public | MethodAttributes.Static, typeof(void), [typeof(int)]).GetILGenerator().Emit(OpCodes.Ret);
        kind.CreateType();
        return assembly;
    }

    [Fact]
    public void ReloadKeepsTheTickAndReentersSpansWithoutRepeatingStartPulses()
    {
        _players.Start(0, Jump);
        Step();
        Assert.Equal(-1, _stamina[0].Value);
        Assert.Equal(0, _players.View.SlotOf(0, 0)->Tick);
        _world.Reload(File.ReadAllBytes(Path("game.tlib")));
        Step();
        Assert.Equal(0, _players.View.SlotOf(0, 0)->Tick);
        Assert.Equal(-1, _stamina[0].Value);
        Assert.Equal(12f, _motion[0].Y);
        var lift = _store.IndexOf("KindGame.Lift");
        var table = _store.Table(lift);
        var row = _store.RowOf(0, lift);
        Assert.Equal(0, table->Length[row]);
        Assert.Equal(PlaybackFlags.Began | PlaybackFlags.ReenterPending, _players.View.SlotOf(0, 0)->Flags & (PlaybackFlags.Began | PlaybackFlags.ReenterPending));
        Step();
        Assert.Equal(1, _players.View.SlotOf(0, 0)->Tick);
        Assert.Equal(-1, _stamina[0].Value);
    }

    [Fact]
    public void ReloadPreservesAPausedPlaybackWithoutApplyingItsSpans()
    {
        _players.Start(0, Jump);
        Step();
        _players.Pause(0, Jump);
        Step();
        var before = _motion[0].Y;
        _world.Reload(File.ReadAllBytes(Path("game.tlib")));
        Step();
        Assert.Equal(PlaybackFlags.Paused, _players.View.SlotOf(0, 0)->Flags & PlaybackFlags.Paused);
        Assert.Equal(0, _players.View.SlotOf(0, 0)->Tick);
        Assert.Equal(before, _motion[0].Y);
        Assert.Equal(-1, _stamina[0].Value);
        _players.Resume(0, Jump);
        Step();
        Assert.Equal(1, _players.View.SlotOf(0, 0)->Tick);
        Assert.Equal(before + 6f, _motion[0].Y);
    }

    [Fact]
    public void ReloadDropsStoppingSlotsWithoutReenteringThem()
    {
        _players.Start(0, Jump);
        Step();
        _players.Stop(0, Jump);
        _world.ApplyRequests(_players);
        _world.Reload(File.ReadAllBytes(Path("game.tlib")));
        Step();
        Assert.Equal(0, _players.View.SlotOf(0, 0)->Timeline);
        Assert.Equal(6f, _motion[0].Y);
        Assert.Equal(-1, _stamina[0].Value);
    }

    [Fact]
    public void ALibraryBakedAgainstOtherFeedersFailsWithARebakeHint()
    {
        using var stale = new KindRunTests("stale.tlib");
        var ex = Assert.Throws<InvalidOperationException>(() => stale.Step());
        Assert.Contains("rebake", ex.Message);
        Assert.Contains("KindGame.", ex.Message);
    }
}
