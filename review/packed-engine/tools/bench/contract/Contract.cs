namespace RvContract;

public sealed class Shape
{
    public string Name = "";
    public int Rows = 1000, Active = 4, Workers = 1, Timelines = 500, Shortest = 30, Spread = 31, Live = 8, Slots;
    public bool Entity, Random, OneShot, ReadView, FindOne, ViewOnce;
    public int Churn, Speed, Reverse, Seek, Stray;
    public int Measure = 64, Burst = 8, Warm = 200;

    public static Shape Parse(string text)
    {
        var s = new Shape { Name = text };
        foreach (var part in text.Split(','))
        {
            var kv = part.Split('=');
            var f = typeof(Shape).GetField(kv[0]) ?? throw new ArgumentException("no field " + kv[0]);
            f.SetValue(s, f.FieldType == typeof(bool) ? kv.Length < 2 || kv[1] == "1" : f.FieldType == typeof(string) ? kv[1] : int.Parse(kv[1]));
        }
        return s;
    }
}

public interface IBenchArm : IDisposable
{
    void Bake(Shape shape);
    void Open(Shape shape);
    void Step();
    ulong Hash();
    long Packed();
}
