using System.Reflection;
using System.Reflection.Emit;
using KindGame;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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

    internal static string Path(string name)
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

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void AnUnratedCapturedHitAndGamePulseSurviveARatedSiblingReload(bool rated, bool reload)
    {
        var vitals = new Vitals { Health = _health };
        vitals.Run(_world, _players);
        _players.Start(0, Stomp);
        _players.Start(1, Stomp);
        for (var i = 0; i < 2; i++)
        {
            _world.Tick(_players);
            vitals.Run(_world, _players);
        }
        if (rated) _players.SetSpeed(1, Stomp, 32);
        _store.Pulses<int>("KindGame.Damage").To(0, 23);
        _world.Tick(_players);

        var kind = _store.IndexOf("KindGame.Damage");
        var row = _store.RowOf(0, kind);
        var hits = _store.PulseHitsOf(kind);
        var table = _store.Table(kind);
        Assert.Equal(0, _store.SamplesOf(0));
        Assert.Equal(rated ? 2 : 0, _store.SamplesOf(1));
        Assert.Equal(rated ? 1 : 2, hits->Count);
        Assert.Equal(0, hits->Items[0].Entity);
        Assert.Equal(1, table->LengthOf(row));
        Assert.Equal(0, table->At(row, 0)->Timeline);

        if (reload) _world.Reload(File.ReadAllBytes(Path("game.tlib")));
        vitals.Run(_world, _players);
        Assert.Equal(952, _health[0].Value);
        Assert.Equal(975, _health[1].Value);
        vitals.Run(_world, _players);
        Assert.Equal(952, _health[0].Value);
        Assert.Equal(975, _health[1].Value);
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
            Assert.Equal(1, table->LengthOf(row));
        }
        Assert.Equal(1000, _health[0].Value);
        table->SetEnabled(row, true);
        Step();
        Assert.Equal(977, _health[0].Value);
        Assert.Equal(0, table->LengthOf(row));
        Assert.Equal(0, _store.DroppedPulses);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReloadKeepsOrCountsOneAdmittedGamePulse(bool removeKind)
    {
        const string name = "KindGame.Damage";
        var kind = _store.IndexOf(name);
        var table = _store.Table(kind);
        var row = _store.RowOf(0, kind);
        var damage = _store.Pulses<int>(name);
        damage.To(0, 23);
        _world.Tick(_players);
        table->SetEnabled(row, false);
        for (var i = 0; i < 64; i++)
        {
            damage.To(0, 17);
            Step();
        }
        Assert.Equal(1, table->LengthOf(row));
        Assert.Equal(1000, _health[0].Value);

        var admitted = table->At(row, 0)->Flags;
        _world.Reload(removeKind ? DamageLibrary([]) : File.ReadAllBytes(Path("game.tlib")));
        Step();
        Assert.Equal(1000, _health[0].Value);
        Assert.Equal(removeKind ? 1 : 0, _store.DroppedPulses);
        if (!removeKind)
        {
            kind = _store.IndexOf(name);
            table = _store.Table(kind);
            row = _store.RowOf(0, kind);
            Assert.False(table->IsEnabled(row));
            Assert.Equal(1, table->LengthOf(row));
            Assert.Equal(admitted, table->At(row, 0)->Flags);
            table->SetEnabled(row, true);
        }
        Step();
        Assert.Equal(removeKind ? 1000 : 977, _health[0].Value);
        Step();
        Assert.Equal(removeKind ? 1000 : 977, _health[0].Value);
        Assert.Equal(removeKind ? 1 : 0, _store.DroppedPulses);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ADisabledPulseOnlyOwnerDropsAuthoredButKeepsAdmittedGameDamage(bool runDisabled)
    {
        _store.PulseHitsEnabled = false;
        var kind = _store.IndexOf("KindGame.Damage");
        var table = _store.Table(kind);
        var row = _store.RowOf(0, kind);
        _players.Start(0, Stomp);
        Step();
        Step();
        _store.Pulses<int>("KindGame.Damage").To(0, 23);
        _world.Tick(_players);
        Assert.Equal(2, table->LengthOf(row));
        table->SetEnabled(row, false);
        var owner = new Vitals { Health = _health };
        if (runDisabled) owner.Run(_world, _players);
        Assert.Equal(1000, _health[0].Value);
        Assert.Equal(runDisabled ? 1 : 2, table->LengthOf(row));
        table->SetEnabled(row, true);
        owner.Run(_world, _players);
        Assert.Equal(runDisabled ? 977 : 952, _health[0].Value);
        owner.Run(_world, _players);
        Assert.Equal(runDisabled ? 977 : 952, _health[0].Value);
        Assert.Equal(0, table->LengthOf(row));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DeferredFastHitsAreDroppedWhenDisabledAtFlush(bool fast)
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
        for (var i = 0; i < 12; i++)
        {
            _players.Start(1, Stomp);
            Step();
            Step();
            Step();
            Assert.Equal(0, table->LengthOf(row));
            Assert.Equal(0, table->LengthOf(arrivingRow));
        }
        Assert.Equal(1000, _health[0].Value);
        table->SetEnabled(row, true);
        table->SetEnabled(arrivingRow, true);
        Step();
        Assert.Equal(1000, _health[1].Value);
        Assert.Equal(1000, _health[0].Value);
        Assert.Equal(0, table->LengthOf(row));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RestorePreservesPendingFastHitsThroughTheNextTick(bool enabled)
    {
        (int Health, float X, int Hits)[] Trace(bool restore, bool recreate)
        {
            string[] names = ["KindGame.Damage", "KindGame.Locomotion"];
            ulong[] reach = [3, 1, 3, 3];
            using var original = new PlaybackTable(N) { KeepHandovers = true };
            using var originalStore = new KindStore(_world, original, names, reach);
            using var image = new PlaybackImage();
            var motion = new Motion[N];
            var stats = new WalkStat[N];
            stats[0].Value = 1;
            var health = new Health[N];
            health[0].Value = 1000;
            void Consume(PlaybackTable players)
            {
                new Movement { Motion = motion, WalkStat = stats }.Run(_world, players);
                new Vitals { Health = health }.Run(_world, players);
            }

            original.Start(0, Run);
            original.Start(0, Stomp);
            for (var i = 0; i < 2; i++)
            {
                _world.Tick(original);
                Consume(original);
            }
            _world.Tick(original);
            var damage = originalStore.IndexOf(names[0]);
            Assert.Equal(1, originalStore.PulseHitsOf(damage)->Count);
            originalStore.Table(damage)->SetEnabled(0, enabled);
            if (restore) original.Save(image);

            using var replacement = recreate ? new PlaybackTable(N) { KeepHandovers = true } : null;
            using var replacementStore = replacement == null ? null : new KindStore(_world, replacement, names, reach);
            if (recreate) originalStore.Dispose();
            var players = replacement ?? original;
            var store = replacementStore ?? originalStore;
            if (restore) players.Restore(image);
            image.Dispose();

            var trace = new (int, float, int)[4];
            for (var i = 0; i < trace.Length; i++)
            {
                if (i == 1) store.Table(damage)->SetEnabled(0, true);
                _world.Tick(players);
                if (i == 0)
                {
                    var table = store.Table(damage);
                    Assert.Equal(enabled ? 1 : 0, table->LengthOf(0));
                    if (enabled)
                    {
                        var firing = table->Provenance(0, 0);
                        Assert.Equal((2, 1, 0, 1), ((int)firing.Tick, (int)firing.Direction, (int)firing.Substep, firing.Batch));
                    }
                }
                Consume(players);
                trace[i] = (health[0].Value, motion[0].X, store.PulseHitsOf(damage)->Count);
            }
            return trace;
        }

        var uninterrupted = Trace(false, false);
        Assert.Equal(enabled
            ? [(975, 6f, 0), (975, 8f, 0), (965, 10f, 0), (965, 12f, 0)]
            : new[] { (1000, 6f, 0), (1000, 8f, 0), (990, 10f, 0), (990, 12f, 0) }, uninterrupted);
        Assert.Equal(uninterrupted, Trace(true, false));
        Assert.Equal(uninterrupted, Trace(true, true));
    }

    [Fact]
    public void AColdRestoreFlushesHitsOnlyForEnabledRows()
    {
        _players.Start(0, Stomp);
        _players.Start(1, Stomp);
        Step();
        Step();
        _world.Tick(_players);
        var damage = _store.IndexOf("KindGame.Damage");
        Assert.Equal(2, _store.PulseHitsOf(damage)->Count);
        _store.Table(damage)->SetEnabled(_store.RowOf(0, damage), false);
        using var image = new PlaybackImage();
        _players.Save(image);

        using var restored = new PlaybackTable(N) { KeepHandovers = true };
        using var store = new KindStore(_world, restored);
        restored.Restore(image);
        Assert.Equal(2, store.PulseHitsOf(damage)->Count);
        _world.Tick(restored);
        Assert.Equal(0, store.PulseHitsOf(damage)->Count);

        var vitals = new Vitals { Health = _health };
        vitals.Run(_world, restored);
        Assert.Equal((1000, 975), (_health[0].Value, _health[1].Value));
        store.Table(damage)->SetEnabled(store.RowOf(0, damage), true);
        vitals.Run(_world, restored);
        Assert.Equal((1000, 975), (_health[0].Value, _health[1].Value));
    }

    readonly struct ConstantPulse(int value) : IKindSpanValues<int>
    {
        public bool Evaluate(int route, LibraryStep* step, LibraryTimeline* timeline, ushort tick, bool backward, out int result)
        {
            result = value;
            return true;
        }

        public void Combine(ref int total, in int next) => total += next;
    }

    static KindPulseValues* PrepareDamage(TimelineWorld world, PlaybackTable players, KindStore store, int value)
    {
        const string name = "KindGame.Damage";
        var kind = store.IndexOf(name);
        store.Join(name, sizeof(int), "KindGame.Hit.Start:1", 0, out var part);
        var eval = new ConstantPulse(value);
        store.PulseValues<int, ConstantPulse>(kind, part, ref eval);
        world.Tick(players);
        return store.PulseValues<int, ConstantPulse>(kind, part, ref eval);
    }

    [Fact]
    public void RestoringAnImageFromBeforePreparationKeepsTheTableAndItsPointers()
    {
        using var image = new PlaybackImage();
        using var warmImage = new PlaybackImage();
        _players.Save(image);
        var values = PrepareDamage(_world, _players, _store, 25);
        Assert.True(values != null && values->Cells > 0);
        var start = values->Start;
        var data = values->Data;
        var cells = values->Cells;
        var first = *(int*)data;
        _players.Save(warmImage);
        Assert.Equal(image.Length, warmImage.Length);

        _players.Restore(image);
        Assert.True(values->Start == start);
        Assert.True(values->Data == data);
        Assert.Equal(cells, values->Cells);
        Assert.Equal(first, *(int*)data);
        var kind = _store.IndexOf("KindGame.Damage");
        Assert.True(_store.PulseValueBytes(kind) > 0);
        _world.Tick(_players);
        var other = new ConstantPulse(10);
        Assert.True(values == _store.PulseValues<int, ConstantPulse>(kind, 0, ref other));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public void CapturedValuesSurviveResaveAndFutureHitsUseTheDestinationEvaluator(bool direct, bool enabled)
    {
        using var fresh = new PlaybackTable(N) { KeepHandovers = true };
        using var destination = new KindStore(_world, fresh);
        using var image = new PlaybackImage();
        using var resaved = new PlaybackImage();
        var kind = _store.IndexOf("KindGame.Damage");
        Assert.True(PrepareDamage(_world, _players, _store, 25) != null);
        var destinationValues = PrepareDamage(_world, fresh, destination, 10);
        Assert.True(destinationValues != null);
        _players.Start(0, Stomp);
        for (var i = 0; i < 3; i++) _world.Tick(_players);
        Assert.Equal(1, _store.PulseHitsOf(kind)->Count);
        _players.Save(image);
        fresh.Restore(image);
        fresh.Save(resaved);
        Assert.Equal(image.Length, resaved.Length);
        fresh.Restore(resaved);
        destination.Table(kind)->SetEnabled(0, enabled);

        if (!direct) _world.Tick(fresh);
        new Vitals { Health = _health }.Run(_world, fresh);
        Assert.Equal(enabled ? 975 : 1000, _health[0].Value);
        Assert.Equal(0, destination.PulseHitsOf(kind)->Count);
        destination.Table(kind)->SetEnabled(0, true);
        new Vitals { Health = _health }.Run(_world, fresh);
        Assert.Equal(enabled ? 975 : 1000, _health[0].Value);

        fresh.Reset(0);
        fresh.Start(0, Stomp);
        for (var i = 0; i < 3; i++)
        {
            _world.Tick(fresh);
            new Vitals { Health = _health }.Run(_world, fresh);
        }
        var other = new ConstantPulse(100);
        Assert.True(destinationValues == destination.PulseValues<int, ConstantPulse>(kind, 0, ref other));
        Assert.Equal(enabled ? 965 : 990, _health[0].Value);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(64)]
    public void DispatchPairsWithPendingHitsBeforeAndAfterSameStoreRestore(int entities)
    {
        using var players = new PlaybackTable(entities) { KeepHandovers = true };
        using var store = new KindStore(_world, players);
        using var image = new PlaybackImage();
        var evaluator = PrepareDamage(_world, players, store, 25);
        var kind = store.IndexOf("KindGame.Damage");
        for (var entity = 0; entity < entities; entity++) players.Start(entity, Stomp);
        for (var tick = 0; tick < 3; tick++) _world.Tick(players);

        var eval = new ConstantPulse(25);
        int[] Delivered()
        {
            var hits = store.PulseHitsOf(kind);
            Assert.Equal(entities, hits->Count);
            var values = store.DispatchPulseValues<int, ConstantPulse>(kind, 0, ref eval);
            Assert.True(values != null);
            var delivered = new int[entities];
            for (var i = 0; i < hits->Count; i++)
            {
                var hit = hits->Items[i];
                Assert.InRange(hit.Cell, 0, values->Cells - 1);
                for (var value = values->Start[hit.Cell]; value < values->Start[hit.Cell + 1]; value++)
                    delivered[hit.Entity] += ((int*)values->Data)[value];
            }
            return delivered;
        }

        Assert.True(evaluator != null && evaluator->Cells < 64);
        var before = Delivered();
        Assert.All(before, value => Assert.Equal(25, value));
        players.Save(image);
        players.Restore(image);
        Assert.Equal(before, Delivered());
        Assert.True(store.PulseValues<int, ConstantPulse>(kind, 0, ref eval) == null);
        store.ClearPulseHits(kind, entities);
        Assert.True(store.PulseValues<int, ConstantPulse>(kind, 0, ref eval) == evaluator);
    }

    [Fact]
    public void ASecondRestoreKeepsTheEvaluatorTableWhileCapturesArePending()
    {
        using var target = new PlaybackTable(N) { KeepHandovers = true };
        using var destination = new KindStore(_world, target);
        using var small = new PlaybackImage();
        using var large = new PlaybackImage();
        Assert.True(PrepareDamage(_world, _players, _store, 25) != null);
        var retained = PrepareDamage(_world, target, destination, 10);
        var kind = _store.IndexOf("KindGame.Damage");

        void SaveHits(PlaybackImage image, int count)
        {
            for (var i = 0; i < count; i++)
            {
                _players.Reset(i);
                _players.Start(i, Stomp);
            }
            for (var i = 0; i < 3; i++) _world.Tick(_players);
            Assert.Equal(count, _store.PulseHitsOf(kind)->Count);
            _players.Save(image);
        }

        SaveHits(small, 1);
        SaveHits(large, N);
        target.Restore(small);
        var eval = new ConstantPulse(100);
        Assert.True(retained != null);
        Assert.True(destination.PulseValues<int, ConstantPulse>(kind, 0, ref eval) == null);
        var starts = retained->Start;
        var values = retained->Data;
        var capture = destination.DispatchPulseValues<int, ConstantPulse>(kind, 0, ref eval);
        Assert.True(capture != null && capture != retained);
        Assert.True(destination.DispatchPulseValues<int, ConstantPulse>(kind, 1, ref eval) == null);
        target.Restore(large);

        Assert.True(destination.PulseValues<int, ConstantPulse>(kind, 0, ref eval) == null);
        Assert.True(starts == retained->Start && values == retained->Data);
        Assert.All(new ReadOnlySpan<int>(values, starts[retained->Cells]).ToArray().Where(value => value != 0), value => Assert.Equal(10, value));
        new Vitals { Health = _health }.Run(_world, target);
        Assert.All(_health, health => Assert.Equal(975, health.Value));
        Assert.True(retained == destination.PulseValues<int, ConstantPulse>(kind, 0, ref eval));
    }

    static byte[] DamageLibrary(int[] amounts, params Assembly[] assemblies)
    {
        var stomp = new Gen.Tlb.TypedTimeline { Name = "stomp", Duration = 5 };
        foreach (var amount in amounts)
        {
            var track = new Gen.Tlb.TypedTrack { Type = typeof(HitTrack), Data = BitConverter.GetBytes(1f) };
            track.Clips.Add(new Gen.Tlb.TypedClip { Type = typeof(HitClip), Start = 2, End = 3, Data = BitConverter.GetBytes(amount) });
            stomp.Tracks.Add(track);
        }
        var manifest = Gen.Tlb.LibraryBake.Manifest(["stomp"], [], 60);
        var tlb = Gen.Tlb.LibraryBake.BakeTyped(stomp, manifest);
        var kinds = assemblies.Length == 0 ? null : Gen.Tlb.LibraryBake.KindPayload("stomp", tlb, Gen.Tlb.LibraryBake.Kinds(assemblies));
        return LibraryAssembler.Assemble([new LibraryPart { Name = "stomp", Tlb = tlb, Kinds = kinds }], 60, LibrarySettings.Default);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ReloadKeepsAdmittedHitsWithTheirFiringValue(bool tickBeforeDelivery, bool disabled)
    {
        var before = DamageLibrary([25], typeof(HitTrack).Assembly);
        int[] Trace(byte[]? after, bool removesDamage = false)
        {
            using var world = new TimelineWorld(before);
            using var players = new PlaybackTable(2) { KeepHandovers = true };
            using var store = new KindStore(world, players);
            var health = new[] { new Health { Value = 1000 }, new Health { Value = 1000 } };
            const int entity = 1;
            const string damage = "KindGame.Damage";
            void Step()
            {
                world.Tick(players);
                new Vitals { Health = health }.Run(world, players);
            }

            Step();
            players.Start(entity, 1);
            Step();
            Step();
            world.Tick(players);
            var kind = store.IndexOf(damage);
            Assert.Equal(entity, store.PulseHitsOf(kind)->Items[0].Entity);
            Assert.Equal(1, store.PulseHitsOf(kind)->Count);
            store.Table(kind)->SetEnabled(entity, !disabled);

            if (removesDamage) store.Pulses<int>(damage).To(entity, 10);
            if (after != null) world.Reload(after);
            if (tickBeforeDelivery)
            {
                world.Tick(players);
                kind = store.IndexOf(damage);
                if (kind >= 0 && !disabled)
                {
                    var table = store.Table(kind);
                    Assert.Equal(1, table->LengthOf(entity));
                    var firing = table->Provenance(entity, 0);
                    Assert.Equal(((ushort)1, (ushort)2, (sbyte)1, 1), (table->At(entity, 0)->Timeline, firing.Tick, firing.Direction, firing.Batch));
                }
            }
            new Vitals { Health = health }.Run(world, players);
            var first = health[entity].Value;
            kind = store.IndexOf(damage);
            Assert.Equal(removesDamage ? 2 : 0, store.DroppedPulses);
            if (kind >= 0) store.Table(kind)->SetEnabled(entity, true);
            new Vitals { Health = health }.Run(world, players);
            Assert.Equal(first, health[entity].Value);
            Assert.Equal(1000, health[0].Value);

            players.Reset(entity);
            players.Start(entity, 1);
            Step();
            Step();
            Step();
            return [first, health[entity].Value];
        }

        var delivered = disabled ? 1000 : 975;
        var uninterrupted = Trace(null);
        Assert.Equal([delivered, delivered - 25], uninterrupted);
        Assert.Equal(uninterrupted, Trace(before));
        Assert.Equal([delivered, delivered - 50], Trace(DamageLibrary([50], typeof(HitTrack).Assembly)));
        Assert.Equal([1000, 1000], Trace(DamageLibrary([]), removesDamage: true));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReloadDeliversTheCapturedValueWhenAForeignFeederJoinsFirst(bool tickBeforeDelivery)
    {
        var foreign = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("ForeignDamage"), AssemblyBuilderAccess.Run);
        var track = foreign.DefineDynamicModule("Tracks").DefineType("ForeignHit", TypeAttributes.Public | TypeAttributes.Sealed, typeof(ValueType));
        track.AddInterfaceImplementation(typeof(ITrack<HitTrack, HitClip>));
        var start = track.DefineMethod("Start", MethodAttributes.Public | MethodAttributes.Static, typeof(int), [typeof(Frame<HitTrack, HitClip>).MakeByRefType()]);
        start.SetCustomAttribute(new CustomAttributeBuilder(typeof(PulseAttribute).GetConstructor([typeof(Type)])!, [typeof(Damage)],
            [typeof(PulseAttribute).GetProperty(nameof(PulseAttribute.On))!], [ClipEvent.Start]));
        var il = start.GetILGenerator();
        il.Emit(OpCodes.Ldc_I4_0);
        il.Emit(OpCodes.Ret);
        track.CreateType();

        using var world = new TimelineWorld(DamageLibrary([25], typeof(HitTrack).Assembly));
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var store = new KindStore(world, players);
        var health = new[] { new Health { Value = 1000 } };
        var vitals = new Vitals { Health = health };
        vitals.Run(world, players);
        players.Start(0, 1);
        for (var tick = 0; tick < 3; tick++) world.Tick(players);
        const string damage = "KindGame.Damage";
        Assert.Equal(1, store.PulseHitsOf(store.IndexOf(damage))->Count);

        world.Reload(DamageLibrary([50], typeof(HitTrack).Assembly, foreign));
        if (tickBeforeDelivery) world.Tick(players);
        store.Sync(world);
        store.Join(damage, sizeof(int), "ForeignHit.Start:1", 1, out var foreignPart);
        Assert.Equal(0, foreignPart);
        var eval = new ConstantPulse(0);
        var foreignReceivedCapture = store.DispatchPulseValues<int, ConstantPulse>(store.IndexOf(damage), foreignPart, ref eval) != null;
        vitals.Run(world, players);
        Assert.Equal(975, health[0].Value);
        Assert.False(foreignReceivedCapture);
        Assert.Equal(0, store.DroppedPulses);
        Assert.Equal(0, store.PulseHitsOf(store.IndexOf(damage))->Count);
        vitals.Run(world, players);
        Assert.Equal(975, health[0].Value);
    }

    [Theory]
    [InlineData(3, false)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    [InlineData(4, true)]
    public void ReloadKeepsTheFiringValueInTheHitBufferAndInTheKindTable(int ticks, bool reload)
    {
        using var world = new TimelineWorld(DamageLibrary([25], typeof(HitTrack).Assembly));
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var store = new KindStore(world, players);
        var health = new[] { new Health { Value = 1000 } };
        var vitals = new Vitals { Health = health };
        vitals.Run(world, players);
        players.Start(0, 1);
        for (var tick = 0; tick < ticks; tick++) world.Tick(players);

        var kind = store.IndexOf("KindGame.Damage");
        var table = store.Table(kind);
        Assert.Equal(ticks == 3 ? 1 : 0, store.PulseHitsOf(kind)->Count);
        Assert.Equal(ticks == 4 ? 1 : 0, table->LengthOf(0));
        if (ticks == 4) Assert.True((table->At(0, 0)->Flags & KindEntryFlags.Ready) != 0);
        if (reload) world.Reload(DamageLibrary([50], typeof(HitTrack).Assembly));

        vitals.Run(world, players);
        Assert.Equal(975, health[0].Value);
        Assert.Equal(0, store.DroppedPulses);
        vitals.Run(world, players);
        Assert.Equal(975, health[0].Value);
    }

    static byte[] HitLibrary((string Name, int[] Amounts)[] timelines, params Assembly[] assemblies)
    {
        var manifest = Gen.Tlb.LibraryBake.Manifest(timelines.Select(static t => t.Name).ToList(), [], 60);
        var kinds = Gen.Tlb.LibraryBake.Kinds(assemblies);
        var parts = new List<LibraryPart>();
        foreach (var (name, amounts) in timelines)
        {
            var timeline = new Gen.Tlb.TypedTimeline { Name = name, Duration = 5 };
            foreach (var amount in amounts)
            {
                var track = new Gen.Tlb.TypedTrack { Type = typeof(HitTrack), Data = BitConverter.GetBytes(1f) };
                track.Clips.Add(new Gen.Tlb.TypedClip { Type = typeof(HitClip), Start = 2, End = 3, Data = BitConverter.GetBytes(amount) });
                timeline.Tracks.Add(track);
            }
            var tlb = Gen.Tlb.LibraryBake.BakeTyped(timeline, manifest);
            parts.Add(new LibraryPart { Name = name, Tlb = tlb, Kinds = Gen.Tlb.LibraryBake.KindPayload(name, tlb, kinds) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    static readonly Lazy<(Assembly Probe, MethodInfo Run)> ForeignDamageFeeder = new(static () =>
    {
        const string probe = """
            using KindGame;
            using Tl;
            namespace ForeignProbe;
            public struct ForeignHit : ITrack<HitTrack, HitClip>
            {
                [Pulse(typeof(Damage), On = ClipEvent.Start)]
                public static int Start(in Frame<HitTrack, HitClip> frame) => 0;
            }
            public static class ForeignFeeder
            {
                public static void Run(TimelineWorld world, PlaybackTable players) => new Tl.Generated.TlAuto_ForeignDamageProbe().Run(world, players);
            }
            """;
        var references = EmissionTests.References().Append(MetadataReference.CreateFromFile(typeof(HitTrack).Assembly.Location));
        var image = TestDomain.Compile("ForeignDamageProbe", probe, references, "ForeignDamageProbe", out _, out _);
        var assembly = Assembly.Load(image);
        return (assembly, assembly.GetType("ForeignProbe.ForeignFeeder", true)!.GetMethod("Run")!);
    });

    [Theory]
    [InlineData(3, false)]
    [InlineData(4, false)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    public void AGeneratedForeignFeederLeavesACarriedHitToItsOwner(int ticks, bool timelineRemoved)
    {
        var (probe, foreignFeeder) = ForeignDamageFeeder.Value;
        var stomp = timelineRemoved ? (ushort)2 : (ushort)1;
        using var world = new TimelineWorld(timelineRemoved
            ? HitLibrary([("idle", []), ("stomp", [25])], typeof(HitTrack).Assembly)
            : DamageLibrary([25], typeof(HitTrack).Assembly));
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var store = new KindStore(world, players);
        var health = new[] { new Health { Value = 1000 } };
        var vitals = new Vitals { Health = health };
        vitals.Run(world, players);
        players.Start(0, stomp);
        for (var tick = 0; tick < ticks; tick++) world.Tick(players);
        if (timelineRemoved)
        {
            players.Stop(0, stomp);
            world.ApplyRequests(players);
        }

        world.Reload(timelineRemoved
            ? HitLibrary([("idle", [50])], typeof(HitTrack).Assembly, probe)
            : DamageLibrary([50], typeof(HitTrack).Assembly, probe));
        world.Tick(players);
        var table = store.Table(store.IndexOf("KindGame.Damage"));
        Assert.Equal(1, table->LengthOf(0));
        Assert.Equal(stomp, table->At(0, 0)->Timeline);
        foreignFeeder.Invoke(null, [world, players]);
        vitals.Run(world, players);
        Assert.Equal(975, health[0].Value);
        Assert.Equal(0, store.DroppedPulses);
        vitals.Run(world, players);
        Assert.Equal(975, health[0].Value);
    }

    [Theory]
    [InlineData(3, false)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    [InlineData(4, true)]
    public void SeekClearsAnAdmittedHitWhetherOrNotTheLibraryWasReloaded(int ticks, bool reload)
    {
        using var world = new TimelineWorld(DamageLibrary([25], typeof(HitTrack).Assembly));
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var store = new KindStore(world, players);
        var health = new[] { new Health { Value = 1000 } };
        var vitals = new Vitals { Health = health };
        vitals.Run(world, players);
        players.Start(0, 1);
        for (var tick = 0; tick < ticks; tick++) world.Tick(players);
        if (reload) world.Reload(DamageLibrary([50], typeof(HitTrack).Assembly));

        players.Seek(0, 1, 0);
        world.Tick(players);
        vitals.Run(world, players);
        Assert.Equal(1000, health[0].Value);
        Assert.Equal(0, store.DroppedPulses);
        for (var tick = 0; tick < 2; tick++) world.Tick(players);
        vitals.Run(world, players);
        Assert.Equal(reload ? 950 : 975, health[0].Value);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReloadCountsEveryPulseFromAnIncompatibleHit(bool flush)
    {
        using var world = new TimelineWorld(DamageLibrary([25, 50], typeof(HitTrack).Assembly));
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var store = new KindStore(world, players);
        var values = PrepareDamage(world, players, store, 25);
        players.Start(0, 1);
        for (var tick = 0; tick < 3; tick++) world.Tick(players);
        var hits = store.PulseHitsOf(store.IndexOf("KindGame.Damage"));
        Assert.Equal(1, hits->Count);
        var cell = hits->Items[0].Cell;
        Assert.Equal(2, values->Start[cell + 1] - values->Start[cell]);
        if (flush) world.Tick(players);

        world.Reload(DamageLibrary([]));
        world.Tick(players);
        Assert.Equal(2, store.DroppedPulses);
    }

    [Fact]
    public void ReloadDropsQueuedPulsesWhenTheKindOnlyAcceptsSpans()
    {
        const string damage = "KindGame.Damage";
        using var world = new TimelineWorld(DamageLibrary([25], typeof(HitTrack).Assembly));
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var store = new KindStore(world, players);
        var pulses = store.Pulses<int>(damage);
        pulses.To(0, 25);
        pulses.To(0, 50);

        const string spans = """
            extern alias Game;
            using Tl;
            using HitClip = Game::KindGame.HitClip;
            using HitTrack = Game::KindGame.HitTrack;
            namespace KindGame;
            [TlKind(Accepts = KindEntries.Spans, Mode = KindMode.Each)]
            public struct Damage
            {
                public static void Apply(in int damage) { }
            }
            public struct SpanDamage : ITrack<HitTrack, HitClip>
            {
                [Feeds(typeof(Damage))]
                public static int Evaluate(in Frame<HitTrack, HitClip> frame) => frame.Clip.Amount;
            }
            """;
        var game = MetadataReference.CreateFromFile(typeof(HitTrack).Assembly.Location, MetadataReferenceProperties.Assembly.WithAliases(["Game"]));
        var compilation = CSharpCompilation.Create("SpanDamage", [CSharpSyntaxTree.ParseText(spans)], EmissionTests.References().Append(game),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var assembly = new MemoryStream();
        var result = compilation.Emit(assembly);
        Assert.True(result.Success, string.Join("\n", result.Diagnostics));

        world.Reload(DamageLibrary([25], Assembly.Load(assembly.ToArray())));
        store.Sync(world);
        var kind = store.IndexOf(damage);
        Assert.True(kind >= 0);
        Assert.Throws<ArgumentException>(() => store.Pulses<int>(damage));
        Assert.Equal(2, store.DroppedPulses);
        world.Tick(players);
        Assert.Equal(0, store.Table(kind)->LengthOf(0));
        Assert.Equal(2, store.DroppedPulses);
    }

    [Fact]
    public void AShortDispatchKeepsCapturedValuesAndProvenanceForLaterRows()
    {
        using var firstImage = new PlaybackImage();
        using var secondImage = new PlaybackImage();
        using var fresh = new PlaybackTable(N) { KeepHandovers = true };
        using var destination = new KindStore(_world, fresh);
        Assert.True(PrepareDamage(_world, _players, _store, 25) != null);
        _players.Start(0, Stomp);
        _players.Start(1, Stomp);
        for (var i = 0; i < 3; i++) _world.Tick(_players);
        var kind = _store.IndexOf("KindGame.Damage");
        Assert.Equal(2, _store.PulseHitsOf(kind)->Count);
        _players.Save(firstImage);
        _players.Restore(firstImage);

        new Vitals { Health = _health.AsSpan(0, 1) }.Run(_world, _players);
        Assert.Equal(975, _health[0].Value);
        Assert.Equal(1000, _health[1].Value);
        Assert.Equal(1, _store.PulseHitsOf(kind)->Count);
        _players.Save(secondImage);
        fresh.Restore(secondImage);

        _world.Tick(fresh);
        var firing = destination.Table(kind)->Provenance(1, 0);
        Assert.Equal((2, 1, 1), ((int)firing.Tick, (int)firing.Direction, firing.Batch));
        new Vitals { Health = _health }.Run(_world, fresh);
        Assert.Equal(975, _health[0].Value);
        Assert.Equal(975, _health[1].Value);
        Assert.Equal(0, destination.PulseHitsOf(kind)->Count);
    }

    [Fact]
    public void AFailedRestoreAfterReadingPendingHitMetadataKeepsTheDestination()
    {
        using var target = new PlaybackTable(N) { KeepHandovers = true };
        using var destination = new KindStore(_world, target);
        using var image = new PlaybackImage();
        Assert.True(PrepareDamage(_world, _players, _store, 25) != null);
        _players.Start(0, Stomp);
        for (var i = 0; i < 3; i++) _world.Tick(_players);
        _players.Save(image);

        Assert.True(PrepareDamage(_world, target, destination, 10) != null);
        target.Start(1, Stomp);
        for (var i = 0; i < 3; i++) _world.Tick(target);
        var kind = destination.IndexOf("KindGame.Damage");
        var hits = destination.PulseHitsOf(kind);
        Assert.Equal(1, hits->Count);
        var capturedBefore = hits->Items[0];
        var slotBefore = *target.View.SlotOf(1, 0);
        typeof(PlaybackImage).GetProperty(nameof(PlaybackImage.Length))!.SetValue(image, image.Length - 1);

        Assert.Throws<InvalidOperationException>(() => target.Restore(image));
        Assert.Equal(1, hits->Count);
        Assert.Equal(capturedBefore, hits->Items[0]);
        Assert.Equal(slotBefore, *target.View.SlotOf(1, 0));
        new Vitals { Health = _health }.Run(_world, target);
        Assert.Equal(1000, _health[0].Value);
        Assert.Equal(990, _health[1].Value);
    }

    [Fact]
    public void AHitDisabledAtDispatchDoesNotReplayAfterReenable()
    {
        Step();
        Step();
        _players.Start(0, Stomp);
        Step();
        Step();
        _world.Tick(_players);
        var kind = _store.IndexOf("KindGame.Damage");
        var table = _store.Table(kind);
        var row = _store.RowOf(0, kind);
        Assert.Equal(1, _store.PulseHitsOf(kind)->Count);

        table->SetEnabled(row, false);
        new Vitals { Health = _health }.Run(_world, _players, true);
        Assert.Equal(1000, _health[0].Value);
        table->SetEnabled(row, true);
        Step();
        Assert.Equal(1000, _health[0].Value);

        _players.Start(0, Stomp, 2);
        Step();
        Assert.Equal(975, _health[0].Value);
    }

    [Fact]
    public void AShortDispatchDropsItsDisabledHitAndKeepsTheRest()
    {
        Step();
        Step();
        _players.Start(0, Stomp);
        _players.Start(1, Stomp);
        Step();
        Step();
        _world.Tick(_players);
        var kind = _store.IndexOf("KindGame.Damage");
        var table = _store.Table(kind);
        var row = _store.RowOf(0, kind);
        Assert.Equal(2, _store.PulseHitsOf(kind)->Count);

        table->SetEnabled(row, false);
        new Vitals { Health = _health.AsSpan(0, 1) }.Run(_world, _players, true);
        Assert.Equal(1000, _health[0].Value);
        Assert.Equal(1000, _health[1].Value);
        Assert.Equal(1, _store.PulseHitsOf(kind)->Count);

        table->SetEnabled(row, true);
        new Vitals { Health = _health }.Run(_world, _players, true);
        Assert.Equal(1000, _health[0].Value);
        Assert.Equal(975, _health[1].Value);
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
        Assert.Equal(0, table->LengthOf(row));
    }

    [Theory]
    [InlineData(false, false, 975)]
    [InlineData(true, false, 975)]
    [InlineData(false, true, 1000)]
    [InlineData(true, true, 1000)]
    public void AnAdmittedHitUsesFiringValueOnlyIfEnabledAtFlush(bool pause, bool disable, int health)
    {
        var stomp = new Gen.Tlb.TypedTimeline { Name = "stomp", Duration = 5 };
        var track = new Gen.Tlb.TypedTrack { Type = typeof(HitTrack), Data = BitConverter.GetBytes(1f) };
        track.Clips.Add(new Gen.Tlb.TypedClip { Type = typeof(HitClip), Start = 2, End = 3, Data = BitConverter.GetBytes(25) });
        stomp.Tracks.Add(track);
        var manifest = Gen.Tlb.LibraryBake.Manifest(["stomp"], [], 60);
        var tlb = Gen.Tlb.LibraryBake.BakeTyped(stomp, manifest);
        var catalog = Gen.Tlb.LibraryBake.Kinds([typeof(HitTrack).Assembly]);
        var settings = LibrarySettings.Default;
        settings.Params = [new LibraryParamDecl { Name = "damage", Type = ParamType.Int }];
        var library = LibraryAssembler.Assemble([
            new LibraryPart { Name = "stomp", Tlb = tlb, Kinds = Gen.Tlb.LibraryBake.KindPayload("stomp", tlb, catalog),
                Params = [new LibraryParam { Name = "damage", ClipStart = 2, Width = 4 }] }
        ], 60, settings);
        using var world = new TimelineWorld(library);
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var store = new KindStore(world, players);
        using var parameters = new ParamTable(1, 1, 1);
        var values = new[] { new Health { Value = 1000 } };
        var vitals = new Vitals { Health = values };
        var kind = store.IndexOf("KindGame.Damage");
        var damage = store.Table(kind);
        world.Tick(players);
        vitals.Run(world, players);
        players.Start(0, 1, 1);
        world.Tick(players);
        vitals.Run(world, players);
        world.Tick(players);
        Assert.Equal(1, store.PulseHitsOf(kind)->Count);
        Assert.Equal(1000, values[0].Value);

        if (pause) players.Pause(0, 1);
        if (disable)
        {
            players.SetPlaying(0, false);
            damage->SetEnabled(0, false);
        }
        parameters.SetLayout(0, parameters.AddLayout([0]));
        parameters.ValuesOf(0)[0] = 7;
        players.Params = parameters.Rows;
        world.Tick(players);
        Assert.Equal(pause, (players.View.SlotOf(0, 0)->Flags & PlaybackFlags.Paused) != 0);
        Assert.Equal(0, store.PulseHitsOf(kind)->Count);
        if (disable)
        {
            damage->SetEnabled(0, true);
            players.SetPlaying(0, true);
        }
        vitals.Run(world, players);
        Assert.Equal(health, values[0].Value);

        players.Start(0, 1, 2);
        world.Tick(players);
        vitals.Run(world, players);
        Assert.Equal(health - 7, values[0].Value);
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
    public void ReloadStartsFreshNextHistory(string edit, int rewoundStamina)
    {
        var pulse = edit is "new pulse" or "recreate" ? 0 : edit is "payload" or "binding" ? 5 : 3;
        var before = HandoverLibrary(10, pulse, edit == "payload" ? 1u : 0u, omitSourceKinds: edit == "payload",
            declareDelta: edit == "binding", bind: edit == "binding");
        using var world = new TimelineWorld(before);
        using var players = new PlaybackTable(1) { KeepHandovers = true };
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
        var reload = edit is not ("recreate without reload" or "recreate with smaller reach");
        if (edit == "inactive row") players.SetPlaying(0, false);
        if (recreate) store.Dispose();
        if (reload) world.Reload(after);
        var nextReach = edit == "recreate with smaller reach" ? 0ul : reach;
        using var replacement = recreate ? new KindStore(world, players, ["KindGame.StatChange"], [nextReach]) : null;
        if (nextReach != reach) Assert.Equal(-1, replacement!.RowOf(0, ordinal));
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
    [InlineData(false)]
    [InlineData(true)]
    public void ParameterRebindingKeepsTheNextReturnPoint(bool withKinds)
    {
        using var world = new TimelineWorld(HandoverLibrary(2, 5, 0, declareDelta: true, bind: true));
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var store = withKinds ? new KindStore(world, players) : null;
        using var parameters = new ParamTable(1, 1, 1);
        var layout = parameters.AddLayout([0]);
        parameters.SetLayout(0, layout);
        players.Params = parameters.Rows;
        players.Start(0, 1);

        if (withKinds)
            for (var i = 0; i < 3; i++) world.Tick(players);
        else
        {
            world.ApplyRequests(players);
            for (var i = 0; i < 2; i++) world.Advance(players);
        }
        Assert.Equal(2, players.View.SlotOf(0, 0)->Timeline);
        Assert.Equal(0, players.View.SlotOf(0, 0)->Tick);
        parameters.SetLayout(0, 0);

        for (var i = 0; i < 2; i++)
        {
            Assert.Equal(2, players.View.SlotOf(0, 0)->Timeline);
            if (withKinds) world.Tick(players, false);
            else world.Advance(players, false);
        }
        Assert.Equal(1, players.View.SlotOf(0, 0)->Timeline);
        Assert.Equal(1, players.View.SlotOf(0, 0)->Tick);
    }

    [Fact]
    public void AForwardPulseIsUndoneWhenRewindExitsTickZero()
    {
        using var world = new TimelineWorld(HandoverLibrary(2, 3, 0));
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var store = new KindStore(world, players);
        var stamina = new Stamina[1];
        var movement = new Movement { Motion = new Motion[1], WalkStat = new WalkStat[1], JumpPower = new JumpPower[1], Stamina = stamina, Heat = new Heat[1] };
        players.Start(0, 1);
        world.Tick(players);
        movement.Run(world, players);
        Assert.Equal(3, stamina[0].Value);

        world.Tick(players, false);
        movement.Run(world, players, false);
        Assert.Equal(0, stamina[0].Value);
    }

    [Fact]
    public void MarkerRegistrationKeepsAQueuedForwardPulseAndTheNextReturnPoint()
    {
        using var world = new TimelineWorld(HandoverLibrary(2, 3, 0));
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var store = new KindStore(world, players);
        var stamina = new Stamina[1];
        var movement = new Movement { Motion = new Motion[1], WalkStat = new WalkStat[1], JumpPower = new JumpPower[1], Stamina = stamina, Heat = new Heat[1] };
        var marker = default(StepMarker);
        players.Start(0, 1);
        world.Tick(players);
        MarkerTableRegistry.Register(world, 3, &marker, sizeof(StepMarker), 0);
        movement.Run(world, players);
        Assert.Equal(3, stamina[0].Value);
        for (var i = 0; i < 2; i++) world.Tick(players);
        Assert.Equal(2, players.View.SlotOf(0, 0)->Timeline);

        MarkerTableRegistry.Register(world, 1, &marker, sizeof(StepMarker), 0);
        world.Tick(players, false);
        Assert.Equal(2, players.View.SlotOf(0, 0)->Timeline);
        world.Tick(players, false);
        Assert.Equal(1, players.View.SlotOf(0, 0)->Timeline);
        Assert.Equal(1, players.View.SlotOf(0, 0)->Tick);
    }

    [Fact]
    public void TickWithTheOldWorldsStoreThrowsBeforeRewinding()
    {
        using var world = new TimelineWorld(HandoverLibrary(2, 3, 0, marker: true));
        using var replacement = new TimelineWorld(HandoverLibrary(2, 3, 0));
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var store = new KindStore(world, players);
        players.Start(0, 1);
        for (var i = 0; i < 3; i++) world.Tick(players);
        Assert.Equal(2, players.View.SlotOf(0, 0)->Timeline);

        var error = Assert.Throws<InvalidOperationException>(() => replacement.Tick(players, false));
        Assert.Contains("Attach a KindStore", error.Message);
        Assert.Equal(2, players.View.SlotOf(0, 0)->Timeline);
        Assert.Throws<InvalidOperationException>(() => replacement.ApplyRequests(players, false));
        Assert.Throws<InvalidOperationException>(() => new Movement().Run(replacement, players, false));
        world.Tick(players, false);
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
        Assert.Equal(0, table->LengthOf(row));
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
        _players.Start(0, Jump, 0, 42);
        Step();
        _players.Stop(0, Jump);
        _world.ApplyRequests(_players);
        _world.Reload(File.ReadAllBytes(Path("game.tlib")));
        Step();
        Assert.Equal(0, _players.View.SlotOf(0, 0)->Timeline);
        Assert.Equal(0u, _players.InstanceKeyOf(0, 0));
        Assert.Equal(6f, _motion[0].Y);
        Assert.Equal(-1, _stamina[0].Value);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StopInstanceFindsTheSurvivingKeyAfterReload(bool withKinds)
    {
        using var players = new PlaybackTable(N) { KeepHandovers = true };
        using var kinds = withKinds ? new KindStore(_world, players) : null;
        void Step()
        {
            if (withKinds) _world.Tick(players);
            else
            {
                _world.ApplyRequests(players);
                _world.Advance(players);
            }
        }

        players.Start(0, Run, 0, 42);
        players.Start(0, Stomp, 0, 43);
        Step();
        _world.Reload(File.ReadAllBytes(Path("game.tlib")));
        Step();
        Assert.Equal(42u, players.InstanceKeyOf(0, 0));
        players.StopInstance(0, 42);
        Step();
        Assert.False(players.IsPlaying(0, Run));
        Assert.True(players.IsPlaying(0, Stomp));
        Assert.Equal(0u, players.InstanceKeyOf(0, 0));
        Assert.Equal(43u, players.InstanceKeyOf(0, 1));
    }

    struct PlaybackRows(PlaybackTable players) : IKindRows
    {
        public KindEntry* Append(int row, LibraryFeeder* feeder, KindProvenance provenance) => throw new NotSupportedException();
        public void Purge(int row, byte slot) { }
        public MotionHistory HistoryOf(int row, int slot) => players.HistoryOf(row, slot);
        public void SetHistory(int row, int slot, in MotionHistory history) => players.SetHistory(row, slot, history);
        public KindCrossing* ReserveCrossings(int row, ushort length) => throw new NotSupportedException();
        public void Sampled(int row, ushort samples) => throw new NotSupportedException();
        public void ClearSlot(int row, int slot) => players.ClearSlot(row, slot);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReloadClearsReturnHistoryAndStopInstanceStillStopsTheSurvivingKey(bool useUnityRebindRule)
    {
        var library = HandoverLibrary(duration: 1, delta: 0, pulseAt: 0, witnessDelta: 0);
        using var world = new TimelineWorld(library);
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        players.Start(0, 1, 0, 42);
        world.ApplyRequests(players);
        world.Advance(players);
        Assert.True(players.IsPlaying(0, 2));
        Assert.Equal(1, players.HistoryOf(0, 0).Predecessor);
        world.Reload(library);
        if (useUnityRebindRule)
        {
            var tables = new KindTables { Timelines = world._view.Timelines, TimelineCount = world._view.TimelineCount };
            var rows = new PlaybackRows(players);
            Assert.True(KindRules.Rebind(in tables, ref rows, 0, ref *players.View.SlotOf(0, 0), 0));
            Assert.True(players.HistoryOf(0, 0).Empty);
            world.BindPlaybacks(players);
        }
        else world.ApplyRequests(players);

        Assert.True(players.IsPlaying(0, 2));
        Assert.Equal(42u, players.InstanceKeyOf(0, 0));
        Assert.True(players.HistoryOf(0, 0).Empty);
        players.StopInstance(0, 42);
        world.ApplyRequests(players);
        Assert.False(players.IsPlaying(0, 2));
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
