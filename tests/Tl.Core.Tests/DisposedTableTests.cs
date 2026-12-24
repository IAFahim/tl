using Xunit;

namespace Tl.Core.Tests;

public sealed class DisposedTableTests
{
    [Fact]
    public void ADisposedTableThrows()
    {
        using var world = new TimelineWorld(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "v1.tlib")));
        using var image = new PlaybackImage();
        var players = new PlaybackTable(4);
        players.Start(1, 1);
        world.ApplyRequests(players, true);
        world.Advance(players);
        players.Save(image);
        Assert.Equal(1, players.SlotCountOf(1));
        players.Dispose();
        players.Dispose();
        Action[] uses = [() => players.CountOf(1), () => players.SlotCountOf(1), () => players.IsPlaying(1, 1), () => players.Find(1, 1, out _), () => players.Start(1, 1), () => players.Start(1, 1, 0, 7), () => players.StopInstance(1, 7), () => players.StopAll(1),
            () => players.Seek(1, 1, 3), () => players.SetSpeed(1, 1, 8), () => players.Reset(1), () => players.Save(image), () => players.Restore(image), () => _ = players.View];
        foreach (var use in uses) Assert.Throws<ObjectDisposedException>(use);
    }
}
