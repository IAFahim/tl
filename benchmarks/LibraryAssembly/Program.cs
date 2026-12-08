using System.Buffers.Binary;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using Tl;
using Tl.Gen.Tlb;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
foreach (var name in args.Length == 0 ? ["one", "shared", "copies", "distinct", "patch"] : args)
{
    var (parts, loops) = Workload(name);
    byte[] image = [];
    for (var i = 0; i < 3; i++) image = Assemble(parts);
    var expected = SHA256.HashData(image);
    var times = new List<double>();
    var allocs = new List<long>();
    for (var sample = 0; sample < 7; sample++)
    {
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var i = 0; i < loops; i++) image = Assemble(parts);
        var ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds / loops;
        allocs.Add((GC.GetAllocatedBytesForCurrentThread() - before) / loops);
        times.Add(ms);
        if (!SHA256.HashData(image).AsSpan().SequenceEqual(expected)) throw new Exception("Unstable output");
    }
    times.Sort(); allocs.Sort();
    Console.WriteLine($"{name,-8} parts={parts.Length} tlbB={parts[0].Tlb.Length} imageB={image.Length} ms={times[3]:F5} range={times[0]:F5}..{times[^1]:F5} allocB={allocs[3]} sha256={Convert.ToHexString(expected)}");
}

static byte[] Assemble(LibraryPart[] parts) => LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);

static (LibraryPart[], int) Workload(string name)
{
    var count = name switch { "one" => 1, "shared" => 1024, "copies" => 128, "distinct" => 4096, "patch" => 256, _ => throw new ArgumentException("unknown workload: " + name) };
    var clips = name is "shared" or "copies" ? 2048 : 1;
    var timeline = new TypedTimeline { Duration = (uint)clips };
    var track = new TypedTrack { Type = typeof(SampleTrack), Data = BitConverter.GetBytes(1) };
    timeline.Tracks.Add(track);
    for (uint i = 0; i < clips; i++)
        track.Clips.Add(new TypedClip { Type = typeof(SampleClip), Start = i, End = i + 1, Data = BitConverter.GetBytes(i) });
    var template = TimelineBaker.BakeTyped(timeline);
    var pair = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(template.AsSpan(28)));
    var valueAt = checked(pair + (int)BinaryPrimitives.ReadUInt32LittleEndian(template.AsSpan(pair + 24)));
    var parts = new LibraryPart[count];
    for (var i = 0; i < count; i++)
    {
        var bytes = name is "distinct" or "copies" ? (byte[])template.Clone() : template;
        if (name == "distinct") BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(valueAt), i);
        parts[i] = new LibraryPart { Name = $"state-{i:D4}", Tlb = bytes, Refs = name == "patch" ? [(uint)valueAt, (uint)i] : null };
    }
    using var check = new TimelineWorld(Assemble([parts[0]]));
    if (check.View.TimelineCount != 1) throw new Exception("Invalid input");
    return (parts, name switch { "one" => 1024, "patch" => 8, _ => 1 });
}

public readonly record struct SampleClip(int Value);
public readonly record struct SampleTrack(int Scale) : IBlend<SampleClip>
{
    public void Blend(in SampleClip first, in SampleClip second, float factor, out SampleClip result)
        => result = factor < 0.5f ? first : second;
}
