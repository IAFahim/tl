using System.Runtime.InteropServices;
using Tl;
using Tl.Gen.Tlb;

#if FIGHT_FUSED
namespace FightFused;
#else
namespace Fight;
#endif

sealed record TrackKind(string Name, bool Decides, Type Type, Func<byte[], byte[]> Quiet);

static class Tracks
{
    public static readonly TrackKind[] All =
    [
        Track<AnimationClip>("animation", false, static clip => clip),
        Track<RootMotionClip>("motion", true, static clip => clip with { MetresPerSecond = default }),
        Track<ImpulseClip>("impulse", true, static clip => default),
        Track<BlowClip>("blow", true, static clip => clip),
        Track<InputWindowClip>("window", true, static clip => clip),
        Track<GuardClip>("guard", true, static clip => clip),
#if FIGHT_FUSED
        Track<HarmClip>("harm", true, static clip => default),
#else
        Track<HarmOverTimeClip>("harm", true, static clip => clip with { Amount = 0 }),
#endif
        Track<BoonClip>("boon", true, static clip => default),
        Track<CostClip>("cost", true, static clip => default),
        Track<CueClip>("cue", false, static clip => clip),
        Track<GlowClip>("glow", false, static clip => clip with { Value = 0f }),
#if !FIGHT_FUSED
        new("footstep", false, typeof(FootMarker), static data => data),
#endif
    ];

    static TrackKind Track<TClip>(string name, bool decides, Func<TClip, TClip> quiet) where TClip : unmanaged => new(name, decides, typeof(TlNoSettings<TClip>), data =>
    {
        var clip = quiet(MemoryMarshal.Read<TClip>(data));
        return MemoryMarshal.AsBytes(new ReadOnlySpan<TClip>(in clip)).ToArray();
    });

    public static TrackKind[] Of(IEnumerable<string> names) => [.. names.Select(static name => All.FirstOrDefault(k => k.Name == name) ?? throw new ArgumentException($"No track kind '{name}'. The kinds are {string.Join(", ", All.Select(static k => k.Name))}."))];

    public static int Double(TypedTimeline timeline, TrackKind kind)
    {
        var tracks = timeline.Tracks.FindAll(t => t.Type == kind.Type);
        var markers = timeline.Markers.FindAll(m => m.Type == kind.Type);
        foreach (var track in tracks)
        {
            var copy = new TypedTrack { Name = track.Name + "Again", Type = track.Type, Data = track.Data };
            copy.Clips.AddRange(track.Clips.Select(c => new TypedClip { Type = c.Type, Start = c.Start, End = c.End, Data = kind.Quiet(c.Data!) }));
            timeline.Tracks.Add(copy);
        }
        timeline.Markers.AddRange(markers.Select(m => new TypedMarker { Type = m.Type, Tick = m.Tick, Data = kind.Quiet(m.Data!) }));
        return tracks.Count + markers.Count;
    }

    public static int Remove(TypedTimeline timeline, TrackKind kind) => timeline.Tracks.RemoveAll(t => t.Type == kind.Type) + timeline.Markers.RemoveAll(m => m.Type == kind.Type);
}
