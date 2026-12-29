# What a version promises

The tl packages on NuGet have one version number and are released together. (The Unity package has its own.) Give the packages of a game and the `tl` tool the same version, update them together and build again. The build then writes the systems anew and bakes the timelines anew.

| From 5.0.0 to | What it brings | What you do |
|---|---|---|
| 5.0.1 | Fixes. | Update and build. |
| 5.1.0 | New calls, options and packages, and fixes. | Update and build. |
| 6.0.0 | Calls may change or go. | Follow the notes in the [release history](package-release-history.md). |

## What stays the same within 5.x

- The types, attributes and calls that the README, [Use tl in a .NET game](using-dotnet.md), [Playback control](playback-control.md), [`Tl.OnDemand`](on-demand.md), [`Tl.Rewind`](rewind.md), [`Tl.Testing`](going-back-tests.md) and [`Tl.Params`](../tools/Tl.Params/pack-readme.md) show for use in a game.
- The [timeline JSON](json-format.md) you wrote, and the `tl` commands and options those pages show.
- The names of generated code that you use: `TlAuto_<Assembly>` and its fields, `Timelines`, `Kinds` and the senders. A field gets its namespace in front when you add a second type with the same name.

## What can change in any version

- **Public members for hosts and generated code.** Your editor shows them, but a game doesn't call them: `KindTable`, `KindStats`, `KindRules`, `IKindRows`, `IPlaybackSlots`, `IKindPulseSink`, `KindStore.Join`, and whatever else the pages above don't use in a game. Your build writes the generated calls anew, so a game doesn't notice a change. If you wrote a host with its own storage, read the release history before you update.
- **Compiled libraries with clips, tracks or kinds.** They hold generated code of the version they were built with. Build them again when you update, or get a build for the new version.
- **Baked bytes.** Bake again after an update, which the build in the guide does. Don't keep a `.tlib`, a `.tlb` or a `PlaybackImage` as a saved game. [Save the game to disk](using-dotnet.md#save-the-game-to-disk) shows what to store.
- **The result of a rule that was wrong.** A fix can change what a timeline does on some tick. Players of a networked game, and a replay with its recording, need the same version.
- **Speed, memory use and the wording of messages.**
