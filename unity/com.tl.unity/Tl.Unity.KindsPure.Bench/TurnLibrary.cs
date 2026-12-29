using System;
using System.Collections.Generic;
using Tl.Gen.Tlb;

namespace KindPure
{
    public static class TurnLibrary
    {
        public const ushort Lap = 1, Opening = 2, Tens = 3;

        public static byte[] Bake()
        {
            var timelines = new[] { Digits("a-lap", 8, true, null), Digits("b-opening", 3, false, "a-lap"), Digits("c-tens", 8, false, null) };
            var names = new List<string>();
            foreach (var timeline in timelines) names.Add(timeline.Name);
            var manifest = LibraryBake.Manifest(names, new List<string>(), 60);
            var kinds = LibraryBake.Kinds(new[] { typeof(StatTrack).Assembly });
            var parts = new List<global::Tl.LibraryPart>();
            foreach (var timeline in timelines)
            {
                var tlb = LibraryBake.BakeTyped(timeline, manifest);
                parts.Add(new global::Tl.LibraryPart { Name = timeline.Name, Tlb = tlb, Kinds = LibraryBake.KindPayload(timeline.Name, tlb, kinds), Next = (ushort)global::Tl.LibraryAssembler.NextOf(tlb) });
            }
            return global::Tl.LibraryAssembler.Assemble(parts, 60, global::Tl.LibrarySettings.Default);
        }

        static TypedTimeline Digits(string name, uint duration, bool loops, string next)
        {
            var timeline = new TypedTimeline { Name = name, Duration = duration, Loops = loops, Next = next };
            var track = new TypedTrack { Name = "t0", Type = typeof(StatTrack), Data = BitConverter.GetBytes(1f) };
            var delta = 1;
            for (uint tick = 0; tick < duration; tick++, delta *= 10)
                track.Clips.Add(new TypedClip { Type = typeof(StatClip), Start = tick, End = tick + 1, Data = BitConverter.GetBytes(delta) });
            timeline.Tracks.Add(track);
            return timeline;
        }
    }
}
