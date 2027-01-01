using System.Buffers.Binary;
using System.Security.Cryptography;
using Xunit;

namespace Tl.Core.Tests;

public sealed class ManifestNameLayoutTests
{
    static byte[] Golden(string file) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, file));
    static int U32(byte[] bytes, int at) => checked((int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(at)));
    static void Put(byte[] bytes, int at, int value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(at), (uint)value);
    static void Redigest(byte[] bytes) => SHA256.HashData(bytes.AsSpan(0, bytes.Length - 32), bytes.AsSpan(bytes.Length - 32));

    static byte[] Library(params string[] names)
    {
        var golden = Golden("v1.tlib");
        var first = U32(golden, 12);
        var tlb = golden.AsSpan(U32(golden, first + 16), U32(golden, first + 20)).ToArray();
        return LibraryAssembler.Assemble(names.Select(name => new LibraryPart { Name = name, Tlb = tlb }).ToArray(), 60, LibrarySettings.Default);
    }

    static (byte[] bytes, int row) Misplaced(string shape)
    {
        var bytes = shape == "overlap" ? Library("AB", "B") : shape == "reordered" ? Library("A", "B") : Library("ordinary");
        var manifest = U32(bytes, 12);
        var blob = U32(bytes, 16);
        var row = manifest;
        if (shape == "header")
        {
            Put(bytes, row + 8, 0);
            Put(bytes, row + 12, 4);
        }
        else if (shape == "blob")
        {
            Put(bytes, row + 8, blob);
            Put(bytes, row + 12, 4);
        }
        else if (shape == "crosses-blob")
        {
            Put(bytes, row + 8, blob - 2);
            Put(bytes, row + 12, 4);
        }
        else if (shape == "overlap")
        {
            row += 32;
            Put(bytes, row + 8, U32(bytes, manifest + 8) + 1);
        }
        else if (shape == "reordered")
        {
            row += 32;
            var firstName = U32(bytes, manifest + 8);
            var secondName = U32(bytes, row + 8);
            (bytes[firstName], bytes[secondName]) = (bytes[secondName], bytes[firstName]);
            Put(bytes, manifest + 8, secondName);
            Put(bytes, row + 8, firstName);
        }
        else throw new ArgumentException(nameof(shape));
        Redigest(bytes);
        return (bytes, row);
    }

    [Theory]
    [InlineData("header")]
    [InlineData("blob")]
    [InlineData("crosses-blob")]
    [InlineData("overlap")]
    [InlineData("reordered")]
    public void RejectsNameRangesOutsideTheOrderedNameSection(string shape)
    {
        var (bytes, row) = Misplaced(shape);
        var check = TimelineWorld.Check(bytes, out var offset, out var message);
        string? loaded = null;
        var error = Record.Exception(() =>
        {
            using var world = new TimelineWorld(bytes);
            loaded = world.NameOf(1);
        });
        Assert.True(check == LibraryError.ManifestNameOutOfBounds && offset == row && error is ArgumentException,
            $"Name range {shape}: check {check} at {offset} (expected row {row}), loaded '{loaded}', error {error?.GetType().Name ?? "none"}, {message}.");
    }

    [Theory]
    [InlineData("header")]
    [InlineData("blob")]
    [InlineData("crosses-blob")]
    [InlineData("overlap")]
    [InlineData("reordered")]
    public void RejectedNameRangeReloadKeepsThePriorLibrary(string shape)
    {
        var (bytes, _) = Misplaced(shape);
        using var world = new TimelineWorld(Library("baseline"));
        var error = Record.Exception(() => world.Reload(bytes));
        Assert.True(error is ArgumentException && world.NameOf(1) == "baseline" && world.Find("baseline") == 1,
            $"Name range {shape}: reload error {error?.GetType().Name ?? "none"}, current name '{world.NameOf(1)}'.");
    }

    [Fact]
    public void AssembledUtf8NamesAndDeduplicatedTimelineBlobsKeepIdentity()
    {
        string[] names = ["", "AB", "B", "cue\U0001f600", "বাংলা"];
        var bytes = Library(names);
        Assert.Equal(LibraryError.None, TimelineWorld.Check(bytes, out _));
        using var world = new TimelineWorld(bytes);
        var manifest = U32(bytes, 12);
        for (ushort n = 1; n <= names.Length; n++)
        {
            Assert.Equal(names[n - 1], world.NameOf(n));
            Assert.Equal(n, world.Find(names[n - 1]));
            Assert.Equal(U32(bytes, manifest + 16), U32(bytes, manifest + (n - 1) * 32 + 16));
        }
    }

    [Fact]
    public void LegacyGoldenArchivesKeepTheirManifestIdentities()
    {
        foreach (var file in new[] { "v1.tlib", "kinds.tlib" })
        {
            var bytes = Golden(file);
            Assert.Equal(LibraryError.None, TimelineWorld.Check(bytes, out _));
            using var world = new TimelineWorld(bytes);
            var manifest = U32(bytes, 12);
            var count = U32(bytes, 8);
            for (ushort n = 1; n <= count; n++)
            {
                var row = manifest + (n - 1) * 32;
                var name = System.Text.Encoding.UTF8.GetString(bytes, U32(bytes, row + 8), U32(bytes, row + 12));
                Assert.Equal(name, world.NameOf(n));
                Assert.Equal(n, world.Find(name));
            }
        }
    }
}
