using System.Diagnostics;
using Tl;

namespace TimeAsMath;

public static class Rewind
{
    const int Window = 8;

    public static int Run()
    {
        const int entities = 10000, active = 40, edits = 100, rounds = 200;
        var library = Shape.Library(new ShapeOptions(1));
        using var tables = new Tables(library, false);
        using var today = new Today(library, entities, active + 8);
        using var journal = new Journal();
        using var crowd = new Crowd(tables, entities, active + 8, journal);
        var random = new Random(5);
        for (var e = 0; e < entities; e++)
            for (var k = 0; k < active; k++)
            {
                var timeline = (ushort)(1 + random.Next(Shape.Timelines));
                var at = (ushort)random.Next(30);
                today.Players.Start(e, timeline, at);
                crowd.Start(e, timeline, at);
            }
        for (var i = 0; i < 40; i++) { today.Tick(); crowd.Tick(); }
        journal.Clear();
        var images = Enumerable.Range(0, Window).Select(static _ => new PlaybackImage()).ToArray();
        var columns = Enumerable.Range(0, Window).Select(_ => (today.Motion.ToArray(), today.Stamina.ToArray(), today.Health.ToArray())).ToArray();
        double save = 0, back = 0, log = 0, scrub = 0;
        long bytes = 0;
        var wrong = 0;
        for (var round = 0; round < rounds; round++)
        {
            for (var i = 0; i < Window; i++)
            {
                var start = Stopwatch.GetTimestamp();
                today.Players.Save(images[i]);
                today.Motion.CopyTo(columns[i].Item1, 0);
                today.Stamina.CopyTo(columns[i].Item2, 0);
                today.Health.CopyTo(columns[i].Item3, 0);
                save += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                for (var n = 0; n < edits; n++)
                {
                    var e = random.Next(entities);
                    var jump = random.Next(1, 9) * 0.25f;
                    today.Jump[e].Value = jump;
                    start = Stopwatch.GetTimestamp();
                    crowd.SetJump(e, jump);
                    log += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                }
                today.Tick();
                crowd.Tick();
            }
            bytes = Math.Max(bytes, journal.Bytes);
            var clock = Stopwatch.GetTimestamp();
            today.Players.Restore(images[0]);
            columns[0].Item1.CopyTo(today.Motion, 0);
            columns[0].Item2.CopyTo(today.Stamina, 0);
            columns[0].Item3.CopyTo(today.Health, 0);
            back += Stopwatch.GetElapsedTime(clock).TotalMilliseconds;
            clock = Stopwatch.GetTimestamp();
            crowd.ScrubTo(crowd.Now - Window);
            scrub += Stopwatch.GetElapsedTime(clock).TotalMilliseconds;
            for (var e = 0; e < entities; e += 97)
            {
                var got = crowd.Read(e);
                today.Jump[e].Value = crowd.JumpOf(e);
                if (got.X != today.Motion[e].X || got.Y != today.Motion[e].Y || got.Stamina != today.Stamina[e].Value || got.Health != today.Health[e].Value) wrong++;
            }
            for (var e = 0; e < entities; e++) today.Jump[e].Value = crowd.JumpOf(e);
        }
        Console.WriteLine($"rollback rows={entities} active={active} edits per tick={edits} window={Window} rounds={rounds} mismatches={wrong}");
        Console.WriteLine($"tl      save per tick {save / rounds / Window:F4} ms, restore 8 ticks {back / rounds:F4} ms");
        Console.WriteLine($"formula edits with journal per tick {log / rounds / Window:F4} ms, scrub back 8 ticks {scrub / rounds:F4} ms, journal for 8 ticks {bytes} B");
        foreach (var image in images) image.Dispose();
        return wrong == 0 ? 0 : 1;
    }
}
