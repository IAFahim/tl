using System.Globalization;
using System.Text.Json.Serialization;

namespace KindFeatures;

sealed class Row
{
    [JsonInclude] public string Feature = "", What = "", Shape = "";
    [JsonInclude] public double Mix;
    [JsonInclude] public int Workers, Rounds, Steps;
    [JsonInclude] public bool Control;
    [JsonInclude] public double NewMs, NewMin, NewMax, TodayMs, TodayMin, TodayMax, NewSetupMs, TodaySetupMs, Packed, Requests, NewBytes, TodayBytes;
    [JsonInclude] public long NewAlloc, TodayAlloc, Playing;
    [JsonInclude] public string? Diff;

    public const string Head = "feature         mix%  shape         new ms (range)            today ms (range)          gain  ns/pb new  today  alloc new  today  packed  playing  req/step  setup new  today  same";
    public const string MemoryHead = "feature         mix%  shape         bytes/pb new   today  less";

    double Per(double ms) => ms * 1e6 / Math.Max(1, Playing);

    static string Text(FormattableString text) => FormattableString.Invariant(text);

    public string Line => Text($"{Feature,-14} {Mix,5}  {Shape,-12} {NewMs,7:F3} {Range(NewMin, NewMax),-16} {TodayMs,8:F3} {Range(TodayMin, TodayMax),-16} {TodayMs / NewMs,5:F2} {Per(NewMs),10:F2} {Per(TodayMs),6:F2} {NewAlloc,10} {TodayAlloc,6} {Packed * 100,6:F1}% {Playing,8} {Requests,9:F0} {NewSetupMs,10:F0} {TodaySetupMs,6:F0}  {(Diff == null ? "yes" : "DIFF")}");

    public string MemoryLine => Text($"{Feature,-14} {Mix,5}  {Shape,-12} {NewBytes,13:F1} {TodayBytes,7:F1} {TodayBytes / NewBytes,5:F2}");

    static string Range(double least, double most) => Text($"({least:F3}-{most:F3})");
}
