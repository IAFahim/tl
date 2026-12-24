using System.Diagnostics;
using KindExtra;
using Tl;

namespace KindFeatures;

sealed unsafe class Arm : IDisposable
{
    readonly Scenario _scenario;
    readonly Library _library;
    readonly Library? _other;
    readonly Script _script;
    readonly TimelineWorld _world;
    readonly PlaybackTable _players;
    readonly KindStore _store;
    readonly TlWorkers? _workers;
    readonly ParamTable? _params;
    readonly PlaybackImage[] _images;
    readonly KindPulses<int> _damage;
    readonly Columns _columns;
    readonly int _stride;
    Events<Note> _notes;
    Events<Hum> _hums;
    int _step;

    internal sealed class Columns
    {
        public readonly Column<KindPure.Motion> Motion;
        public readonly Column<KindPure.WalkStat> WalkStat;
        public readonly Column<KindPure.JumpPower> JumpPower;
        public readonly Column<KindPure.Stamina> Stamina;
        public readonly Column<KindPure.Health> Health;
        public readonly Column<KindGame.Heat> Heat;
        public readonly Column<Gauge> Gauge;
        public readonly Column<Vault> Vault;
        public readonly IColumn[] All;

        public Columns(Scenario scenario, int rows)
        {
            var frames = scenario.Rollback == 0 ? 0 : scenario.Rollback + 1;
            var extra = scenario.Library.Extra;
            Motion = new(rows, frames);
            WalkStat = new(rows, 0, new() { Value = 1f });
            JumpPower = new(rows, 0, new() { Value = 1f });
            Stamina = new(rows, frames);
            Health = new(rows, frames, new() { Value = 1_000_000 });
            Heat = new(scenario.Library.Entity ? rows : 0, frames);
            Gauge = new(extra is "" or "events" or "active" or "long" ? 0 : rows, frames);
            Vault = new(extra == "long" ? rows : 0, frames);
            All = [Motion, Stamina, Health, Heat, Gauge, Vault];
        }
    }

    public ulong Heard { get; private set; } = 14695981039346656037;
    public double SetupMs { get; }

    public Arm(bool packs, Scenario scenario, Script script, Shape shape, Columns columns)
    {
        _scenario = scenario;
        _script = script;
        _library = Library.Of(scenario.Library);
        _other = scenario.Reload ? Library.Of(scenario.Library with { Seed = 1 }) : null;
        _columns = columns;
        var clock = Stopwatch.StartNew();
        _world = new(_library.Bytes);
        _players = new(shape.Rows, scenario.Starts ? shape.Active + (shape.Active + 7) / 8 : shape.Active);
        var reach = new ulong[shape.Rows];
        Array.Fill(reach, (1ul << _library.Kinds.Length) - 1);
        _store = new(_world, _players, _library.Kinds, reach) { DenseEnabled = packs };
        _workers = scenario.Workers > 1 ? new(scenario.Workers) : null;
        if (scenario.Library.Params) _params = Bind(shape.Rows);
        if (scenario.Disabled > 0) Disable(shape.Rows);
        if (scenario.Pulses > 0) (_damage, _stride) = (_store.Pulses<int>("KindPure.Damage"), (int)Math.Round(1 / scenario.Pulses));
        if (scenario.Library.Extra == "events") _notes = new(shape.Rows);
        if (scenario.Library.Extra == "active") _hums = new(shape.Rows);
        _images = new PlaybackImage[scenario.Rollback == 0 ? 0 : scenario.Rollback + 1];
        for (var i = 0; i < _images.Length; i++) _images[i] = new();
        script.Open(_players);
        RunTo(1);
        SetupMs = clock.Elapsed.TotalMilliseconds;
    }

    public int Packed => _store.PackedEntities;
    public long PackBytes => _store.PackBytes;
    public long Dropped => _players.DroppedStarts + _store.DroppedPulses;

    ParamTable Bind(int rows)
    {
        var table = new ParamTable(_world.ParamCount, 1, rows);
        _players.Params = table.Rows;
        var layout = table.AddLayout([(ushort)_world.ParamOf("velocity")]);
        for (var e = 0; e < rows; e++)
        {
            if (!Script.Picked(e, 0x2C1B3C6D, _scenario.Bound)) continue;
            table.SetLayout(e, layout);
            *table.ValuesOf(e) = BitConverter.SingleToInt32Bits(1 + e % 5);
        }
        return table;
    }

    void Disable(int rows)
    {
        var table = _store.Table(_store.IndexOf("KindPure.Lift"));
        for (var e = 0; e < rows; e++)
            if (Script.Picked(e, 0x297A2D39, _scenario.Disabled)) table->SetEnabled(e, false);
    }

    public void RunTo(int end)
    {
        for (; _step < end; _step++)
            if (_images.Length == 0) Step(_step);
            else Rollback(_step);
    }

    void Rollback(int frame)
    {
        var from = Math.Max(0, frame - _scenario.Rollback);
        if (from != frame)
        {
            _players.Restore(_images[from % _images.Length]);
            foreach (var column in _columns.All) column.Restore(from % _images.Length);
        }
        for (var step = from; step <= frame; step++)
        {
            if (step != from || from == frame)
            {
                _players.Save(_images[step % _images.Length]);
                foreach (var column in _columns.All) column.Save(step % _images.Length);
            }
            Step(step);
        }
    }

    void Step(int step)
    {
        if (_other != null && step % Script.Window == 32) _world.Reload((step / Script.Window & 1) == 0 ? _other.Bytes : _library.Bytes);
        Send(_script.At(step));
        if (_stride != 0)
            for (var e = step % _stride; e < _players.EntityCapacity; e += _stride) _damage.To(e, 1 + (e + step) % 5);
        var forward = _script.Forward(step);
        _world.Tick(_players, forward, _workers);
        if (_scenario.Library.Entity) Game(forward);
        else Pure(forward);
        Extra(forward);
    }

    void Send(ReadOnlySpan<Request> requests)
    {
        foreach (ref readonly var r in requests)
            switch (r.Op)
            {
                case RequestOp.Start when r.Key != 0: _players.Start(r.Entity, r.Timeline, r.At, r.Key); break;
                case RequestOp.Start: _players.Start(r.Entity, r.Timeline, r.At); break;
                case RequestOp.Stop: _players.Stop(r.Entity, r.Timeline); break;
                case RequestOp.StopInstance: _players.StopInstance(r.Entity, r.Key); break;
                case RequestOp.Pause: _players.Pause(r.Entity, r.Timeline); break;
                case RequestOp.Resume: _players.Resume(r.Entity, r.Timeline); break;
                case RequestOp.Seek: _players.Seek(r.Entity, r.Timeline, r.At); break;
                case RequestOp.Speed: _players.SetSpeed(r.Entity, r.Timeline, r.At); break;
                case RequestOp.Reverse: _players.Reverse(r.Entity, r.Timeline, r.At != 0); break;
                default: throw new InvalidOperationException(r.Op.ToString());
            }
    }

    void Pure(bool forward)
    {
        var movement = new KindPure.Movement { Motion = _columns.Motion.Data, WalkStat = _columns.WalkStat.Data, JumpPower = _columns.JumpPower.Data, Stamina = _columns.Stamina.Data };
        var vitals = new KindPure.Vitals { Health = _columns.Health.Data };
        if (_workers == null)
        {
            movement.Run(_world, _players, forward);
            vitals.Run(_world, _players, forward);
            return;
        }
        movement.Run(_world, _players, forward, _workers);
        vitals.Run(_world, _players, forward, _workers);
    }

    static Span<TTo> As<TFrom, TTo>(Column<TFrom> column) where TFrom : unmanaged where TTo : unmanaged
        => System.Runtime.InteropServices.MemoryMarshal.Cast<TFrom, TTo>(column.Data.AsSpan());

    void Game(bool forward)
    {
        var movement = new KindGame.Movement
        {
            Motion = As<KindPure.Motion, KindGame.Motion>(_columns.Motion),
            WalkStat = As<KindPure.WalkStat, KindGame.WalkStat>(_columns.WalkStat),
            JumpPower = As<KindPure.JumpPower, KindGame.JumpPower>(_columns.JumpPower),
            Stamina = As<KindPure.Stamina, KindGame.Stamina>(_columns.Stamina),
            Heat = _columns.Heat.Data,
        };
        var vitals = new KindGame.Vitals { Health = As<KindPure.Health, KindGame.Health>(_columns.Health) };
        if (_workers == null)
        {
            movement.Run(_world, _players, forward);
            vitals.Run(_world, _players, forward);
            return;
        }
        movement.Run(_world, _players, forward, _workers);
        vitals.Run(_world, _players, forward, _workers);
    }

    void Extra(bool forward)
    {
        var gauge = _columns.Gauge.Data;
        switch (_scenario.Library.Extra)
        {
            case "": return;
            case "sum": { var s = new TallySystem { Gauge = gauge }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "max": { var s = new PeakSystem { Gauge = gauge }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "min": { var s = new TroughSystem { Gauge = gauge }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "or": { var s = new BitsSystem { Gauge = gauge }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "pick": { var s = new RankSystem { Gauge = gauge }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "wide": { var s = new WideSystem { Gauge = gauge }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "signed": { var s = new SignedSystem { Gauge = gauge }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "tenth": { var s = new TenthSystem { Gauge = gauge }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "long": { var s = new VaultSystem { Vault = _columns.Vault.Data }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "each": { var s = new EchoSystem { Gauge = gauge }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "both": { var s = new BothSystem { Gauge = gauge }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "custom": { var s = new MixSystem { Gauge = gauge }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "idle": { var s = new CaptionSystem { Gauge = gauge }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "reader": { var s = new ReaderSystem { Gauge = gauge, WalkStat = _columns.WalkStat.Data }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "group": { var s = new EmberSystem { Gauge = gauge }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "context": { var s = new PacedSystem { Gauge = gauge, Pace = new Pace { Value = 2f } }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "markers": { var s = new FootSystem { Gauge = gauge }; if (_workers == null) s.Run(_world, _players, forward); else s.Run(_world, _players, forward, _workers); return; }
            case "events": Notes(forward); return;
            case "active": Hums(forward); return;
        }
    }

    void Notes(bool forward)
    {
        var system = new NoteSystem { Notes = _notes.Writer };
        if (_workers == null) system.Run(_world, _players, forward);
        else system.Run(_world, _players, forward, _workers);
        var heard = Heard;
        foreach (ref readonly var note in _notes.Drain()) heard = Hear(heard, note.Entity.Index, note.Slot, note.Value.Amount, note.Value.Tick);
        Heard = heard;
    }

    void Hums(bool forward)
    {
        var system = new HumSystem { Hums = _hums.Writer };
        if (_workers == null) system.Run(_world, _players, forward);
        else system.Run(_world, _players, forward, _workers);
        var heard = Heard;
        foreach (ref readonly var hum in _hums.Drain()) heard = Hear(heard, hum.Entity.Index, hum.Slot, hum.Value.Amount, hum.Value.Tick);
        Heard = heard;
    }

    static ulong Hear(ulong heard, int entity, int slot, int amount, int tick)
        => (heard ^ ((ulong)(uint)entity << 32 | (uint)(slot << 24 ^ amount << 16 ^ tick))) * 1099511628211;

    PlaybackView Read()
    {
        _ = _players.SystemPlaying;
        return _players.SystemView;
    }

    public long Playing()
    {
        var view = Read();
        var playing = 0L;
        for (var e = 0; e < view.EntityCount; e++)
        {
            var run = view.RunOf(e);
            for (int i = 0, n = view.SlotCountOf(e); i < n; i++)
                if (run[i].Timeline != 0 && (run[i].Flags & (PlaybackFlags.Paused | PlaybackFlags.Ended | PlaybackFlags.Stopping)) == 0) playing++;
        }
        return playing;
    }

    public string? DiffColumns(Arm today)
    {
        for (var i = 0; i < _columns.All.Length; i++)
            if (_columns.All[i].Diff(today._columns.All[i]) is { } diff) return diff;
        return Heard == today.Heard ? null : $"events new {Heard:X16} today {today.Heard:X16}";
    }

    public string? DiffSlots(Arm today)
    {
        var mine = Read();
        var its = today.Read();
        for (var e = 0; e < mine.EntityCount; e++)
        {
            var (a, b) = (TlStateHash.Begin(), TlStateHash.Begin());
            a.Slots(in mine, _players, e);
            b.Slots(in its, today._players, e);
            if (a.Value != b.Value) return $"slots of entity {e} new {Show(in mine, e)} today {Show(in its, e)}";
        }
        return Dropped == today.Dropped ? null : $"dropped new {Dropped} today {today.Dropped}";
    }

    static string Show(in PlaybackView view, int entity)
    {
        var run = view.RunOf(entity);
        var parts = new List<string>();
        for (var i = 0; i < view.SlotCountOf(entity) && i < 300; i++) parts.Add($"{run[i].Timeline}@{run[i].Tick}.{run[i].Phase}/{(int)run[i].Flags:X2}");
        return "[" + string.Join(" ", parts) + "]";
    }

    public void Dispose()
    {
        _notes.Dispose();
        _hums.Dispose();
        foreach (var image in _images) image.Dispose();
        _workers?.Dispose();
        _store.Dispose();
        _params?.Dispose();
        _players.Dispose();
        _world.Dispose();
    }
}
