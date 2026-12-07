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
    [InlineData("duration", 3)]
    [InlineData("new pulse", 0)]
    [InlineData("catalog", 3)]
    [InlineData("delta", 3)]
    [InlineData("successor", 3)]
    [InlineData("unrelated", 3)]
    [InlineData("inactive row", 3)]
    [InlineData("identical", 3)]
    [InlineData("payload", 0)]
    [InlineData("binding", 3)]
    [InlineData("recreate", 0)]
    [InlineData("recreate identical", 3)]
    [InlineData("recreate without reload", 3)]
    [InlineData("recreate with smaller reach", 3)]
    [InlineData("recreate with restore", 3)]
    [InlineData("marker", 3)]
    public void ReloadStartsFreshNextHistory(string edit, int rewoundStamina)
    {
        var pulse = edit is "new pulse" or "recreate" ? 0 : edit is "payload" or "binding" ? 5 : 3;
        var before = HandoverLibrary(10, pulse, edit == "payload" ? 1u : 0u, omitSourceKinds: edit == "payload",
            declareDelta: edit == "binding", bind: edit == "binding", marker: edit == "marker");
        using var world = new TimelineWorld(before);
        using var players = new PlaybackTable(1);
        var reach = pulse == 0 || edit == "payload" ? 0ul : 1ul;
        using var store = new KindStore(world, players, ["KindGame.StatChange"], [reach]);
        using var parameters = new ParamTable(1, 1, 1);
        if (edit == "binding")
        {
            parameters.SetLayout(0, parameters.AddLayout([0]));
            parameters.ValuesOf(0)[0] = 3;
            players.Params = parameters.Rows;
        }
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
        Assert.Equal(edit == "binding" ? 3 : reach == 0 ? 0 : pulse, stamina[0].Value);
        Assert.False(players.HistoryOf(0, 0).Empty);

        var after = edit switch
        {
            "duration" => HandoverLibrary(2, 3, 0),
            "new pulse" or "recreate" or "payload" => HandoverLibrary(10, 5, 1),
            "catalog" => HandoverLibrary(10, 3, 0, shiftCatalog: true),
            "delta" or "binding" => HandoverLibrary(10, 5, 0, declareDelta: edit == "binding"),
            "successor" => HandoverLibrary(10, 3, 0, targetDuration: 13),
            "unrelated" => HandoverLibrary(10, 3, 0, witnessDelta: 2),
            _ => before
        };
        var ordinal = store.IndexOf("KindGame.StatChange");
        var recreate = edit.StartsWith("recreate", StringComparison.Ordinal);
        var reload = edit is not ("recreate without reload" or "recreate with smaller reach" or "recreate with restore" or "marker");
        using var image = edit == "recreate with restore" ? new PlaybackImage() : null;
        if (image != null) players.Save(image);
        if (edit == "inactive row") players.SetPlaying(0, false);
        if (recreate) store.Dispose();
        if (reload) world.Reload(after);
        var nextReach = edit == "recreate with smaller reach" ? 0ul : reach;
        using var replacement = recreate ? new KindStore(world, players, ["KindGame.StatChange"], [nextReach]) : null;
        if (image != null)
        {
            players.Restore(image);
            Assert.Equal(2, players.View.SlotOf(0, 0)->Timeline);
            Assert.True(players.HistoryOf(0, 0).Empty);
        }
        if (nextReach != reach) Assert.Equal(-1, replacement!.RowOf(0, ordinal));
        var marker = default(StepMarker);
        if (edit == "marker")
        {
            Assert.True(MarkerTableRegistry.TryResolve(world, 1, 0, sizeof(StepMarker), out _));
            MarkerTableRegistry.Register(world, 1, &marker, sizeof(StepMarker), 0);
            Assert.False(MarkerTableRegistry.TryResolve(world, 1, 0, sizeof(StepMarker), out _));
        }

        Step(false);
        Assert.NotEqual(1, players.View.SlotOf(0, 0)->Timeline);
        Assert.True(players.HistoryOf(0, 0).Empty);
        if (edit == "catalog") Assert.Equal(ordinal + 1, store.IndexOf("KindGame.StatChange"));
        Step(false);
        Assert.False(players.IsPlaying(0, 1));
        for (var i = 0; i < 9; i++) Step(false);
        Assert.Equal(rewoundStamina, stamina[0].Value);
    }

    [Theory]
    [InlineData("layout")]
    [InlineData("binding")]
    [InlineData("restore")]
    [InlineData("queued")]
    public void RebindingDropsOnlyThatRowsHistory(string change)
    {
        using var world = new TimelineWorld(HandoverLibrary(2, 5, 0, declareDelta: true, bind: true));
        using var players = new PlaybackTable(2);
        using var store = new KindStore(world, players);
        using var parameters = new ParamTable(1, 1, 2);
        using var image = new PlaybackImage();
        var layout = parameters.AddLayout([0]);
        parameters.SetLayout(0, layout);
        parameters.ValuesOf(0)[0] = 3;
        players.Params = parameters.Rows;
        var stamina = new Stamina[2];
        var movement = new Movement { Motion = new Motion[2], WalkStat = new WalkStat[2], JumpPower = new JumpPower[2], Stamina = stamina, Heat = new Heat[2] };
        players.Start(0, 1);
        players.Start(1, 1);
        for (var i = 0; i < 3; i++)
        {
            world.Tick(players);
            movement.Run(world, players);
        }
        Assert.Equal(3, stamina[0].Value);
        Assert.Equal(5, stamina[1].Value);
        players.Save(image);

        if (change == "queued")
        {
            world.Tick(players, false);
            movement.Run(world, players, false);
            world.Tick(players, false);
        }
        if (change == "binding") players.Params = default;
        else parameters.SetLayout(0, 0);
        if (change == "restore") players.Restore(image);

        for (var i = 0; i < 3; i++)
        {
            if (i != 0 || change != "queued") world.Tick(players, false);
            movement.Run(world, players, false);
        }
        Assert.Equal(3, stamina[0].Value);
        Assert.Equal(0, stamina[1].Value);
    }

    [Fact]
    public void ARemovedMarkerCannotBeConsumedAfterItsInverseWasQueued()
    {
        using var world = new TimelineWorld(HandoverLibrary(2, 3, 0, marker: true));
        using var players = new PlaybackTable(1);
        using var store = new KindStore(world, players);
        var stamina = new Stamina[1];
        var movement = new Movement { Motion = new Motion[1], WalkStat = new WalkStat[1], JumpPower = new JumpPower[1], Stamina = stamina, Heat = new Heat[1] };
        players.Start(0, 1);
        for (var i = 0; i < 3; i++)
        {
            world.Tick(players);
            movement.Run(world, players);
        }
        world.Tick(players, false);
        movement.Run(world, players, false);
        world.Tick(players, false);
        var kind = store.IndexOf("KindGame.StatChange");
        Assert.True((store.Table(kind)->At(0, 0)->Flags & KindEntryFlags.Inverse) != 0);
        var marker = default(StepMarker);
        MarkerTableRegistry.Register(world, 1, &marker, sizeof(StepMarker), 0);
        movement.Run(world, players, false);
        Assert.Equal(3, stamina[0].Value);
    }

    [Fact]
    public void TickWithTheOldWorldsStoreThrowsBeforeRewinding()
    {
        using var world = new TimelineWorld(HandoverLibrary(2, 3, 0, marker: true));
        using var replacement = new TimelineWorld(HandoverLibrary(2, 3, 0));
        using var players = new PlaybackTable(1);
        using var store = new KindStore(world, players);
        players.Start(0, 1);
        for (var i = 0; i < 3; i++) world.Tick(players);
        Assert.Equal(2, players.View.SlotOf(0, 0)->Timeline);

        var error = Assert.Throws<InvalidOperationException>(() => replacement.Tick(players, false));
        Assert.Contains("Attach a KindStore", error.Message);
        Assert.Equal(2, players.View.SlotOf(0, 0)->Timeline);
        world.Tick(players, false);
        Assert.Equal(1, players.View.SlotOf(0, 0)->Timeline);
    }

    [Fact]
    public void RegisteringUnrelatedMarkersKeepsDamageDisabledOnRewind()
    {
        _players.Start(0, Stomp);
        Step();
        Step();
        Step();
        Assert.Equal(975, _health[0].Value);
        var kind = _store.IndexOf("KindGame.Damage");
        _store.Table(kind)->SetEnabled(_store.RowOf(0, kind), false);

        var marker = default(StepMarker);
        MarkerTableRegistry.Register(_world, Run, &marker, sizeof(StepMarker), 0);
        for (var i = 0; i < 4; i++) Step(false);
        Assert.False(_store.Table(kind)->IsEnabled(_store.RowOf(0, kind)));
        Assert.Equal(975, _health[0].Value);
    }

    [Theory]
    [InlineData(-2)]
    [InlineData(0)]
    public void ReloadDoesNotInvertAnActiveTickZeroPulse(int replacement)
    {
        using var world = new TimelineWorld(HandoverLibrary(10, -1, 0));
        using var players = new PlaybackTable(1);
        using var store = new KindStore(world, players, ["KindGame.StatChange"], [1]);
        var stamina = new Stamina[1];
        var movement = new Movement { Motion = new Motion[1], WalkStat = new WalkStat[1], JumpPower = new JumpPower[1], Stamina = stamina, Heat = new Heat[1] };
        players.Start(0, 1);
        for (var step = 0; step < 2; step++)
        {
            world.Tick(players);
            movement.Run(world, players, true);
        }
        Assert.Equal(-1, stamina[0].Value);
        Assert.Equal(1, players.View.SlotOf(0, 0)->Tick);
        Assert.False(players.HistoryOf(0, 0).Empty);

        world.Reload(HandoverLibrary(10, replacement, 0, witnessDelta: replacement == 0 ? 0 : 1));
        for (var step = 0; step < 2; step++)
        {
            world.Tick(players, false);
            movement.Run(world, players, false);
        }
        Assert.Equal(0, players.View.SlotOf(0, 0)->Tick);
        Assert.True(players.HistoryOf(0, 0).Empty);
        Assert.Equal(-1, stamina[0].Value);
    }

    static byte[] HandoverLibrary(uint duration, int delta, uint pulseAt, uint targetDuration = 12,
        bool shiftCatalog = false, bool omitSourceKinds = false, bool declareDelta = false, bool bind = false, int witnessDelta = 1, bool marker = false)
    {
        var source = new Gen.Tlb.TypedTimeline { Name = "source", Duration = duration, Next = "target" };
        var target = new Gen.Tlb.TypedTimeline { Name = "target", Duration = targetDuration };
        var witness = new Gen.Tlb.TypedTimeline { Name = "witness", Duration = 2 };
        if (delta != 0) source.Tracks.Add(StatPulse(marker ? 0 : delta, pulseAt));
        if (marker) source.Markers.Add(new Gen.Tlb.TypedMarker { Type = typeof(StepMarker), Tick = 0, Data = BitConverter.GetBytes(delta) });
        if (witnessDelta != 0) witness.Tracks.Add(StatPulse(witnessDelta, 0));
        var manifest = Gen.Tlb.LibraryBake.Manifest(["source", "target", "witness"], [], 60);
        var catalog = Gen.Tlb.LibraryBake.Kinds(shiftCatalog ? [typeof(HitTrack).Assembly, EarlierKind()] : [typeof(HitTrack).Assembly]);
        var tlb = Gen.Tlb.LibraryBake.BakeTyped(source, manifest);
        var witnessTlb = Gen.Tlb.LibraryBake.BakeTyped(witness, manifest);
        var settings = LibrarySettings.Default;
        if (declareDelta) settings.Params = [new LibraryParamDecl { Name = "delta", Type = ParamType.Int }];
        return LibraryAssembler.Assemble([
            new LibraryPart { Name = "source", Tlb = tlb, Next = 2,
                Kinds = omitSourceKinds || delta == 0 ? null : Gen.Tlb.LibraryBake.KindPayload("source", tlb, catalog),
                Params = bind ? [new LibraryParam { Name = "delta", ClipStart = pulseAt, Width = 4 }] : null },
            new LibraryPart { Name = "target", Tlb = Gen.Tlb.LibraryBake.BakeTyped(target, manifest) },
            new LibraryPart { Name = "witness", Tlb = witnessTlb, Kinds = witnessDelta == 0 ? null : Gen.Tlb.LibraryBake.KindPayload("witness", witnessTlb, catalog) }
        ], 60, settings);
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
