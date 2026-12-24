using Tl;

namespace MemoryBench;

public sealed class Snapshots : IDisposable
{
    readonly IScene _scene;
    readonly PlaybackImage[] _images;
    readonly byte[][][] _columns;

    public Snapshots(IScene scene, int count)
    {
        _scene = scene;
        _images = new PlaybackImage[count];
        _columns = new byte[count][][];
        for (var i = 0; i < count; i++)
        {
            _images[i] = new();
            _columns[i] = [.. scene.Columns.Select(static c => new byte[c.Bytes])];
        }
    }

    public long Bytes => _images.Max(static i => i.Length) + _scene.Columns.Sum(static c => c.Bytes);

    public void Save(long tick)
    {
        var at = (int)(tick % _images.Length);
        _scene.Players.Save(_images[at]);
        for (var c = 0; c < _columns[at].Length; c++) _scene.Columns[c].Save(_columns[at][c]);
    }

    public void Load(long tick)
    {
        var at = (int)(tick % _images.Length);
        _scene.Players.Restore(_images[at]);
        for (var c = 0; c < _columns[at].Length; c++) _scene.Columns[c].Load(_columns[at][c]);
    }

    public void Dispose()
    {
        foreach (var image in _images) image.Dispose();
    }
}
