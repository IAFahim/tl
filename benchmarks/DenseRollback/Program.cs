using System.Diagnostics;
using System.Reflection;
using KindPure;
using Tl;
using Tl.Gen.Tlb;

const int Rows = 8192, Slots = 4, Frames = 120, Runs = 5;
var rewind = args.Contains("--deep") ? 24 : 4;
var cadence = args.Contains("--deep") ? 6 : 12;
var library = Bake();
var modes = new[] { "step", "save+step", "rollback" };
var capacity = typeof(PlaybackImage).GetField("_capacity", BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new Exception("Snapshot capacity field not found");
foreach (var active in new[] { 128, Rows })
{
    ulong expected = 0;
    foreach (var mode in modes)
    {
        var wall = new double[Runs];
        var snapshots = new double[Runs];
        var restores = new double[Runs];
        long imageCapacity = 0, imageLength = 0, alloc = 0;
        var dense = 0;
        for (var run = -1; run < Runs; run++)
        {
            using var world = new TimelineWorld(library);
            using var players = new PlaybackTable(Rows, Slots);
            using var kinds = new KindStore(world, players);
            using var image = new PlaybackImage();
            var stats = new WalkStat[Rows];
            var powers = new JumpPower[Rows];
            var damage = kinds.Pulses<int>("KindPure.Damage");
            var columns = new Columns();
            var saved = new Columns();
            for (var e = 0; e < Rows; e++)
            {
                stats[e].Value = 1;
                powers[e].Value = 1;
                columns.Health[e].Value = 1_000_000;
            }
            for (var i = 0; i < active; i++)
            {
                var e = i * Rows / active;
                for (var slot = 0; slot < Slots; slot++)
                    players.Start(e, (ushort)(1 + (i * 3 + slot * 5) % 12), (ushort)((i * 11 + slot * 7) % 48));
            }
            void Step(int frame, bool predicted = false)
            {
                if (frame >= 0)
                {
                    for (var i = frame % 47; i < active; i += 47)
                        damage.To(i * Rows / active, predicted ? 97 : 1 + i % 5);
                    for (var i = frame % 173; i < active; i += 173)
                    {
                        var slot = (frame + i) % Slots;
                        players.Seek(i * Rows / active, (ushort)(1 + (i * 3 + slot * 5) % 12), (ushort)((i + frame * 7) % 48));
                    }
                }
                world.Tick(players);
                new Movement { Motion = columns.Motion, WalkStat = stats, JumpPower = powers, Stamina = columns.Stamina }.Run(world, players, true);
                new Vitals { Health = columns.Health }.Run(world, players, true);
            }
            for (var f = -32; f < 0; f++) Step(f);
            if (mode != "step") players.Save(image);
            for (var f = -8; f < 0; f++) Step(f);
            if (mode != "step") players.Save(image);
            for (var f = -8; f < 0; f++) Step(f);
            var bytes = GC.GetAllocatedBytesForCurrentThread();
            var start = Stopwatch.GetTimestamp();
            long saveTicks = 0, restoreTicks = 0;
            for (var f = 0; f < Frames; f++)
            {
                if (mode != "step")
                {
                    var t = Stopwatch.GetTimestamp(); players.Save(image); saveTicks += Stopwatch.GetTimestamp() - t;
                }
                if (mode == "rollback" && f % cadence == 0)
                {
                    columns.CopyTo(saved);
                    for (var j = f; j < f + rewind; j++) Step(j, predicted: true);
                    var t = Stopwatch.GetTimestamp(); players.Restore(image); restoreTicks += Stopwatch.GetTimestamp() - t;
                    saved.CopyTo(columns);
                }
                Step(f);
            }
            var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            var allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            dense = 0;
            for (var e = 0; e < Rows; e++) if (players.SystemView.IsDense(e)) dense++;
            if (dense < active / 2) throw new Exception("Fixture did not exercise the dense path");
            var h = Digest(players, kinds, columns);
            if (mode == "step" && run == -1) expected = h;
            if (h != expected) throw new Exception($"Divergent playback: {mode} {h:X16} expected {expected:X16}");
            if (run < 0) continue;
            wall[run] = elapsed / Frames;
            snapshots[run] = saveTicks * 1000d / Stopwatch.Frequency / Frames;
            restores[run] = restoreTicks * 1000d / Stopwatch.Frequency / (Frames / cadence);
            imageCapacity = Math.Max(imageCapacity, (long)capacity.GetValue(image)!);
            imageLength = Math.Max(imageLength, image.Length);
            alloc = Math.Max(alloc, allocated);
        }
        Array.Sort(wall); Array.Sort(snapshots); Array.Sort(restores);
        Console.WriteLine($"active={active}/{Rows} slots={Slots} dense={dense} mode={mode} predictedFrames={rewind} cadence={cadence} frameMs={wall[Runs / 2]:F5} min={wall[0]:F5} max={wall[^1]:F5} saveMs={snapshots[Runs / 2]:F5} restoreMs={restores[Runs / 2]:F5} nativeImageB={imageCapacity} imageB={imageLength} managedB={alloc} digest={expected:X16}");
    }
}

static unsafe ulong Digest(PlaybackTable players, KindStore kinds, Columns state)
{
    var hash = TlStateHash.Begin();
    var view = players.View;
    for (var e = 0; e < players.EntityCapacity; e++)
    {
        hash.Float(state.Motion[e].X); hash.Float(state.Motion[e].Y);
        hash.Int(state.Health[e].Value); hash.Int(state.Stamina[e].Value);
        hash.Slots(view.RunOf(e), view.CountOf(e));
    }
    for (var k = 0; k < kinds.KindCount; k++)
    {
        var table = kinds.Table(k);
        if (table == null) continue;
        for (var w = 0; w < table->Words; w++) { hash.Lane(table->Active[w]); hash.Lane(table->Enabled[w]); }
        for (var r = 0; r < table->Rows; r++) hash.Bytes(table->Data(r), table->Length[r] * table->Stride);
    }
    for (var w = 0; w < players.PlayingWords; w++) hash.Lane(players.Playing[w]);
    hash.Lane((ulong)players.DroppedStarts); hash.Lane((ulong)kinds.DroppedPulses);
    return hash.Value;
}

static byte[] Bake()
{
    var names = Enumerable.Range(0, 12).Select(i => $"move-{i:D2}").ToArray();
    var manifest = LibraryBake.Manifest(names, [], 60);
    var kinds = LibraryBake.Kinds([typeof(Movement).Assembly]);
    var parts = new LibraryPart[names.Length];
    for (var i = 0; i < names.Length; i++)
    {
        var timeline = new TypedTimeline { Name = names[i], Loops = true, Duration = 48 + (uint)i };
        timeline.Tracks.Add(Track(new WalkTrack { Scale = 1f }, new WalkClip { Speed = 1 + i % 3, Priority = (byte)(i % 5) }, 0, timeline.Duration));
        timeline.Tracks.Add(Track(new ArcTrack { Scale = 1f }, new ArcClip { Velocity = .5f }, 5, 36));
        timeline.Tracks.Add(Track(new HitTrack { Scale = 1f }, new HitClip { Amount = 3 + i % 5 }, 14, 38));
        timeline.Tracks.Add(Track(new StatTrack { Scale = 1f }, new StatClip { Delta = 1 + i % 2 }, 3, 15));
        var tlb = LibraryBake.BakeTyped(timeline, manifest);
        parts[i] = new LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, kinds) };
    }
    return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
}

static TypedTrack Track<T, C>(T track, C clip, uint from, uint to) where T : unmanaged where C : unmanaged
{
    var typed = new TypedTrack { Type = typeof(T), Data = Raw(track) };
    typed.Clips.Add(new TypedClip { Type = typeof(C), Start = from, End = to, Data = Raw(clip) });
    return typed;
}

static unsafe byte[] Raw<T>(T value) where T : unmanaged => new ReadOnlySpan<byte>(&value, sizeof(T)).ToArray();

sealed class Columns
{
    public readonly Motion[] Motion = new Motion[8192];
    public readonly Health[] Health = new Health[8192];
    public readonly Stamina[] Stamina = new Stamina[8192];

    public void CopyTo(Columns target)
    {
        Motion.CopyTo(target.Motion, 0); Health.CopyTo(target.Health, 0); Stamina.CopyTo(target.Stamina, 0);
    }
}
