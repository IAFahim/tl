using System.Reflection;
using System.Text.Json.Nodes;
using ParamGame;
using Tl;
using Tl.Params;

if (args.Length != 4 || args[0] is not ("loop" or "act"))
{
    Console.Error.WriteLine("Usage: ParamsFed <loop|act> <rebaked|rebaked-off|rebaked-row|chained|chained-empty|chained-few|chained-half|chained-all> <entities> <ticks>");
    return 1;
}
var config = args[1];
var entities = int.Parse(args[2]);
var ticks = int.Parse(args[3]);
var project = Path.Combine(AppContext.BaseDirectory, "Timelines", "tl.project.json");
string[] game = [typeof(Body).Assembly.Location];
var rebaked = config.StartsWith("rebaked", StringComparison.Ordinal);
var row = new Dictionary<string, JsonNode?> { ["jump_height"] = 7.0, ["can_come_back"] = false, ["chime_count"] = 3, ["chime_tone"] = "High", ["lean_angle"] = 6.5 };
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
    var every = config switch { "chained-few" => 1000, "chained-half" => 2, "chained-all" => 1, _ => 0 };
    string[] names = ["jump_height", "can_come_back", "chime_count", "chime_tone", "lean_angle"];
    int[] slots = [BitConverter.SingleToInt32Bits(7f), 0, 3, 2, BitConverter.SingleToInt32Bits(6.5f)];
    var layout = table.AddLayout(names.Select(n => (ushort)world.ParamOf(n)).ToArray());
    for (var e = 0; every != 0 && e < entities; e += every)
    {
        table.SetLayout(e, layout);
        unsafe
        {
            var values = table.ValuesOf(e);
            for (var s = 0; s < slots.Length; s++) values[s] = slots[s];
        }
    }
}
var id = args[0] == "loop" ? (ushort)2 : (ushort)1;
var period = id == 2 ? 50 : 160;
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
foreach (var b in kinds.Column<Body>())
    hash = ((((hash * 31 + (uint)BitConverter.SingleToInt32Bits(b.X)) * 31 + (uint)BitConverter.SingleToInt32Bits(b.Y)) * 31 + (uint)BitConverter.SingleToInt32Bits(b.Z)) * 31 + (uint)BitConverter.SingleToInt32Bits(b.W)) * 31 + (uint)(b.Hops ^ b.Rings ^ b.Tolls);
Console.WriteLine($"{args[0]} {config} entities={entities} ticks={ticks} hash={hash:x16}");
return 0;
