using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Tl;

bool smoke = args.Length == 2 && args[1] == "--smoke";
if (args.Length == 0 || args.Length > 2 || (args.Length == 2 && !smoke) || (args[0] != "restore" && args[0] != "save"))
    throw new ArgumentException("Usage: Tl710.ZeroHitAb restore|save [--smoke]");

var mode = args[0];
var entities = smoke ? 4096 : 1_000_000;
var warmups = smoke ? 1 : 7;
var repeats = smoke ? 2 : 13;
using var world = new TimelineWorld(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "game.tlib")));
using var source = new PlaybackTable(entities, 4);
using var target = new PlaybackTable(entities, 4);
using var image = new PlaybackImage();
const string damage = "KindGame.Damage";
string[] kinds = [damage];
var reach = new ulong[entities];
Array.Fill(reach, 1ul);
using var sourceKinds = new KindStore(world, source, kinds, reach);
using var targetKinds = new KindStore(world, target, kinds, reach);
var stomp = world.Find("stomp");
for (var entity = 0; entity < entities; entity++)
    source.Start(entity, stomp);
world.Tick(source);
source.Save(image);
var imageBytes = image.Length;
if (imageBytes <= 0 || target.SlotCountOf(0) != 0)
    throw new InvalidDataException("Expected a nonempty image and an initially empty target.");
var expected = Hash(source, sourceKinds);
var rate = RateOf(source);
target.Restore(image);
Verify(expected);

ExpectDigestRejection(() => Iterate(false, false));
target.Restore(image);
ExpectDigestRejection(() => Iterate(true, false));
source.Save(image);
target.Restore(image);
ExpectDigestRejection(() => Verify(expected ^ 1));
Verify(expected);

var save = mode == "save";
for (var i = 0; i < warmups; i++)
    Iterate(save, true);
var milliseconds = new double[repeats];
var managedBytes = new long[repeats];
for (var i = 0; i < repeats; i++)
    (milliseconds[i], managedBytes[i]) = Iterate(save, true);

if (Hash(source, sourceKinds) != expected)
    throw new InvalidDataException("The source changed during the benchmark.");
Console.WriteLine(JsonSerializer.Serialize(new
{
    mode, entities, warmups, repeats, imageBytes, milliseconds, managedBytes,
    frameHash = expected.ToString("X16"),
    runtime = RuntimeInformation.FrameworkDescription,
    arch = RuntimeInformation.ProcessArchitecture.ToString(),
    negatives = new[] { "restore-no-op", "save-no-op", "digest-mismatch" }
}));

(double Ms, long ManagedBytes) Iterate(bool save, bool execute)
{
    Poison(target, rate);
    if (save)
        target.Save(image);
    var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
    var start = Stopwatch.GetTimestamp();
    if (execute)
    {
        if (save) source.Save(image);
        else target.Restore(image);
    }
    var elapsed = Stopwatch.GetTimestamp() - start;
    var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
    if (save)
        target.Restore(image);
    Verify(expected);
    return (elapsed * 1000.0 / Stopwatch.Frequency, allocated);
}

void Verify(ulong hash)
{
    if (image.Length != imageBytes)
        throw new InvalidDataException($"Image length changed from {imageBytes} to {image.Length}.");
    if (Hash(target, targetKinds) != hash)
        throw new InvalidDataException("Playback digest mismatch.");
}

static void ExpectDigestRejection(Action attempt)
{
    try { attempt(); }
    catch (InvalidDataException e) when (e.Message == "Playback digest mismatch.") { return; }
    throw new InvalidDataException("The benchmark did not reject a divergent result.");
}

static unsafe byte RateOf(PlaybackTable players) => players.View.SlotOf(0, 0)->Rate;

static unsafe void Poison(PlaybackTable players, byte expectedRate)
{
    var slot = players.View.SlotOf(0, 0);
    if (players.SlotCountOf(0) != 1 || slot->Rate != expectedRate)
        throw new InvalidDataException("Expected a fully restored canary before applying divergence.");
    slot->Rate = expectedRate == 12 ? (byte)18 : (byte)12;
}

unsafe ulong Hash(PlaybackTable players, KindStore store)
{
    var index = store.IndexOf(damage);
    var table = store.Table(index);
    if (store.DroppedPulses != 0 || players.DroppedStarts != 0 || table->Rows != entities || store.PulseHitsOf(index)->Count != 0)
        throw new InvalidDataException("Expected all entities, zero pending hits and zero drops.");
    var view = players.View;
    var hash = TlStateHash.Begin();
    for (var entity = 0; entity < entities; entity++)
    {
        if (view.SlotCountOf(entity) != 1)
            throw new InvalidDataException($"Entity {entity} did not retain its one Stomp.");
        var slot = view.SlotOf(entity, 0);
        if (slot->Timeline != stomp || slot->Tick != 0 || table->Length[entity] != 0)
            throw new InvalidDataException($"Entity {entity} was not Stomp at tick zero with an empty kind row.");
        hash.Slots(in view, players, entity);
    }
    return hash.Value;
}
