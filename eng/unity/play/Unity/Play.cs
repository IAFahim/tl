using System;
using System.IO;
using System.Linq;
using Tl.Gen.Tlb;
using Tl.Unity;
using Unity.Entities;

public static class Play
{
    public static void Main(string[] args)
    {
        var library = File.ReadAllBytes(args[1]);
        var scene = TlScene.Read(File.ReadAllBytes(args[0]), BakerAssemblyResolver.FromAssemblies(TlAssemblies.Loaded()), TlScene.ManifestOf(library, out _));
        var steps = int.Parse(args[2]);
        using var output = new StreamWriter(args[3]);
        var hash = TlSceneRun.Run(Data(scene), library, steps, (step, value) => output.WriteLine($"step {step} hash={value}"));
        output.WriteLine($"hash={hash} steps={steps} entities={scene.Entities.Count}");
        var games = args.Skip(4).ToHashSet();
        var own = TlAssemblies.Loaded().Where(a => games.Contains(a.GetName().Name)).SelectMany(static a => a.GetTypes())
            .Where(static t => !t.IsAbstract && t.Namespace != "Tl.Generated" && (typeof(ISystem).IsAssignableFrom(t) || typeof(ComponentSystemBase).IsAssignableFrom(t))).ToLookup(Under);
        if (own[true].Any()) Console.WriteLine("note: the game's own systems that ran: " + string.Join(", ", own[true].Select(static t => t.FullName)));
        if (own[false].Any()) Console.WriteLine("note: not run, because they are not in TlSimulationGroup: " + string.Join(", ", own[false].Select(static t => t.FullName)));
    }

    static bool Under(Type type)
    {
        for (; type != null; type = type.GetCustomAttributes(typeof(UpdateInGroupAttribute), true).Cast<UpdateInGroupAttribute>().FirstOrDefault()?.GroupType)
            if (type == typeof(Tl.TlSimulationGroup)) return true;
        return false;
    }

    static TlSceneData Data(TlScene scene)
    {
        var data = new TlSceneData();
        data.Columns.AddRange(scene.Columns.Select(static t => t.FullName));
        foreach (var entity in scene.Entities)
        {
            var item = new TlSceneData.EntityData { Name = entity.Name ?? "" };
            item.States.AddRange(entity.States.Select(static s => new TlSceneData.State(s.Type.FullName, s.Bytes)));
            item.Plays.AddRange(entity.Play.Select(static p => new TlSceneData.Play(p.Timeline, p.Tick)));
            data.Entities.Add(item);
        }
        data.Requests.AddRange(scene.Requests.Select(static r => new TlSceneData.Request(r.Step, r.Entity, r.Op, r.Target, r.Value)));
        data.Turns.AddRange(scene.Direction.Select(static d => new TlSceneData.Turn(d.Step, d.Forward)));
        return data;
    }
}
