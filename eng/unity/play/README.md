# Run a Unity game without Unity

`play.sh` plays an exported scene of a Unity game with only the .NET SDK. It does so twice:

1. **With the game's Unity code.** It compiles the game's assemblies as Unity does, runs the systems tl generated for them and the game's own `ISystem` and `SystemBase` types in `TlSimulationGroup`, and prints the state hash.
2. **On the .NET host.** It takes the files of the game that use no Unity API, runs them the way `tl run` does, and prints the state hash.

The hash is the one of [`TlSceneRun.Run`](../../../unity/com.tl.unity/Tl.Unity/Scene/TlSceneRun.cs) in Unity and of `tl run`. When the two differ, it names the first step that differs.

```bash
bash eng/unity/play/play.sh MyScene.scene.json --game MyProject/Assets --library game.tlib --steps 600
```

| Argument | What it is |
|---|---|
| `<scene.json>` | the file that **Tl > Export Scene JSON** writes |
| `--game <folder>` | a folder with the game's scripts, `Assets` or a package. Repeat it for each. Scripts without an asmdef become `Assembly-CSharp`, as in Unity |
| `--library <game.tlib>` | the file that **Tl > Export Library** writes. Without it the scene's `project` is baked |
| `--steps <n>` | how many steps, 600 if left out |
| `--unity-only` | leaves the .NET host out. For a game whose own systems change what the scene holds |

It exits with 0 when both hashes are the same, and with 1 when they differ or something did not compile.

## What it can and can't run

- It runs on the [stand-in](../standin/README.md), a small copy of the parts of Unity ECS that tl uses. Systems, `SystemAPI.Query`, `IJobEntity`, `IJobChunk`, buffers, lookups and a command buffer that you play back yourself work. Physics, input, rendering and managed components don't.
- Authoring scripts, bakers and `MonoBehaviour`s are left out, and it lists them. A system, job, component, kind or track that needs something it doesn't have is an error, so nothing of the simulation is left out silently.
- Systems outside `TlSimulationGroup` don't run, the same as in `TlSceneRun`. It lists them.
- The .NET host runs no `ISystem`. When such a system changes a value of the scene or sends a request, the two hashes differ, and that is expected. Compare the Unity hash with a run in Unity instead.
- It checks results, not Burst and not speed.

`check.sh` plays the Stats and Inventory demos, and a small game with a system of its own whose decisions are also written into a second scene. Both must give the same hash.
