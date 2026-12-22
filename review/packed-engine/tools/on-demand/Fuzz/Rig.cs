using System; using System.Linq; using Tl; using Tl.Gen.Tlb;
namespace Game;
public static class Rig
{
    static byte[] Raw<T>(T value) where T : unmanaged => System.Runtime.InteropServices.MemoryMarshal.AsBytes(new Span<T>(ref value)).ToArray();
    static TypedTrack Track<T>(Random r, int duration, Func<T> clip) where T : unmanaged
    {
        var track = new TypedTrack { Type = typeof(TlNoSettings<T>), Data = Raw(default(TlNoSettings<T>)) };
        for (var at = r.Next(1 + duration / 3); at < duration && track.Clips.Count < 5;)
        {
            var end = Math.Min(duration, at + 1 + r.Next(1 + duration / 2));
            track.Clips.Add(new TypedClip { Type = typeof(T), Start = (uint)at, End = (uint)end, Data = Raw(clip()) });
            at = end + r.Next(1 + duration / 5);
        }
        return track;
    }
    static byte[] Make(Random r, int count)
    {
        var names = Enumerable.Range(1, count).Select(static i => $"line{i}").ToList();
        var channels = new System.Collections.Generic.List<string> { "body" };
        var manifest = LibraryBake.Manifest(names, channels, 60);
        var kinds = LibraryBake.Kinds([typeof(View).Assembly]);
        var parts = new System.Collections.Generic.List<LibraryPart>();
        for (var i = 0; i < count; i++)
        {
            var duration = r.Next(5) == 0 ? 60 + r.Next(80) : 2 + r.Next(24);
            var line = new TypedTimeline { Name = names[i], Duration = (uint)duration };
            switch (r.Next(5)) { case 0 or 1: line.Loops = true; break; case 2: line.Hold = true; break; case 3: line.Next = names[r.Next(count)]; break; }
            if (r.Next(4) == 0) line.Channel = "body";
            for (var n = 1 + r.Next(3); n > 0; n--) line.Tracks.Add(TRACKS);
            var tlb = LibraryBake.BakeTyped(line, manifest);
            parts.Add(new LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        var settings = LibrarySettings.Default; settings.ChannelCount = 1; settings.StackDepth = 8;
        return LibraryAssembler.Assemble(parts, 60, settings);
    }
    static string Show(object v)
    {
        var t = v.GetType();
        if (t.IsPrimitive) return v is float f ? f.ToString("R") : v.ToString();
        return "{" + string.Join(" ", t.GetFields().Where(static f => !f.IsStatic).Select(f => f.Name + "=" + Show(f.GetValue(v)))) + "}";
    }
    static bool Same(object a, object b, double peak)
    {
        var t = a.GetType();
        if (a is float x) return x.Equals((float)b) || Math.Abs(x - (float)b) <= 1e-2 + 1e-4 * peak;
        if (t.IsPrimitive) return a.Equals(b);
        foreach (var f in t.GetFields()) if (!f.IsStatic && !Same(f.GetValue(a), f.GetValue(b), peak)) return false;
        return true;
    }
    public static string Go(int seed)
    {
        var r = new Random(seed);
        var count = 1 + r.Next(5);
        var library = Make(r, count);
        using var world = new TimelineWorld(library);
        using var players = new PlaybackTable(1, 8);
        using var kinds = new KindStore(world, players);
        using var other = new TimelineWorld(library);
        using var table = new OnDemandTable<View>(other, 1, 1 + r.Next(4), 6);
        var aShine = new Shine[1]; var aArmor = new Armor[1];
        var log = "";
        double peak = 0;
        void Both(Action<Requests> send) { send(world.Requests(players).For(0, -1)); send(table[0]); }
        for (var tick = 0; tick < 130; tick++)
        {
            if (tick == 0 || r.Next(14) == 0)
            {
                Shine s = new() { Value = r.Next(1, 7), Peak = r.Next(1, 7), Soft = r.Next(4) * .5f, Seen = (byte)r.Next(8), Up = r.Next(2) == 0, Big = r.Next(9) };
                Armor a = new() { Value = r.Next(-2, 7), Rate = r.Next(4) * .5f };
                aShine[0] = s; aArmor[0] = a; table.Write(0, s); table.Write(0, a);
                log += $"t{tick} write {Show(s)} {Show(a)}\n";
            }
            for (var n = tick == 0 ? 2 : r.Next(9) == 0 ? 1 + r.Next(3) : 0; n > 0; n--)
            {
                var line = (ushort)(1 + r.Next(count)); var at = (ushort)r.Next(20); var on = r.Next(2) == 0; var speed = (ushort)(r.Next(3) == 0 ? 16 : r.Next(0, 90));
                switch (tick == 0 ? 0 : r.Next(14))
                {
                    case < 6: log += $"t{tick} start {line}\n"; Both(q => q.Start(line)); break;
                    case 6: log += $"t{tick} start {line} at {at}\n"; Both(q => q.Start(line, at)); break;
                    case 7: log += $"t{tick} stop {line}\n"; Both(q => q.Stop(line)); break;
                    case 8: log += $"t{tick} pause {line}\n"; Both(q => q.Pause(line)); break;
                    case 9 or 10: log += $"t{tick} resume {line}\n"; Both(q => q.Resume(line)); break;
                    case 11: log += $"t{tick} reverse {line} {on}\n"; Both(q => q.Reverse(line, on)); break;
                    case 12: log += $"t{tick} speed {line} {speed}\n"; Both(q => q.SetSpeed(line, speed)); break;
                    default: log += $"t{tick} seek {line} {at}\n"; Both(q => q.Seek(line, at)); break;
                }
            }
            string A = null, B = null;
            try { world.Tick(players); new Tl.Generated.AUTO { FIELDS }.Run(world, players); } catch (Exception e) { A = e.GetType().Name; }
            try { table.Tick(); } catch (Exception e) { B = e.GetType().Name; }
            if (A != null || B != null) return A != null ? null : log + $"t{tick}: only on demand threw {B}";
            foreach (var v in new double[] { aShine[0].Soft }) if (Math.Abs(v) > peak) peak = Math.Abs(v);
            if (peak > 1e7 || double.IsNaN(aShine[0].Soft)) return null;
            if (r.Next(3) != 0) continue;
            View today = new() { Shine = aShine[0], Armor = aArmor[0] }, here;
            try { here = r.Next(2) == 0 ? table.Read<View>(0) : new() { Shine = table.Read<Shine>(0), Armor = table.Read<Armor>(0) }; } catch (Exception e) { return log + $"t{tick}: READ THREW {e.GetType().Name}: {e.Message}"; }
            if (!Same(today, here, peak)) return log + $"after tick {tick + 1}:\n  today {Show(today)}\n  here  {Show(here)}";
        }
        return null;
    }
}
