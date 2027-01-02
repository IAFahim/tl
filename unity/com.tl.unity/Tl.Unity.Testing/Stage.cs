using System;
using System.Collections.Generic;
using System.Linq;
using Tl.Gen.Tlb;
using Tl.Unity;
using Unity.Entities;
using Unity.Transforms;

namespace Tl.Testing
{
    public sealed class Stage
    {
        internal readonly List<Entity> SetupSpawns = new List<Entity>();
        internal readonly List<TypedTrack> Tracks = new List<TypedTrack>();
        internal readonly List<TypedMarker> Markers = new List<TypedMarker>();
        internal readonly List<Func<TlRewindBuffer, TlRewindBuffer>> Kept = new List<Func<TlRewindBuffer, TlRewindBuffer>>();

        internal Stage(EntityManager entities)
        {
            Entities = entities;
            Player = Spawn("Player", typeof(LocalTransform));
        }

        public EntityManager Entities { get; }

        public Entity Player { get; }

        public Entity Spawn(string name, params ComponentType[] components)
        {
            var made = Entities.CreateEntity(components);
            SetupSpawns.Add(made);
            Entities.SetName(made, name);
            if (Entities.HasComponent<LocalTransform>(made)) Entities.SetComponentData(made, LocalTransform.Identity);
            return made;
        }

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

        public Stage Keep(Func<TlRewindBuffer, TlRewindBuffer> keep)
        {
            Kept.Add(keep);
            return this;
        }

        internal IEnumerable<Type> Types => Tracks.SelectMany(track => track.Clips.Select(clip => clip.Type).Append(track.Type)).Concat(Markers.Select(marker => marker.Type));

        internal int End => Math.Max(Tracks.SelectMany(track => track.Clips).Select(clip => (int)clip.End).DefaultIfEmpty().Max(), Markers.Select(marker => (int)marker.Tick + 1).DefaultIfEmpty().Max());

        internal bool HasClip(Type clip, Type[] p = null) =>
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

        static unsafe byte[] Bytes<T>(T value) where T : unmanaged
        {
            var bytes = new byte[sizeof(T)];
            fixed (byte* at = bytes) *(T*)at = value;
            return bytes;
        }
    }
}
