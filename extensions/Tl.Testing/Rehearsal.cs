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
    readonly Assembly[] used;
    readonly Dictionary<Type, EventOutput> outputs = new();
    readonly Type[] events;
    public int[] Delivered { get; }
    public bool UsesCustomTick => stage.Ticks.Count != 0;
    RewindBuffer? buffer;
    long recorded;

    public Rehearsal(Action<Stage> play, uint rate, bool loops, int copies, Type[] events, Func<Type, bool>? keep = null)
    {
        play(stage);
        stage.Repeat(copies);
        used = Libraries.Behind(stage.Types.Select(type => type.Assembly).Append(play.Method.DeclaringType!.Assembly));
        world = new TimelineWorld(Bake(used, rate, loops ? (uint)End + 2 : ushort.MaxValue / 2, loops, keep));
        players = new PlaybackTable(stage.Capacity);
        kinds = new KindStore(world, players);
        sample = world.Find(Name);
        this.events = events;
        Delivered = new int[events.Length];
        try
        {
            foreach (var type in events)
                outputs.Add(type, (EventOutput)Activator.CreateInstance(typeof(EventOutput<>).MakeGenericType(type.GenericTypeArguments), nonPublic: true)!);
            systems = UsesCustomTick ? stage.Ticks : used.Select(MadeFor).OfType<TickOfYours>().ToList();
            Step();
            Array.Clear(Delivered);
            foreach (var give in stage.Given) give(kinds);
            players.Start(stage.Player, sample);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public int End => stage.End;

    public static bool IsEvent(Type type) => type.IsConstructedGenericType && type.GetGenericTypeDefinition() == typeof(Events<>);

    public bool Plays(Type clip) => stage.Plays(clip) || clip.IsDefined(typeof(TlKindAttribute)) && (UsesCustomTick || GoesBack.Runs(clip, stage, used));

    public bool PlaysClip(Type type) => stage.Tracks.Any(track => track.Clips.Any(clip => clip.Type == type && clip.Start < clip.End))
        || stage.Markers.Any(marker => marker.Type == type);

    public void Step(bool isForward = true)
    {
        world.Tick(players, isForward);
        foreach (var run in systems) run(world, players, kinds, isForward);
        Deliveries();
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

    public bool GoTo(int tick)
    {
        var moved = buffer!.GoTo(recorded + tick);
        Deliveries();
        return moved;
    }

    public void PlayOnFrom(int tick)
    {
        buffer!.Rewind(recorded + tick);
        Deliveries();
    }

    void Deliveries()
    {
        for (var i = 0; i < events.Length; i++) Delivered[i] = outputs[events[i]].Take(stage.Player);
    }

    public void Dispose()
    {
        foreach (var output in outputs.Values) output.Dispose();
        buffer?.Dispose();
        kinds.Dispose();
        players.Dispose();
        world.Dispose();
    }

    byte[] Bake(Assembly[] used, uint rate, uint duration, bool loops, Func<Type, bool>? keep)
    {
        var timeline = new TypedTimeline { Name = Name, Duration = duration, Loops = loops };
        GoesBack.Fill(timeline, stage, keep);
        var tlb = LibraryBake.BakeTyped(timeline, LibraryBake.Manifest([Name], [], rate));
        var part = new LibraryPart { Name = Name, Tlb = tlb, Kinds = LibraryBake.KindPayload(Name, tlb, LibraryBake.Kinds(used)) };
        return LibraryAssembler.Assemble([part], rate, LibrarySettings.Default);
    }

    TickOfYours? MadeFor(Assembly library)
    {
        var name = string.Concat(library.GetName().Name!.Select(letter => char.IsLetterOrDigit(letter) ? letter : '_'));
        var system = library.GetType("Tl.Generated.TlAuto_" + name);
        var run = system?.GetMethod("Run", [typeof(TimelineWorld), typeof(PlaybackTable), typeof(bool)]);
        if (system == null || run == null) return null;
        var fields = system.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Where(field => outputs.ContainsKey(field.FieldType)).ToArray();
        var writers = fields.Select(field => outputs[field.FieldType].Writer).ToArray();
        var made = new DynamicMethod("Run", null, [typeof(object[]), typeof(TimelineWorld), typeof(PlaybackTable), typeof(KindStore), typeof(bool)], library.ManifestModule, true);
        var il = made.GetILGenerator();
        var one = il.DeclareLocal(system);
        il.Emit(OpCodes.Ldloca, one);
        il.Emit(OpCodes.Initobj, system);
        for (var i = 0; i < fields.Length; i++)
        {
            il.Emit(OpCodes.Ldloca, one);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldc_I4, i);
            il.Emit(OpCodes.Ldelem_Ref);
            il.Emit(OpCodes.Unbox_Any, fields[i].FieldType);
            il.Emit(OpCodes.Stfld, fields[i]);
        }
        il.Emit(OpCodes.Ldloca, one);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Ldarg_2);
        il.Emit(OpCodes.Ldarg_S, (byte)4);
        il.Emit(OpCodes.Call, run);
        il.Emit(OpCodes.Ret);
        return (TickOfYours)made.CreateDelegate(typeof(TickOfYours), writers);
    }

    abstract class EventOutput : IDisposable
    {
        public abstract object Writer { get; }
        public abstract int Take(int player);
        public abstract void Dispose();
    }

    sealed class EventOutput<T> : EventOutput where T : unmanaged
    {
        Events<T> events = new(0);

        public override object Writer => events.Writer;
        public override int Take(int player) => events.Drain().Of(player).Length;
        public override void Dispose() => events.Dispose();
    }
}
