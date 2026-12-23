using System.Threading;

public static class Gate
{
    [System.ThreadStatic] public static int Me;
    static readonly SemaphoreSlim[] Turns = { new(1), new(0) };
    public static void Enter() => Turns[Me].Wait();
    public static void Leave() => Turns[1 - Me].Release();
}
