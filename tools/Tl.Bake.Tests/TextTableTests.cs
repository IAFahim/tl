using System;
using System.Text;
using System.Text.Json;
using System.Runtime.InteropServices;
using Tl;
using Tl.Gen.Tlb;
using Xunit;

namespace Txt
{
public readonly struct CaptionClip(TlText line, int size)
{
    public readonly TlText Line = line;
    public readonly int Size = size;
}

public readonly struct CaptionTrack(float weight) : IBlend<CaptionClip>
{
    public readonly float Weight = weight;

    public void Blend(in CaptionClip first, in CaptionClip second, float factor, out CaptionClip result)
        => result = first;
}

public struct SavedCaption
{
    public TlText Line;
    public TlText Repeated;
    public TlText Empty;
}

public readonly struct SayMarker(TlText line)
{
    public readonly TlText Line = line;
}
}

namespace Tl.Bake.Tests
{
public class TextTableTests
{
    static BakerAssemblyResolver Resolver()
        => BakerAssemblyResolver.FromAssemblies([typeof(TextTableTests).Assembly]);

    static string Film(string first, string second, string said) =>
        "{\"duration\":6,\"tracks\":[{\"namespace\":\"Txt\",\"type\":\"CaptionTrack\",\"data\":{\"Weight\":1},\"clips\":["
        + "{\"namespace\":\"Txt\",\"type\":\"CaptionClip\",\"start\":0,\"end\":2,\"data\":{\"Line\":\"" + first + "\",\"Size\":12}},"
        + "{\"namespace\":\"Txt\",\"type\":\"CaptionClip\",\"start\":2,\"end\":4,\"data\":{\"Line\":\"" + second + "\",\"Size\":12}},"
        + "{\"namespace\":\"Txt\",\"type\":\"CaptionClip\",\"start\":4,\"end\":6,\"data\":{\"Line\":\"" + first + "\",\"Size\":14}}]}],"
        + "\"markers\":[{\"namespace\":\"Txt\",\"type\":\"SayMarker\",\"tick\":1,\"data\":{\"Line\":\"" + said + "\"}}]}";

    [Fact]
    public void TextFieldsBakeEachStringOnceAndDecodeBackToTheSameJson()
    {
        var bytes = TimelineBaker.BakeJson(Film("Hello, world", "Röntgen ✓", "hi"), Resolver());
        Assert.Equal(3, BitConverter.ToInt32(bytes, 76));
        var inspect = TlbInspection.Inspect(bytes);
        Assert.Contains("\"text\": \"Hello, world\"", inspect);
        var json = TimelineJson.Decode(bytes, Resolver());
        Assert.Contains("\"Line\": \"Röntgen ✓\"", json);
        Assert.Contains("\"Line\": \"hi\"", json);
        Assert.Equal(bytes, TimelineBaker.BakeJson(json, Resolver()));
    }

    [Fact]
    public void AnEmptyTextIsNoneAndAddsNoString()
    {
        var bytes = TimelineBaker.BakeJson(Film("", "", ""), Resolver());
        Assert.Equal(0, BitConverter.ToInt32(bytes, 72));
        Assert.Equal(0, BitConverter.ToInt32(bytes, 76));
        Assert.Equal(bytes, TimelineBaker.BakeJson(TimelineJson.Decode(bytes, Resolver()), Resolver()));
    }

    [Fact]
    public void ALibraryLooksUpEveryTimelinesTextsByKey()
    {
        var parts = new[]
        {
            new LibraryPart { Name = "a", Tlb = TimelineBaker.BakeJson(Film("Hello", "Bye", "hi"), Resolver()) },
            new LibraryPart { Name = "b", Tlb = TimelineBaker.BakeJson(Film("Hello", "Again", "yo"), Resolver()) },
        };
        using var world = new TimelineWorld(LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default));
        Assert.Equal(5, world.View.TextCount);
        Assert.Equal("Hello", world.Text(TlText.Of("Hello")));
        Assert.Equal("Again", world.Text(TlText.Of("Again")));
        Assert.Equal("yo", Encoding.UTF8.GetString(LibraryViewReader.Text(world.View, TlText.Of("yo"))));
        Assert.Equal("", world.Text(TlText.Of("missing")));
        Assert.Equal("", world.Text(TlText.None));
    }

    [Fact]
    public void ALibraryRejectsATextThatDoesNotMatchItsKey()
    {
        var tlb = TimelineBaker.BakeJson(Film("Hello", "Bye", "hi"), Resolver());
        var at = Encoding.UTF8.GetBytes("Bye");
        var index = tlb.AsSpan().IndexOf(at);
        tlb[index] = (byte)'b';
        var library = LibraryAssembler.Assemble([new LibraryPart { Name = "a", Tlb = tlb }], 60, LibrarySettings.Default);
        var error = Assert.Throws<ArgumentException>(() => new TimelineWorld(library));
        Assert.Contains("does not match its key", error.Message);
    }

    [Fact]
    public void ANumberInATextFieldFailsTheBake()
    {
        var error = Assert.Throws<BakeDiagnosticException>(() => TimelineBaker.BakeJson(Film("Hello", "Bye", "hi").Replace("\"Bye\"", "7"), Resolver()));
        Assert.Contains("expected text string", error.Message);
    }

    [Fact]
    public void ATypedTimelineCarriesItsTextsAndExportsThem()
    {
        var timeline = new TypedTimeline { Duration = 2 };
        var track = new TypedTrack { Type = typeof(Txt.CaptionTrack), Data = Bytes(new Txt.CaptionTrack(1)) };
        track.Clips.Add(new TypedClip { Type = typeof(Txt.CaptionClip), Start = 0, End = 2, Data = Bytes(new Txt.CaptionClip(TlText.Of("Typed"), 3)) });
        timeline.Tracks.Add(track);
        var missing = Assert.Throws<BakeDiagnosticException>(() => TimelineJson.Export(timeline));
        Assert.Contains("carries no string", missing.Message);
        timeline.Texts.Add("Typed");
        Assert.Contains("\"Line\": \"Typed\"", TimelineJson.Export(timeline));
    }

    [Theory]
    [InlineData("Welcome")]
    [InlineData("বাংলা ✨")]
    public void ATypedTimelineExportRejectsSceneOnlyTexts(string sceneText)
    {
        var timeline = new TypedTimeline { Duration = 2 };
        var track = new TypedTrack { Type = typeof(Txt.CaptionTrack), Data = Bytes(new Txt.CaptionTrack(1)) };
        track.Clips.Add(new TypedClip { Type = typeof(Txt.CaptionClip), Start = 0, End = 2, Data = Bytes(new Txt.CaptionClip(TlText.Of("Typed"), 3)) });
        timeline.Tracks.Add(track);
        timeline.Texts.Add("Typed");
        timeline.Texts.Add(sceneText);
        var original = TimelineBaker.BakeTyped(timeline, Resolver());
        byte[] Library(byte[] tlb) => LibraryAssembler.Assemble([new LibraryPart { Name = "captions", Tlb = tlb }], 60, LibrarySettings.Default);
        using var before = new TimelineWorld(Library(original));
        Assert.Equal(sceneText, before.Text(TlText.Of(sceneText)));
        Assert.Equal(2, BitConverter.ToInt32(original, 76));
        Assert.Equal("Typed", before.Text(TlText.Of("Typed")));
        var error = Assert.Throws<BakeDiagnosticException>(() => TimelineJson.Export(timeline));
        Assert.Contains("cannot represent this TLB exactly as JSON", error.Message);
        var decode = Assert.Throws<BakeDiagnosticException>(() => TimelineJson.Decode(original, Resolver()));
        Assert.Contains("cannot represent this TLB exactly as JSON", decode.Message);
        Assert.Equal(2, timeline.Texts.Count);
        Assert.True(timeline.Texts.Remove(sceneText));
        var exported = TimelineJson.Export(timeline);
        var rebaked = TimelineBaker.BakeJson(exported, Resolver());
        Assert.Equal(TimelineBaker.BakeTyped(timeline, Resolver()), rebaked);
        Assert.Contains("\"Line\": \"Typed\"", exported);
    }

    [Theory]
    [InlineData("Welcome")]
    [InlineData("বাংলা ✨")]
    public void ATypedTimelineExportKeepsOrdinaryAndSharedTextBytes(string text)
    {
        var timeline = new TypedTimeline { Duration = 2 };
        var track = new TypedTrack { Type = typeof(Txt.CaptionTrack), Data = Bytes(new Txt.CaptionTrack(1)) };
        track.Clips.Add(new TypedClip { Type = typeof(Txt.CaptionClip), Start = 0, End = 1, Data = Bytes(new Txt.CaptionClip(TlText.Of(text), 3)) });
        track.Clips.Add(new TypedClip { Type = typeof(Txt.CaptionClip), Start = 1, End = 2, Data = Bytes(new Txt.CaptionClip(TlText.Of(text), 5)) });
        timeline.Tracks.Add(track);
        timeline.Texts.Add(text);
        var original = TimelineBaker.BakeTyped(timeline, Resolver());
        Assert.Equal(1, BitConverter.ToInt32(original, 76));
        var exported = TimelineJson.Export(timeline);
        Assert.Equal(TimelineJson.Decode(original, Resolver()), exported);
        var rebaked = TimelineBaker.BakeJson(exported, Resolver());
        Assert.Equal(original, rebaked);
        var library = LibraryAssembler.Assemble([new LibraryPart { Name = "captions", Tlb = rebaked }], 60, LibrarySettings.Default);
        var manifest = TlScene.ManifestOf(library, out _);
        var scene = TlScene.Read(JsonSerializer.SerializeToUtf8Bytes(new
        {
            schema = 1,
            entities = new[] { new { states = new[] { new { @namespace = "Txt", type = "SavedCaption", data = new { Line = text, Repeated = text, Empty = "" } } } } },
        }), Resolver(), manifest);
        var sceneJson = scene.ToJson(manifest);
        var again = TlScene.Read(Encoding.UTF8.GetBytes(sceneJson), Resolver(), manifest);
        var state = MemoryMarshal.Read<Txt.SavedCaption>(Assert.Single(Assert.Single(again.Entities).States).Bytes);
        Assert.Equal(TlText.Of(text), state.Line);
        Assert.Equal(state.Line, state.Repeated);
        Assert.Equal(TlText.None, state.Empty);
        Assert.Equal(sceneJson, again.ToJson(manifest));
        using var world = new TimelineWorld(library);
        Assert.Equal(text, world.Text(state.Line));
    }

    [Theory]
    [InlineData("Hello, timeline")]
    [InlineData("বাংলা ✨")]
    [InlineData("Quote \"line\"\n🦋")]
    [InlineData("")]
    public void AReadSceneKeepsTheSpellingOfItsOwnTextState(string text)
    {
        var values = new[] { text, "Other: " + text };
        var resolver = Resolver();
        var timeline = new TypedTimeline { Duration = (uint)values.Length };
        var track = new TypedTrack { Type = typeof(Txt.CaptionTrack), Data = Bytes(new Txt.CaptionTrack(1)) };
        for (var i = 0; i < values.Length; i++)
        {
            timeline.Texts.Add(values[i]);
            track.Clips.Add(new TypedClip { Type = typeof(Txt.CaptionClip), Start = (uint)i, End = (uint)i + 1, Data = Bytes(new Txt.CaptionClip(TlText.Of(values[i]), 12)) });
        }
        timeline.Tracks.Add(track);
        var tlb = TimelineBaker.BakeTyped(timeline, resolver);
        var library = LibraryAssembler.Assemble([new LibraryPart { Name = "speech", Tlb = tlb }], 60, LibrarySettings.Default);
        var manifest = TlScene.ManifestOf(library, out _);
        using var world = new TimelineWorld(library);
        byte[] Scene(string value) => JsonSerializer.SerializeToUtf8Bytes(new
        {
            schema = 1,
            entities = new[] { new { states = new[] { new { @namespace = "Txt", type = "SavedCaption", data = new { Line = value, Repeated = value, Empty = "" } } } } },
        });
        var scene = TlScene.Read(Scene(text), resolver, manifest);
        var other = TlScene.Read(Scene(values[1]), resolver, manifest);
        var original = Assert.Single(Assert.Single(scene.Entities).States).Bytes;
        var caption = MemoryMarshal.Read<Txt.SavedCaption>(original);
        Assert.Equal(text, world.Text(caption.Line));
        Assert.Equal(caption.Line, caption.Repeated);
        Assert.Equal(TlText.None, caption.Empty);
        var exported = scene.ToJson(manifest);
        using (var document = JsonDocument.Parse(exported))
        {
            var fields = document.RootElement.GetProperty("entities")[0].GetProperty("states")[0].GetProperty("data");
            Assert.Equal(text, fields.GetProperty("Line").GetString());
            Assert.Equal(text, fields.GetProperty("Repeated").GetString());
            Assert.Equal("", fields.GetProperty("Empty").GetString());
        }
        var again = TlScene.Read(Encoding.UTF8.GetBytes(exported), resolver, manifest);
        Assert.Equal(original, Assert.Single(Assert.Single(again.Entities).States).Bytes);
        Assert.Equal(exported, again.ToJson(manifest));
        if (text.Length != 0)
        {
            using var document = JsonDocument.Parse(other.ToJson(manifest));
            Assert.Equal(values[1], document.RootElement.GetProperty("entities")[0].GetProperty("states")[0].GetProperty("data").GetProperty("Line").GetString());
        }
        Assert.Equal(exported, scene.ToJson(manifest));
    }

    [Fact]
    public void ASceneWithOnlyAnUnresolvedTextKeyStillCannotExport()
    {
        var scene = new TlScene();
        var entity = new TlScene.Entity();
        entity.States.Add((typeof(Txt.SavedCaption), Bytes(new Txt.SavedCaption { Line = TlText.Of("unresolved") })));
        scene.Entities.Add(entity);
        var error = Assert.Throws<BakeDiagnosticException>(() => scene.ToJson(new LibraryManifest()));
        Assert.Contains("carries no string", error.Message);
    }

    [Theory]
    [InlineData("Hello, timeline")]
    [InlineData("বাংলা ✨")]
    [InlineData("Quote \"line\"\n🦋")]
    public void AHandBuiltSceneResolvesTextFromTheAmbientTable(string text)
    {
        var scene = new TlScene();
        var entity = new TlScene.Entity();
        var value = TlText.Of(text);
        entity.States.Add((typeof(Txt.SavedCaption), Bytes(new Txt.SavedCaption { Line = value, Repeated = value })));
        scene.Entities.Add(entity);
        var manifest = new LibraryManifest();
        var previous = TextTable.Current;
        var ambient = TextTable.Of([text], "ambient");
        using (TextTable.Use(ambient))
        {
            using var document = JsonDocument.Parse(scene.ToJson(manifest));
            var fields = document.RootElement.GetProperty("entities")[0].GetProperty("states")[0].GetProperty("data");
            Assert.Equal(text, fields.GetProperty("Line").GetString());
            Assert.Equal(text, fields.GetProperty("Repeated").GetString());
            Assert.Equal("", fields.GetProperty("Empty").GetString());
            Assert.Same(ambient, TextTable.Current);
        }
        Assert.Same(previous, TextTable.Current);
    }

    [Theory]
    [InlineData("")]
    [InlineData("owned")]
    public void AReadSceneDoesNotBorrowAnAmbientSpellingAndRestoresItsScope(string owned)
    {
        var manifest = new LibraryManifest();
        var previous = TextTable.Current;
        var ambient = TextTable.Of(["foreign"], "ambient");
        using (TextTable.Use(ambient))
        {
            var scene = TlScene.Read(JsonSerializer.SerializeToUtf8Bytes(new
            {
                schema = 1,
                entities = new[] { new { states = new[] { new { @namespace = "Txt", type = "SavedCaption", data = new { Line = owned, Repeated = owned, Empty = "" } } } } },
            }), Resolver(), manifest);
            Assert.Same(ambient, TextTable.Current);
            using (var document = JsonDocument.Parse(scene.ToJson(manifest)))
            {
                var fields = document.RootElement.GetProperty("entities")[0].GetProperty("states")[0].GetProperty("data");
                Assert.Equal(owned, fields.GetProperty("Line").GetString());
                Assert.Equal(owned, fields.GetProperty("Repeated").GetString());
            }
            Assert.Same(ambient, TextTable.Current);
            scene.Entities[0].States[0] = (typeof(Txt.SavedCaption), Bytes(new Txt.SavedCaption { Line = TlText.Of("foreign") }));
            var error = Assert.Throws<BakeDiagnosticException>(() => scene.ToJson(manifest));
            Assert.Contains("carries no string", error.Message);
            Assert.Same(ambient, TextTable.Current);
        }
        Assert.Same(previous, TextTable.Current);
    }

    static unsafe byte[] Bytes<T>(T value) where T : unmanaged
    {
        var bytes = new byte[sizeof(T)];
        fixed (byte* p = bytes) *(T*)p = value;
        return bytes;
    }
}
}
