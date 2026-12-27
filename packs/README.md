# Packs

A pack is ready-made clips with the tracks, kinds and columns that play them, in one C# file that is the same on plain .NET and in Unity.

| Pack | Clips and markers | Writes | In Unity, the package adds |
|---|---|---|---|
| [Motion](https://github.com/IAFahim/tl.motion/blob/main/Tl.Pack.Motion/Motion.cs) | Move, Step, Scale, Spin, Tint | `Pose` (position, scale, yaw) and `Tint` | a system that shows `Pose` and `Tint` on the object |

When two Move clips play at once, the one with the higher `Priority` wins. Step adds up.

tl carries no gameplay packs. A game keeps its stats and items in [sv](https://github.com/IAFahim/sv), its forces in [py](https://github.com/IAFahim/py) and its influence in [bond](https://github.com/IAFahim/bond). The Stats and Inventory clips that the demos and the Unity samples play are in [demos/shared](../demos/shared).

## In Unity

Install the host first, then the pack. Package Manager > **+** > **Install package from git URL**:

```
https://github.com/IAFahim/tl.git?path=/unity/com.tl.unity#main
https://github.com/IAFahim/tl.motion.git#main
```

The clips are then in the Timeline window's **+** menu. The Motion demo is a sample of the Motion package.

**The host rule.** A pack needs `Tl.Core` and `Tl.Unity`, which come with `com.tl.unity`. So its `.asmdef` files compile only while `com.tl.unity` is installed: Unity then sets the define `TL_PACK_UNITY`, and the assemblies ask for it. Without the host a pack's types do not exist. If a pack seems to be missing, look for `com.tl.unity` in the Package Manager. `tests/test_pack_assemblies.py` checks this.

## In .NET

The packs are not on NuGet. Clone this repository with `--recurse-submodules` (`packs/Motion` is [IAFahim/tl.motion](https://github.com/IAFahim/tl.motion)) and reference the project; it brings `Tl.Core` with it:

```xml
<ProjectReference Include="../tl/packs/Motion.DotNet/Tl.Pack.Motion.csproj" />
```

To see it play without writing code, run the [crowd](../demos/crowd) demo.

## What is checked

`dotnet test tests/Tl.Packs.Tests -c Release` runs the packs on .NET. The tests in `packs/Motion/Tl.Pack.Motion.Tests` run in Unity and compare the state hash with the one from .NET.
