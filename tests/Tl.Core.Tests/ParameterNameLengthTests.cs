using System.Reflection;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using Tl.TestSupport;
using Xunit;
using Xunit.Abstractions;

namespace Tl.Core.Tests;

public sealed class ParameterNameLengthTests(ITestOutputHelper output)
{
    const string Short = "z-short-control";
    static readonly UTF8Encoding Utf8 = new(false, true);

    struct Clip { public int Value; }

    struct Track : IBlend<Clip>
    {
        public void Blend(in Clip first, in Clip second, float factor, out Clip result) => result = first;
    }

    public static IEnumerable<object[]> Cases()
    {
        foreach (var style in new[] { 1, 2, 3, 4 })
        foreach (var bytes in new[] { 12, 65534, 65535, 65536, 65537, 65538 })
            yield return [style, bytes];
    }

    static string Name(int style, int bytes) => style switch
    {
        1 => new string('a', bytes),
        2 => new string('é', bytes / 2) + new string('a', bytes % 2),
        3 => new string('界', bytes / 3) + new string('a', bytes % 3),
        4 => string.Concat(Enumerable.Repeat("😀", bytes / 4)) + new string('a', bytes % 4),
        _ => throw new ArgumentOutOfRangeException(nameof(style)),
    };

    static byte[] Library(string name)
    {
        var tlb = new DomainBaker().Track<Track, Clip>(default)
            .Clip(0, 0, 1, new Clip { Value = 7 }).Clip(0, 2, 3, new Clip { Value = 11 }).Bake();
        var settings = LibrarySettings.Default;
        settings.Params = [new LibraryParamDecl { Name = Short, Type = ParamType.Int }, new LibraryParamDecl { Name = name, Type = ParamType.Int }];
        var part = new LibraryPart
        {
            Name = "parameter-boundary",
            Tlb = tlb,
            Params =
            [
                new LibraryParam { Name = name, Track = 0, ClipStart = 0, Width = 4 },
                new LibraryParam { Name = Short, Track = 0, ClipStart = 2, Width = 4 },
            ],
        };
        return LibraryAssembler.Assemble([part], 60, settings);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void EncodedByteLimitPreservesValidNamesAndRejectsOversizeAtAuthoring(int style, int bytes)
    {
        var loaded = typeof(TimelineWorld).Assembly.GetCustomAttribute<TargetFrameworkAttribute>()!.FrameworkName;
#if TLCORE21
        Assert.Equal(".NETStandard,Version=v2.1", loaded);
#else
        Assert.Equal(".NETCoreApp,Version=v10.0", loaded);
#endif
        var name = Name(style, bytes);
        Assert.Equal(bytes, Utf8.GetByteCount(name));
        if (bytes > ushort.MaxValue)
        {
            var error = Assert.Throws<InvalidOperationException>(() => Library(name));
            Assert.Contains("UTF-8 bytes", error.Message);
            Assert.Contains("65535", error.Message);
            return;
        }

        var library = Library(name);
        using var world = new TimelineWorld(library);
        var index = world.ParamOf(name);
        var shortIndex = world.ParamOf(Short);
        Assert.Equal(2, world.ParamCount);
        Assert.InRange(index, 0, 1);
        Assert.Equal(1 - index, shortIndex);
        Assert.Equal(name, world.ParamName(index));
        Assert.Equal(Short, world.ParamName(shortIndex));
        Assert.Equal(ParamType.Int, world.ParamTypeOf(index));
        Assert.Equal(ParamType.Int, world.ParamTypeOf(shortIndex));
        output.WriteLine($"valid style={style} utf8={bytes} sha256={Convert.ToHexStringLower(SHA256.HashData(library))} framework={loaded}");
    }
}
