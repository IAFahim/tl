using System.Runtime.InteropServices;
using Tl;
using Tl.Gen.Tlb;
namespace KernE2E;

static unsafe partial class Program
{
    static byte[] Bytes<T>(T value) where T : unmanaged => MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value)).ToArray();

    static TypedTrack Track<T>(params (int From, int To, T Clip)[] clips) where T : unmanaged
    {
        var track = new TypedTrack { Type = typeof(TlNoSettings<T>) };
        foreach (var (from, to, clip) in clips) track.Clips.Add(new TypedClip { Type = typeof(T), Start = (uint)from, End = (uint)to, Data = Bytes(clip) });
        return track;
    }

    static TypedTimeline Line(int duration, bool loops, params TypedTrack[] tracks)
    {
        var line = new TypedTimeline { Duration = (uint)duration, Loops = loops };
        line.Tracks.AddRange(tracks);
        return line;
    }

    static byte[] Bake(params TypedTimeline[] lines)
    {
        for (var i = 0; i < lines.Length; i++) lines[i].Name = "t" + (i + 1).ToString("00000");
        var kinds = LibraryBake.Kinds([typeof(Program).Assembly]);
        var manifest = LibraryBake.Manifest(lines.Select(l => l.Name).ToList(), [], 60);
        var parts = new List<LibraryPart>();
        foreach (var line in lines)
        {
            var tlb = LibraryBake.BakeTyped(line, manifest);
            parts.Add(new LibraryPart { Name = line.Name, Tlb = tlb, Kinds = LibraryBake.KindPayload(line.Name, tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    sealed class Arm : IDisposable
    {
        public TimelineWorld World; public PlaybackTable Players; public KindStore Kinds; public Stats[] Stats; public Tight[] Tight;
        public Arm(byte[] library, int entities, int slots, bool dense)
        {
            World = new TimelineWorld(library);
            Players = new PlaybackTable(entities, slots);
            Kinds = new KindStore(World, Players) { DenseEnabled = dense };
            Stats = new Stats[entities];
            Tight = new Tight[entities];
        }
        public void Dispose() { Kinds.Dispose(); Players.Dispose(); World.Dispose(); }
    }

    static int Main(string[] args)
    {
        Console.WriteLine($"{args[0]}: AVX-512 {System.Runtime.Intrinsics.X86.Avx512BW.IsSupported}, AVX2 {System.Runtime.Intrinsics.X86.Avx2.IsSupported}");
        return args[0] switch { "rise" => Rises(), "tight" => Tights(), "look" => Looks(args.Length > 1 ? args[1] : ""), "cost" => Cost(int.Parse(args[1]), int.Parse(args[2]), args.Length > 3 ? int.Parse(args[3]) : 0), "race" => Race(int.Parse(args[1]), int.Parse(args[2]), int.Parse(args[3])), "crew" => Crew(int.Parse(args[1]), int.Parse(args[2]), int.Parse(args[3])), _ => 2 };
    }

    static int Packed(KindStore kinds)
#if OLD
        => 0;
#else
        => kinds.PackedEntities;
#endif

    static int Rises()
    {
        var library = Bake(
            Line(20, true, Track((0, 20, new RiseClip { Height = 1e8f })), Track((0, 20, new RiseClip { Height = -1e8f }))),
            Line(20, true, Track((0, 20, new RiseClip { Height = 1.5f }))),
            Line(20, true, Track((0, 20, new RiseClip { Height = 0.3f })), Track((0, 20, new RiseClip { Height = -0.2f })), Track((0, 20, new RiseClip { Height = -0.1f + 0.5f }))));
        using var on = new Arm(library, 64, 8, true);
        using var off = new Arm(library, 64, 8, false);
        var bad = 0;
        foreach (var arm in new[] { on, off })
            for (var e = 0; e < 64; e++)
            {
                arm.Players.Start(e, 2);
                arm.Players.Start(e, e % 2 == 0 ? (ushort)1 : (ushort)3);
                if (e % 3 == 0) arm.Players.Start(e, 3);
            }
        for (var step = 0; step < 40; step++)
        {
            foreach (var arm in new[] { on, off }) { arm.World.Tick(arm.Players, true); new RiseSystem { Stats = arm.Stats }.Run(arm.World, arm.Players, true); }
            for (var e = 0; e < 64; e++)
                if (BitConverter.SingleToInt32Bits(on.Stats[e].Rise) != BitConverter.SingleToInt32Bits(off.Stats[e].Rise) && bad++ < 6) Console.WriteLine($"step {step} entity {e}: packed {on.Stats[e].Rise:R} per-slot rules {off.Stats[e].Rise:R}");
        }
        Console.WriteLine($"last step, entities 0 to 2: {on.Stats[0].Rise:R} {on.Stats[1].Rise:R} {on.Stats[2].Rise:R}, per-slot rules {off.Stats[0].Rise:R} {off.Stats[1].Rise:R} {off.Stats[2].Rise:R}");
        Console.WriteLine($"packed entities {Packed(on.Kinds)}, wrong {bad}");
        return bad == 0 ? 0 : 1;
    }

    static int Tights()
    {
        var library = Bake(Line(20, true, Track((0, 20, new GrainClip { Amount = 1 }))));
        using var on = new Arm(library, 64, 2, true);
        using var off = new Arm(library, 64, 2, false);
        var bad = 0;
        foreach (var arm in new[] { on, off }) for (var e = 0; e < 64; e++) arm.Players.Start(e, 1);
        for (var step = 0; step < 8; step++)
        {
            foreach (var arm in new[] { on, off }) { arm.World.Tick(arm.Players, true); new GrainSystem { Tight = arm.Tight }.Run(arm.World, arm.Players, true); }
            for (var e = 0; e < 64; e++)
                if (!Bytes(on.Tight[e]).AsSpan().SequenceEqual(Bytes(off.Tight[e])) && bad++ < 4) Console.WriteLine($"step {step} entity {e}: packed {Convert.ToHexString(Bytes(on.Tight[e]))} per-slot rules {Convert.ToHexString(Bytes(off.Tight[e]))}");
        }
        Console.WriteLine($"last step, entities 0 to 2: {on.Stats[0].Rise:R} {on.Stats[1].Rise:R} {on.Stats[2].Rise:R}, per-slot rules {off.Stats[0].Rise:R} {off.Stats[1].Rise:R} {off.Stats[2].Rise:R}");
        Console.WriteLine($"packed entities {Packed(on.Kinds)}, wrong {bad}");
        return bad == 0 ? 0 : 1;
    }

    [DllImport("libc")] static extern void* mmap(void* at, nuint bytes, int prot, int flags, int fd, nint offset);
    [DllImport("libc")] static extern int mprotect(void* at, nuint bytes, int prot);

    static void* Private(object of, string name)
    {
        var value = of.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(of);
        return System.Reflection.Pointer.Unbox(value);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Dirty(byte with)
    {
        var room = stackalloc byte[200_000];
        new Span<byte>(room, 200_000).Fill(with);
    }

    static int Looks(string how)
    {
#if OLD
        return 0;
#else
        var track = Track(Enumerable.Range(0, 40).Select(n => (n, n + 1, new OrderClip { Priority = n % 5, Value = 1000 + n })).ToArray());
        var library = Bake(Line(40, true, track));
        using var on = new Arm(library, 64, 16, true);
        for (var e = 0; e < 40; e++) for (var s = 0; s < 14; s++) on.Players.Start(e, 1, (ushort)((e + 3 * s) % 40));
        var guarded = false;
        long worst = 0, bytes = 0;
        PackField* moved = null;
        byte* old = null;
        for (var step = 0; step < 200; step++)
        {
            if (how != "clean") Dirty(0xFF);
            on.World.Tick(on.Players, true);
            var pack = (KindPack*)Private(on.Kinds, "_pack");
            if (pack != null)
            {
                var kind = on.Kinds.IndexOf(on.Kinds.NameOf(Enumerable.Range(0, on.Kinds.KindCount).First(k => on.Kinds.NameOf(k).Contains("Chosen"))));
                var field = pack->Fields + pack->Kind[kind].First;
                var chunk = (byte*)Private(on.Kinds, "_chunks");
                var window = *(byte**)(chunk + 16);
                if (field->Op == PackOp.Table)
                {
                    bytes = (field->Back == 0 ? 1 : 2) * (long)field->Back;
                    if (window != null)
                        for (var j = 0; j < 32; j++)
                            for (var e = 40; e < 64; e++) worst = Math.Max(worst, (long)((ushort*)(window + j * pack->Record))[field->Ref[0] + e] * field->Size + 4);
                    if (how == "guard" && !guarded && step == 20)
                    {
                        var body = (nuint)(bytes + 4095 & ~4095L);
                        var room = (byte*)mmap(null, body + (8 << 20), 3, 0x22, -1, 0);
                        mprotect(room + body, 8 << 20, 0);
                        var table = room + body - bytes;
                        Buffer.MemoryCopy(field->Table, table, bytes, bytes);
                        Console.WriteLine($"step {step}: the value table ({bytes} bytes) now ends at an unreadable page; every packed entity's own index stays inside it");
                        Console.Out.Flush();
                        moved = field;
                        old = field->Table;
                        field->Table = table;
                        guarded = true;
                    }
                }
            }
            new OrderSystem { Stats = on.Stats }.Run(on.World, on.Players, true);
        }
        if (moved != null) moved->Table = old;
        Console.WriteLine($"packed {Packed(on.Kinds)} of 64, value table {bytes} bytes, furthest byte the vector loop reads for an entity that is not packed: {worst}");
        return how != "guard" && worst > bytes ? 1 : 0;
#endif
    }
    static int Cost(int ticks, int lines, int entities)
    {
        var random = new Random(1);
        var library = Bake(Enumerable.Range(0, lines).Select(n => Line(ticks, true, Track((0, ticks, new PeakClip { Top = n % 50 })), Track((0, ticks, new GrainClip { Amount = n % 7 })))).ToArray());
        var private_ = Environment.GetEnvironmentVariable("KERN_TIMES") == "1";
        foreach (var dense in new[] { true, false })
        {
            using var arm = new Arm(library, Math.Max(1024, entities), 2, dense);
            for (var e = 0; e < (entities == 0 ? Math.Min(lines, 1024) : entities); e++) arm.Players.Start(e, (ushort)(e % lines + 1), (ushort)(e * 37 % ticks));
            var builds = 0;
            nint before = 0;
            long steps = 0;
            var watch = new System.Diagnostics.Stopwatch();
            for (var step = 0; step < 400; step++)
            {
                if (step == 100) watch.Start();
                arm.World.Tick(arm.Players, true);
                new PeakSystem { Stats = arm.Stats }.Run(arm.World, arm.Players, true);
                new GrainSystem { Tight = arm.Tight }.Run(arm.World, arm.Players, true);
                steps++;
#if !OLD
                var pack = (KindPack*)Private(arm.Kinds, "_pack");
                var serial = pack == null ? 0 : (nint)pack;
                if (serial != before) { builds++; before = serial; }
                if (step == 399 && pack != null)
                {
                    long used = 0;
                    used = pack->Work;
                    Console.WriteLine($"  words {pack->Words} floats {pack->Floats} cells {pack->Cells} pack bytes {pack->Bytes:N0}; {arm.Kinds.PackedEntities} packed playbacks; Spread rewrites {used:N0} ticks = {used * (4 + 2 * pack->Words + 4 * pack->Floats):N0} bytes every step, {(double)Math.Max(entities, Math.Min(lines, 1024)) / Math.Max(1, used):0.#####} playbacks per rewritten tick; builds {builds}");
                }
#endif
            }
            if (private_) Console.WriteLine($"  dense {dense}: {watch.Elapsed.TotalMilliseconds / 300:0.0000} ms/step");
        }
        return 0;
    }

    static void Everything(Arm arm, TlWorkers workers, bool forward)
    {
        if (workers == null)
        {
            arm.World.Tick(arm.Players, forward);
            new PeakSystem { Stats = arm.Stats }.Run(arm.World, arm.Players, forward);
            new RiseSystem { Stats = arm.Stats }.Run(arm.World, arm.Players, forward);
            new OrderSystem { Stats = arm.Stats }.Run(arm.World, arm.Players, forward);
            return;
        }
        arm.World.Tick(arm.Players, forward, workers);
        new PeakSystem { Stats = arm.Stats }.Run(arm.World, arm.Players, forward, workers);
        new RiseSystem { Stats = arm.Stats }.Run(arm.World, arm.Players, forward, workers);
        new OrderSystem { Stats = arm.Stats }.Run(arm.World, arm.Players, forward, workers);
    }

    static byte[] Mixed(Random r, int lines)
        => Bake(Enumerable.Range(0, lines).Select(n =>
        {
            var d = r.Next(4, 90);
            var a = r.Next(d - 2);
            return Line(d, n % 3 != 0, Track((a, r.Next(a + 1, d), new PeakClip { Top = r.Next(1, 90) })), Track((0, d, new RiseClip { Height = r.Next(1, 40) * .25f })), Track((a, d, new OrderClip { Priority = r.Next(5), Value = r.Next(1000) })));
        }).ToArray());

    static int Race(int entities, int crew, int rounds)
    {
        using var workers = new TlWorkers(crew);
        var library = Mixed(new Random(5), 20);
        var bad = 0;
        for (var round = 0; round < rounds; round++)
        {
            using var on = new Arm(library, entities, 2, true);
            using var alone = new Arm(library, entities, 2, true);
            foreach (var arm in new[] { on, alone }) for (var e = 0; e < entities; e++) arm.Players.Start(e, (ushort)(1 + e % 20));
            for (var step = 0; step < 6; step++)
            {
                if (step == 3) foreach (var arm in new[] { on, alone }) for (var e = 0; e < entities / 2; e++) arm.Players.SetSpeed(e, (ushort)(1 + e % 20), 40);
                foreach (var arm in new[] { on, alone }) for (var e = entities / 2; e < entities; e++) arm.Players.Seek(e, (ushort)(1 + e % 20), (ushort)(step % 3));
                Everything(on, workers, true);
                Everything(alone, null, true);
                for (var e = 0; e < entities; e++)
                    if (!Bytes(on.Stats[e]).AsSpan().SequenceEqual(Bytes(alone.Stats[e])) && bad++ < 4) Console.WriteLine($"round {round} step {step} entity {e}: {crew} workers {Convert.ToHexString(Bytes(on.Stats[e]))} alone {Convert.ToHexString(Bytes(alone.Stats[e]))}");
            }
            if (round == rounds - 1) Console.WriteLine($"packed {Packed(on.Kinds)} of {entities}");
        }
        Console.WriteLine($"race: {rounds} rounds, {entities} entities, {crew} workers, wrong {bad}");
        return bad == 0 ? 0 : 1;
    }

    static int Crew(int entities, int crew, int steps)
    {
        using var workers = new TlWorkers(crew);
        var r = new Random(entities * 31 + crew);
        var library = Mixed(r, 40);
        using var on = new Arm(library, entities, 4, true);
        using var alone = new Arm(library, entities, 4, true);
        using var slow = new Arm(library, entities, 4, false);
        var arms = new[] { on, alone, slow };
        long bad = 0;
        var forward = true;
        for (var step = 0; step < steps; step++)
        {
            if (step == 0) foreach (var arm in arms) for (var e = 0; e < entities; e++) { arm.Players.Start(e, (ushort)(1 + e % 40)); arm.Players.Start(e, (ushort)(1 + e * 7 % 40)); }
            for (var n = entities / 20; n > 0; n--)
            {
                int e = r.Next(entities), op = r.Next(9), a = r.Next(4, 80);
                var t = (ushort)(1 + r.Next(40));
                foreach (var arm in arms)
                    switch (op)
                    {
                        case 0 or 1 or 2: arm.Players.Start(e, t); break;
                        case 3: arm.Players.Stop(e, t); break;
                        case 4: arm.Players.SetSpeed(e, t, (ushort)a); break;
                        case 5: arm.Players.Reverse(e, t, a % 2 == 0); break;
                        case 6: arm.Players.Pause(e, t); break;
                        case 7: arm.Players.Resume(e, t); break;
                        default: arm.Players.StopAll(e); break;
                    }
            }
            if (r.Next(25) == 0) forward = !forward;
            Everything(on, workers, forward);
            Everything(alone, null, forward);
            Everything(slow, null, forward);
            for (var e = 0; e < entities; e++)
            {
                byte[] x = Bytes(on.Stats[e]), y = Bytes(alone.Stats[e]), z = Bytes(slow.Stats[e]);
                if ((!x.AsSpan().SequenceEqual(y) || !y.AsSpan().SequenceEqual(z)) && bad++ < 4) Console.WriteLine($"step {step} entity {e}: {crew} workers {Convert.ToHexString(x)} alone {Convert.ToHexString(y)} per slot {Convert.ToHexString(z)}");
            }
        }
        Console.WriteLine($"crew: {steps} steps, {entities} entities, {crew} workers, packed {Packed(on.Kinds)}, wrong {bad}");
        return bad == 0 ? 0 : 1;
    }
}
