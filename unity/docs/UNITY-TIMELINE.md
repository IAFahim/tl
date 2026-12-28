# Unity Timeline baking, preview and live edit

How a Timeline asset made in Unity's Timeline window becomes data that Burst systems play. The coder side is in
[USING-ECS.md](USING-ECS.md); the design notes are in [design/zero-config-arch.md](design/zero-config-arch.md) and
[design/live-preview.md](design/live-preview.md).

## Authoring objects

| Object | Where | What it holds |
|---|---|---|
| `TlTrack` | sub-asset of the `.playable` | the clip type (`Template`, a generated `<Clip>_TlData` mirror; a clip in a namespace gets the namespace in front, `Tl.Pack.Stats.HitClip` -> `Tl_Pack_Stats_HitClip_TlData`, so same-named clips never clash). One package class for every clip type. |
| `TlClip` | sub-asset | the clip's values as the same mirror (`[SerializeReference]`), so Unity's Inspector, Undo, prefab and copy logic apply |
| `<Clip>_TlMenu` | `Assets/Tl Generated/Editor/TlMenus/<Clip>_TlMenu.cs`, written by Tl, never saved in a timeline | the **+** menu entry; picking it creates a real `TlTrack` in one Undo step. Timeline wants every track class in a file named after the class, so Tl writes one tiny file per clip (rewritten or deleted when the clip changes; commit or ignore it). Clips get one when compiled from `Assets/`, from a `com.tl.pack.*` package, or from any assembly marked `[assembly: Tl.Unity.TlMenuEntries]` (a UPM package of clips opts in this way, IAFahim/tl.unity#50) |
| `TlTimelineSettings` | marker at time 0, made by the Tl section on the first change | When it ends (Stop, Loop, Hold, Next), Play next, Channel. Duplicating or renaming the `.playable` keeps it. |
| `TlMarker` | marker sub-asset, on the marker row at the top or on any track | one Tl marker (`IMarker<T>`): the values of `T` as a generated `<T>_TlMarkerData` mirror. Right-click the marker row > the marker type name adds one (a `<T>_TlMarkerMenu` stub file, swapped for a real `TlMarker` in one Undo step); its tick is its time. It bakes into the timeline like `tl` markers, so the `[Pulse(..., On = ClipEvent.Marker)]` methods run at that tick. |
| `PlayableDirector` | the object, in a SubScene | Playable, Play On Awake, Initial Time. Unity's Wrap Mode is not used. |
| `TlAlsoPlays` | hidden component, edited in the Tl foldout | more timelines the object can play |

For a GameObject, **Tl Director** converts Playable Director time to logical ticks. For smoother poses between ticks, select a
visual clip that supports sampling and choose **Presentation Clock > Interpolated** in the Inspector. **Logical** is the default.
Markers and gameplay still run on logical ticks. See [Presentation clock](../com.tl.unity/README.md#presentation-clock) for scaled and
unscaled sampling, pause, seek and the ECS bridge.

### Updating or removing Tl

If you have menu files from an older release, open the project once with the updated `com.tl.unity` installed. Wait for script compilation and the next reload to finish before removing Tl. The Editor moves recognized entries into `Assets/Tl Generated/Editor/TlMenus` and preserves their asset GUIDs. Keep that folder for generated files only. Commit or ignore its assembly definition and menu scripts together. Unity compiles them only while Tl is installed. Reinstalling Tl restores the menus for the available clips and markers.

If you removed Tl before this upgrade and old menu files report CS0234, restore Tl first and let the migration finish. Move any custom script reported as a name collision to a different path and reload.

Mirror field rules: numbers, `bool`, enums and `float2/3/4` copy as they are; `TlCurve` is an `AnimationCurve` (sampled to 16 points);
`TlTimeline` and `TimelineId` are Timeline object fields. If the clip type's code is missing (compile error, rename), the values are kept and
the clip Inspector says so.

## Baking (`TlDirectorBaker`)

1. Timelines of the object, each once, in this order: the Playable, Also Plays, then every timeline reached through Play next and through
   `TlTimeline`/`TimelineId` fields of clips and Tl markers. Each one, its Tl tracks, their clips, its Tl markers and the settings marker
   get a `DependsOn`, so editing a clip rebakes only the objects that play it. Timelines without Tl tracks and Tl markers are skipped.
2. Per timeline: Tl tracks top to bottom (groups flattened, muted tracks skipped), clips by start. **Project Settings > Tl > Ticks per second**
   sets the logical rate (1 to 1,000, default 60). Tl rounds each clip's start and end separately to the nearest tick, ties to even,
   and keeps at least one tick. Each clip's `ITlBaker`s run once on the object.
3. The timeline is packed in process (no tool, no file) into one blob: TLB bytes, the per-timeline kind data, the asset id, a content hash,
   the tick rate, the timelines it names and where its `TimelineId` values sit. The same timeline on many objects is one blob.
4. The entity gets `TlTimelineSet` (the blobs), `Playback` and its side buffers, `TimelineRequest`, `TimelinePlaying`, `TimelineHorizon`,
   Play On Awake (the Playable's, plus the Also Plays timelines ticked **Play On Awake**, started after it in list order), the entry
   buffers of every kind its timelines reach, and every component those kinds write.

At run time `TlTimelineRegisterSystem` assembles one library from all loaded blobs (sorted, so ids never move when a SubScene streams in
later), writes the ids into `TlTimelineSet` and patches `Next` and `TimelineId` values to library ids. Two SubScenes with the same timeline
share it. Mixed tick rates are refused with a message.

## Live edit in Play

With the SubScene open (its checkbox ticked), Unity rebakes the object when a clip, track or setting changes, and patches the running
entity (measured 0.04 s). Tl re-registers the timeline under the same id; each playback of it keeps its tick (clamped to the new length)
and its clips feed their kinds again from that tick. A change that makes the timeline reach other kinds (a track of another type added or removed),
or a bake from before a script change, is refused with one console error and the old version keeps playing.

## Preview without Play

The Timeline frame rate controls snapping. At 50 ticks per second, a clip from 0 to 2 seconds spans ticks 0 through 99.
On a 24 fps Timeline, scrub to one second to preview tick 50. Changing the display grid leaves those ticks intact.

When the Timeline window previews (playhead dragged, clip edited), `TlTrack`'s mixer asks Tl to show the object at the playhead tick. Tl
bakes the object and its bound actors into a private world (cached until something changes), runs the real Tl systems and every system in
`TlSimulationGroup` for the ticks up to the playhead, writes resulting positions, rotations and scales onto their Transforms, and notifies
pack preview hooks (`MotionTintPreview`) for the director and every explicit bound actor with its owned child renderers. Timeline restores
Transforms and preview hooks restore prior `MaterialPropertyBlock` state when preview ends or aborts; the scene is not marked changed.

Not previewed unless a package adds it: components other than the object's own Transform, systems outside `TlSimulationGroup` (physics, transform hierarchy,
other packages), children of the object, and objects in a closed SubScene. The Scene view shows the preview; the Game view in Edit mode
draws Entities' own Editor world.

For other packages that preview more than the Transform (IAFahim/tl.unity#49):
- `TlPreview.Evaluated` is raised for every director the Timeline window previews.
- `TlPreview.Version(director)` changes when anything the preview reads changes.
- `TlPreview.Record(director, readTick)` steps the Playable from start to end on the cached bake.
  - It calls `readTick(entities, entity, tick)` after every tick.
  - It calls it once more, with the tick after the last, for the state after the end.
- `TlPreview.Previewed` is raised after each previewed tick with the private world's `EntityManager`, the entity and the director, and
  `TlPreview.PreviewEnded` when that preview stops. The Motion pack shows its tint this way.
- `TlPreview.ScenePreview` lets a package simulate several objects together instead of the one the director is on.

## Plain .NET and other hosts

`Tl > Export Library` writes the selected timelines (and the ones they name) as one `game.tlib`, the format the plain host loads. See
[USING-PLAIN-CSHARP.md](USING-PLAIN-CSHARP.md).

`Tl > Export` writes the same selection as portable JSON into a folder: one `<timeline>.json` per timeline and a `tl.project.json`
(schema 1, the format of tl's `docs/json-format.md`). The project file records the logical rate in `tickRate`. Running `tl bake tl.project.json`
in that folder produces the same TLB bytes as the Editor (checked by `ExportWritesJsonThatBakesToTheSamePackedBytes`).
`tl decode` gives the JSON back. Channels are written with their names from `Project Settings > Tl`; a channel without a name is written as its number (`"1"`, `"2"`).
`Tl > Import` makes Timeline assets from such a project.
Kinds are identified by full type name (`Tl.Pack.Stats.StatsDamage` and a game's `StatsDamage` are two kinds).

## Not supported yet

- Bindings to other scene objects from a clip.
- Starting values per object (components get their defaults; set them in your own baker).
- Off-grid warnings per clip. The Timeline Inspector reports a frame rate mismatch in the **Tl** section for the whole asset.
