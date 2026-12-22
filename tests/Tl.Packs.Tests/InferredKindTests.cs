using System.Reflection;
using System.Runtime.InteropServices;
using Tl.Gen.Tlb;
using Tl.Mathematics;
using Xunit;

namespace Tl.Packs.Tests;

public sealed class InferredKindTests
{
    const int Rows = 48, Steps = 400, Timelines = 6;

    interface IGame
    {
        void Run(TimelineWorld world, PlaybackTable players, bool forward, TlWorkers? workers);
        byte[] State { get; set; }
    }

    sealed class Columns<TFirst, TSecond>(Action<TFirst[], TSecond[], TimelineWorld, PlaybackTable, bool, TlWorkers?> run) : IGame where TFirst : unmanaged where TSecond : unmanaged
    {
        readonly TFirst[] _first = new TFirst[Rows];
        readonly TSecond[] _second = new TSecond[Rows];
        public void Run(TimelineWorld world, PlaybackTable players, bool forward, TlWorkers? workers) => run(_first, _second, world, players, forward, workers);
        public byte[] State
        {
            get => [.. MemoryMarshal.AsBytes(_first.AsSpan()), .. MemoryMarshal.AsBytes(_second.AsSpan())];
            set
            {
                var split = MemoryMarshal.AsBytes(_first.AsSpan()).Length;
                value.AsSpan(0, split).CopyTo(MemoryMarshal.AsBytes(_first.AsSpan()));
                value.AsSpan(split).CopyTo(MemoryMarshal.AsBytes(_second.AsSpan()));
            }
        }
    }

    sealed record Game(string[] Tabled, Type[] Clips, Type? Marker, Func<IGame> Open);

    static readonly Dictionary<string, Game> Games = new()
    {
        ["motion"] = new(["Tl.Pack.Motion.MotionPosition", "Tl.Pack.Motion.MotionStep", "Tl.Pack.Motion.MotionScale", "Tl.Pack.Motion.MotionYaw", "Tl.Pack.Motion.MotionTint"],
            [typeof(Pack.Motion.MoveClip), typeof(Pack.Motion.StepClip), typeof(Pack.Motion.ScaleClip), typeof(Pack.Motion.SpinClip), typeof(Pack.Motion.TintClip)], null,
            static () => new Columns<Pack.Motion.Pose, Pack.Motion.Tint>(static (a, b, world, players, forward, workers) =>
            {
                var system = new Tl.Generated.TlAuto_Tl_Pack_Motion { C0_Pose = a, C1_Tint = b };
                if (workers == null) system.Run(world, players, forward); else system.Run(world, players, forward, workers);
            })),
        ["force"] = new(["Tl.Pack.Force.ForceKind"], [typeof(Pack.Force.ForceClip)], null, static () => new Columns<Pack.Force.Force, byte>(static (a, _, world, players, forward, workers) =>
            {
                var system = new Tl.Generated.TlAuto_Tl_Pack_Force { C0_Force = a };
                if (workers == null) system.Run(world, players, forward); else system.Run(world, players, forward, workers);
            })),
        ["stats"] = new(["Tl.Pack.Stats.StatsDamage"], [typeof(Pack.Stats.HitClip), typeof(Pack.Stats.HealClip), typeof(Pack.Stats.PoisonClip), typeof(Pack.Stats.BuffClip)], null,
            static () => new Columns<Pack.Stats.Health, Pack.Stats.Attack>(static (a, b, world, players, forward, workers) =>
            {
                var system = new Tl.Generated.TlAuto_Tl_Pack_Stats { C0_Health = a, C1_Attack = b };
                if (workers == null) system.Run(world, players, forward); else system.Run(world, players, forward, workers);
            })),
        ["influence"] = new(["Tl.Pack.Influence.InfluenceAura"], [typeof(Pack.Influence.AuraClip), typeof(Pack.Influence.MarkClip)], null, static () => new Columns<Pack.Influence.Emission, byte>(static (a, _, world, players, forward, workers) =>
            {
                var system = new Tl.Generated.TlAuto_Tl_Pack_Influence { C0_Emission = a };
                if (workers == null) system.Run(world, players, forward); else system.Run(world, players, forward, workers);
            })),
        ["inventory"] = new([], [typeof(Pack.Inventory.GiveClip), typeof(Pack.Inventory.CraftClip)], typeof(Pack.Inventory.PickupMarker), static () => new Columns<Pack.Inventory.Bag, byte>(static (a, _, world, players, forward, workers) =>
            {
                var system = new Tl.Generated.TlAuto_Tl_Pack_Inventory { C0_Bag = a };
                if (workers == null) system.Run(world, players, forward); else system.Run(world, players, forward, workers);
            })),
        ["film"] = new(["Film.ShowScene", "Film.ScenePhase", "Film.ShowCaption", "Film.ShowFootage", "Film.ShowFootageTick", "Film.ShowElements", "Film.MoveSweep"],
            [typeof(Film.SceneClip), typeof(Film.CaptionClip), typeof(Film.VoiceClip), typeof(Film.FootageClip), typeof(Film.RevealClip), typeof(Film.SweepClip), typeof(Film.BeatClip)], null,
            static () => new Columns<Film.OnScreen, byte>(static (a, _, world, players, forward, workers) =>
            {
                var system = new Tl.Generated.TlAuto_FilmTl { C0_OnScreen = a };
                if (workers == null) system.Run(world, players, forward); else system.Run(world, players, forward, workers);
            })),
        ["ability"] = new(["HelloAbility.DoubleJumpKind"], [typeof(HelloAbility.DoubleJumpWindowClip)], null, static () => new Columns<HelloAbility.Abilities, byte>(static (a, _, world, players, forward, workers) =>
            {
                var system = new Tl.Generated.TlAuto_HelloAbility { C0_Abilities = a };
                if (workers == null) system.Run(world, players, forward); else system.Run(world, players, forward, workers);
            })),
        ["hello"] = new([], [typeof(HelloTl.TeleportClip)], null, static () => new Columns<HelloTl.Teleported, byte>(static (a, _, world, players, forward, workers) =>
            {
                var system = new Tl.Generated.TlAuto_HelloTl { C0_Teleported = a };
                if (workers == null) system.Run(world, players, forward); else system.Run(world, players, forward, workers);
            })),
        ["side"] = new([], [typeof(HelloSide.TeleportClip)], null, static () => new Columns<HelloSide.Teleported, byte>(static (a, _, world, players, forward, workers) =>
            {
                var system = new Tl.Generated.TlAuto_HelloSide { C0_Teleported = a };
                if (workers == null) system.Run(world, players, forward); else system.Run(world, players, forward, workers);
            })),
    };

    static object Value(Type type, Random random)
    {
        if (type == typeof(float)) return random.Next(8) switch { 0 => 0f, 1 => -0f, 2 => random.Next(-4, 5) * 0.25f, _ => random.NextSingle() * 7f - 3f };
        if (type == typeof(int)) return random.Next(-3, 12);
        if (type == typeof(uint)) return (uint)random.Next(256);
        if (type == typeof(bool)) return random.Next(2) == 0;
        if (type.IsEnum) return Enum.ToObject(type, random.Next(Enum.GetValues(type).Length));
        var value = Activator.CreateInstance(type)!;
        if (value is TlCurve curve)
        {
            for (var i = 0; i < TlCurve.Samples; i++) curve[i] = random.NextSingle() * 1.5f - 0.25f;
            return curve;
        }
        foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance)) field.SetValue(value, Value(field.FieldType, random));
        return value;
    }

    static byte[] Bytes<T>(T value) where T : unmanaged => MemoryMarshal.AsBytes(new Span<T>(ref value)).ToArray();

    static byte[] Bytes(object value) => (byte[])typeof(InferredKindTests).GetMethods(BindingFlags.NonPublic | BindingFlags.Static).Single(static m => m.Name == nameof(Bytes) && m.IsGenericMethod).MakeGenericMethod(value.GetType()).Invoke(null, [value])!;

    static byte[] Library(Game game, Random random)
    {
        var names = Enumerable.Range(0, Timelines).Select(static i => "t" + i).ToList();
        var manifest = LibraryBake.Manifest(names, [], 60);
        var kinds = LibraryBake.Kinds([game.Clips[0].Assembly]);
        var parts = new List<LibraryPart>();
        for (var t = 0; t < Timelines; t++)
        {
            var duration = (uint)random.Next(t == 0 ? 1 : 12, t == 0 ? 3 : 70);
            var timeline = new TypedTimeline { Name = names[t], Duration = duration };
            switch (random.Next(4))
            {
                case 0: timeline.Hold = true; break;
                case 1: timeline.Next = names[random.Next(Timelines)]; break;
                default: timeline.Loops = t != 1; break;
            }
            for (var n = game.Clips.Length + random.Next(game.Clips.Length + 1); n >= 0; n--)
            {
                var clip = game.Clips[random.Next(game.Clips.Length)];
                var track = new TypedTrack { Type = typeof(TlNoSettings<>).MakeGenericType(clip) };
                for (var at = (uint)random.Next((int)duration); at < duration;)
                {
                    var end = Math.Min(duration, at + 1 + (uint)random.Next(24));
                    track.Clips.Add(new TypedClip { Type = clip, Start = at, End = end, Data = Bytes(Value(clip, random)) });
                    at = end + (uint)random.Next(9);
                }
                if (track.Clips.Count > 0) timeline.Tracks.Add(track);
            }
            if (game.Marker != null)
                for (var n = random.Next(3); n > 0; n--) timeline.Markers.Add(new TypedMarker { Type = game.Marker, Tick = (uint)random.Next((int)duration), Data = Bytes(Value(game.Marker, random)) });
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            parts.Add(new LibraryPart { Name = names[t], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[t], tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    static void Set(KindStore kinds, string name, bool value) => typeof(KindStore).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(kinds, value);

    sealed class Arm : IDisposable
    {
        public readonly TimelineWorld World;
        public readonly PlaybackTable Players;
        public readonly KindStore Kinds;
        public readonly IGame Game;
        public readonly TlWorkers? Workers;
        readonly PlaybackImage _image = new();
        byte[] _state = [];

        public Arm(Game game, byte[] library, int slots, int workers, params string[] off)
        {
            World = new TimelineWorld(library);
            Players = new PlaybackTable(Rows, slots);
            Kinds = new KindStore(World, Players);
            Game = game.Open();
            Workers = workers > 0 ? new TlWorkers(workers) : null;
            foreach (var name in off) Set(Kinds, name, false);
        }

        public void Save() { Players.Save(_image); _state = Game.State; }
        public void Restore() { Players.Restore(_image); Game.State = _state; }

        public void Dispose()
        {
            _image.Dispose();
            Workers?.Dispose();
            Kinds.Dispose();
            Players.Dispose();
            World.Dispose();
        }
    }

    static void Control(PlaybackTable players, Random random, int calm)
    {
        for (var e = 0; e < Rows; e++)
        {
            var timeline = (ushort)(1 + random.Next(Timelines));
            switch (random.Next(calm))
            {
                case 0: players.Start(e, timeline, (ushort)random.Next(12)); break;
                case 1: players.Start(e, timeline); break;
                case 2: if (random.Next(4) == 0) players.Stop(e, timeline); break;
                case 3: players.SetSpeed(e, timeline, (ushort)(8 * random.Next(1, 6))); break;
                case 4: players.SetSpeed(e, timeline, 16); break;
                case 5: players.Reverse(e, timeline, random.Next(2) == 0); break;
                case 6: players.Seek(e, timeline, (ushort)random.Next(40)); break;
                case 7: if (random.Next(3) == 0) players.Pause(e, timeline); break;
                case 8: players.Resume(e, timeline); break;
                case 9: if (random.Next(9) == 0) players.StopAll(e); break;
            }
        }
    }

    public static IEnumerable<object[]> Plays() => from name in Games.Keys from seed in new[] { 1, 2, 3, 4 } select new object[] { name, seed };

    [Theory]
    [MemberData(nameof(Plays))]
    public void EveryShippedKindGivesTheSameBitsFromItsTablesAsFromItsOwnCode(string name, int seed)
    {
        var game = Games[name];
        var library = Library(game, new Random(seed));
        var slots = seed == 3 ? 2 : 6;
        using var plain = new Arm(game, library, slots, 0, "SpanValuesEnabled", "PulseHitsEnabled");
        using var spans = new Arm(game, library, slots, 0, "SpanValuesEnabled");
        using var tables = new Arm(game, library, slots, 0);
        using var exact = new Arm(game, library, slots, 0, "DenseEnabled");
        using var shared = new Arm(game, library, slots, 2);
        var arms = new[] { plain, spans, tables, exact, shared };
        var forward = true;
        var moved = 0;
        var before = plain.Game.State;
        for (var step = 0; step < Steps; step++)
        {
            var calm = step % 100 < 50 ? 24 : 600;
            foreach (var arm in arms) Control(arm.Players, new Random(seed * 100_000 + step), calm);
            if (new Random(seed * 7_000_000 + step).Next(40) == 0) forward = !forward;
            if (step is 60 or 200) foreach (var arm in arms) arm.Save();
            if (step is 90 or 260) foreach (var arm in arms) arm.Restore();
            foreach (var arm in arms)
            {
                arm.World.Tick(arm.Players, forward);
                arm.Game.Run(arm.World, arm.Players, forward, arm.Workers);
            }
            var expected = plain.Game.State;
            if (!expected.AsSpan().SequenceEqual(before)) moved++;
            before = expected;
            for (var i = 1; i < arms.Length; i++) Assert.True(expected.AsSpan().SequenceEqual(arms[i].Game.State), $"{name} seed {seed} arm {i} differs at step {step}");
        }
        Assert.True(moved > Steps / 4, $"only {moved} steps changed a column.");
        foreach (var kind in game.Tabled)
        {
            var index = tables.Kinds.IndexOf(kind);
            if (index < 0) continue;
            Assert.True(tables.Kinds.SpanValueBytes(index) > 0, $"{kind} never built its table.");
            Assert.Equal(0L, plain.Kinds.SpanValueBytes(index));
        }
    }
}
