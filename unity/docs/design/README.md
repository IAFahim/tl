# Design papers

These papers are plans and notes from the time the work was done. They keep the names, paths, numbers and hashes of that day, so do not copy
code or numbers from them. How things work today is in [USING-ECS.md](../USING-ECS.md), [UNITY-TIMELINE.md](../UNITY-TIMELINE.md),
[KINDS.md](../KINDS.md) and [USING-PLAIN-CSHARP.md](../USING-PLAIN-CSHARP.md). The table compares each paper with the code of 2026-12-23.

| Paper | What became of it |
|---|---|
| [zero-config-ux.md](zero-config-ux.md) | **Built** for its main path: git URL, Force track in the `+` menu, Playable Director, Play, live edit, scrub preview. |
| [zero-config-arch.md](zero-config-arch.md) | **Built.** Sections 7 to 14 hold the result of each phase. |
| [live-preview.md](live-preview.md) | **Built.** Packages can now also show more than the Transform (`TlPreview.Previewed`) and preview several objects together (`TlPreview.ScenePreview`). |
| [engine-agnostic.md](engine-agnostic.md) | **Built**, with a different control API and host API. The packed engine is one part too since IAFahim/tl#759. |
| [engine-agnostic-spikes.md](engine-agnostic-spikes.md), [spikes/](spikes) | **Done.** All four answers are used. The sources in `spikes/` are not compiled by anything. |
| [decisions.md](decisions.md) | **In force**, except the two state hashes and the line about no releases. Previews are released since; [HANDOFF.md](../HANDOFF.md) has the hashes of today. |
| [demo-set.md](demo-set.md) | **Built**, except the Arena scene (F). |

`phase4/` and `phase5/` hold the pictures of zero-config-arch.md and live-preview.md.

## Replaced

| In the papers | Today |
|---|---|
| `TlTimelineRef` | `TlTimeline`, the same type in clips, components and jobs |
| `TlRequest`, `TlControl`, `IRequestSink`, `TlSpeed` | the same verbs on `PlaybackTable` (.NET) and `TlRequests` (Unity); speed is a number in sixteenths |
| `TlProject.Load`, `TlHost.Create` | `TimelineWorld`, `PlaybackTable` and `KindStore` |
| `TlSceneLoader`, `TlStateHashSystem` | `TlSceneRunner` (Editor) and the **Scene player** sample |
| `[assembly: TlPack]` | not needed: types are named by their full name, without the assembly |
| Playback panel sample (demo B) | the `Tl Panel` component, `GameObject > Tl > Panel` |
| Packs copied into `com.tl.unity` by a sync script | packs are packages of their own, each with its Unity components: Motion in its own repository, the demo clips in `demos/shared/`; `com.tl.unity` holds no pack code |
| `demos/arena` (demo F) | the inventory and stats scenes run in both hosts and give one hash |
| Ticks per second as a project setting | fixed at 60 |
| Hello Tl scene with Walker, Dummy and Crate | a smaller **Hello Tl** sample; the Force demo has the Crate's part |

## Not built

- `Window > Tl > Monitor`, the `Tl Trigger` component and `GameObject > Tl > Timeline Object`.
- Start values edited in the Tl foldout (`TlStartValues`) and clip bindings to scene objects (`TlBindings`).
- Buttons that fix a problem for you, except the frame rate button on a timeline. Messages for a clip that starts between ticks.
- A Godot host. The small second host is `demos/crowd/Server` in tl.
