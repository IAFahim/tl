using System.Reflection;
using System.Reflection.Emit;
using Tl.Gen.Tlb;

namespace Tl.Testing;

sealed class Rehearsal : IDisposable
{
    const string Name = "sample";

    readonly Stage stage = new();
    readonly TimelineWorld world;
    readonly PlaybackTable players;
    readonly KindStore kinds;
    readonly List<TickOfYours> systems;
    readonly ushort sample;
    RewindBuffer? buffer;
    long recorded;

    public Rehearsal(Action<Stage> play, uint rate, bool loops, int copies)
    {
        play(stage);
        stage.Repeat(copies);
        var used = Libraries.Behind(stage.Types.Select(type => type.Assembly).Append(play.Method.DeclaringType!.Assembly));
        world = new TimelineWorld(Bake(used, rate, loops ? (uint)End + 2 : ushort.MaxValue / 2, loops));
        players = new PlaybackTable(stage.Capacity);
        kinds = new KindStore(world, players);
        sample = world.Find(Name);
        systems = stage.Ticks.Count > 0 ? stage.Ticks : used.Select(MadeFor).OfType<TickOfYours>().ToList();
        Step();
        foreach (var give in stage.Given) give(kinds);
        players.Start(stage.Player, sample);
    }

    public int End => stage.End;

    public bool Plays(Type clip) => stage.Plays(clip) || clip.IsDefined(typeof(TlKindAttribute));

    public bool PlaysClip(Type type) => stage.Tracks.Any(track => track.Clips.Any(clip => clip.Type == type && clip.Start < clip.End))
        || stage.Markers.Any(marker => marker.Type == type);

    public void Step(bool isForward = true)
    {
        world.Tick(players, isForward);
        foreach (var run in systems) run(world, players, kinds, isForward);
        buffer?.Record();
    }

    public void SetSpeed(int sixteenths) => players.SetSpeed(stage.Player, sample, (ushort)sixteenths);

    public WorldState Look()
        => new([.. stage.Kept.Select(kept => (kept.Type, kept.Copy())), .. kinds._columns.Select(column => (column.Key, Column.Of(column.Key, column.Value, players.EntityCapacity)))]);

    public void Record(int ticks)
    {
        buffer = new RewindBuffer(players, ticks);
        foreach (var kept in stage.Kept) kept.Keep(buffer);
        recorded = buffer.Now;
    }

    public bool GoTo(int tick) => buffer!.GoTo(recorded + tick);

    public void PlayOnFrom(int tick) => buffer!.Rewind(recorded + tick);

    public void Dispose()
    {
        buffer?.Dispose();
        kinds.Dispose();
        players.Dispose();
        world.Dispose();
    }

    byte[] Bake(Assembly[] used, uint rate, uint duration, bool loops)
    {
        var timeline = new TypedTimeline { Name = Name, Duration = duration, Loops = loops };
        timeline.Tracks.AddRange(stage.Tracks);
        timeline.Markers.AddRange(stage.Markers);
        var tlb = LibraryBake.BakeTyped(timeline, LibraryBake.Manifest([Name], [], rate));
        var part = new LibraryPart { Name = Name, Tlb = tlb, Kinds = LibraryBake.KindPayload(Name, tlb, LibraryBake.Kinds(used)) };
        return LibraryAssembler.Assemble([part], rate, LibrarySettings.Default);
    }

    static TickOfYours? MadeFor(Assembly library)
    {
        var name = string.Concat(library.GetName().Name!.Select(letter => char.IsLetterOrDigit(letter) ? letter : '_'));
        var system = library.GetType("Tl.Generated.TlAuto_" + name);
        var run = system?.GetMethod("Run", [typeof(TimelineWorld), typeof(PlaybackTable), typeof(bool)]);
        if (run == null) return null;
        var made = new DynamicMethod("Run", null, [typeof(TimelineWorld), typeof(PlaybackTable), typeof(KindStore), typeof(bool)], library.ManifestModule, true);
        var il = made.GetILGenerator();
        var one = il.DeclareLocal(system!);
        il.Emit(OpCodes.Ldloca, one);
        il.Emit(OpCodes.Initobj, system!);
        il.Emit(OpCodes.Ldloca, one);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Ldarg_3);
        il.Emit(OpCodes.Call, run);
        il.Emit(OpCodes.Ret);
        return made.CreateDelegate<TickOfYours>();
    }
}
