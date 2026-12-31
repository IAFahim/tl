using Tl.TestSupport;
using Xunit;

namespace Tl.Core.Tests;

public sealed class RequestOrderTests
{
    struct Clip { public int Value; }
    struct Track : IBlend<Clip>
    {
        public void Blend(in Clip first, in Clip second, float factor, out Clip result) => result = first;
    }

    static byte[] Library()
    {
        var tlb = new DomainBaker().Track<Track, Clip>(default).Clip(0, 0, 64, new Clip { Value = 1 }).Looping().Bake();
        return LibraryAssembler.Assemble([new LibraryPart { Name = "Run", Tlb = tlb }], 60, LibrarySettings.Default);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RequestsApplyInTheOrderSentWhicheverCallSentThem(bool saved)
    {
        using var world = new TimelineWorld(Library());
        using var players = new PlaybackTable(3);
        using var image = new PlaybackImage();
        players.Start(0, 1);
        world.Requests(players).For(0, -1).Stop(1);
        world.Requests(players).For(1, -1).Start(1);
        players.Stop(1, 1);
        world.Requests(players).For(2, -1).Stop(1);
        players.Start(2, 1);
        if (saved)
        {
            players.Save(image);
            players.StopAll(2);
            players.Restore(image);
        }
        world.ApplyRequests(players);
        Assert.False(players.IsPlaying(0, 1));
        Assert.False(players.IsPlaying(1, 1));
        Assert.True(players.IsPlaying(2, 1));
    }
}
