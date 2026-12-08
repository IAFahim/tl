# Rollback snapshot benchmark
Reuses a single PlaybackImage with 8,192 configured entities and four slots each.
The repository's real kinds.tlib is loaded. Each active entity plays timeline 1 and
receives a Damage pulse; the benchmark checks the number of saved kind entries.
Save and restore are timed separately. Playback slots, kind entries and enabled and
active masks are hashed before mutation and after restoring. This does not include
application-owned columns, game simulation, packet latency or Unity.

To compare a revision against c39e92ce, copy this project's csproj and Program.cs
to the corresponding location in the clean checkout, build both in Release, and
run the two PlaybackImages.dll files. The comparison used .NET 10.0.401 on Linux
x86-64; the process was pinned to one logical CPU, with tiered compilation off.
Three processes per revision in alternating order; each had seven timed batches
of 48 calls after a warmup batch. Table reports medians of the process medians.
Numbers on this shared host are noisy; rerun on deployment hardware.

| Active entities / kind entries | Save before → after (ms) | Restore before → after (ms) | Image length (both) |
|---:|---:|---:|---:|
| 0 | 0.53252 → 0.02907 | 0.57644 → 0.03122 | 449,706 B |
| 128 | 0.55135 → 0.03252 | 0.53241 → 0.03304 | 451,242 B |
| 8,192 | 0.55935 → 0.13783 | 0.66113 → 0.13475 | 548,010 B |

All six warm paths (save and restore at each occupancy) allocated zero managed
bytes per operation both before and after. Image length did not shrink. This
optimization replaces a per-kind-row length copy with one contiguous copy and
then visits row payloads, not a different game-state model or a lossy encoding.
Restored state digests matched the baseline at every occupancy. PlaybackImage is
an opaque, in-process object, not an interchange format.
