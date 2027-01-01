using System.Reflection;
using System.Text.Json.Nodes;
using ParamGame;
using Xunit;

namespace Tl.Params.Tests;

public struct BellAndChimeTrack : IBlend<BellClip>, IBlend<ChimeClip>
{
    public void Blend(in BellClip first, in BellClip second, float factor, out BellClip result) => result = first;
    public void Blend(in ChimeClip first, in ChimeClip second, float factor, out ChimeClip result) => result = first;
}

public sealed unsafe class ParamRunTests
{
    const int Steps = 320, BackwardFrom = 200, BackwardTo = 240;
    const ushort Act = 1, Loop = 2, Walk = 3;

    static readonly string Project = Path.Combine(AppContext.BaseDirectory, "Timelines", "tl.project.json");
    static readonly string[] Game = [typeof(Body).Assembly.Location];

    sealed record Profile(string Name, Dictionary<string, JsonNode?> Rebake, Dictionary<string, int> Row);

    static readonly Profile Goblin = new("goblin", new(), new());
    static readonly Profile Player50 = new("player50",
        new() { ["jump_height"] = 7.0, ["can_come_back"] = false, ["chime_count"] = 3, ["chime_tone"] = "High", ["lean_angle"] = 6.5 },
        new() { ["jump_height"] = BitConverter.SingleToInt32Bits(7f), ["can_come_back"] = 0, ["chime_count"] = 3, ["chime_tone"] = 2, ["lean_angle"] = BitConverter.SingleToInt32Bits(6.5f) });
    static readonly Profile Player80 = new("player80",
        new() { ["lean_angle"] = -1.25, ["jump_height"] = 10.0, ["can_come_back"] = true },
        new() { ["lean_angle"] = BitConverter.SingleToInt32Bits(-1.25f), ["jump_height"] = BitConverter.SingleToInt32Bits(10f), ["can_come_back"] = 1 });

    static readonly Profile[] ProfileOf = [Player50, Goblin, Player80, Player50, Goblin, Player80, Player50, Player80, Goblin];

    static void Script(PlaybackTable players, int step)
    {
        if (step == 0)
        {
            players.Start(0, Act);
            players.Start(1, Act);
            players.Start(2, Act);
            players.SetSpeed(2, Act, 32);
            players.Start(3, Act);
            players.Start(4, Act);
            players.SetSpeed(4, Act, 8);
            players.Start(5, Loop);
            players.Start(6, Loop);
            players.SetSpeed(6, Loop, 24);
            players.Start(6, Walk);
            players.Start(7, Act, 25);
            players.Start(7, Walk);
            players.Start(8, Walk);
        }
        if (step == 25) players.Stop(0, Act);
        if (step == 27) players.Start(0, Act);
        if (step == 55) players.Reverse(3, Act, true);
        if (step == 90) players.Reverse(3, Act, false);
        if (step == 130) players.Start(0, Act);
    }

    static (Body Body, Pose Pose)[][] Run(byte[] library, Func<TimelineWorld, PlaybackTable, ParamTable?>? rows, out string facts, int bindAt = 0, bool exact = false)
    {
        using var world = new TimelineWorld(library);
        using var players = new PlaybackTable(ProfileOf.Length);
        using var kinds = new KindStore(world, players);
        if (exact) typeof(KindStore).GetField("DenseEnabled", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(kinds, false);
        var table = bindAt == 0 ? rows?.Invoke(world, players) : null;
        var body = kinds.Column<Body>();
        var poses = new Pose[ProfileOf.Length];
        using var leans = new Events<float>(64);
        using var marks = new Events<int>(64);
        var trace = new (Body, Pose)[Steps][];
        var dense = false;
        var denseBound = false;
        var denseAtBind = false;
        for (var step = 0; step < Steps; step++)
        {
            var forward = step < BackwardFrom || step >= BackwardTo;
            if (step == bindAt && bindAt != 0)
            {
                for (var e = 0; e < ProfileOf.Length; e++) denseAtBind |= ProfileOf[e].Row.Count != 0 && players.SystemView.IsDense(e);
                table = rows?.Invoke(world, players);
            }
            Script(players, step);
            world.ApplyRequests(players);
            new Posing { Leans = leans.Writer, Marks = marks.Writer }.Run(world, players, forward);
            Fold(poses, leans, marks);
            world.Tick(players, forward);
            new Tl.Generated.TlAuto_Tl_Params_Tests().Run(world, players, forward);
            trace[step] = new (Body, Pose)[ProfileOf.Length];
            for (var e = 0; e < ProfileOf.Length; e++) trace[step][e] = (body[e], poses[e]);
            dense |= players.SystemView.IsDense(8);
            for (var e = 0; e < ProfileOf.Length; e++) denseBound |= players.Params.Header != null && players.Params.Header->Layouts[e] != 0 && players.SystemView.IsDense(e);
        }
        facts = string.Join(" ", new[] { "ParamGame.Lift", "ParamGame.Sway", "ParamGame.Hop", "ParamGame.Ring", "ParamGame.Toll" }
            .Select(k => $"{k[10..]}:bound={kinds.FedByParams(kinds.IndexOf(k))},spans={kinds.SpanValueBytes(kinds.IndexOf(k)) > 0},pulses={kinds.PulseValueBytes(kinds.IndexOf(k)) > 0}")) + $" dense={dense} denseBound={denseBound}" + (bindAt != 0 ? $" denseAtBind={denseAtBind}" : "");
        table?.Dispose();
        return trace;
    }

    static void Fold(Pose[] poses, Events<float> leans, Events<int> marks)
    {
        foreach (var lean in leans.Drain())
        {
            ref var pose = ref poses[lean.Entity.Index];
            pose.Angle += lean.Value;
            pose.Bits = pose.Bits * 31 + BitConverter.SingleToInt32Bits(lean.Value);
        }
        foreach (var mark in marks.Drain()) poses[mark.Entity.Index].Marks = poses[mark.Entity.Index].Marks * 7 + mark.Value;
    }

    static ParamTable Rows(TimelineWorld world, PlaybackTable players)
    {
        var table = new ParamTable(world.ParamCount, 6, 2);
        players.Params = table.Rows;
        var layouts = new Dictionary<Profile, int>();
        for (var e = 0; e < ProfileOf.Length; e++)
        {
            if (e == 2) table.Resize(ProfileOf.Length);
            var profile = ProfileOf[e];
            if (profile.Row.Count == 0) continue;
            var names = profile.Row.Keys.ToArray();
            if (!layouts.TryGetValue(profile, out var layout))
                layouts[profile] = layout = table.AddLayout(names.Select(n => (ushort)world.ParamOf(n)).ToArray());
            table.SetLayout(e, layout);
            var values = table.ValuesOf(e);
            for (var slot = 0; slot < names.Length; slot++) values[slot] = profile.Row[names[slot]];
        }
        table.SetLayout(1, 1);
        table.SetLayout(1, 0);
        Assert.Equal(6, players.Params.Bound);
        return table;
    }

    [Fact]
    public void ARunWithParamsEqualsTheSameRunOnALibraryRebakedWithEachEntitysValues()
    {
        var chained = ParamPack.Pack(Project, Game);
        Assert.Equal(3u, BitConverter.ToUInt32(chained.Bytes, 4));
        Assert.Equal(9, chained.Chained.Count);
        var withParams = Run(chained.Bytes, Rows, out var facts);
        Assert.Equal("Lift:bound=True,spans=True,pulses=False Sway:bound=False,spans=True,pulses=False Hop:bound=True,spans=False,pulses=True Ring:bound=True,spans=False,pulses=True Toll:bound=False,spans=False,pulses=True dense=True denseBound=True", facts);
        foreach (var profile in new[] { Goblin, Player50, Player80 })
        {
            var rebaked = ParamPack.Pack(Project, Game, profile.Rebake);
            Assert.Equal(2u, BitConverter.ToUInt32(rebaked.Bytes, 4));
            var reference = Run(rebaked.Bytes, null, out _);
            for (var step = 0; step < Steps; step++)
                for (var e = 0; e < ProfileOf.Length; e++)
                    if (ProfileOf[e] == profile && !Same(withParams[step][e], reference[step][e]))
                        Assert.Fail($"{profile.Name} entity {e} step {step}: with params {Show(withParams[step][e])}, rebaked {Show(reference[step][e])}");
        }
        var moved = 0;
        for (var step = 0; step < Steps; step++)
            if (!Same(withParams[step][0], withParams[step][1])) moved++;
        Assert.True(moved > 50, $"player and goblin differ on only {moved} steps");
    }

#if TL_CHECKED
    [Fact]
    public void ACheckedBuildRejectsALayoutWrittenPastSetLayout()
    {
        using var world = new TimelineWorld(ParamPack.Pack(Project, Game).Bytes);
        using var players = new PlaybackTable(ProfileOf.Length);
        using var kinds = new KindStore(world, players);
        using var table = Rows(world, players);
        players.Start(1, Act);
        world.Tick(players, true);
        var h = players.Params.Header;
        h->Layouts[1] = h->Layouts[0];
        h->Bound++;
        var error = Assert.Throws<InvalidOperationException>(() => world.Tick(players, true));
        Assert.Contains("SetLayout", error.Message);
    }
#endif

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EventsRaisedOnWorkersMatchOneThread(bool bound)
    {
        const int n = 200;
        var library = ParamPack.Pack(Project, Game).Bytes;
        Pose[][] Once(int workers)
        {
            using var world = new TimelineWorld(library);
            using var players = new PlaybackTable(n);
            using var kinds = new KindStore(world, players);
            using var table = bound ? new ParamTable(world.ParamCount, 6, n) : null;
            if (table != null)
            {
                players.Params = table.Rows;
                var names = Player50.Row.Keys.ToArray();
                var layout = table.AddLayout(names.Select(k => (ushort)world.ParamOf(k)).ToArray());
                for (var e = 0; e < n; e += 2)
                {
                    table.SetLayout(e, layout);
                    var values = table.ValuesOf(e);
                    for (var slot = 0; slot < names.Length; slot++) values[slot] = Player50.Row[names[slot]];
                }
            }
            using var pool = workers > 1 ? new TlWorkers(workers) : null;
            using var leans = new Events<float>(64);
            using var marks = new Events<int>(64);
            var poses = new Pose[n];
            var trace = new Pose[Steps][];
            for (var e = 0; e < n; e++) players.Start(e, e % 3 == 0 ? Loop : Act, (ushort)(e * 7 % 40));
            for (var step = 0; step < Steps; step++)
            {
                var forward = step < BackwardFrom || step >= BackwardTo;
                world.ApplyRequests(players);
                var posing = new Posing { Leans = leans.Writer, Marks = marks.Writer };
                if (pool != null) posing.Run(world, players, forward, pool);
                else posing.Run(world, players, forward);
                Fold(poses, leans, marks);
                world.Tick(players, forward, pool);
                trace[step] = (Pose[])poses.Clone();
            }
            return trace;
        }
        var one = Once(1);
        var four = Once(4);
        var raised = 0;
        for (var e = 0; e < n; e++) if (one[Steps - 1][e].Bits != 0) raised++;
        Assert.True(raised > 100, $"only {raised} entities raised events");
        for (var step = 0; step < Steps; step++)
            for (var e = 0; e < n; e++)
            {
                var a = one[step][e];
                var b = four[step][e];
                Assert.True(a.Bits == b.Bits && a.Marks == b.Marks && BitConverter.SingleToInt32Bits(a.Angle) == BitConverter.SingleToInt32Bits(b.Angle), $"entity {e} step {step}: one thread {a.Angle}/{a.Marks}, workers {b.Angle}/{b.Marks}");
            }
    }

    sealed class Twin : IDisposable
    {
        const int Rows = 70;
        readonly TimelineWorld _world;
        readonly PlaybackTable _players;
        readonly KindStore _kinds;
        readonly ParamTable _table;
        readonly int[] _layouts;
        readonly Events<float> _leans = new(64);
        readonly Events<int> _marks = new(64);
        readonly Pose[] _poses = new Pose[Rows];
        public int Packed;

        public Twin(byte[] library, bool exact)
        {
            _world = new TimelineWorld(library);
            _players = new PlaybackTable(Rows, 2);
            _kinds = new KindStore(_world, _players);
            if (exact) typeof(KindStore).GetField("DenseEnabled", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(_kinds, false);
            _table = new ParamTable(_world.ParamCount, 6, Rows);
            _players.Params = _table.Rows;
            _layouts = [0, .. new[] { Player50, Player80 }.Select(p => _table.AddLayout(p.Row.Keys.Select(n => (ushort)_world.ParamOf(n)).ToArray()))];
        }

        void Bind(Random random)
        {
            for (var n = random.Next(8) == 0 ? random.Next(1, 6) : 0; n > 0; n--)
            {
                var e = random.Next(Rows);
                var kind = random.Next(3);
                _table.SetLayout(e, _layouts[kind]);
                if (kind == 0) continue;
                var row = kind == 1 ? Player50.Row : Player80.Row;
                var values = _table.ValuesOf(e);
                var slot = 0;
                foreach (var value in row.Values) values[slot++] = value + (value > 100 ? 0 : random.Next(2));
            }
        }

        public string Step(int seed)
        {
            var random = new Random(seed);
            Bind(random);
            for (var n = random.Next(6); n > 0; n--)
            {
                var e = random.Next(Rows);
                var timeline = (ushort)random.Next(1, 4);
                switch (random.Next(9))
                {
                    case 0: _players.Stop(e, timeline); break;
                    case 1: _players.Seek(e, timeline, (ushort)random.Next(60)); break;
                    case 2: _players.Reverse(e, timeline, random.Next(2) == 0); break;
                    case 3: _players.SetSpeed(e, timeline, (ushort)(8 * random.Next(1, 7))); break;
                    case 4: _players.Pause(e, timeline); break;
                    case 5: _players.Resume(e, timeline); break;
                    default: _players.Start(e, timeline, (ushort)(random.Next(3) == 0 ? random.Next(60) : 0)); break;
                }
            }
            var forward = seed % 97 < 80;
            _world.Tick(_players, forward);
            Bind(random);
            new Tl.Generated.TlAuto_Tl_Params_Tests().Run(_world, _players, forward);
            new Posing { Leans = _leans.Writer, Marks = _marks.Writer }.Run(_world, _players, forward);
            Fold(_poses, _leans, _marks);
            for (var e = 0; e < Rows; e++) if (_players.Params.Header->Layouts[e] != 0 && _players.SystemView.IsDense(e)) Packed++;
            var body = _kinds.Column<Body>();
            var lines = new string[Rows];
            for (var e = 0; e < Rows; e++) lines[e] = $"entity {e}: {Show((body[e], _poses[e]))}";
            return string.Join("\n", lines);
        }

        public string Late(int bindAt, bool skip)
        {
            var text = new System.Text.StringBuilder();
            var body = _kinds.Column<Body>();
            for (var e = 0; e < Rows; e++) _players.Start(e, e % 3 == 0 ? Loop : Act, (ushort)(e * 2));
            for (var step = 0; step < bindAt + 4; step++)
            {
                _world.Tick(_players);
                if (step == bindAt)
                    for (var e = 0; e < Rows; e++)
                    {
                        _table.SetLayout(e, _layouts[1 + e % 2]);
                        var slot = 0;
                        foreach (var value in (e % 2 == 0 ? Player50 : Player80).Row.Values) _table.ValuesOf(e)[slot++] = value;
                    }
                if (step != bindAt || !skip) new Tl.Generated.TlAuto_Tl_Params_Tests().Run(_world, _players, true);
                for (var e = 0; e < Rows; e++) text.AppendLine($"step {step} entity {e}: {Show((body[e], default))}");
            }
            return text.ToString();
        }

        public void Dispose()
        {
            _leans.Dispose();
            _marks.Dispose();
            _table.Dispose();
            _kinds.Dispose();
            _players.Dispose();
            _world.Dispose();
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void EntitiesWithValuesOfTheirOwnMatchThePerSlotRulesWhileLayoutsChange(int seed)
    {
        var library = ParamPack.Pack(Project, Game).Bytes;
        using var fresh = new Twin(library, false);
        using var exact = new Twin(library, true);
        for (var step = 0; step < 700; step++)
        {
            string mine = fresh.Step(seed * 100_000 + step), its = exact.Step(seed * 100_000 + step);
            if (mine == its) continue;
            var (a, b) = mine.Split('\n').Zip(its.Split('\n')).First(static p => p.First != p.Second);
            Assert.Fail($"step {step}: packed {a}\nper slot {b}");
        }
        Assert.True(fresh.Packed > 1000 && exact.Packed == 0, $"{fresh.Packed} steps of bound entities ran packed");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheFirstLayoutsMayComeBetweenATickAndItsSystem(bool skip)
    {
        var library = ParamPack.Pack(Project, Game).Bytes;
        for (var bindAt = 2; bindAt < 24; bindAt++)
        {
            using var fresh = new Twin(library, false);
            using var exact = new Twin(library, true);
            Assert.Equal(exact.Late(bindAt, skip), fresh.Late(bindAt, skip));
        }
    }

    [Fact]
    public void AnEntityWithoutParamsMatchesTheUnchainedLibraryAndWarmStepsAllocateNothing()
    {
        var chained = ParamPack.Pack(Project, Game);
        var defaults = ParamPack.Pack(Project, Game, new Dictionary<string, JsonNode?>());
        var unbound = Run(chained.Bytes, null, out _);
        var plain = Run(defaults.Bytes, null, out _);
        for (var step = 0; step < Steps; step++)
            for (var e = 0; e < ProfileOf.Length; e++)
                Assert.True(Same(unbound[step][e], plain[step][e]), $"entity {e} step {step}");
        using var world = new TimelineWorld(chained.Bytes);
        using var players = new PlaybackTable(ProfileOf.Length);
        using var kinds = new KindStore(world, players);
        using var table = Rows(world, players);
        var system = new Tl.Generated.TlAuto_Tl_Params_Tests();
        for (var e = 0; e < ProfileOf.Length; e++) players.Start(e, e % 2 == 0 ? Loop : Act, (ushort)(e * 5));
        using var leans = new Events<float>(64);
        using var marks = new Events<int>(64);
        var poses = new Pose[ProfileOf.Length];
        for (var step = 0; step < 200; step++) { world.Tick(players, true); system.Run(world, players, true); world.ApplyRequests(players); new Posing { Leans = leans.Writer, Marks = marks.Writer }.Run(world, players, true); Fold(poses, leans, marks); }
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var step = 0; step < 200; step++) { world.Tick(players, true); system.Run(world, players, true); world.ApplyRequests(players); new Posing { Leans = leans.Writer, Marks = marks.Writer }.Run(world, players, true); Fold(poses, leans, marks); }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0L, allocated);
    }

    [Fact]
    public void FedKindsKeepTheirTablesAndDenseModeWhileNoEntityHasParams()
    {
        var chained = ParamPack.Pack(Project, Game);
        var defaults = ParamPack.Pack(Project, Game, new Dictionary<string, JsonNode?>());
        var unbound = Run(chained.Bytes, (world, players) =>
        {
            var table = new ParamTable(world.ParamCount, 6, ProfileOf.Length);
            players.Params = table.Rows;
            return table;
        }, out var facts);
        var plain = Run(defaults.Bytes, null, out var plainFacts);
        Assert.Equal(plainFacts, facts.Replace("bound=True", "bound=False"));
        Assert.Contains("Ring:bound=True", facts);
        for (var step = 0; step < Steps; step++)
            for (var e = 0; e < ProfileOf.Length; e++)
                Assert.True(Same(unbound[step][e], plain[step][e]), $"entity {e} step {step}");
    }

    [Fact]
    public void ParamsGivenAfterTheTablesAreBuiltStillMatchTheRebakedLibrary()
    {
        var chained = ParamPack.Pack(Project, Game);
        var withParams = Run(chained.Bytes, (world, players) =>
        {
            new Tl.Generated.TlAuto_Tl_Params_Tests().Run(world, players, true);
            return Rows(world, players);
        }, out var facts);
        Assert.Contains("Ring:bound=True,spans=False,pulses=True", facts);
        foreach (var profile in new[] { Goblin, Player50, Player80 })
        {
            var reference = Run(ParamPack.Pack(Project, Game, profile.Rebake).Bytes, null, out _);
            for (var step = 0; step < Steps; step++)
                for (var e = 0; e < ProfileOf.Length; e++)
                    if (ProfileOf[e] == profile) Assert.True(Same(withParams[step][e], reference[step][e]), $"{profile.Name} entity {e} step {step}");
        }
    }

    [Fact]
    public void AnEntityThatWasDenseWhenItGetsParamsStaysExact()
    {
        var chained = ParamPack.Pack(Project, Game);
        var late = Run(chained.Bytes, Rows, out var facts, bindAt: 60);
        var exact = Run(chained.Bytes, Rows, out _, bindAt: 60, exact: true);
        Assert.Contains("denseAtBind=True", facts);
        for (var step = 0; step < Steps; step++)
            for (var e = 0; e < ProfileOf.Length; e++)
                Assert.True(Same(late[step][e], exact[step][e]), $"entity {e} step {step}: dense run {Show(late[step][e])}, exact run {Show(exact[step][e])}");
    }

    [Fact]
    public void TheDumpNamesEveryChainedField()
    {
        var text = ParamDump.Text(ParamPack.Pack(Project, Game).Bytes);
        Assert.Contains("param 0 can_come_back bool", text);
        Assert.Contains("timeline act track 0 clip at tick 110 bytes 0+4 <- jump_height", text);
        Assert.Contains("timeline act track 3 clip at tick 20 bytes 4+4 <- chime_tone", text);
        Assert.Contains("timeline loop track 1 clip at tick 0 bytes 4+1 <- can_come_back", text);
        using var world = new TimelineWorld(ParamPack.Pack(Project, Game).Bytes);
        Assert.Equal(5, world.ParamCount);
        Assert.Equal(ParamType.Bool, world.ParamTypeOf(world.ParamOf("can_come_back")));
        Assert.Equal(-1, world.ParamOf("dexterity"));
    }

    [Fact]
    public void ChainingToAnUnknownOrMistypedParamFailsTheBakeByName()
    {
        var folder = Directory.CreateTempSubdirectory("tl-params-bad-").FullName;
        try
        {
            foreach (var file in Directory.GetFiles(Path.GetDirectoryName(Project)!)) File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
            var act = Path.Combine(folder, "act.json");
            var text = File.ReadAllText(act);
            File.WriteAllText(act, text.Replace("\"param\": \"can_come_back\", \"default\": true", "\"param\": \"jump_height\", \"default\": true"));
            var mistyped = Assert.ThrowsAny<Exception>(() => ParamPack.Pack(folder, Game));
            Assert.Contains("param 'jump_height' is float but the field is bool", mistyped.Message);
            File.WriteAllText(act, text.Replace("\"param\": \"can_come_back\"", "\"param\": \"can_teleport\""));
            var unknown = Assert.ThrowsAny<Exception>(() => ParamPack.Pack(folder, Game));
            Assert.Contains("param 'can_teleport' is not declared", unknown.Message);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void AParamCannotBindTwoClipTypesAtTheSameTrackAndStart()
    {
        var folder = Directory.CreateTempSubdirectory("tl-params-ambiguous-");
        try
        {
            File.WriteAllText(Path.Combine(folder.FullName, "tl.project.json"), """
                {"schema":1,"tickRate":60,"channels":[],"timelines":["act.json"],"params":[{"name":"amount","type":"int"}]}
                """);
            File.WriteAllText(Path.Combine(folder.FullName, "act.json"), """
                {"schema":1,"name":"act","duration":3,"tracks":[
                  {"namespace":"Tl.Params.Tests","type":"BellAndChimeTrack","data":{},"clips":[
                    {"namespace":"ParamGame","type":"BellClip","start":0,"end":3,"data":{"Strength":{"param":"amount","default":1}}},
                    {"namespace":"ParamGame","type":"ChimeClip","start":0,"end":3,"data":{"Count":2,"Tone":"Low"}}
                  ]}
                ]}
                """);
            Assert.Empty(ParamPack.Pack(folder.FullName, Game, new Dictionary<string, JsonNode?> { ["amount"] = 99 }).Chained);
            var error = Assert.Throws<Tl.Gen.Tlb.BakeDiagnosticException>(() => ParamPack.Pack(folder.FullName, Game));
            Assert.Contains("timeline 'act' track 0", error.Message);
            Assert.Contains("tick 0", error.Message);
            Assert.Contains("BellClip", error.Message);
            Assert.Contains("ChimeClip", error.Message);
        }
        finally { folder.Delete(true); }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(0, 2)]
    public void ProgrammaticParamAssemblyRejectsKeysWithoutExactlyOneClip(byte track, uint start)
    {
        const string json = """
            {"schema":1,"name":"act","duration":3,"tracks":[
              {"namespace":"Tl.Params.Tests","type":"BellAndChimeTrack","data":{},"clips":[
                {"namespace":"ParamGame","type":"BellClip","start":0,"end":3,"data":{"Strength":1}},
                {"namespace":"ParamGame","type":"ChimeClip","start":0,"end":3,"data":{"Count":2,"Tone":"Low"}}
              ]}
            ]}
            """;
        var resolver = new Tl.Gen.Tlb.BakerAssemblyResolver(Game);
        var tlb = Tl.Gen.Tlb.TimelineBaker.BakeJson(json, resolver);
        var part = new LibraryPart
        {
            Name = "act",
            Tlb = tlb,
            Params = [new LibraryParam { Name = "amount", Track = track, ClipStart = start, FieldOffset = 4, Width = 4 }],
        };
        var settings = LibrarySettings.Default;
        settings.Params = [new LibraryParamDecl { Name = "amount", Type = ParamType.Int }];
        var error = Assert.Throws<InvalidOperationException>(() => LibraryAssembler.Assemble([part], 60, settings));
        Assert.Contains($"timeline 'act' track {track} tick {start}", error.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ProgrammaticParamBindingChecksThePayloadSizeWithOrWithoutMetadata(bool strip)
    {
        const string json = """
            {"schema":1,"name":"act","duration":3,"tracks":[
              {"namespace":"Tl.Params.Tests","type":"BellAndChimeTrack","data":{},"clips":[
                {"namespace":"ParamGame","type":"BellClip","start":0,"end":3,"data":{"Strength":1}}
              ]}
            ]}
            """;
        var resolver = new Tl.Gen.Tlb.BakerAssemblyResolver(Game);
        var tlb = Tl.Gen.Tlb.TimelineBaker.BakeJson(json, resolver);
        if (strip) tlb = Tl.Gen.Tlb.TlbMetadata.Strip(tlb);
        var part = new LibraryPart
        {
            Name = "act",
            Tlb = tlb,
            Params = [new LibraryParam { Name = "amount", Width = 4 }],
        };
        var settings = LibrarySettings.Default;
        settings.Params = [new LibraryParamDecl { Name = "amount", Type = ParamType.Int }];
        using var world = new TimelineWorld(LibraryAssembler.Assemble([part], 60, settings));
        Assert.Equal(0, world.ParamOf("amount"));
        part.Params[0].FieldOffset = 1;
        Assert.Throws<InvalidOperationException>(() => LibraryAssembler.Assemble([part], 60, settings));
    }

    static bool Same((Body Body, Pose Pose) a, (Body Body, Pose Pose) b) => Same(a.Body, b.Body) && BitConverter.SingleToInt32Bits(a.Pose.Angle) == BitConverter.SingleToInt32Bits(b.Pose.Angle) && a.Pose.Bits == b.Pose.Bits && a.Pose.Marks == b.Pose.Marks;

    static bool Same(Body a, Body b) => BitConverter.SingleToInt32Bits(a.X) == BitConverter.SingleToInt32Bits(b.X) && BitConverter.SingleToInt32Bits(a.Y) == BitConverter.SingleToInt32Bits(b.Y)
        && BitConverter.SingleToInt32Bits(a.Z) == BitConverter.SingleToInt32Bits(b.Z) && BitConverter.SingleToInt32Bits(a.W) == BitConverter.SingleToInt32Bits(b.W) && a.Hops == b.Hops && a.Rings == b.Rings && a.Tolls == b.Tolls;

    static string Show((Body Body, Pose Pose) s) => $"x {s.Body.X:R} y {s.Body.Y:R} z {s.Body.Z:R} w {s.Body.W:R} hops {s.Body.Hops} rings {s.Body.Rings} tolls {s.Body.Tolls} angle {s.Pose.Angle:R} bits {s.Pose.Bits} marks {s.Pose.Marks}";

    [Theory]
    [InlineData("root-empty")]
    [InlineData("nested-matching")]
    [InlineData("nested-empty")]
    [InlineData("nested-empty-backslash")]
    [InlineData("missing-file")]
    [InlineData("missing-folder")]
    public void ExistingEmptyNestedGlobIsIgnoredWithoutLosingChainedFields(string mode)
    {
        var folder = Directory.CreateTempSubdirectory("tl-params-empty-glob-");
        try
        {
            foreach (var file in Directory.GetFiles(Path.GetDirectoryName(Project)!))
                File.Copy(file, Path.Combine(folder.FullName, Path.GetFileName(file)));
            var filePath = Path.Combine(folder.FullName, "tl.project.json");
            var project = JsonNode.Parse(File.ReadAllText(filePath))!.AsObject();
            var timelines = project["timelines"]!.AsArray();
            var baseline = ParamPack.Pack(folder.FullName, Game);
            if (mode == "root-empty") timelines.Add("unmatched*.json");
            else if (mode == "missing-file") timelines.Add("absent.json");
            else if (mode == "missing-folder") timelines.Add("missing/*.json");
            else
            {
                var occupied = Directory.CreateDirectory(Path.Combine(folder.FullName, "nested", "occupied"));
                File.Move(Path.Combine(folder.FullName, "walk.json"), Path.Combine(occupied.FullName, "walk.json"));
                timelines[1] = "nested/occupied/*.json";
                if (mode != "nested-matching")
                {
                    var optional = Directory.CreateDirectory(Path.Combine(folder.FullName, "nested", "optional"));
                    File.WriteAllText(Path.Combine(optional.FullName, "notes.txt"), "not a timeline");
                    timelines.Add(mode == "nested-empty" ? "nested/optional/*.json" : @"nested\optional\*.json");
                }
            }
            File.WriteAllText(filePath, project.ToJsonString());
            if (mode == "missing-file" || mode == "missing-folder")
            {
                var expected = mode == "missing-file" ? "timeline file not found: 'absent.json'" : "timeline glob directory not found: 'missing/*.json'";
                Assert.Contains(expected, Assert.Throws<Tl.Gen.Tlb.BakeDiagnosticException>(() => ParamPack.Pack(folder.FullName, Game)).Message);
                return;
            }
            var packed = ParamPack.Pack(folder.FullName, Game);
            Assert.Equal(baseline.Bytes, packed.Bytes);
            Assert.Equal(baseline.Chained, packed.Chained);
            Assert.Equal(baseline.Timelines, packed.Timelines);
        }
        finally { folder.Delete(true); }
    }
}
