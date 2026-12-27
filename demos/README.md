# Demos

Each one runs from the repository root with the .NET 10 SDK, no Unity and no other setup.

| Demo | Shows | Start with |
|---|---|---|
| [hello](hello) | the smallest program: a clip, a track, a kind and a column | `dotnet run --project demos/hello -c Release` |
| [hello-side](hello-side) | hello with a second number in the same move ([how](hello/README.md#add-a-sideways-move)) | `dotnet run --project demos/hello-side -c Release` |
| [hello-ability](hello-ability) | a flag that is on while a clip plays ([how](hello/README.md#an-ability-window-can-double-jump-now)) | `dotnet run --project demos/hello-ability -c Release` |
| [stats](stats) | hits, poison, healing and a buff on its own channel | its README |
| [inventory](inventory) | giving, taking and crafting items, and playback speeds | its README |
| [crowd](crowd) | 625 dancers from their own start ticks, and a small server host | its README |
| [film](film) | the project's videos, made from Tl timelines | its README; it also needs Python and `ffmpeg` |

`tests/Tl.Packs.Tests` runs all of them.

[shared](shared) holds the Stats and Inventory clips as two small packages, because both these demos and the Unity samples of
`com.tl.unity` play them.
