# Prove that your clips go back

A timeline that plays backward has to undo what it did. A clip that forgets to do so looks fine until a player rewinds. The test library plays every clip forward and back and compares the whole game after every tick.

A test project gets that test when it references the test library. tl adds the test by itself. You write one short sample for each clip. A clip without a sample fails the test run, and so does a clip that leaves something behind.

It works in .NET and in [Unity](#in-unity).

## Write a sample

A sample puts the player where the clip has something to do, and plays the clip:

```csharp
using Tl.Testing;

static class Samples
{
    [GoesBack(typeof(HitClip), typeof(Health))]
    static void Hit(Stage stage) => stage
        .Give(new Health { Value = 100 })
        .Play(new HitClip { Amount = 10 });
}
```

`[GoesBack]` names the clip and then what it changes. If `Health` never changes, the test fails, because a clip that did nothing proves nothing. Name more types when the clip changes more. For a named clip or marker, a changed type must also differ at some forward tick from the same sample without that named type. Keep the setup equivalent for both runs. An unrelated writer cannot supply the change; a clip may still cause a change through another consumer. If another writer completely masks its effect, use a sample in which the effect can be observed.

That is all. There is no test method to write. Run your tests, and you see:

```
EveryClipGoesBack.Forward_and_back("every clip has a proof")
EveryClipGoesBack.Forward_and_back("HitClip in Samples.Hit")
```

When `HitTrack` forgets `frame.Direction`, it says so:

```
HitClip played backward:
  back from tick 24 to 3: Health.Value is 80 instead of 100 on Player
  back from tick 24 to 2: Health.Value is 80 instead of 100 on Player
  back from tick 24 to 1: Health.Value is 80 instead of 100 on Player
  and 601 more
```

When nobody wrote a sample for a clip:

```
Nothing proves that HealClip goes back. Add this to a test class that can see Tl.Testing, and name what the clip changes:
  [GoesBack(typeof(HealClip), typeof(...))]
  static void HealClipGoesBack(Stage stage) => stage.Play(new HealClip { ... });
```

## Clips that set a value

A clip that adds goes back when it multiplies by `frame.Direction`. A clip that feeds `While<T>` goes back by itself, because the value is the default when no clip is on. Your own kind does the same when it has `[TlKind(Sets = true)]` and an `Idle` that puts the default back:

```csharp
[TlKind(Sets = true)]
public struct Shielding
{
    public static void Combine(ref float total, in float next) => total = Math.Max(total, next);
    public static void Apply(in float total, ref Shield shield) => shield.Strength = total;
    public static void Idle(ref Shield shield) => shield.Strength = 0;
}
```

Use `Sets` only when `Apply` sets each value from the total alone, and let the clip return the value itself, not multiplied by `frame.Direction`. tl refuses the common ways to add to what is there in `Apply` or `Idle`, such as `x += total`, `x++` or `x = Math.Min(x + total, 100)` (`TLGEN118`). It gives no warning about other mistakes: a missing `Idle`, a clip that multiplies by `frame.Direction`, or a helper method that adds or moves the value toward a target. Only the forward-and-back test finds those, so give every clip that feeds such a kind a sample. A kind that owns only some bits of a value writes `x = (x & ~mask) | total`.

A clip that sets a value with `Set<T>`, or with a kind without `Sets`, doesn't go back by itself, although `Set<T>` has nearly the same name. It forgets what was there before, and holds still for one step at a turn. [Backward play](https://github.com/IAFahim/tl/blob/main/docs/rewind.md#backward-play) explains both. Such a clip fails here. The [rewind buffer](https://github.com/IAFahim/tl/blob/main/docs/rewind.md) brings its old values back, but backward play can't. To pass, let the clip remember the old value, or add the difference since the last tick.

## What it plays

For each sample:

1. Forward to the end and back to the start, tick by tick.
2. Forward again and back again. The second time has to look like the first.
3. Forward to every tick and back from there, so also a turn in the middle of the clip and on its first and last tick.
4. The same at 30 ticks a second, in a loop, at half speed, at 2.5 times the speed, and with the clip twice, two ticks apart.
5. With a [rewind buffer](https://github.com/IAFahim/tl/blob/main/docs/rewind.md): to every tick, and playing on from the middle and from the start.

After every tick it compares the game with what it was the first time. The comparison is exact: a fraction that differs in its last digit counts as different.

## What it compares

| | .NET | Unity |
|---|---|---|
| Values | every column your kinds write, and every array you name with `Keep` | every component and buffer of every entity, also whether it is switched on |
| Things that appear and disappear | rows of the arrays you name | entities: one that is gone, one that stays behind, one that is different |
| Not compared | what tl keeps for itself, and `Events<T>` | what tl keeps for itself, `LocalToWorld`, `Child` and `PreviousParent` (Unity works them out again), shared and managed components |

In Unity an empty buffer counts as no buffer. So does a `LinkedEntityGroup` that holds only its own entity. An entity that is spawned again may be another `Entity`, so spawned ones are compared by what they hold.

It can't see what isn't in the game's data: a file, a sound, a static field, a `GameObject`.

## In .NET

The library is the package `Tl.Testing`, from version 5.1.0 on. Add it to your test project, in the same version as your other tl packages:

```
dotnet add package Tl.Testing
```

xUnit, NUnit and MSTest work. A project that references more than one of them gets the test in each, so it runs whichever adapter you installed. With the adapters of two frameworks it runs twice.

| Call | What it does |
|---|---|
| `Play(clip, start = 3, length = 8)` | Puts a clip on a track of its own. `Play(settings, clip)` also takes the settings of a track. |
| `Mark(marker, tick = 3)` | Puts a marker on the timeline. |
| `Give(value, entity = 0)` | The value a column starts with. The player is entity 0. |
| `Keep(array)` | Also compares this array, and gives it to the rewind buffer. |
| `EachTick(run)` | What your game runs after `world.Tick`. Without it, the `TlAuto_` systems of your projects run. |

## In Unity

Reference the assembly `Tl.Unity.Testing` in the assembly definition of your EditMode tests. The library needs Entities. It exists only in the Editor, so keep the samples in an EditMode test assembly. A sample in a PlayMode test assembly breaks the build when you run those tests in a player, such as on a phone.

```csharp
using Tl.Testing;
using Unity.Entities;

static class Samples
{
    [GoesBack(typeof(HitClip), typeof(Health))]
    static void Hit(Stage stage)
    {
        stage.Entities.AddComponentData(stage.Player, new Health { Value = 100 });
        stage.Play(new HitClip { Amount = 10 });
    }
}
```

The sample plays in a world of its own with all the systems of your project, except those that draw.

| Call | What it does |
|---|---|
| `Player` | The entity the timeline plays on. |
| `Entities` | The `EntityManager` of the world, to put things in place. |
| `Spawn(name, components)` | Makes another entity. The name appears in the messages. |
| `Play`, `Mark` | As in .NET. |
| `Keep(buffer => buffer.Keep<Wolf>())` | Tells the rewind buffer about components that your own systems change. |

Destroy with `TlDestroy`, so that the rewind buffer can bring an entity back.

A clip that acts on a `GameObject` through a Tl Director isn't checked. Its ECS side is.

## Clips that raise events

Name the event output type if a clip raises an event. On .NET, use `Events<T>`.

```csharp
public struct BeepTrack : ITlTrack<BeepClip>
{
    public static void OnClipStart(in TlFrame<BeepClip> frame, ref Events<Beep> beeps)
    {
        if (frame.Direction > 0) beeps.Raise(new Beep { Code = frame.Clip.Code });
    }
}

[GoesBack(typeof(BeepClip), typeof(Events<Beep>))]
static void Beeps(Stage stage) => stage.Play(new BeepClip { Code = 3 });
```

In Unity, the same clip uses `typeof(TimelineEvent<Beep>)` in the sample.

The full sample must deliver more forward events of the declared type on the player than the sample without the named clip or marker. A second check plays only instances of the named type and requires a fresh player delivery there too. Seed any inputs the emitter needs in `Stage` so it runs in that check. Setup deliveries are discarded. The check isolates other timeline types. It observes player deliveries, so use a setup where automatic host systems leave the declared event to the code under test.

The declared events must stay quiet during backward play and history seeks. They can be raised again when the timeline actually plays forward.

Event output is observed separately from the world state. If the clip also changes values or spawns entities, the normal comparisons still cover those changes. The .NET rehearsal observes the generated automatic systems. A sample that replaces them with `EachTick` cannot use that observer.

## Recorded commands

Keep the default for clips that reverse their own effects. Use `Mode = GoesBackMode.Recorded` for a clip or marker whose effect can go back through history. A max command illustrates the difference. Taking the maximum with 5 sends both 1 and 2 to 5, so the resulting value cannot tell the clip which value came before.

```csharp
using Tl.Testing;

static class RecordedSamples
{
    [GoesBack(typeof(MaxClip), typeof(MaxLevel), Mode = GoesBackMode.Recorded)]
    static void Max(Stage stage) => stage
        .Give(new MaxLevel { Value = 2 })
        .Play(new MaxClip { Value = 5 });
}
```

In Unity, seed the component through `stage.Entities` and name state changed by your own systems with `stage.Keep(buffer => buffer.Keep<MaxLevel>())`. In .NET, use `Keep(array)` for arrays your own code changes. Check live state in the owning host when a consumer writes beyond what the test library records.

A recorded case ends in `[recorded]`. It must play the named clip or marker and change each declared type. It compares every captured checkpoint exactly, including out-of-order seeks, and compares the resumed world and every subsequent tick after branching from the middle and the start. It runs at 60 ticks a second and again at 30 with overlapping copies. Existing samples keep the same directional and rewind checks and the same case names.

## Which clips need a sample

Every clip, every marker, and every kind that no clip of the same project feeds. The test looks at the test project itself and at every project it references, also one that no test mentions. It leaves out what has its own tests: a NuGet package, and in Unity a package from a Git address or a registry. In Unity it also leaves out a package in your project or on your disk, when an assembly definition in that package references `Tl.Unity.Testing`.

A sample that names a kind has to run that kind. The clip it plays feeds the kind, or a kind or method that runs calls it, or in Unity a system of your project does. Otherwise the test fails, even when something else in the sample changes the declared type:

```
StatsAttackBonus played backward:
  the sample never plays StatsAttackBonus, so nothing was proven
```

tl reads this from the compiled code: it follows the calls, without knowing which of them your sample reaches. A call behind an `if` counts, and so does everything that an object or value implements, once your code creates it or gives it to code outside your project. A `typeof`, a boxed kind or a type argument alone doesn't. It can't follow a call made through reflection, and it doesn't check what a .NET sample does in `EachTick`, so make sure yourself that such a sample runs the kind it names.

A test project that doesn't reference the test library isn't checked. From tl 6.0 on it will fail instead.

In Unity the samples can be in any test assembly of the project. Write them once, in an EditMode assembly that references `Tl.Unity.Testing`.

## Clips that can't pass yet

For `While<T>`, see the [remaining playback cases](https://github.com/IAFahim/tl/blob/main/docs/rewind.md).

## Check one clip yourself

`GoesBack.Check(sample, new GoesBackAttribute(typeof(HitClip), typeof(Health)))` returns what went wrong as a list of texts, which is empty when the clip goes back. Use it to test that a faulty clip is caught.
