using Tl;

namespace OmittedData;

public struct Nested
{
    public int A;
    public int B;
    public Nested() { A = 101; B = 102; }
}

public struct Clip
{
    public int A;
    public int B;
    public Nested Nested;
    public Clip() { A = 201; B = 202; Nested = new Nested(); }
}

public struct Track : IBlend<Clip>
{
    public int A;
    public int B;
    public Track() { A = 301; B = 302; }
    public void Blend(in Clip first, in Clip second, float factor, out Clip result) => result = first;
}

public struct Marker
{
    public int A;
    public int B;
    public Marker() { A = 401; B = 402; }
}
