using System.Globalization;
using KindGame;
using RvContract;
using Tl;
using Tl.Gen.Tlb;

namespace RvArm;

public sealed unsafe class Arm : IBenchArm
{
    const int Tracks = 16, Overlap = 5;
    byte[] _library = [];
    TimelineWorld? _world;
    PlaybackTable? _players;
    KindStore? _store;
    TlWorkers? _workers;
    Shape _s = new();
    uint _rand;
    int _step;
    Motion[] _motion = []; WalkStat[] _stat = []; JumpPower[] _power = []; Stamina[] _stamina = []; Heat[] _heat = []; Health[] _health = [];
    KindPure.Motion[] _pm = []; KindPure.WalkStat[] _ps = []; KindPure.JumpPower[] _pp = []; KindPure.Stamina[] _pt = []; KindPure.Health[] _ph = [];

    static uint Next(ref uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
    static byte[] Raw<T>(T value) where T : unmanaged { var b = new byte[sizeof(T)]; fixed (byte* at = b) *(T*)at = value; return b; }
    static TypedClip Clip(Type type, uint start, uint end, byte[] data) => new() { Type = type, Start = start, End = end, Data = data };
    static bool Blends(int track) => track < 4 || track == 8 || track == 9;

    public void Bake(Shape s)
    {
        var names = new List<string>();
        for (var i = 0; i < s.Timelines; i++) names.Add("shape" + (i + 1).ToString("D5", CultureInfo.InvariantCulture));
        var manifest = LibraryBake.Manifest(names, new List<string>(), 60);
        var kinds = LibraryBake.Kinds(new[] { typeof(WalkTrack).Assembly });
        var parts = new List<LibraryPart>();
        var state = 0x9E3779B9u;
        var pure = !s.Entity;
        for (var i = 0; i < s.Timelines; i++)
        {
            var duration = s.Shortest + (s.Spread < 2 ? 0 : i * 7 % s.Spread);
            var timeline = new TypedTimeline { Name = names[i], Duration = (uint)duration, Loops = !s.OneShot };
            for (var track = 0; track < Tracks; track++)
            {
                var covered = Math.Max(1, duration * s.Live / Tracks);
                var start = Next(ref state) % (uint)(duration - covered + 1);
                var end = start + (uint)covered;
                var split = Blends(track) && covered >= 2 * Overlap - 1;
                var firstEnd = split ? start + (uint)((covered + Overlap) / 2) : end;
                var secondStart = firstEnd - Overlap;
                var seed = i + track;
                var typed = new TypedTrack { Name = "t" + track };
                if (track < 8)
                {
                    typed.Type = pure ? typeof(KindPure.ArcTrack) : typeof(ArcTrack);
                    typed.Data = pure ? Raw(new KindPure.ArcTrack { Scale = 1f }) : Raw(new ArcTrack { Scale = 1f });
                    typed.Clips.Add(Clip(pure ? typeof(KindPure.ArcClip) : typeof(ArcClip), start, firstEnd, BitConverter.GetBytes((float)(1 + seed % 5))));
                    if (split) typed.Clips.Add(Clip(pure ? typeof(KindPure.ArcClip) : typeof(ArcClip), secondStart, end, BitConverter.GetBytes((float)(1 + (seed + 2) % 5))));
                }
                else if (track < 12)
                {
                    var priority = (byte)(seed % 3);
                    typed.Type = pure ? typeof(KindPure.WalkTrack) : typeof(WalkTrack);
                    typed.Data = pure ? Raw(new KindPure.WalkTrack { Scale = 1f }) : Raw(new WalkTrack { Scale = 1f });
                    var walk = pure ? Raw(new KindPure.WalkClip { Speed = 1 + priority, Priority = priority }) : Raw(new WalkClip { Speed = 1 + priority, Priority = priority });
                    typed.Clips.Add(Clip(pure ? typeof(KindPure.WalkClip) : typeof(WalkClip), start, firstEnd, walk));
                    if (split) typed.Clips.Add(Clip(pure ? typeof(KindPure.WalkClip) : typeof(WalkClip), secondStart, end, walk));
                }
                else if (track < 14)
                {
                    typed.Type = pure ? typeof(KindPure.HitTrack) : typeof(HitTrack);
                    typed.Data = pure ? Raw(new KindPure.HitTrack { Scale = 1f }) : Raw(new HitTrack { Scale = 1f });
                    typed.Clips.Add(Clip(pure ? typeof(KindPure.HitClip) : typeof(HitClip), start, end, BitConverter.GetBytes(1 + seed % 5)));
                }
                else
                {
                    typed.Type = pure ? typeof(KindPure.StatTrack) : typeof(StatTrack);
                    typed.Data = pure ? Raw(new KindPure.StatTrack { Scale = 1f }) : Raw(new StatTrack { Scale = 1f });
                    typed.Clips.Add(Clip(pure ? typeof(KindPure.StatClip) : typeof(StatClip), start, end, BitConverter.GetBytes(1 + seed % 3)));
                }
                timeline.Tracks.Add(typed);
            }
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            parts.Add(new LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, kinds) });
        }
        _library = LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    void Begin(int e)
    {
        for (var k = 0; k < _s.Active; k++)
            if (_s.Random) _players!.Start(e, (ushort)(1 + Next(ref _rand) % (uint)_s.Timelines), (ushort)(Next(ref _rand) % (uint)_s.Shortest));
            else _players!.Start(e, (ushort)(1 + (e * 7 + k * 13) % _s.Timelines), (ushort)((e * 31 + k * 17) % _s.Shortest));
    }

    public void Open(Shape s)
    {
        _s = s; _rand = 0xC0FFEE11; _step = 0;
        var space = s.Entity ? "KindGame" : "KindPure";
        var names = typeof(WalkTrack).Assembly.GetTypes().Where(t => t.Namespace == space && t.IsDefined(typeof(TimelineKindAttribute), false)).Select(static t => t.FullName!).OrderBy(static n => n, StringComparer.Ordinal).ToArray();
        _workers = s.Workers > 1 ? new TlWorkers(s.Workers) : null;
        _world = new TimelineWorld(_library);
        _players = new PlaybackTable(s.Rows, s.Slots != 0 ? s.Slots : s.Active);
        var reach = new ulong[s.Rows];
        Array.Fill(reach, (1ul << names.Length) - 1);
        _store = new KindStore(_world, _players, names, reach);
        if (s.Entity)
        {
            _motion = new Motion[s.Rows]; _stat = new WalkStat[s.Rows]; _power = new JumpPower[s.Rows]; _stamina = new Stamina[s.Rows]; _heat = new Heat[s.Rows]; _health = new Health[s.Rows];
            for (var e = 0; e < s.Rows; e++) { _stat[e].Value = 1f; _power[e].Value = 1f; _health[e].Value = 1_000_000; }
        }
        else
        {
            _pm = new KindPure.Motion[s.Rows]; _ps = new KindPure.WalkStat[s.Rows]; _pp = new KindPure.JumpPower[s.Rows]; _pt = new KindPure.Stamina[s.Rows]; _ph = new KindPure.Health[s.Rows];
            for (var e = 0; e < s.Rows; e++) { _ps[e].Value = 1f; _pp[e].Value = 1f; _ph[e].Value = 1_000_000; }
        }
        for (var e = 0; e < s.Rows; e++) Begin(e);
    }

    public void Step()
    {
        var p = _players!;
        _step++;
        for (var i = 0; i < _s.Churn; i++) { var e = (int)(Next(ref _rand) % (uint)_s.Rows); p.StopAll(e); Begin(e); }
        for (var i = 0; i < _s.Seek; i++) { var e = (int)(Next(ref _rand) % (uint)_s.Rows); p.SeekChannel(e, 0, (ushort)(Next(ref _rand) % (uint)_s.Shortest)); }
        if (_step == 5)
            for (var e = 0; e < _s.Rows; e++)
            {
                if (_s.Speed != 0 && e % 1000 * 7 % 1000 < _s.Speed) p.SetChannelSpeed(e, 0, 24);
                if (_s.Reverse != 0 && e % 1000 * 11 % 1000 < _s.Reverse) p.ReverseChannel(e, 0, true);
            }
        _world!.Tick(p, true, _workers);
        if (_s.Entity)
        {
            new Movement { Motion = _motion, WalkStat = _stat, JumpPower = _power, Stamina = _stamina, Heat = _heat }.Run(_world, p, true);
            new Vitals { Health = _health }.Run(_world, p, true);
        }
        else
        {
            { var m = new KindPure.Movement { Motion = _pm, WalkStat = _ps, JumpPower = _pp, Stamina = _pt }; if (_workers is null) m.Run(_world, p, true); else m.Run(_world, p, true, _workers); }
            { var v = new KindPure.Vitals { Health = _ph }; if (_workers is null) v.Run(_world, p, true); else v.Run(_world, p, true, _workers); }
        }
        if (_s.ViewOnce && _step == 10) { var once = p.View; _seen += once.SlotOf(0, 0)->Tick; }
        if (_s.ReadView) { var view = p.View; _seen += view.SlotOf(_step % _s.Rows, 0)->Tick; }
        if (_s.FindOne) { p.Find(_step % _s.Rows, 0, out var one); _seen += one.Tick; }
    }

    long _seen;

    public ulong Hash()
    {
        var h = TlStateHash.Begin();
        var p = _players!;
        var view = p.View;
        for (var e = 0; e < _s.Rows; e++)
        {
            if (_s.Entity) { h.Float(_motion[e].X); h.Float(_motion[e].Y); h.Int(_stamina[e].Value); h.Int(_health[e].Value); }
            else { h.Float(_pm[e].X); h.Float(_pm[e].Y); h.Int(_pt[e].Value); h.Int(_ph[e].Value); }
            h.Slots(view, p, e);
        }
        h.Int((int)_seen);
        return h.Value;
    }

    public long Packed()
    {
        var f = typeof(KindStore).GetProperty("PackedEntities", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (f != null) return (int)f.GetValue(_store)!;
        long n = 0;
        for (var e = 0; e < _s.Rows; e++) if (_players!.SystemView.IsDense(e)) n++;
        return n;
    }

    public void Dispose() { _workers?.Dispose(); _store?.Dispose(); _players?.Dispose(); _world?.Dispose(); }
}
