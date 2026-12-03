using System.Reflection;
using System.Text.Json.Nodes;
using ParamGame;
using Tl;
using Tl.Params;

if (args.Length != 4 || args[0] is not ("loop" or "act"))
{
    Console.Error.WriteLine("Usage: ParamsFed <loop|act> <rebaked|rebaked-off|rebaked-row|chained|chained-empty|chained-few|chained-half|chained-all|mixed-few|mixed-half> <entities> <ticks>");
    return 1;
}
var config = args[1];
var entities = int.Parse(args[2]);
var ticks = int.Parse(args[3]);
var project = Path.Combine(AppContext.BaseDirectory, "Timelines", "tl.project.json");
string[] game = [typeof(Body).Assembly.Location];
var rebaked = config.StartsWith("rebaked", StringComparison.Ordinal);
var row = new Dictionary<string, JsonNode?> { ["jump_height"] = 7.0, ["can_come_back"] = false, ["chime_count"] = 3, ["chime_tone"] = "High", ["lean_angle"] = 6.5 };
var every = config switch { "chained-few" or "mixed-few" => 1000, "chained-half" or "mixed-half" => 2, "chained-all" => 1, _ => 0 };
var id = args[0] == "loop" ? (ushort)2 : (ushort)1;
var period = id == 2 ? 50 : 160;
if (config is "mixed-few" or "mixed-half") return Mixed();
var library = rebaked ? ParamPack.Pack(project, game, config == "rebaked-row" ? row : new Dictionary<string, JsonNode?>()) : ParamPack.Pack(project, game);
using var world = new TimelineWorld(library.Bytes);
using var players = new PlaybackTable(entities);
using var kinds = new KindStore(world, players);
if (config == "rebaked-off")
    foreach (var name in new[] { "SpanValuesEnabled", "PulseHitsEnabled" })
        typeof(KindStore).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(kinds, false);
else if (config is not ("rebaked" or "rebaked-row" or "chained" or "chained-empty" or "chained-few" or "chained-half" or "chained-all"))
    throw new ArgumentException("Unknown config " + config);
using var table = config.StartsWith("chained-", StringComparison.Ordinal) ? new ParamTable(world.ParamCount, 6, entities) : null;
if (table != null)
{
    players.Params = table.Rows;
    string[] names = ["jump_height", "can_come_back", "chime_count", "chime_tone", "lean_angle"];
    int[] slots = [BitConverter.SingleToInt32Bits(7f), 0, 3, 2, BitConverter.SingleToInt32Bits(6.5f)];
    var layout = table.AddLayout(names.Select(n => (ushort)world.ParamOf(n)).ToArray());
    for (var e = 0; e < entities; e++)
    {
        if (!Bound(e)) continue;
        table.SetLayout(e, layout);
        unsafe
        {
            var values = table.ValuesOf(e);
            for (var s = 0; s < slots.Length; s++) values[s] = slots[s];
        }
    }
}
for (var e = 0; e < entities; e++) players.Start(e, id, (ushort)(e % period));
var system = new Tl.Generated.TlAuto_ParamsFed();
using var leans = new Events<float>(entities);
using var marks = new Events<int>(entities);
var events = 0ul;
for (var t = 0; t < ticks; t++)
{
    if (id == 1)
        for (var e = (period - t % period) % period; e < entities; e += period)
            players.Start(e, id);
    world.ApplyRequests(players);
    new Posing { Leans = leans.Writer, Marks = marks.Writer }.Run(world, players, true);
    foreach (var lean in leans.Drain()) events = events * 31 + (uint)BitConverter.SingleToInt32Bits(lean.Value) + (uint)lean.Entity.Index;
    foreach (var mark in marks.Drain()) events = events * 7 + (uint)mark.Value + (uint)mark.Entity.Index;
    world.Tick(players, true);
    system.Run(world, players, true);
}
var hash = events;
foreach (var b in kinds.Column<Body>()) hash = Fold(hash, b);
Console.WriteLine($"{args[0]} {config} entities={entities} ticks={ticks} hash={hash:x16}");
return 0;

bool Bound(int e) => every != 0 && e % every == e / every % every;

static ulong Fold(ulong hash, Body b)
    => ((((hash * 31 + (uint)BitConverter.SingleToInt32Bits(b.X)) * 31 + (uint)BitConverter.SingleToInt32Bits(b.Y)) * 31 + (uint)BitConverter.SingleToInt32Bits(b.Z)) * 31 + (uint)BitConverter.SingleToInt32Bits(b.W)) * 31 + (uint)(b.Hops ^ b.Rings ^ b.Tolls);

int Mixed()
{
    using var plain = new Sim(ParamPack.Pack(project, game, new Dictionary<string, JsonNode?>()).Bytes, entities, id, period);
    using var held = new Sim(ParamPack.Pack(project, game, row).Bytes, entities, id, period);
    var events = 0ul;
    for (var t = 0; t < ticks; t++)
    {
        var (leansA, marksA) = plain.Step(t);
        var (leansB, marksB) = held.Step(t);
        if (leansA.Count != leansB.Count || marksA.Count != marksB.Count) throw new InvalidOperationException($"tick {t}: the two libraries raise different events");
        for (var i = 0; i < leansA.Count; i++)
        {
            if (leansA[i].Entity != leansB[i].Entity) throw new InvalidOperationException($"tick {t}: lean {i} on different entities");
            var lean = Bound(leansA[i].Entity) ? leansB[i] : leansA[i];
            events = events * 31 + lean.Value + (uint)lean.Entity;
        }
        for (var i = 0; i < marksA.Count; i++)
        {
            if (marksA[i].Entity != marksB[i].Entity) throw new InvalidOperationException($"tick {t}: mark {i} on different entities");
            var mark = Bound(marksA[i].Entity) ? marksB[i] : marksA[i];
            events = events * 7 + mark.Value + (uint)mark.Entity;
        }
    }
    var a = plain.Kinds.Column<Body>();
    var b = held.Kinds.Column<Body>();
    var hash = events;
    for (var e = 0; e < entities; e++) hash = Fold(hash, Bound(e) ? b[e] : a[e]);
    Console.WriteLine($"{args[0]} {config} entities={entities} ticks={ticks} hash={hash:x16}");
    return 0;
}

sealed class Sim : IDisposable
{
    readonly TimelineWorld _world;
    readonly PlaybackTable _players;
    readonly Events<float> _leans;
    readonly Events<int> _marks;
    readonly ushort _id;
    readonly int _period;
    public readonly KindStore Kinds;

    public Sim(byte[] library, int entities, ushort id, int period)
    {
        _world = new TimelineWorld(library);
        _players = new PlaybackTable(entities);
        Kinds = new KindStore(_world, _players);
        _leans = new Events<float>(entities);
        _marks = new Events<int>(entities);
        _id = id;
        _period = period;
        for (var e = 0; e < entities; e++) _players.Start(e, id, (ushort)(e % period));
    }

    public (List<(int Entity, uint Value)> Leans, List<(int Entity, uint Value)> Marks) Step(int t)
    {
        if (_id == 1)
            for (var e = (_period - t % _period) % _period; e < _players.EntityCapacity; e += _period)
                _players.Start(e, _id);
        _world.ApplyRequests(_players);
        new Posing { Leans = _leans.Writer, Marks = _marks.Writer }.Run(_world, _players, true);
        var leans = new List<(int, uint)>();
        var marks = new List<(int, uint)>();
        foreach (var lean in _leans.Drain()) leans.Add((lean.Entity.Index, (uint)BitConverter.SingleToInt32Bits(lean.Value)));
        foreach (var mark in _marks.Drain()) marks.Add((mark.Entity.Index, (uint)mark.Value));
        _world.Tick(_players, true);
        new Tl.Generated.TlAuto_ParamsFed().Run(_world, _players, true);
        return (leans, marks);
    }

    public void Dispose()
    {
        _leans.Dispose();
        _marks.Dispose();
        Kinds.Dispose();
        _players.Dispose();
        _world.Dispose();
    }
}
