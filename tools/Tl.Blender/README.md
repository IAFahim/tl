# Blender export

An add-on for Blender 5.0 and newer. It turns the NLA tracks of the selected objects into tl timelines: one JSON file per object, and a baked `.tlb` beside it. An NLA track becomes a track and a strip becomes a clip. Frames become ticks, counted from the scene's start frame. The poses themselves aren't exported.

## Install

```sh
git clone https://github.com/IAFahim/tl
git -C tl archive --prefix=tl_blender/ -o ../tl_blender.zip HEAD:tools/Tl.Blender
dotnet tool install --global Tl.Bake --prerelease
```

In Blender, open **Edit > Preferences > Add-ons**, choose **Install from Disk** in the menu at the top right, pick `tl_blender.zip` and switch on **tl bridge**. In its preferences, set **Consumer assemblies** to your game's built dll, the one that holds the clip structs. It then finds the namespaces, the track types and the fields by itself.

## Export

Say which clip each strip is. That goes in a custom property of the object called `tl_nla`: in the Properties editor, open **Object > Custom Properties**, press **New**, then edit it, choose the type **Python** and paste the value. Strips and tracks go by their names in the NLA editor.

```python
{"strips": {"swing": {"tl_clip": "SlashClip", "tl_data": {"Damage": 4.0}}}}
```

Select the objects and press **Export tl timelines** in the **tl** tab of the 3D viewport's sidebar (N).

| Setting | What it does |
|---|---|
| `strips["swing"].tl_clip` | The clip type, `SlashClip` or `Game.SlashClip`. Not needed when the preference **Default clip type** or the only clip type of the assembly fits. |
| `strips["swing"].tl_data` | The clip's fields. Fields left out are zero. |
| `strips["swing"].tl_amount` | Short for a field called `Amount`. Without it, a clip that has an `Amount` gets the strip's influence. When no assembly is set, that happens only for a strip without `tl_data`. |
| `tracks["arm"].tl_track` | The track type. Only needed when more than one track type takes this clip, or when no assembly is set: then write `TlNoSettings<Game.SlashClip>` for a track without settings. |
| `tl_loop`, a second custom property of type Boolean | Loops the timeline. |

Muted tracks are skipped. Blend modes, extrapolation, repeats and trims have no counterpart in tl, and the export says so for each strip that uses one. Strips have to start and end on whole frames.

## Use it in the game

List the exported JSON files in `tl.project.json` and run `tl library`, as in [Get started](https://github.com/IAFahim/tl#get-started). The `.tlb` is only a check that the timeline bakes. [JSON format](https://github.com/IAFahim/tl/blob/main/docs/json-format.md) describes the files.
