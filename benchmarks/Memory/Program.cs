using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using MemoryBench;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var mode = args.Length > 0 ? args[0] : "";
var shapes = Arg("--shapes", "10000x4,10000x40").Split(',').Select(static s => s.Split('x')).Select(static s => (Entities: int.Parse(s[0]), Active: int.Parse(s[1]))).ToArray();
var edits = double.Parse(Arg("--edits", mode == "rollback" ? "1" : "0"));
var ticks = int.Parse(Arg("--ticks", mode == "rollback" ? "1000" : "300"));
var receipt = Arg("--json", "");
var rows = new List<object>();
foreach (var (entities, active) in shapes)
{
    IScene Open() => new Loops(entities, active, edits);
    switch (mode)
    {
        case "bytes": { var bytes = Bytes.Of(Open, ticks); bytes.Print(Console.Out); rows.Add(bytes); break; }
        case "rollback": { var rollback = Rollback.Of(Open, ticks); rollback.Print(Console.Out); rows.Add(rollback); break; }
        default: Console.Error.WriteLine("Memory bytes|rollback [--shapes 10000x4,10000x40] [--edits 1] [--ticks 1000] [--json rows.json]"); return 2;
    }
}
if (receipt.Length > 0) File.WriteAllText(receipt, JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } }));
return 0;

string Arg(string name, string fallback)
{
    var at = Array.IndexOf(args, name);
    return at >= 0 && at + 1 < args.Length ? args[at + 1] : fallback;
}
