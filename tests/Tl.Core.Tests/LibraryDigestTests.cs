using System.Security.Cryptography;
using Xunit;

namespace Tl.Core.Tests;

public sealed class LibraryDigestTests
{
    static byte[] Bytes(int length, uint seed)
    {
        var bytes = new byte[length];
        var state = seed | 1u;
        for (var i = 0; i < bytes.Length; i++)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            bytes[i] = (byte)(state >> 24);
        }
        return bytes;
    }

    static void AssertMatchesTheBcl(byte[] bytes)
    {
        Span<byte> managed = stackalloc byte[32];
        TimelineWorld.HashSha256(bytes, managed);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(bytes)), Convert.ToHexString(managed));
    }

    [Fact]
    public void EveryLengthAcrossThreeBlocksMatchesTheBcl()
    {
        for (var length = 0; length <= 200; length++) AssertMatchesTheBcl(Bytes(length, (uint)length));
    }

    [Fact]
    public void LengthsBesideEachPaddingBoundaryMatchTheBcl()
    {
        foreach (var blocks in new[] { 1, 2, 15, 16, 1023, 1024, 16384 })
            for (var delta = -9; delta <= 9; delta++)
            {
                var length = blocks * 64 + delta;
                AssertMatchesTheBcl(Bytes(length, (uint)(length * 7919)));
            }
    }

    [Fact]
    public void AllZeroAndAllOneBlocksMatchTheBcl()
    {
        AssertMatchesTheBcl(new byte[4096]);
        var ones = new byte[4096];
        Array.Fill(ones, (byte)0xFF);
        AssertMatchesTheBcl(ones);
    }

    [Fact]
    public void TheKnownAnswerForAbcIsTheFipsDigest()
    {
        Span<byte> digest = stackalloc byte[32];
        TimelineWorld.HashSha256("abc"u8, digest);
        Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", Convert.ToHexString(digest));
    }
}
