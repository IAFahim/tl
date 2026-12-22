namespace DiffContract;

public enum Op : byte
{
    Start, Stop, StopInstance, StopChannel, StopAll, Pause, Resume, Seek, Reverse,
    PauseChannel, ResumeChannel, SeekChannel, ReverseChannel, Speed, SpeedChannel, Reset,
    Tick, Run, Pulse, Enable, Save, Restore, Reload, Apply, Find, View, Hits, Poke, Layout, Param, Column, Remake, Hash, Enters,
}

public struct Act
{
    public Op Op;
    public int T, E, A, B, C;
    public uint Key;

    public override readonly string ToString() => $"{Op} t{T} e{E} a={A} b={B} c={C}" + (Key != 0 ? $" key={Key}" : "");
    public readonly string Code => $"{Op},{T},{E},{A},{B},{C},{Key}";

    public static Act Parse(string line)
    {
        var p = line.Split(',');
        return new Act { Op = Enum.Parse<Op>(p[0]), T = int.Parse(p[1]), E = int.Parse(p[2]), A = int.Parse(p[3]), B = int.Parse(p[4]), C = int.Parse(p[5]), Key = uint.Parse(p[6]) };
    }
}

public sealed class ClipPlan { public int Start, End; public int[] Raw = []; }
public sealed class TrackPlan { public string Type = ""; public List<ClipPlan> Clips = []; }
public sealed class TimelinePlan
{
    public string Name = "";
    public int Duration;
    public bool Loops, Hold;
    public string? Next, Channel;
    public List<TrackPlan> Tracks = [];
    public List<(int Tick, int Value)> Markers = [];
}
public sealed class LibraryPlan { public List<TimelinePlan> Timelines = []; }

public sealed class TablePlan { public int Entities, Slots; public int Reach; public ulong Systems; }

public sealed class Spec
{
    public List<LibraryPlan> Libraries = [];
    public List<TablePlan> Tables = [];
    public int Workers;
    public int PackLimit = 65536;
}

public sealed class Section { public string Name = ""; public int At, Stride, Count; public Func<ReadOnlyMemory<byte>, string>? Show; }

public interface IArm : IDisposable
{
    void Open(Spec spec);
    string Do(in Act act);
    int Look(int table, bool slots, List<Section> sections, ref byte[] into);
    byte[] Library(int index);
    long PackedNow(int table);
    long PlayingNow(int table);
    int Systems { get; }
    int PulseKinds { get; }
    int Kinds(int table);
}
