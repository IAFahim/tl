using System.Text;
using Tl.TestSupport;
using Xunit;

namespace Tl.Core.Tests;

public sealed class AuthoredNameEncodingTests
{
    struct Clip { public int Value; }

    struct Track : IBlend<Clip>
    {
        public void Blend(in Clip first, in Clip second, float factor, out Clip result) => result = first;
    }

    static byte[] Tlb() => new DomainBaker().Track<Track, Clip>(default).Clip(0, 0, 3, new Clip { Value = 1 }).Bake();

    static byte[] Library(string name) =>
        LibraryAssembler.Assemble([new LibraryPart { Name = name, Tlb = Tlb() }], 60, LibrarySettings.Default);

    static byte[] ParamLibrary(string name)
    {
        var part = new LibraryPart
        {
            Name = "track",
            Tlb = Tlb(),
            Params = [new LibraryParam { Name = name, Track = 0, ClipStart = 0, Width = 4 }]
        };
        var settings = LibrarySettings.Default;
        settings.Params = [new LibraryParamDecl { Name = name, Type = ParamType.Int }];
        return LibraryAssembler.Assemble([part], 60, settings);
    }

    [Theory]
    [InlineData(0xd800)]
    [InlineData(0xdbff)]
    [InlineData(0xdc00)]
    [InlineData(0xdfff)]
    public void TimelineAssemblyRejectsAnUnpairedAuthoredSurrogate(int code)
    {
        var name = "name" + (char)code;
        string? stored = null;
        ushort alias = 0;
        var error = Record.Exception(() =>
        {
            using var world = new TimelineWorld(Library(name));
            stored = world.NameOf(1);
            alias = world.Find("name\ufffd");
        });
        Assert.True(error is EncoderFallbackException, $"Timeline assembly accepted or misdiagnosed U+{code:X4}, stored '{stored}', replacement lookup {alias}, error {error?.GetType().Name ?? "none"}.");
    }

    [Theory]
    [InlineData(0xd800)]
    [InlineData(0xdbff)]
    [InlineData(0xdc00)]
    [InlineData(0xdfff)]
    public void ParamAssemblyRejectsAnUnpairedAuthoredSurrogate(int code)
    {
        var name = "name" + (char)code;
        string? stored = null;
        int alias = -1;
        var error = Record.Exception(() =>
        {
            using var world = new TimelineWorld(ParamLibrary(name));
            stored = world.ParamName(0);
            alias = world.ParamOf("name\ufffd");
        });
        Assert.True(error is EncoderFallbackException, $"Param assembly accepted or misdiagnosed U+{code:X4}, stored '{stored}', replacement lookup {alias}, error {error?.GetType().Name ?? "none"}.");
    }

    [Theory]
    [InlineData("ordinary")]
    [InlineData("নাম")]
    [InlineData("name\ufffd")]
    [InlineData("name\U0001f600")]
    [InlineData("e\u0301")]
    public void ValidAuthoredNamesRoundTripWithoutNormalization(string name)
    {
        using var world = new TimelineWorld(Library(name));
        Assert.Equal(name, world.NameOf(1));
        Assert.Equal((ushort)1, world.Find(name));
        using var param = new TimelineWorld(ParamLibrary(name));
        Assert.Equal(name, param.ParamName(0));
        Assert.Equal(0, param.ParamOf(name));
    }

    [Fact]
    public void ValidOrdinalNamesRemainDistinct()
    {
        var tlb = Tlb();
        using var world = new TimelineWorld(LibraryAssembler.Assemble([
            new LibraryPart { Name = "e\u0301", Tlb = tlb },
            new LibraryPart { Name = "\u00e9", Tlb = tlb }
        ], 60, LibrarySettings.Default));
        Assert.Equal("e\u0301", world.NameOf(1));
        Assert.Equal("\u00e9", world.NameOf(2));
        Assert.Equal((ushort)1, world.Find("e\u0301"));
        Assert.Equal((ushort)2, world.Find("\u00e9"));
    }
}
