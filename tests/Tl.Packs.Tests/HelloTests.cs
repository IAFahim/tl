using Tl.Bake;
using Xunit;

namespace Tl.Packs.Tests;

public sealed class HelloTests
{
    const ulong Hash = 13966574682605917409UL;

    static string Demo(string file) => Path.Combine(ForceTests.Root(), "demos", "hello", file);

    [Fact]
    public void ThePlayerJumpsAtTheClipsAndComesBackWhenAsked()
    {
        var changes = HelloTl.Host.Run(File.ReadAllBytes(Demo("HelloTl.tlib")));
        Assert.Equal(new[] { (30, 5f), (90, 13f), (119, 5f) }, changes);
    }

    [Fact]
    public void TheCommittedLibraryIsTheBakeOfTheJson()
    {
        var scene = Demo("hello.scene.json");
        Assert.Equal(File.ReadAllBytes(Demo("HelloTl.tlib")), RunCommand.BakeProject(scene, File.ReadAllBytes(scene), [typeof(HelloTl.Teleported).Assembly.Location]));
    }

    [Fact]
    public void TheSceneGivesItsPinnedHash()
    {
        var hash = RunCommand.Scene(Demo("hello.scene.json"), null, [typeof(HelloTl.Teleported).Assembly.Location], HelloTl.Host.Steps, 0, false, new StringWriter(), out _);
        Assert.Equal(Hash, hash);
    }

    [Fact]
    public void ASystemThatASceneRunCannotCallIsNamed()
    {
        var before = Console.Error;
        var errors = new StringWriter();
        Console.SetError(errors);
        try
        {
            var hash = RunCommand.Scene(Demo("hello.scene.json"), null, [typeof(HelloTl.Teleported).Assembly.Location, typeof(NeedsMoreThanSpans).Assembly.Location], HelloTl.Host.Steps, 0, false, new StringWriter(), out _);
            Assert.Equal(Hash, hash);
        }
        finally
        {
            Console.SetError(before);
        }
        Assert.Contains($"system '{typeof(NeedsMoreThanSpans).FullName}' did not run", errors.ToString());
    }
}

[TimelineSystem]
public ref struct NeedsMoreThanSpans
{
    public int Steps;

    public void Run(TimelineWorld world, PlaybackTable players, bool forward) => Steps++;
}
