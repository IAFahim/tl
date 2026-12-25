using System;
using System.IO;
using System.Linq;
using FightHost;
using NUnit.Framework;

public sealed class FightCheck
{
    static readonly string Files = Environment.GetEnvironmentVariable("FIGHT_FILES");

    [TestCase("automatic", true)]
    [TestCase("fused", true)]
    [TestCase("fused", false)]
    public void Same(string route, bool packs)
    {
        var version = route == "fused" ? "fused" : "written";
        var library = File.ReadAllBytes(Path.Combine(Files, version + "-library.bytes"));
        var rules = File.ReadAllBytes(Path.Combine(Files, version + "-rules.bytes"));
        var expected = File.ReadAllLines(Path.Combine(Files, version + "-expected.txt"));
        var at = new long[Phase.Count + 1];
        foreach (var shape in File.ReadAllLines(Path.Combine(Files, "shapes.txt")).Where(static l => l.Length != 0).Select(static l => new Shape(l)))
        {
            if (shape.Fighters > 2000) continue;
            var packed = 0L;
            using var fight = version == "fused" ? new FightFused.FightWorld(library, rules, shape, packs) : (IFight)new Fight.FightWorld(library, rules, shape, packs);
            foreach (var line in expected.Where(l => l.StartsWith(shape.Name + " ", StringComparison.Ordinal)))
            {
                var parts = line.Split(new[] { ' ' }, 3);
                while (fight.Step < int.Parse(parts[1]))
                {
                    fight.Run(at, false);
                    packed += fight.Packed();
                }
                Assert.AreEqual(parts[2], fight.Hashes(), route + " " + shape.Name + " after step " + parts[1]);
            }
            Assert.AreEqual(0, fight.Dropped);
            Assert.IsFalse(fight.Full);
            Console.WriteLine(route + (packs ? "" : " with nothing packed") + " " + shape.Name + ": same as .NET, " + (100d * packed / fight.Step / shape.Fighters).ToString("F1") + " % packed");
        }
    }
}
