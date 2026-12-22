using System.Runtime.InteropServices;
namespace KernReview;

unsafe sealed class Guard : IDisposable
{
    [DllImport("libc", SetLastError = true)] static extern void* mmap(void* at, nuint bytes, int prot, int flags, int fd, nint offset);
    [DllImport("libc", SetLastError = true)] static extern int mprotect(void* at, nuint bytes, int prot);
    [DllImport("libc", SetLastError = true)] static extern int munmap(void* at, nuint bytes);
    const int Page = 4096;
    readonly byte* _base;
    readonly nuint _all, _body;

    public Guard(long bytes)
    {
        _body = (nuint)((bytes + Page - 1) / Page * Page);
        if (_body == 0) _body = Page;
        _all = _body + 2 * Page;
        _base = (byte*)mmap(null, _all, 3, 0x22, -1, 0);
        if ((nint)_base == -1) throw new OutOfMemoryException("mmap");
        if (mprotect(_base, Page, 0) != 0 || mprotect(_base + Page + _body, Page, 0) != 0) throw new Exception("mprotect");
        new Span<byte>(_base + Page, (int)_body).Fill(0xA5);
    }

    public byte* At(long bytes, bool end) => end ? _base + Page + _body - bytes : _base + Page;

    public static T* Of<T>(long count, bool end, List<Guard> keep) where T : unmanaged
    {
        var g = new Guard(count * sizeof(T));
        keep.Add(g);
        return (T*)g.At(count * sizeof(T), end);
    }

    public static T* Copy<T>(T* from, long count, bool end, List<Guard> keep) where T : unmanaged
    {
        var to = Of<T>(count, end, keep);
        Buffer.MemoryCopy(from, to, count * sizeof(T), count * sizeof(T));
        return to;
    }

    public void Dispose() => munmap(_base, _all);

    public static void Free(List<Guard> keep)
    {
        foreach (var g in keep) g.Dispose();
        keep.Clear();
    }
}
