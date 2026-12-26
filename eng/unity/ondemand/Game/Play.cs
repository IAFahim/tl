using System;
using System.Collections.Generic;
using Tl;

namespace OnDemandHost
{
    public abstract class Host
    {
        public abstract void Read(OnDemandTable<ArenaRow> table, ArenaRow[] rows);
        public abstract void Read(OnDemandTable<OreRow> table, OreRow[] rows);
        public abstract void Read(OnDemandTable<MixRow> table, MixRow[] rows);
        public abstract void Read(OnDemandTable<HarborRow> table, HarborRow[] rows);
        public abstract void Read(OnDemandTable<FighterRow> table, FighterRow[] rows);
        public abstract void Read(OnDemandTable<FighterRow> table, int[] entities, int count, KindPure.Motion[] values);
        public abstract void Read(OnDemandTable<FighterRow> table, int[] entities, int count, KindPure.Health[] values);
    }

    public sealed class TableHost : Host
    {
        int[] _all = new int[0];

        ReadOnlySpan<int> All(int count)
        {
            if (_all.Length < count)
            {
                _all = new int[count];
                for (var i = 0; i < count; i++) _all[i] = i;
            }
            return _all.AsSpan(0, count);
        }

        public override void Read(OnDemandTable<ArenaRow> table, ArenaRow[] rows) => table.Read<ArenaRow>(All(rows.Length), rows);
        public override void Read(OnDemandTable<OreRow> table, OreRow[] rows) => table.Read<OreRow>(All(rows.Length), rows);
        public override void Read(OnDemandTable<MixRow> table, MixRow[] rows) => table.Read<MixRow>(All(rows.Length), rows);
        public override void Read(OnDemandTable<HarborRow> table, HarborRow[] rows) => table.Read<HarborRow>(All(rows.Length), rows);
        public override void Read(OnDemandTable<FighterRow> table, FighterRow[] rows) => table.Read<FighterRow>(All(rows.Length), rows);
        public override void Read(OnDemandTable<FighterRow> table, int[] entities, int count, KindPure.Motion[] values) => table.Read<KindPure.Motion>(entities.AsSpan(0, count), values);
        public override void Read(OnDemandTable<FighterRow> table, int[] entities, int count, KindPure.Health[] values) => table.Read<KindPure.Health>(entities.AsSpan(0, count), values);
    }

    public struct Dice
    {
        uint _state;
        public Dice(uint seed) => _state = seed;

        public int Next(int limit)
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return (int)(_state % (uint)limit);
        }
    }

    public struct Hash
    {
        public ulong Value;
        public void Add(long number) => Value = (Value ^ (ulong)number) * 0x9E3779B97F4A7C15UL ^ Value >> 29;
        public void Add(float number) => Add(BitConverter.SingleToInt32Bits(number));
        public void Add(double number) => Add(BitConverter.DoubleToInt64Bits(number));
    }

    public sealed class Game : IDisposable
    {
        const int Entities = 400;
        const int Kept = 6;

        readonly TimelineWorld _world;
        readonly OnDemandTable<ArenaRow> _arena;
        readonly OnDemandTable<OreRow> _ore;
        readonly OnDemandTable<MixRow> _mix;
        readonly OnDemandTable<HarborRow> _harbor;
        readonly OnDemandTable<FighterRow> _fighter;
        readonly ArenaRow[] _arenas = new ArenaRow[Entities];
        readonly OreRow[] _ores = new OreRow[Entities];
        readonly MixRow[] _mixes = new MixRow[Entities];
        readonly HarborRow[] _harbors = new HarborRow[Entities];
        readonly FighterRow[] _fighters = new FighterRow[Entities];
        readonly int[] _mixed = new int[Entities];
        readonly KindPure.Motion[] _motions = new KindPure.Motion[Entities];
        readonly KindPure.Health[] _healths = new KindPure.Health[Entities];
        readonly int _timelines;
        Dice _dice = new Dice(0x2545F491);

        Game(byte[] library, int timelines, int slots)
        {
            _timelines = timelines;
            _world = new TimelineWorld(library);
            _arena = new OnDemandTable<ArenaRow>(_world, Entities, slots, Kept);
            _ore = new OnDemandTable<OreRow>(_world, Entities, slots, Kept);
            _mix = new OnDemandTable<MixRow>(_world, Entities, slots, Kept);
            _harbor = new OnDemandTable<HarborRow>(_world, Entities, slots, Kept);
            _fighter = new OnDemandTable<FighterRow>(_world, Entities, slots, Kept);
            for (var e = 0; e < Entities; e++)
            {
                _mixed[e] = e * 7 % Entities;
                _fighter.Write(e, new KindPure.WalkStat { Value = 1 + e % 3 });
                _fighter.Write(e, new KindPure.JumpPower { Value = 1 });
            }
        }

        public static List<string> Run(string name, byte[] library, int timelines, int playing, int steps, Host host)
        {
            var lines = new List<string>();
            using var game = new Game(library, timelines, Math.Min(playing, 8));
            for (var e = 0; e < Entities; e++)
                for (var n = 0; n < playing; n++) game.Start(e);
            for (var step = 1; step <= steps; step++)
            {
                if (step % 3 == 0)
                    for (var n = 0; n < Entities / 50; n++) game.Command();
                game.Tick();
                if (step % 90 == 0) game.Rewind(Kept);
                if (step % 25 == 0) lines.Add(name + " " + step + " " + game.State(host));
            }
            for (var i = 0; i < 5000; i++) game.Tick();
            lines.Add(name + " later " + game.State(host));
            return lines;
        }

        void Start(int entity)
        {
            var timeline = (ushort)(1 + _dice.Next(_timelines));
            var at = (ushort)_dice.Next(20);
            Each(entity, requests => requests.Start(timeline, at));
        }

        void Command()
        {
            var entity = _dice.Next(Entities);
            var timeline = (ushort)(1 + _dice.Next(_timelines));
            var number = _dice.Next(24);
            switch (_dice.Next(8))
            {
                case 0: Each(entity, requests => requests.Stop(timeline)); break;
                case 1: Each(entity, requests => requests.Reverse(timeline, number % 2 == 0)); break;
                case 2: Each(entity, requests => requests.SetSpeed(timeline, (ushort)(4 + number))); break;
                case 3: Each(entity, requests => requests.Pause(timeline)); break;
                case 4: Each(entity, requests => requests.Seek(timeline, (ushort)number)); break;
                default: Start(entity); break;
            }
        }

        void Each(int entity, Action<Requests> send)
        {
            send(_arena[entity]);
            send(_ore[entity]);
            send(_mix[entity]);
            send(_harbor[entity]);
            send(_fighter[entity]);
        }

        void Tick()
        {
            _arena.Tick();
            _ore.Tick();
            _mix.Tick();
            _harbor.Tick();
            _fighter.Tick();
        }

        void Rewind(int ticks)
        {
            _arena.Rewind(_arena.Now - ticks);
            _ore.Rewind(_ore.Now - ticks);
            _mix.Rewind(_mix.Now - ticks);
            _harbor.Rewind(_harbor.Now - ticks);
            _fighter.Rewind(_fighter.Now - ticks);
        }

        string State(Host host)
        {
            host.Read(_arena, _arenas);
            host.Read(_ore, _ores);
            host.Read(_mix, _mixes);
            host.Read(_harbor, _harbors);
            host.Read(_fighter, _fighters);
            host.Read(_fighter, _mixed, Entities, _motions);
            host.Read(_fighter, _mixed, Entities, _healths);
            for (var i = 0; i < Entities; i++)
            {
                var row = _fighters[_mixed[i]];
                if (!row.Motion.X.Equals(_motions[i].X) || !row.Motion.Y.Equals(_motions[i].Y) || row.Health.Value != _healths[i].Value) throw new InvalidOperationException("entity " + _mixed[i] + " reads one component different from its row");
            }
            Hash arena = default, ore = default, mix = default, harbor = default, fighter = default;
            for (var e = 0; e < Entities; e++)
            {
                var a = _arenas[e];
                arena.Add(a.Rage.Level); arena.Add(a.Rage.Peak); arena.Add(a.Score.Points); arena.Add(a.Score.Bonus); arena.Add(a.Stance.Kind); arena.Add(a.Stance.Lean);
                arena.Add(a.Shield.Strength); arena.Add(a.Shield.Glow); arena.Add(a.Shield.Up ? 1 : 0); arena.Add(a.Trail.Length); arena.Add(a.Trail.Seen); arena.Add(a.Heat.Value);
                var o = _ores[e];
                ore.Add(o.Life.Value); ore.Add(o.Gold.Value); ore.Add(o.Bank.Value); ore.Add(o.Ore.Half); ore.Add(o.Ore.Hits); ore.Add(o.Orbit.Angle);
                var m = _mixes[e];
                mix.Add(m.Mix.Level); mix.Add(m.Mix.Seen); mix.Add(m.Mix.Peak); mix.Add(m.Height.Value);
                harbor.Add(_harbors[e].Tide.Value); harbor.Add(_harbors[e].Mast.Value);
                var f = _fighters[e];
                fighter.Add(f.Motion.X); fighter.Add(f.Motion.Y); fighter.Add(f.Health.Value); fighter.Add(f.Stamina.Value);
            }
            return arena.Value.ToString("X16") + " " + ore.Value.ToString("X16") + " " + mix.Value.ToString("X16") + " " + harbor.Value.ToString("X16") + " " + fighter.Value.ToString("X16");
        }

        public void Dispose()
        {
            _arena.Dispose();
            _ore.Dispose();
            _mix.Dispose();
            _harbor.Dispose();
            _fighter.Dispose();
            _world.Dispose();
        }
    }
}
