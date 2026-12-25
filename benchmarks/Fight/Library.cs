using System.Runtime.CompilerServices;
using Tl;
using Tl.Gen.Tlb;
using Tl.Mathematics;

#if FIGHT_FUSED
namespace FightFused;
#else
namespace Fight;
#endif

sealed unsafe class Library
{
    static readonly (string Name, float Tempo, float Reach, int Power, int Health, int Poise, string Blessing, bool Ally)[] Fighters =
    [
        ("sword", 1f, 2.2f, 10, 420, 7, "life_steal", false),
        ("dagger", 0.8f, 1.8f, 7, 340, 5, "haste", false),
        ("brute", 1.35f, 2.8f, 17, 640, 14, "shield", false),
        ("spear", 1.1f, 3.2f, 11, 420, 7, "attack_up", false),
        ("archer", 0.95f, 9f, 8, 320, 4, "haste", false),
        ("healer", 1.05f, 6f, 6, 340, 5, "regen", true),
        ("grunt", 1.1f, 2f, 5, 150, 3, "attack_up", false),
        ("hound", 0.75f, 1.8f, 4, 110, 2, "haste", false),
    ];

    static readonly string[] Channels = ["locomotion", "action", "life_steal", "haste", "attack_up", "regen", "shield", "slow", "cooldown_skill", "cooldown_bless", "cooldown_ultimate"];
    static readonly TlCurve Flat = TlCurve.Constant(1f), EaseOut = Curve(static x => (1f - x) * (1f - x)), Swell = Curve(static x => 4f * x * (1f - x)), Stride = Curve(static x => 0.85f + 0.3f * Math.Abs(2f * x - 1f));
    const int PassiveCount = 24;

    public byte[] Bytes = [];
    public string[] TimelineNames = [];
    public Moves[] Classes = [];
    public Effects Effects;
    public int Timelines, Clips, Ticks;
    public int[] Changed = [];

    static TlCurve Curve(Func<float, float> shape)
    {
        var curve = default(TlCurve);
        for (var i = 0; i < TlCurve.Samples; i++) curve[i] = shape(i / (float)(TlCurve.Samples - 1));
        return curve;
    }

    sealed class Sheet(string name, int duration, string? channel = null, bool loops = false, bool hold = false)
    {
        public readonly TypedTimeline Timeline = new() { Name = name, Duration = (uint)duration, Loops = loops, Hold = hold, Channel = channel };

        Sheet Add<TClip>(int start, int end, TClip clip) where TClip : unmanaged
        {
            var track = Timeline.Tracks.Find(t => t.Type == typeof(TlNoSettings<TClip>) && t.Clips[^1].End <= start);
            if (track == null) Timeline.Tracks.Add(track = new() { Name = typeof(TClip).Name + Timeline.Tracks.Count, Type = typeof(TlNoSettings<TClip>), Data = new byte[Unsafe.SizeOf<TlNoSettings<TClip>>()] });
            track.Clips.Add(new() { Type = typeof(TClip), Start = (uint)start, End = (uint)Math.Min(end, Timeline.Duration), Data = new ReadOnlySpan<byte>(&clip, sizeof(TClip)).ToArray() });
            return this;
        }

        public Sheet Animate(int clip, byte layer, int start, int end, bool loop = false, float speed = 1f) => Add(start, end, new AnimationClip { Clip = clip, Layer = layer, Loop = (byte)(loop ? 1 : 0), Weight = 1f, BlendSeconds = 0.08f, Speed = speed });
        public Sheet Travel(int start, int end, float speed, TlCurve strength) => Add(start, end, new RootMotionClip { MetresPerSecond = new float3(0f, 0f, speed), Strength = strength });
        public Sheet Push(int at, float newtonSeconds) => Add(at, at + 1, new ImpulseClip { NewtonSeconds = new float3(0f, 0f, newtonSeconds) });
        public Sheet Swing(int start, int end, Blow blow) => Add(start, end, new BlowClip { Blow = blow });
        public Sheet Window(int start, int end, Openings open) => Add(start, end, new InputWindowClip { Open = open });
        public Sheet Guard(int start, int end, int flags) => Add(start, end, new GuardClip { Flags = flags });
        public Sheet Pay(int stamina, int mana) => Add(0, 1, new CostClip { Stamina = stamina, Mana = mana });
        public Sheet Give(int start, int end, Boon boon) => Add(start, end, new BoonClip { Boon = boon });
        public Sheet Glow(int start, int end, float value, TlCurve strength) => Add(start, end, new GlowClip { Value = value, Strength = strength });
        public Sheet Hear(int at, int sound, int effect = 0, int shake = 0) => Add(at, at + 1, new CueClip { Cue = new Cue { Sound = (ushort)sound, Effect = (ushort)effect, Shake = (byte)shake, Socket = (byte)(sound % 5) } });

        public Sheet HarmEvery(int amount, int every)
        {
#if FIGHT_FUSED
            for (var at = 0; at < Timeline.Duration; at += every) Add(at, at + 1, new HarmClip { Amount = amount });
            return this;
#else
            return Add(0, (int)Timeline.Duration, new HarmOverTimeClip { Amount = amount, Every = every });
#endif
        }

        public Sheet Footstep(int at, int sound)
        {
#if FIGHT_FUSED
            return Add(at, at + 1, new CueClip { Cue = new Cue { Sound = (ushort)sound } });
#else
            var marker = new FootMarker { Sound = (ushort)sound };
            Timeline.Markers.Add(new() { Type = typeof(FootMarker), Tick = (uint)at, Data = new ReadOnlySpan<byte>(&marker, sizeof(FootMarker)).ToArray() });
            return this;
#endif
        }
    }

    static List<string> Names()
    {
        string[] own = ["idle", "run", "light_1", "light_2", "light_3", "heavy_1", "heavy_2", "dodge", "skill", "bless", "ultimate", "flinch", "stagger", "knockdown", "death", "spawn"];
        string[] shared = ["bleed", "burn", "poison", "slow", "life_steal", "haste", "attack_up", "regen", "shield", "cooldown_skill", "cooldown_bless", "cooldown_ultimate"];
        var names = Fighters.SelectMany(f => own.Select(o => f.Name + "_" + o)).Concat(shared).Concat(Enumerable.Range(0, PassiveCount).Select(static i => $"passive_{i:D2}")).ToList();
        names.Sort(StringComparer.Ordinal);
        return names;
    }

    public static Library Bake(Options? options = null)
    {
        options ??= new();
        var names = Names();
        ushort Id(string name) => (ushort)(names.BinarySearch(name, StringComparer.Ordinal) + 1);
        var sheets = new List<Sheet>();
        var library = new Library { Classes = new Moves[Fighters.Length], Changed = new int[names.Count] };
        for (var c = 0; c < Fighters.Length; c++) library.Classes[c] = Fighter(c, Id, sheets);
        library.Effects = Shared(Id, sheets);
        sheets.Sort(static (a, b) => string.CompareOrdinal(a.Timeline.Name, b.Timeline.Name));
        if (!sheets.Select(static s => s.Timeline.Name!).SequenceEqual(names)) throw new InvalidOperationException("The sheets and the manifest name different timelines.");
        var manifest = LibraryBake.Manifest(names, Channels, 60);
        var kinds = LibraryBake.Kinds([typeof(Library).Assembly]);
        var parts = new List<LibraryPart>();
        foreach (var sheet in sheets)
        {
            library.Changed[parts.Count] = options.Without.Sum(k => Tracks.Remove(sheet.Timeline, k)) + options.Twice.Sum(k => Tracks.Double(sheet.Timeline, k));
            var tlb = LibraryBake.BakeTyped(sheet.Timeline, manifest);
            parts.Add(new LibraryPart { Name = sheet.Timeline.Name!, Tlb = tlb, Kinds = LibraryBake.KindPayload(sheet.Timeline.Name!, tlb, kinds) });
            library.Clips += sheet.Timeline.Tracks.Sum(static t => t.Clips.Count) + sheet.Timeline.Markers.Count;
            library.Ticks += (int)sheet.Timeline.Duration;
        }
        var settings = LibrarySettings.Default;
        settings.ChannelCount = Channels.Length;
        library.TimelineNames = [.. names];
        library.Timelines = names.Count;
        library.Bytes = LibraryAssembler.Assemble(parts, 60, settings);
        return library;
    }

    static Moves Fighter(int c, Func<string, ushort> id, List<Sheet> sheets)
    {
        var f = Fighters[c];
        int At(float ticks) => Math.Max(1, (int)(ticks * f.Tempo + 0.5f));
        ushort Own(string move) => id(f.Name + "_" + move);
        Sheet New(string move, float ticks, string channel = "action", bool loops = false, bool hold = false)
        {
            var sheet = new Sheet(f.Name + "_" + move, At(ticks), channel, loops, hold);
            sheets.Add(sheet);
            return sheet;
        }
        int animation = 100 * c, sound = 40 * c;
        Blow Of(int number, float power, int reaction, int stop, int targets, int inflicts = 0, float reach = 1f) => new()
        {
            Priority = 1, Id = (byte)number, Damage = (short)(f.Power * power), Reach = f.Reach * reach, Reaction = (byte)reaction, HitStop = (byte)stop, Targets = (byte)targets, Inflicts = (byte)inflicts,
        };

        New("idle", 150, "locomotion", loops: true).Animate(animation, 0, 0, 1000, loop: true).Glow(At(20), At(130), 0.25f, Swell);
        New("run", 44, "locomotion", loops: true).Animate(animation + 1, 0, 0, 1000, loop: true).Travel(0, At(44), 5.5f / f.Tempo, Stride).Footstep(At(10), sound + 1).Footstep(At(32), sound + 2);

        void Light(string move, float ticks, float startup, float active, float power, int reaction, string? next, int number)
            => New(move, ticks).Animate(animation + 2 + number, 1, 0, 1000).Travel(At(2), At(startup + 2), 3.5f, EaseOut).Swing(At(startup), At(startup + active), Of(number, power, reaction, 5, 2))
                .Window(At(startup + active), At(ticks - 3), new Openings { OnLight = next == null ? (ushort)0 : Own(next), OnHeavy = Own("heavy_1"), OnDodge = Own("dodge") })
                .Guard(0, 1000, Flags.Acting).Pay(8, 0).Hear(At(startup) - 1, sound + 3 + number, number).Glow(At(startup) - 1, At(startup + active + 5), 1f, Swell);

        Light("light_1", 30, 7, 4, 1f, 1, "light_2", 1);
        Light("light_2", 32, 8, 4, 1.1f, 1, "light_3", 2);
        Light("light_3", 42, 11, 5, 1.6f, 2, null, 3);
        New("heavy_1", 64).Animate(animation + 6, 1, 0, 1000).Travel(At(12), At(26), 5f, EaseOut).Push(At(20), 2f).Swing(At(22), At(27), Of(4, 2.4f, 2, 9, 4, inflicts: 1 + c % 4, reach: 1.2f))
            .Window(At(27), At(56), new Openings { OnLight = Own("heavy_2"), OnHeavy = Own("heavy_2"), OnDodge = Own("dodge") }).Guard(0, 1000, Flags.Acting).Guard(At(8), At(27), Flags.Armored)
            .Pay(22, 0).Hear(At(4), sound + 7).Hear(At(21), sound + 8, 4, 6).Glow(At(10), At(34), 2f, Swell);
        New("heavy_2", 74).Animate(animation + 7, 1, 0, 1000).Travel(At(14), At(30), 5f, EaseOut).Push(At(26), 3f).Swing(At(28), At(34), Of(5, 3f, 3, 11, 5, inflicts: 1 + c % 4, reach: 1.3f))
            .Guard(0, 1000, Flags.Acting).Guard(At(10), At(34), Flags.Armored).Pay(26, 0).Hear(At(5), sound + 9).Hear(At(27), sound + 10, 5, 10).Glow(At(12), At(42), 2.5f, Swell);
        New("dodge", 40).Animate(animation + 8, 1, 0, 1000).Travel(0, At(26), 9f, EaseOut).Guard(0, 1000, Flags.Acting).Guard(At(3), At(29), Flags.Invulnerable)
            .Window(At(28), At(38), new Openings { OnLight = Own("light_1"), OnHeavy = Own("heavy_1") }).Pay(18, 0).Hear(1, sound + 11, 6);
        var skill = New("skill", 96).Animate(animation + 9, 1, 0, At(30)).Animate(animation + 10, 1, At(30), 1000).Travel(At(18), At(70), 2.5f, Swell).Guard(0, 1000, Flags.Acting).Guard(At(16), At(72), Flags.Armored)
            .Pay(10, 25).Hear(1, sound + 12, 7).Glow(0, At(80), 3f, Swell);
        for (var hit = 0; hit < 4; hit++) skill.Swing(At(24 + 14 * hit), At(27 + 14 * hit), Of(6 + hit, 1.1f, hit == 3 ? 2 : 1, 4, 6, inflicts: hit == 3 ? 1 + (c + 1) % 4 : 0, reach: 1.4f)).Hear(At(24 + 14 * hit) - 1, sound + 13, 8, 3);
        New("bless", 48).Animate(animation + 11, 1, 0, 1000).Guard(0, 1000, Flags.Acting).Pay(0, 15).Hear(1, sound + 14, 9).Hear(At(26), sound + 15, 10).Glow(At(10), At(44), 2f, Swell);
        var ultimate = New("ultimate", 170).Animate(animation + 12, 1, 0, At(50)).Animate(animation + 13, 1, At(50), At(146)).Animate(animation + 14, 1, At(146), 1000).Animate(animation + 15, 2, 0, 1000)
            .Travel(At(44), At(140), 3f, Swell).Guard(0, 1000, Flags.Acting).Guard(0, At(150), Flags.Invulnerable).Give(At(40), At(160), new Boon { Attack = 6 }).Pay(0, 60).Hear(1, sound + 16, 11, 4).Glow(0, 1000, 4f, Swell);
        for (var hit = 0; hit < 8; hit++) ultimate.Swing(At(50 + 12 * hit), At(53 + 12 * hit), Of(10 + hit, 1.4f, hit == 7 ? 3 : 1, 3, 8, reach: 1.8f)).Hear(At(50 + 12 * hit) - 1, sound + 17 + hit % 3, 12, 8);

        New("flinch", 20).Animate(animation + 16, 1, 0, 1000).Push(0, -1f).Travel(0, At(10), -1.5f, EaseOut).Guard(0, 1000, Flags.Acting).Hear(0, sound + 20, 13).Glow(0, At(8), 4f, EaseOut);
        New("stagger", 44).Animate(animation + 17, 1, 0, 1000).Push(0, 2f).Travel(0, At(24), -2.5f, EaseOut).Guard(0, 1000, Flags.Acting).Hear(0, sound + 21, 14, 2).Glow(0, At(10), 4f, EaseOut);
        New("knockdown", 88).Animate(animation + 18, 1, 0, At(50)).Animate(animation + 19, 1, At(50), 1000).Push(0, 4f).Travel(0, At(30), -4f, EaseOut).Guard(0, 1000, Flags.Acting).Guard(At(24), 1000, Flags.Invulnerable)
            .Hear(0, sound + 22, 15, 5).Hear(At(26), sound + 23, 16, 3).Glow(0, At(12), 4f, EaseOut);
        New("death", 100, hold: true).Animate(animation + 20, 1, 0, 1000).Push(0, 2f).Guard(0, 1000, Flags.Acting | Flags.Invulnerable).Hear(0, sound + 24, 17).Hear(At(60), sound + 25).Glow(At(50), At(96), 2f, EaseOut);
        New("spawn", 45).Animate(animation + 21, 1, 0, 1000).Guard(0, 1000, Flags.Acting | Flags.Invulnerable).Hear(1, sound + 26, 18).Glow(0, At(40), 3f, EaseOut);

        return new Moves
        {
            Idle = Own("idle"), Run = Own("run"), Light = Own("light_1"), Heavy = Own("heavy_1"), Dodge = Own("dodge"), Skill = Own("skill"), Bless = Own("bless"), Ultimate = Own("ultimate"),
            Flinch = Own("flinch"), Stagger = Own("stagger"), Knockdown = Own("knockdown"), Death = Own("death"), Spawn = Own("spawn"), Blessing = id(f.Blessing),
            Range = (int)(f.Reach * 0.85f * 256f), Health = f.Health, Poise = f.Poise, BlessesAlly = f.Ally ? 1 : 0,
        };
    }

    static Effects Shared(Func<string, ushort> id, List<Sheet> sheets)
    {
        Sheet New(string name, int ticks, string? channel = null, bool loops = false)
        {
            var sheet = new Sheet(name, ticks, channel, loops);
            sheets.Add(sheet);
            return sheet;
        }
        New("bleed", 300).HarmEvery(3, 30).Hear(0, 400, 20).Glow(0, 300, 0.5f, Flat);
        New("burn", 180).HarmEvery(3, 15).Hear(0, 401, 21).Glow(0, 180, 1f, Flat);
        New("poison", 480).HarmEvery(5, 60).Hear(0, 402, 22).Glow(0, 480, 0.5f, Flat);
        New("slow", 150, "slow").Give(0, 150, new Boon { Haste = -50 }).Hear(0, 403, 23).Glow(0, 150, 0.5f, Flat);
        New("life_steal", 480, "life_steal").Give(0, 480, new Boon { LifeSteal = 20 }).Hear(0, 404, 24).Hear(479, 405).Glow(0, 480, 0.75f, Flat).Animate(900, 2, 0, 480, loop: true);
        New("haste", 360, "haste").Give(0, 360, new Boon { Haste = 25 }).Hear(0, 406, 25).Hear(359, 407).Glow(0, 360, 0.75f, Flat);
        New("attack_up", 600, "attack_up").Give(0, 600, new Boon { Attack = 4 }).Hear(0, 408, 26).Hear(599, 409).Glow(0, 600, 0.75f, Flat);
        New("regen", 600, "regen").HarmEvery(-6, 60).Hear(0, 410, 27).Hear(599, 411).Glow(0, 600, 0.75f, Flat);
        New("shield", 300, "shield").Guard(0, 300, Flags.Shielded).Give(0, 300, new Boon { Armor = 2 }).Hear(0, 412, 28).Hear(299, 413).Glow(0, 300, 1.5f, Flat).Animate(901, 2, 0, 300, loop: true);
        New("cooldown_skill", 360, "cooldown_skill").Guard(0, 360, Flags.SkillLocked).Hear(359, 414);
        New("cooldown_bless", 900, "cooldown_bless").Guard(0, 900, Flags.BlessLocked).Hear(899, 415);
        New("cooldown_ultimate", 2700, "cooldown_ultimate").Guard(0, 2700, Flags.UltimateLocked).Hear(2699, 416);
        for (var i = 0; i < PassiveCount; i++)
        {
            var ticks = 90 + i * 67 % 510;
            var sheet = New($"passive_{i:D2}", ticks, loops: true);
            if (i % 4 == 0) sheet.HarmEvery(-1, ticks);
            if (i % 4 == 1) sheet.Pay(0, -2);
            if (i % 4 == 2) sheet.Glow(ticks / 4, ticks * 3 / 4, 0.5f, Swell);
            if (i % 4 == 3) sheet.Hear(ticks / 2, 420 + i, 30 + i);
        }
        return new Effects
        {
            Bleed = id("bleed"), Burn = id("burn"), Poison = id("poison"), Slow = id("slow"), LifeSteal = id("life_steal"), SkillCooldown = id("cooldown_skill"), BlessCooldown = id("cooldown_bless"), UltimateCooldown = id("cooldown_ultimate"),
            FirstPassive = id("passive_00"), Passives = PassiveCount,
        };
    }
}
