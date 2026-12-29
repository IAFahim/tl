using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Tl;
using Tl.Gen.Tlb;
using Xunit;

namespace OmittedData;

public struct Nested
{
    public int A;
    public int B;
    public Nested() { A = 101; B = 102; }
}

public struct Clip
{
    public int A;
    public int B;
    public Nested Nested;
    public Clip() { A = 201; B = 202; Nested = new Nested(); }
}

public struct Track : IBlend<Clip>
{
    public int A;
    public int B;
    public Track() { A = 301; B = 302; }
    public void Blend(in Clip first, in Clip second, float factor, out Clip result) => result = first;
}

public struct Marker
{
    public int A;
    public int B;
    public Marker() { A = 401; B = 402; }
}

public sealed class OmittedDataTests
{
    static readonly BakerAssemblyResolver Resolver = BakerAssemblyResolver.FromAssemblies([typeof(Clip).Assembly]);

    [Theory]
    [InlineData("{}",0,0)]
    [InlineData("{\"A\":17}",17,0)]
    [InlineData("{\"A\":0,\"Nested\":{\"B\":23}}",0,23)]
    public void OmittedFieldsUseZeroNotParameterlessConstructor(string clipData, int a, int nestedB)
    {
        var clip = default(Clip);
        clip.A = a;
        clip.Nested.B = nestedB;
        using var json = JsonDocument.Parse(clipData);
        var result = (Clip)BakerAssemblyResolver.PopulateStruct(typeof(Clip), json.RootElement, "clip");
        Assert.Equal(Bytes(clip), Bytes(result));
    }

    [Theory]
    [InlineData("{}","{}",0,0)]
    [InlineData("{\"A\":17}","{\"A\":17}",17,0)]
    [InlineData("{\"A\":0,\"Nested\":{\"B\":23}}","{\"A\":0}",0,23)]
    public void PortableTimelineDataMatchesTypedZeroDefaults(string clipData, string otherData, int a, int nestedB)
    {
        var clip = default(Clip);
        clip.A = a;
        clip.Nested.B = nestedB;
        var track = default(Track);
        track.A = a;
        var marker = default(Marker);
        marker.A = a;
        var timeline = new TypedTimeline { Duration = 3 };
        var typedTrack = new TypedTrack { Type = typeof(Track), Data = Bytes(track) };
        typedTrack.Clips.Add(new TypedClip { Type = typeof(Clip), Start = 0, End = 3, Data = Bytes(clip) });
        timeline.Tracks.Add(typedTrack);
        timeline.Markers.Add(new TypedMarker { Type = typeof(Marker), Tick = 1, Data = Bytes(marker) });
        var expected = TimelineBaker.BakeTyped(timeline, Resolver);

        var authored = Document(clipData, otherData, deferred:false);
        var deferred = Document(clipData, otherData, deferred:true);
        var batch = TimelineBaker.BakeJsonBatch([Encoding.UTF8.GetBytes(authored), Encoding.UTF8.GetBytes(deferred)], Resolver);
        foreach (var bytes in batch)
        {
            var read = TimelineJson.Read(bytes, Resolver);
            Assert.Equal(Bytes(track), Assert.Single(read.Tracks).Data);
            Assert.Equal(Bytes(clip), Assert.Single(Assert.Single(read.Tracks).Clips).Data);
            Assert.Equal(Bytes(marker), Assert.Single(read.Markers).Data);
            Assert.Equal(expected, bytes);
        }
        Assert.Equal(expected, TimelineBaker.BakeJson(authored, Resolver));
        Assert.Equal(expected, TimelineBaker.BakeJson(deferred, Resolver));
        var canonical = TimelineJson.Decode(expected, Resolver);
        Assert.Equal(expected, TimelineBaker.BakeJson(canonical, Resolver));
    }

    static string Document(string clipData, string otherData, bool deferred)
    {
        const string trackType = "\"namespace\":\"OmittedData\",\"type\":\"Track\"";
        const string clipType = "\"namespace\":\"OmittedData\",\"type\":\"Clip\"";
        const string markerType = "\"namespace\":\"OmittedData\",\"type\":\"Marker\"";
        var track = deferred ? $"\"data\":{otherData},{trackType}" : $"{trackType},\"data\":{otherData}";
        var clip = deferred ? $"\"data\":{clipData},{clipType}" : $"{clipType},\"data\":{clipData}";
        return "{\"schema\":1,\"duration\":3,\"tracks\":[{" + track + ",\"clips\":[{" + clip + ",\"start\":0,\"end\":3}]}],\"markers\":[{" + markerType + ",\"tick\":1,\"data\":" + otherData + "}]}";
    }

    static unsafe byte[] Bytes<T>(T value) where T : unmanaged => new ReadOnlySpan<byte>(&value, sizeof(T)).ToArray();
}
