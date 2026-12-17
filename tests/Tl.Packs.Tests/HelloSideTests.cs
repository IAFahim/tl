using Xunit;

namespace Tl.Packs.Tests;

public sealed class HelloSideTests
{
    [Fact]
    public void TheSideMoveArrivesWithTheForwardMoveAndUndoesWithIt()
    {
        var path = Path.Combine(ForceTests.Root(), "demos", "hello-side", "HelloSide.tlib");
        var changes = HelloSide.Host.Run(File.ReadAllBytes(path));
        Assert.Equal(new[] { (30, 5f, -2f), (90, 13f, 1f), (119, 5f, -2f) }, changes);
    }
}
