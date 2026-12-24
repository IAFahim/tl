using System.Globalization;
using System.Text.Json;

#if FIGHT_FUSED
namespace FightFused;
#else
namespace Fight;
#endif

sealed record Result
{
    internal static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public string Version { get; init; } = Name;
    public string Machine { get; init; } = Host.Processor;
    public int Processors { get; init; } = Environment.ProcessorCount;
    public string Runtime { get; init; } = Host.Runtime;
    public int VectorBits { get; init; } = Host.VectorBits;
    public required string Shape { get; init; }
    public required string Game { get; init; }
    public required int Fighters { get; init; }
    public required int Workers { get; init; }
    public required int Runs { get; init; }
    public required int Steps { get; init; }
    public required int WarmSteps { get; init; }
    public required int BetweenMegabytes { get; init; }
    public required int StepsPerSecond { get; init; }
    public required string Without { get; init; }
    public required string Twice { get; init; }
    public required int Kinds { get; init; }
    public required int SlotsPerFighter { get; init; }
    public required int LibraryBytes { get; init; }
    public required double TimelinesPerFighter { get; init; }
    public required int MostTimelines { get; init; }
    public required double OverSlots { get; init; }
    public required double Starts { get; init; }
    public required double Stops { get; init; }
    public required double Pauses { get; init; }
    public required double SpeedChanges { get; init; }
    public required double Pulses { get; init; }
    public required double Attacks { get; init; }
    public required double Hits { get; init; }
    public required double Packed { get; init; }
    public required double PackedLowest { get; init; }
    public required double InHitStop { get; init; }
    public required double AtOtherSpeed { get; init; }
    public required double Asked { get; init; }
    public required double Unexplained { get; init; }
    public required double Resting { get; init; }
    public required ArmResult[] Arms { get; init; }

#if FIGHT_FUSED
    public const string Name = "fused";
#else
    public const string Name = "written";
#endif

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public string ToText() => string.Join(Environment.NewLine,
    [
        "",
        Text($"{Shape}: {Fighters} fighters, {Game}; {TimelinesPerFighter:F1} timelines playing per fighter (most {MostTimelines}), {SlotsPerFighter} slots per fighter, {OverSlots:P1} of the fighters over it, {Kinds} kinds"),
        Text($"  per fighter and second: {Starts:F2} starts, {Stops:F2} stops, {Pauses:F2} pauses, {SpeedChanges:F2} speed changes, {Pulses:F2} pulses, {Attacks:F2} attacks, {Hits:F2} hits"),
        Text($"  packed {Packed:P1} (lowest step {PackedLowest:P1}); not packed: {InHitStop:P1} in hit-stop, {AtOtherSpeed:P1} at another speed, {Asked:P1} started or stopped something, {Unexplained:P1} unexplained; {Resting:P1} have nothing that advances"),
        .. Arms.SelectMany(static a => new[]
        {
            Text($"  {a.Arm,-6} tl median {a.MedianMs:F4} ms, p99 {a.P99Ms:F4}, slowest step {a.SlowestStepMs:F4}, slowest seen {a.SlowestSeenMs:F4}; {a.NsPerFighter:F1} ns per fighter, {a.NsPerTimeline:F1} per playing timeline"),
            Text($"         send {a.SendMs:F4} ms, tick {a.TickMs:F4}, systems {a.SystemsMs:F4}; game code {a.GameMs:F4}; setup {a.SetupMs:F2}, first step {a.FirstStepMs:F3}; {a.AllocatedBytes} B allocated"),
        }),
    ]);

    static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}

sealed record TrackResult
{
    public string Version { get; init; } = Result.Name;
    public string Machine { get; init; } = Host.Processor;
    public int Processors { get; init; } = Environment.ProcessorCount;
    public string Runtime { get; init; } = Host.Runtime;
    public int VectorBits { get; init; } = Host.VectorBits;
    public required string Kind { get; init; }
    public required string Change { get; init; }
    public required string Shape { get; init; }
    public required int Fighters { get; init; }
    public required int Workers { get; init; }
    public required int Runs { get; init; }
    public required int Steps { get; init; }
    public required int WarmSteps { get; init; }
    public required int BetweenMegabytes { get; init; }
    public required int StepsPerSecond { get; init; }
    public required int Timelines { get; init; }
    public required int Tracks { get; init; }
    public required double Playing { get; init; }
    public required double Packed { get; init; }
    public required double PackedBefore { get; init; }
    public required int LibraryBytes { get; init; }
    public required int LibraryBytesBefore { get; init; }
    public required double Ms { get; init; }
    public required double MsBefore { get; init; }
    public required double SendMs { get; init; }
    public required double TickMs { get; init; }
    public required double SystemsMs { get; init; }
    public required double GameMs { get; init; }

    public string ToJson() => JsonSerializer.Serialize(this, Result.Json);

    public string ToText()
    {
        var gained = (Ms - MsBefore) * 1e6;
        return string.Create(CultureInfo.InvariantCulture, $"{Shape,-7}{Kind,-10}{Change,-8} {Ms:F4} ms, before {MsBefore:F4}: {gained / Fighters:+0.0;-0.0;0.0} ns per fighter{(Playing == 0 ? "" : string.Create(CultureInfo.InvariantCulture, $", {gained / Fighters / Playing:+0.0;-0.0;0.0} per playing track"))}; send {SendMs * 1e6 / Fighters:+0.0;-0.0;0.0}, tick {TickMs * 1e6 / Fighters:+0.0;-0.0;0.0}, systems {SystemsMs * 1e6 / Fighters:+0.0;-0.0;0.0}, game {GameMs * 1e6 / Fighters:+0.0;-0.0;0.0}; {Playing:F2} tracks playing per fighter, {Tracks} tracks on {Timelines} timelines, library {LibraryBytes - LibraryBytesBefore:+0;-0;0} B, packed {Packed:P1} from {PackedBefore:P1}");
    }
}

sealed record ArmResult
{
    public required string Arm { get; init; }
    public required double MedianMs { get; init; }
    public required double P99Ms { get; init; }
    public required double SlowestStepMs { get; init; }
    public required double SlowestSeenMs { get; init; }
    public required double NsPerFighter { get; init; }
    public required double NsPerTimeline { get; init; }
    public required double SendMs { get; init; }
    public required double TickMs { get; init; }
    public required double SystemsMs { get; init; }
    public required double GameMs { get; init; }
    public required double SetupMs { get; init; }
    public required double FirstStepMs { get; init; }
    public required long AllocatedBytes { get; init; }
}
