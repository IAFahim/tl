using OnDemandHost;
using Tl.OnDemand.Bench;

(string Name, uint Seed, int Timelines, bool Whole, bool Chains, int Playing, int Steps)[] games =
[
    ("whole", 11, 120, true, false, 4, 300),
    ("fractions", 12, 120, false, false, 4, 300),
    ("crowd", 13, 120, true, false, 90, 75),
    ("chains", 14, 400, true, true, 2, 300),
];

if (args.Length == 2 && args[0] == "export")
{
    var expected = new List<string>();
    foreach (var game in games)
    {
        var library = Library.Bake(game.Seed, game.Timelines, game.Whole, game.Chains);
        File.WriteAllBytes(Path.Combine(args[1], $"game-{game.Name}.bytes"), library);
        expected.AddRange(Game.Run(game.Name, library, game.Timelines, game.Playing, game.Steps, new TableHost()));
    }
    File.WriteAllLines(Path.Combine(args[1], "games.txt"), games.Select(static g => $"{g.Name} {g.Timelines} {g.Playing} {g.Steps}"));
    File.WriteAllLines(Path.Combine(args[1], "expected.txt"), expected);
    File.WriteAllBytes(Path.Combine(args[1], "speed.bytes"), Shape.Library(new ShapeOptions(1)));
    Console.WriteLine($"exported {games.Length} games with {expected.Count} states");
}
else if (args.Length is 1 or 2 && args[0] == "measure")
{
    foreach (var shape in (args.Length == 2 ? args[1] : Speed.Shapes).Split(','))
        Speed.Measure(Shape.Library(new ShapeOptions(1)), shape, [(".NET", new TableHost())], static line => Console.WriteLine("ONDEMAND " + line));
}
else
{
    Console.Error.WriteLine("usage: export <folder> | measure [shapes]");
    return 2;
}
return 0;
