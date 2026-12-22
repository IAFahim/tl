namespace DiffDriver;

public sealed class Rand(ulong seed)
{
    ulong _s = seed * 0x9E3779B97F4A7C15UL + 0x1234567;
    public uint Next()
    {
        _s += 0x9E3779B97F4A7C15UL;
        var z = _s;
        z = (z ^ z >> 30) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ z >> 27) * 0x94D049BB133111EBUL;
        return (uint)((z ^ z >> 31) >> 32);
    }
    public int Below(int n) => n <= 1 ? 0 : (int)(Next() % (uint)n);
    public int In(int low, int high) => low + Below(high - low + 1);
    public bool Chance(double p) => Below(1000000) < p * 1000000;
    public T Pick<T>(params T[] items) => items[Below(items.Length)];
}
