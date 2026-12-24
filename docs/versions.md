# What a version promises

The tl packages on NuGet have one version number and are released together. (The Unity package has its own.) Give the packages of a game and the `tl` tool the same version, update them together and build again. The build then writes the systems anew and bakes the timelines anew.

| From 5.0.0 to | What it brings | What you do |
|---|---|---|
| 5.0.1 | Fixes. | Update and build. |
| 5.1.0 | New calls, options and packages, and fixes. | Update and build. |
| 6.0.0 | Calls may change or go. | Follow the notes in the [release history](package-release-history.md). |

## What stays the same within 5.x

- The types, attributes and calls that the README, [Use tl in a .NET game](using-dotnet.md), [Playback control](playback-control.md), [`Tl.OnDemand`](on-demand.md), [`Tl.Rewind`](rewind.md) and [`Tl.Params`](../tools/Tl.Params/pack-readme.md) show for use in a game.
- The [timeline JSON](json-format.md) you wrote, and the `tl` commands and options those pages show.
- The names of generated code that you use: `TlAuto_<Assembly>` and its fields, `Timelines`, `Kinds` and the senders. A field gets its namespace in front when you add a second type with the same name.

## What can change in any version

- **Public members that aren't for games.** Generated code, the Unity package and hosts with their own storage call into tl through public members, so your editor shows them too. Examples are `KindTable`, `KindStats`, `KindRules`, `IKindRows`, `IPlaybackSlots`, `IKindPulseSink`, `KindStore.Join`, and any member with a pointer in its signature. A game is safe because its build writes the calling code anew. If you wrote such a host yourself, read the release history before you update.
- **Baked bytes.** Bake again after an update, which the build in the guide does. Don't keep a `.tlib`, a `.tlb` or a `PlaybackImage` as a saved game. [Save the game to disk](using-dotnet.md#save-the-game-to-disk) shows what to store.
- **The result of a rule that was wrong.** A fix can change what a timeline does on some tick. Players of a networked game, and a replay with its recording, need the same version.
- **Speed, memory use and the wording of messages.**
