using KindPure;
using Tl;

namespace TimeAsMath;

public sealed class Today : IDisposable
{
    public static readonly string[] KindNames = typeof(Movement).Assembly.GetTypes()
        .Where(static t => t.Namespace == "KindPure" && t.IsDefined(typeof(TimelineKindAttribute), false))
        .Select(static t => t.FullName!).OrderBy(static n => n, StringComparer.Ordinal).ToArray();

    public readonly TimelineWorld World;
    public readonly PlaybackTable Players;
    public readonly KindStore Store;
    public readonly Motion[] Motion;
    public readonly Stamina[] Stamina;
    public readonly Health[] Health;
    public readonly WalkStat[] Walk;
    public readonly JumpPower[] Jump;

    public Today(byte[] library, int entities, int capacity)
    {
        World = new TimelineWorld(library);
        Players = new PlaybackTable(entities, capacity);
        var reach = new ulong[entities];
        Array.Fill(reach, (1ul << KindNames.Length) - 1);
        Store = new KindStore(World, Players, KindNames, reach);
        Motion = new Motion[entities];
        Stamina = new Stamina[entities];
        Health = new Health[entities];
        Walk = new WalkStat[entities];
        Jump = new JumpPower[entities];
        Array.Fill(Walk, new WalkStat { Value = 1f });
        Array.Fill(Jump, new JumpPower { Value = 1f });
    }

    public void Tick(bool forward = true)
    {
        World.Tick(Players, forward);
        new Movement { Motion = Motion, WalkStat = Walk, JumpPower = Jump, Stamina = Stamina }.Run(World, Players, forward);
        new Vitals { Health = Health }.Run(World, Players, forward);
    }

    public void Dispose()
    {
        Store.Dispose();
        Players.Dispose();
        World.Dispose();
    }
}
