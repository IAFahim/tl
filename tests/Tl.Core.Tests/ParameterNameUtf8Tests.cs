using System.Buffers.Binary;
using System.Security.Cryptography;
using Tl.TestSupport;
using Xunit;

namespace Tl.Core.Tests;

public sealed class ParameterNameUtf8Tests
{
    struct Clip { public int Value; }

    struct Track : IBlend<Clip>
    {
        public void Blend(in Clip first, in Clip second, float factor, out Clip result) => result = first;
    }

    static byte[] Library(string name, bool literal = true)
    {
        var tlb = new DomainBaker().Track<Track, Clip>(default).Clip(0, 0, 3, new Clip { Value = 1 }).Bake();
        var part = new LibraryPart
        {
            Name = "track", Tlb = tlb,
            Params = [new LibraryParam { Name = name, Track = 0, ClipStart = 0, Width = 4 }]
        };
        var settings = LibrarySettings.Default;
        settings.Params = literal
            ? [new LibraryParamDecl { Name = name, Type = ParamType.Int }, new LibraryParamDecl { Name = "\ufffd", Type = ParamType.Int }]
            : [new LibraryParamDecl { Name = name, Type = ParamType.Int }];
        return LibraryAssembler.Assemble([part], 60, settings);
    }

    static int U32(byte[] bytes, int at) => checked((int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(at)));

    [Theory]
    [InlineData("FF")]
    [InlineData("80")]
    [InlineData("C2")]
    [InlineData("E282")]
    [InlineData("F09F92")]
    [InlineData("C0AF")]
    [InlineData("EDA080")]
    public void InvalidParameterNameBytesAreRejectedBeforeLookup(string hex)
    {
        var invalid = Convert.FromHexString(hex);
        var bytes = Library(new string('A', invalid.Length));
        var section = U32(bytes, 36);
        var namesAt = section + 16 + U32(bytes, section + 4) * 8 + U32(bytes, section + 8) * 12;
        var firstName = namesAt + U32(bytes, section + 16);
        Assert.Equal(invalid.Length, (int)BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(section + 20)));
        invalid.CopyTo(bytes.AsSpan(firstName));
        SHA256.HashData(bytes.AsSpan(0, bytes.Length - 32), bytes.AsSpan(bytes.Length - 32));

        var actual = TimelineWorld.Check(bytes, out int offset, out string message);
        string? stored = null;
        int alias = -1;
        var error = Record.Exception(() =>
        {
            using var world = new TimelineWorld(bytes);
            stored = world.ParamName(0);
            alias = world.ParamOf("\ufffd");
        });
        Assert.True(actual == LibraryError.ParamSection && offset == 36 && error is ArgumentException,
            $"Invalid parameter bytes {hex}: check {actual} at {offset}, stored '{stored}', literal lookup {alias}, error {error?.GetType().Name ?? "none"}, {message}.");
    }

    [Theory]
    [InlineData("ordinary")]
    [InlineData("নাম")]
    [InlineData("\ufffd")]
    [InlineData("name\U0001f600")]
    [InlineData("e\u0301")]
    [InlineData("\u00e9")]
    public void ValidParameterNameBytesRetainTheirIdentity(string name)
    {
        var bytes = Library(name, false);
        Assert.Equal(LibraryError.None, TimelineWorld.Check(bytes, out _));
        using var world = new TimelineWorld(bytes);
        Assert.Equal(name, world.ParamName(0));
        Assert.Equal(0, world.ParamOf(name));
    }

    [Fact]
    public void LiteralReplacementCharacterDoesNotShadowOrdinaryParameter()
    {
        using var world = new TimelineWorld(Library("A"));
        Assert.Equal("A", world.ParamName(0));
        Assert.Equal("\ufffd", world.ParamName(1));
        Assert.Equal(0, world.ParamOf("A"));
        Assert.Equal(1, world.ParamOf("\ufffd"));
    }
}
