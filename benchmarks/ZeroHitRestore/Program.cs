using System.Diagnostics;
using System.Text.Json;
using Tl;

const int entities = 1_000_000, warmups = 7, repeats = 13;
using var world = new TimelineWorld(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "game.tlib")));
using var source = new PlaybackTable(entities, 4);
using var target = new PlaybackTable(entities, 4);
using var image = new PlaybackImage();
string[] kinds = ["KindGame.Damage"];
var reach = new ulong[entities];
Array.Fill(reach, 1ul);
using var sourceKinds = new KindStore(world, source, kinds, reach);
using var targetKinds = new KindStore(world, target, kinds, reach);
var stomp = world.Find("stomp");
for (var entity = 0; entity < entities; entity++) source.Start(entity, stomp);
world.Tick(source);
source.Save(image);
var expected = Hash(source, sourceKinds);
if (target.SlotCountOf(0) != 0) throw new InvalidOperationException("The destination must start empty.");

for (var i = 0; i < warmups; i++) target.Restore(image);
if (Hash(target, targetKinds) != expected) throw new InvalidOperationException("Warm restore diverged.");

var milliseconds = new double[repeats];
var allocated = GC.GetAllocatedBytesForCurrentThread();
for (var i = 0; i < repeats; i++)
{
    var start = Stopwatch.GetTimestamp();
    target.Restore(image);
    milliseconds[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
}
allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
var hash = Hash(target, targetKinds);
if (hash != expected) throw new InvalidOperationException("Timed restore diverged.");
Console.WriteLine(JsonSerializer.Serialize(new { hash = hash.ToString("X16"), imageBytes = image.Length, allocated, milliseconds }));

unsafe ulong Hash(PlaybackTable players, KindStore store)
{
    var damage = store.IndexOf(kinds[0]);
    var table = store.Table(damage);
    if (store.DroppedPulses != 0 || players.DroppedStarts != 0 || table->Rows != entities || store.PulseHitsOf(damage)->Count != 0)
        throw new InvalidOperationException("Expected every entity to reach Damage, with zero pending hits and zero drops.");
    var view = players.View;
    var hash = TlStateHash.Begin();
    for (var entity = 0; entity < entities; entity++)
    {
        var slot = view.SlotOf(entity, 0);
        if (view.SlotCountOf(entity) != 1 || slot->Timeline != stomp || slot->Tick != 0 || table->LengthOf(entity) != 0)
            throw new InvalidOperationException($"Expected only Stomp at tick zero and an empty kind row for entity {entity}.");
        hash.Slots(in view, players, entity);
    }
    return hash.Value;
}
