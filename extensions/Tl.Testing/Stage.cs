using Tl.Gen.Tlb;

namespace Tl.Testing;

public delegate void TickOfYours(TimelineWorld world, PlaybackTable players, KindStore kinds, bool forward);

public sealed class Stage
{
    internal readonly List<TypedTrack> Tracks = [];
    internal readonly List<TypedMarker> Markers = [];
    internal readonly List<Action<KindStore>> Given = [];
    internal readonly List<TickOfYours> Ticks = [];
    internal readonly List<IKept> Kept = [];

    public int Player => 0;

    public int Capacity => 8;

    public Stage Play<T>(in T clip, int start = 3, int length = 8) where T : unmanaged => Play(default(TlNoSettings<T>), clip, start, length);

    public Stage Play<TSettings, T>(in TSettings settings, in T clip, int start = 3, int length = 8)
        where TSettings : unmanaged, IBlend<T>
        where T : unmanaged
    {
        var track = new TypedTrack { Type = typeof(TSettings), Data = typeof(TSettings) == typeof(TlNoSettings<T>) ? null : Bytes(settings) };
        track.Clips.Add(new TypedClip { Type = typeof(T), Start = (uint)start, End = (uint)(start + length), Data = Bytes(clip) });
        Tracks.Add(track);
        return this;
    }

    public Stage Mark<T>(in T marker, int tick = 3) where T : unmanaged
    {
        Markers.Add(new TypedMarker { Type = typeof(T), Tick = (uint)tick, Data = Bytes(marker) });
        return this;
    }

    public Stage Give<T>(T value, int entity = 0) where T : unmanaged
    {
        Given.Add(kinds => kinds.Column<T>()[entity] = value);
        return this;
    }

    public Stage Keep<T>(T[] values) where T : unmanaged
    {
        Kept.Add(new Kept<T>(values));
        return this;
    }

    public Stage EachTick(TickOfYours run)
    {
        Ticks.Add(run);
        return this;
    }

    internal IEnumerable<Type> Types => Tracks.SelectMany(track => track.Clips.Select(clip => clip.Type).Append(track.Type)).Concat(Markers.Select(marker => marker.Type));

    internal int End => Math.Max(Tracks.SelectMany(track => track.Clips).Select(clip => (int)clip.End).DefaultIfEmpty().Max(), Markers.Select(marker => (int)marker.Tick + 1).DefaultIfEmpty().Max());

    internal bool HasClip(Type clip, Type[]? p = null) =>
        (p?.Length is null or 1) && Markers.Any(m => m.Type == clip)
        || Tracks.Any(t => (p == null || p.Length == 2 && t.Type == p[0]) && t.Clips.Any(c => c.Type == clip && c.Start < c.End));

    internal void Repeat(int copies)
    {
        var once = Tracks.ToArray();
        for (var copy = 1; copy < copies; copy++)
            foreach (var track in once)
            {
                var later = new TypedTrack { Type = track.Type, Data = track.Data };
                foreach (var clip in track.Clips) later.Clips.Add(new TypedClip { Type = clip.Type, Data = clip.Data, Start = clip.Start + (uint)copy * 2, End = clip.End + (uint)copy * 2 });
                Tracks.Add(later);
            }
    }

    internal static byte[] Bytes<T>(T value) where T : unmanaged => System.Runtime.InteropServices.MemoryMarshal.AsBytes([value]).ToArray();
}
