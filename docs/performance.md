# Performance and memory

What tl costs in time and memory, how it stores a timeline that plays, and what going back in time takes. [Go back in time](rewind.md) explains how to use the rewind buffer. This page only says what it costs.

Every table names its engine commit, machine and command. A script writes the tables from the measured files in `benchmarks/report/results`, so no number is typed by hand.

## In short

One step of a fight in .NET on one core. Attacks, combos from input windows, hits, hit stop, life steal and other buffs, damage over time, animation, root motion, impulses, footsteps, sounds and cooldowns all run on timelines. The time is everything tl does in the step: taking the requests of the game, moving the timelines, and running every kind and event. *At 60 steps a second* plays one step and then sleeps until the next frame, as a game does, so tl's data has left the caches by then. The other times on this page are from steps played back to back.

<!-- measured: in-short. Written by benchmarks/report/render.py, don't edit -->
| Fight | Fighters | Timelines on each | tl in one step | The same at 60 steps a second | tl's memory for them | Remember one step | Memory to go back 1,000 steps | Go back 40 steps and play them again |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `duel`: one against one | 2 | 8.5 | 0.005 ms | 0.051 ms | 13 KB | 0.004 ms | 674 KB | 0.671 ms |
| `pack`: a hero against a pack | 24 | 2.1 | 0.009 ms | 0.073 ms | 25 KB | 0.006 ms | 1.5 MB | 1.38 ms |
| `arena`: five brawls of heroes and minions | 120 | 2.6 | 0.038 ms | 0.156 ms | 144 KB | 0.012 ms | 5.8 MB | 4.49 ms |
| `horde`: ten hordes with two heroes each | 500 | 3.3 | 0.142 ms | 0.326 ms | 567 KB | 0.033 ms | 19 MB | 8.12 ms |
| `raid`: ten against ten with many buffs, a hundred times | 2,000 | 13.4 | 0.994 ms | 1.77 ms | 5.0 MB | 0.196 ms | 82 MB | 63.5 ms |
| `battle`: five against five, a thousand times | 10,000 | 3.6 | 2.86 ms | 3.38 ms | 7.5 MB | 0.596 ms | 287 MB | 155 ms |

Engine `37aa67a4`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Fight -c Release -- measure --steps 600 --runs 1`, the middle of 5 runs; `dotnet run --project benchmarks/Fight -c Release -- measure --steps 600 --runs 1 --pace 60`, the middle of 3 runs; `dotnet run --project benchmarks/Memory -c Release -- bytes --shapes all`

Engine `37aa67a4`, Tl.Rewind `3acdf8fc`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory -c Release -- rollback --shapes all`, the middle of 5 runs
<!-- /measured -->

At 60 steps a second there are 16.7 ms for the whole game in a step, and 1,000 steps are 17 seconds of game. MB means 1,048,576 bytes. The memory leaves out the tables that every fighter shares. They are made once per library: [see below](#what-the-library-takes-once). The memory figures are [from before a large saving](#how-a-playing-timeline-is-stored).

- **Playing on is cheap, changing is not.** A timeline that only moves to its next tick costs almost nothing. A start, a stop, an end or another speed costs far more, and a fight is full of them. That is why a fight costs more per entity than the [looping test](#speed-of-looping-timelines), which is close to the best case.
- **Most of a fight's memory is room kept ready.** tl reserves it for the hits, footsteps and costs an entity could get in one step, for values worked out ahead, and for requests. After a step nearly all of the room for pulses is empty.
- **Going back is cheap, and playing again is what takes time.** Going back 40 steps and playing them again costs about as much as 40 normal steps with `Record`.

## Speed of a fight

`benchmarks/Fight` plays whole fights with a library of eight classes. Fighters choose attacks, chain them inside input windows, hit each other, freeze in hit stop, bleed, heal, dodge, die and come back. One attack timeline holds its animation layers, root motion, the ticks on which the blade is active, input windows, a stamina cost, swing sounds and super armor. [Its README](../benchmarks/Fight/README.md) lists all of it. Sampling animation curves and simulating physics are the engine's work and are not in here. No clip in this fight reads the fighter's own components: [that costs much more](#what-makes-a-step-slower).

<!-- measured: fight. Written by benchmarks/report/render.py, don't edit -->
| Fight | Fighters | tl in one step, ms | The slowest of 100, ms | Per fighter, ns | Per playing timeline, ns | On 4 cores, ms | With nothing packed, ms | The game's own code, ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `duel`: one against one | 2 | 0.005 | 0.015 | 2,512 | 295 |  | 0.002 | 0.000 |
| `pack`: a hero against a pack | 24 | 0.009 | 0.033 | 362 | 171 |  | 0.007 | 0.001 |
| `arena`: five brawls of heroes and minions | 120 | 0.038 | 0.092 | 319 | 125 |  | 0.057 | 0.004 |
| `horde`: ten hordes with two heroes each | 500 | 0.142 | 0.255 | 284 | 86 | 0.283 | 0.306 | 0.017 |
| `raid`: ten against ten with many buffs, a hundred times | 2,000 | 0.994 | 1.33 | 497 | 37 | 0.919 | 2.54 | 0.061 |
| `battle`: five against five, a thousand times | 10,000 | 2.86 | 4.55 | 286 | 79 | 2.00 | 6.98 | 0.337 |

Engine `37aa67a4`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Fight -c Release -- measure --steps 600 --runs 1`, the middle of 5 runs
<!-- /measured -->

- **More cores only help large fights.** Sharing a short step between cores costs more than it saves.
- **Packed** entities are the ones tl can step in a short form, [explained below](#how-a-playing-timeline-is-stored). *With nothing packed* steps every timeline one at a time. In fights of fewer than about 100 fighters that is the faster way, by a few hundredths of a millisecond at most, because packing has a fixed cost that they don't earn back.
- **The game's own code** is this fight's decisions, hit tests and movement. It is not in the other columns.

The table above plays the steps back to back, which is kinder than a game is. In a game the rest of the frame runs between two steps, or the processor sleeps, and tl's data has to come back into the caches. The same fights again, in both ways:

<!-- measured: fight-paced. Written by benchmarks/report/render.py, don't edit -->
| Fight | Back to back, ms | With cold caches, ms | At 60 steps a second, ms | The slowest of 100 at that pace, ms | At that pace with nothing packed, ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| duel, 2 | 0.005 | 0.031 | 0.051 | 0.100 | 0.034 |
| pack, 24 | 0.009 | 0.040 | 0.073 | 0.144 | 0.055 |
| arena, 120 | 0.038 | 0.090 | 0.156 | 0.292 | 0.178 |
| horde, 500 | 0.142 | 0.245 | 0.326 | 0.518 | 0.556 |
| raid, 2,000 | 0.994 | 1.09 | 1.77 | 2.59 | 3.23 |
| battle, 10,000 | 2.86 | 3.40 | 3.38 | 5.10 | 8.09 |

Engine `37aa67a4`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Fight -c Release -- measure --steps 600 --runs 1`, the middle of 5 runs; `dotnet run --project benchmarks/Fight -c Release -- measure --steps 600 --runs 1 --pace 60`, the middle of 3 runs
<!-- /measured -->

- **With cold caches** reads 16 MB of other memory between two steps, as the rest of a busy frame would.
- **At 60 steps a second** plays one step and sleeps until the next frame is due, as a game with little else to do. This is the figure to plan with. For a small fight it is several times the time back to back, and still a small part of a frame. For ten thousand fighters the difference is small, because their data doesn't fit in the fast caches anyway.

What costs the time, in the horde and in the battle:

<!-- measured: fight-parts. Written by benchmarks/report/render.py, don't edit -->
|  | horde, 500, ms | Packed | battle, 10,000, ms | Packed |
| --- | ---: | ---: | ---: | ---: |
| The whole fight | 0.128 | 89% | 2.78 | 83% |
| Without hit stop | 0.140 | 90% | 1.86 | 92% |
| Without fighters at another speed | 0.118 | 90% | 2.25 | 85% |
| Without both, and without hits | 0.109 | 97% | 1.20 | 99% |
| The whole fight, with kinds that don't use `Idle` or events | 0.099 | 95% | 1.54 | 94% |

Engine `37aa67a4`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Fight -c Release -- measure --shapes horde,battle --steps 600 --runs 1`, the middle of 9 runs
<!-- /measured -->

*Packed* is the share of the fighters that tl could step in the short form. A fighter leaves it for a step when it starts or stops something or plays at another speed. While it is frozen in hit stop it stays out as long as one of its kinds has an `Idle`. The last row is the same fight written without `Idle` and without events: the game clears those columns itself before the step. If a kind only needs `Idle` to go back to zero, that is the faster way to write it. The other rows of the table come from the same command with `--without`, and the last one from `benchmarks/Fight/Fused`. In the horde the differences are smaller than what this shared machine varies by, so read the battle.

## How a playing timeline is stored

This section and every memory figure on this page are from the engine of the tables. Since then, values that wait for a system are kept in [pages that hold only what waits](playback-control.md), so today's engine takes less memory than shown here. Both are measured and written again for 5.0.0.

tl stores three kinds of things: the library once, a little for each entity, and the game's own components, which stay yours.

**The library, once.** `new TimelineWorld(bytes)` copies the baked file and lays its clips out for playing. The first steps then work out what every timeline adds on every tick, for every kind, and keep the answers in tables. All entities read the same tables, so a thousand fighters with the same sword swing cost one swing.

**A slot for each timeline on an entity: 8 bytes.** `new PlaybackTable(entities, slotsPerEntity)` makes them all at once, so an empty slot takes as much as a used one.

| Bytes | What is in it |
| --- | --- |
| 2 | Which timeline |
| 2 | The tick it is on |
| 1 | The channel |
| 1 | Flags, such as paused, ended or backward |
| 1 | The speed, in sixteenths |
| 1 | The part of a tick that another speed leaves over |

An entity that needs more slots than that gets a block of its own, outside the table. Instance keys and the way back through a `Next` are kept beside the table, only for the slots that have them.

**A position for each playing timeline: 2 bytes.** Entities are handled in groups of 64. When tl can write everything an entity plays in a short form, the entity is *packed*: each timeline becomes 2 bytes (4 in a library with more than 65,536 ticks in all) that say where in the shared tables it stands against a clock that all entities share. A step only moves that clock. Nothing is written for the entity, and its 8-byte slots are brought up to date when somebody reads them. Two more bytes per entity say on which step something other than "one tick further" happens.

**Values worked out ahead.** A group with 12 or more timelines on each entity adds up the values of the next 32 steps in one go and keeps them. That makes many timelines on one entity nearly free, and it costs memory: 64 bytes per entity for a few whole numbers that share one 16-bit word, and 128 bytes for each fraction that can't. With the four kinds of the loops that is 256 bytes, and with the ten kinds of the fight about 1,600.

**A part for each kind: 8 bytes, or 16 for a kind that takes no pulses.** A kind is a rule such as "add up the damage". Every entity pays for every kind in the store, whether it uses it or not. A `KindStore` made without a list of kinds holds every kind of your program.

**Room for pulses.** A pulse is a value that arrives once, such as a hit. Each kind that takes pulses keeps room for as many as one entity can get in one step, between 56 and 80 bytes per entity for the ones in the fight. The room is made for a group of 64 entities when the first of them needs it, and is given back when all 64 are packed. `[TlKind(Inline = 1)]` makes the room smaller. Pulses that don't fit go to a block of their own.

**What is on its way.** Starts, stops, events and pulses wait in lists until the next step. The lists grow with the busiest step so far, and the one for starts and stops keeps up to about 200 KB for the next busy step. In a small world that is the largest part.

[Playback control](playback-control.md) has the exact rules under all of this.

## Where the bytes go

The fights give each fighter 4 to 16 slots, which is enough for most of them. Their bytes are counted after 300 steps. A fighter that plays more timelines than that gets a block of its own. The loops play the same number on every entity, all the time.

<!-- measured: entity-bytes. Written by benchmarks/report/render.py, don't edit -->
| Bytes for one entity | horde | raid | battle | 10,000 x 4 | 10,000 x 40 | 50,000 x 100 | 1,000,000 x 1 | 1,000,000 x 4 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Timelines playing then | 2.8 | 13.5 | 3.5 | 4.0 | 40.0 | 100.0 | 1.0 | 4.0 |
| Kinds they reach | 10 | 10 | 10 | 4 | 4 | 4 | 4 | 4 |
| Playback slots, used or not | 65 | 259 | 55 | 32 | 320 | 800 | 8 | 32 |
| Positions and due ticks | 42 | 47 | 21 | 10 | 83 | 202 | 4 | 10 |
| Values worked out ahead | 33 | 1,606 | 32 | 2 | 259 | 258 | 2 | 2 |
| Room for pulses | 396 | 468 | 464 | 0 | 0 | 0 | 0 | 0 |
| A fixed part per kind | 115 | 112 | 112 | 48 | 48 | 48 | 48 | 48 |
| Other fixed parts | 22 | 21 | 21 | 17 | 17 | 17 | 17 | 17 |
| Requests, events and pulses on their way | 490 | 109 | 77 | 0 | 0 | 0 | 0 | 0 |
| **All of tl, per entity** | **1,162** | **2,622** | **781** | **110** | **727** | **1,326** | **79** | **109** |
| The game's own components, not tl's | 222 | 222 | 222 | 16 | 16 | 16 | 16 | 16 |

Engine `37aa67a4`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory -c Release -- bytes --shapes all`; `dotnet run --project benchmarks/Memory/Loops -c Release -- bytes --shapes all`
<!-- /measured -->

The tool adds up every block that tl holds and compares the sum with what the system says was allocated. They differ by less than 0.5% in every column.

To guess the memory of your own game in bytes per entity, add these up:

- 8 for each slot, used or not
- 2 for each timeline that plays, and 2 for the entity
- 8 for each kind that takes pulses, and 16 for each other kind
- the room for pulses, which the Kind Report of the baker shows as inline bytes
- the values worked out ahead, when 12 or more timelines play on each entity
- about 20 for the rest

### What the library takes once

<!-- measured: shared-bytes. Written by benchmarks/report/render.py, don't edit -->
|  | The fight | The loops: 500 timelines |
| --- | ---: | ---: |
| The library file | 690 KB | 5.5 MB |
| Clips laid out for playing | 784 KB | 13 MB |
| What each clip adds on each tick | 5.3 MB | 7.9 MB |
| The same, packed for many entities at once | 2.1 MB | 492 KB |
| **Once per library** | **8.9 MB** | **27 MB** |

Engine `37aa67a4`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory -c Release -- bytes --shapes all`; `dotnet run --project benchmarks/Memory/Loops -c Release -- bytes --shapes all`
<!-- /measured -->

The size follows the number of timelines, their length and the number of kinds, not the number of entities. Earlier pages divided these tables by the number of entities and called the result bytes per entity. That made 10,000 entities with 40 timelines each look like 3,751 bytes per entity, which was mostly the shared tables.

## What going back in time costs

After each step, `RewindBuffer.Record` compares the game with how it was one step before and stores the old value of what changed. A timeline that only plays on stores nothing, because its place follows from the clock. A component is compared in pieces of 4 bytes, and a piece that didn't change stores nothing either. The buffer also holds one copy of the present to compare with. [Go back in time](rewind.md) describes all of it.

The fights keep all 11 components of the game, 222 bytes per fighter. The buffer holds the last 1,000 steps. A step here includes the game's own code.

<!-- measured: fight-rollback. Written by benchmarks/report/render.py, don't edit -->
|  | duel, 2 | pack, 24 | arena, 120 | horde, 500 | raid, 2,000 | battle, 10,000 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| One step without the buffer | 0.010 ms | 0.022 ms | 0.088 ms | 0.220 ms | 1.36 ms | 3.01 ms |
| One step with it | 0.010 ms | 0.022 ms | 0.089 ms | 0.230 ms | 1.35 ms | 3.05 ms |
| `Record` after each step | 0.004 ms | 0.006 ms | 0.012 ms | 0.033 ms | 0.196 ms | 0.596 ms |
| `Record`, the slowest of 100 | 0.019 ms | 0.021 ms | 0.038 ms | 0.096 ms | 0.393 ms | 1.03 ms |
| Stored for each step | 0.4 KB | 1.2 KB | 5.6 KB | 19 KB | 83 KB | 291 KB |
| The same per entity | 202.8 B | 52.9 B | 47.6 B | 39.4 B | 42.2 B | 29.8 B |
| Buffer that holds 1,000 steps | 674 KB | 1.5 MB | 5.8 MB | 19 MB | 82 MB | 287 MB |
| Go back 1 step from the present | 0.007 ms | 0.008 ms | 0.016 ms | 0.017 ms | 0.158 ms | 0.657 ms |
| Each of 100 steps back in a row | 0.004 ms | 0.006 ms | 0.011 ms | 0.024 ms | 0.155 ms | 0.703 ms |
| Go back 40 steps | 0.012 ms | 0.020 ms | 0.044 ms | 0.179 ms | 1.20 ms | 3.61 ms |
| Go back 1,000 steps | 0.018 ms | 0.034 ms | 0.063 ms | 0.170 ms | 1.15 ms | 4.08 ms |
| `Return` from 40 steps back | 0.003 ms | 0.006 ms | 0.017 ms | 0.036 ms | 0.454 ms | 1.02 ms |
| Go back 40 steps and play them again | 0.671 ms | 1.38 ms | 4.49 ms | 8.12 ms | 63.5 ms | 155 ms |

Engine `37aa67a4`, Tl.Rewind `3acdf8fc`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory -c Release -- rollback --shapes all`, the middle of 5 runs
<!-- /measured -->

**What changes decides the cost, not how much there is.** Below, every entity plays 4 loops and moves on every step, and a share of the entities starts a timeline and stops another one on every step. That share decides how long a step, a jump back and a replay take. The components that move decide the memory.

<!-- measured: loops-rollback. Written by benchmarks/report/render.py, don't edit -->
|  | 10,000 x 4, 0.1% change | 10,000 x 4, 1% change | 100,000 x 4, 0.1% change | 100,000 x 4, 1% change |
| --- | ---: | ---: | ---: | ---: |
| One step without the buffer | 0.114 ms | 0.221 ms | 1.15 ms | 2.99 ms |
| One step with it | 0.126 ms | 0.263 ms | 1.16 ms | 3.13 ms |
| `Record` after each step | 0.060 ms | 0.149 ms | 0.678 ms | 2.01 ms |
| `Record`, the slowest of 100 | 0.171 ms | 0.468 ms | 1.14 ms | 4.91 ms |
| Stored for each step | 107 KB | 139 KB | 1.0 MB | 1.3 MB |
| The same per entity | 11.0 B | 14.2 B | 10.8 B | 14.0 B |
| Buffer that holds 1,000 steps | 105 MB | 136 MB | 1,036 MB | 1,342 MB |
| Go back 1 step from the present | 0.052 ms | 0.077 ms | 0.501 ms | 1.37 ms |
| Each of 100 steps back in a row | 0.058 ms | 0.214 ms | 0.701 ms | 2.95 ms |
| Go back 40 steps | 0.325 ms | 1.18 ms | 2.74 ms | 15.6 ms |
| Go back 1,000 steps | 1.30 ms | 1.74 ms | 23.1 ms | 21.2 ms |
| `Return` from 40 steps back | 0.109 ms | 0.476 ms | 0.918 ms | 5.80 ms |
| Go back 40 steps and play them again | 6.35 ms | 17.0 ms | 79.6 ms | 258 ms |

Engine `37aa67a4`, Tl.Rewind `3acdf8fc`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory/Loops -c Release -- rollback --shapes 10000x4,100000x4 --edits 1`, the middle of 3 runs
<!-- /measured -->

- Ten times more changes make going back 40 steps four to six times slower, and playing them again about three times slower. The memory grows by only a third, because most of it is the components that move on every entity.
- In a fight, going back 1,000 steps takes less than twice as long as going back 40, and sometimes less time. tl reads the log forward from the step you want and stops once every value is found, and a whole copy of a component ends that early.
- Stepping back again and again, as a replay viewer does, undoes only what changed between the step you see and the one before it. From the second step in a row on, the buffer keeps one more copy of each component for that, if `maxBytes` leaves room.
- Now and then one `Record` takes several times longer, because it stores a whole copy of a component. Those copies are what keeps a long way back fast.
- `rewindTicks` sets how far back you can go. `maxBytes` sets a limit, and the oldest steps are dropped to stay under it.

### Against a full snapshot

A snapshot copies everything on every step: `PlaybackTable.Save` for tl's part, and a copy of each component. It is simple, and right for a save file. For rollback it takes several times more memory.

<!-- measured: snapshot. Written by benchmarks/report/render.py, don't edit -->
| Fight | 1,000 steps in the buffer | 1,000 snapshots | Snapshots take | `Record`, ms | Save a snapshot, ms | Back 40 and again, ms | The same from a snapshot, ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| duel, 2 | 674 KB | 1.2 MB | 1.8x | 0.004 | 0.003 | 0.671 | 0.613 |
| pack, 24 | 1.5 MB | 8.6 MB | 5.8x | 0.006 | 0.006 | 1.38 | 1.25 |
| arena, 120 | 5.8 MB | 42 MB | 7.2x | 0.012 | 0.022 | 4.49 | 4.00 |
| horde, 500 | 19 MB | 180 MB | 9.4x | 0.033 | 0.135 | 8.12 | 13.5 |
| raid, 2,000 | 82 MB | 1,054 MB | 12.9x | 0.196 | 0.527 | 63.5 | 72.2 |
| battle, 10,000 | 287 MB | 3,341 MB | 11.7x | 0.596 | 1.10 | 155 | 177 |

Engine `37aa67a4`, Tl.Rewind `3acdf8fc`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory -c Release -- rollback --shapes all`, the middle of 5 runs
<!-- /measured -->

In a tiny world the difference is small, because the buffer has a fixed part: 8 bytes per kept step for each component and each kind.

## Speed of looping timelines

This test is synthetic. Every entity plays loops of 30 to 60 ticks that never stop, with 16 tracks each, and nothing starts or ends. Every entity stays packed all the time. It shows how tl grows with the number of entities, and how fast it can be, not what a fight costs.

<!-- measured: loops. Written by benchmarks/report/render.py, don't edit -->
| Entities x timelines on each | One step, 1 core | Per entity | One step, 4 cores | Per entity |
| --- | ---: | ---: | ---: | ---: |
| 10,000 x 4 | 0.089 ms | 8.9 ns | 0.275 ms | 27.5 ns |
| 10,000 x 40 | 0.130 ms | 13.0 ns | 0.272 ms | 27.2 ns |
| 50,000 x 100 | 1.24 ms | 24.9 ns | 0.582 ms | 11.6 ns |
| 1,000,000 x 1 | 4.26 ms | 4.3 ns | 1.61 ms | 1.6 ns |
| 1,000,000 x 4 | 5.76 ms | 5.8 ns | 2.07 ms | 2.1 ns |

Engine `37aa67a4`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/KindShape -c Release -- --domain pure --rows 10000 --active 40 --runs 3 --workers 1`, the middle of 5 runs
<!-- /measured -->

At a million entities most of the time goes to reading and writing the game's own components. With 10,000 entities a step is so short that sharing it between cores makes it slower.

### What makes a step slower

The same loops with 8 timelines on each of 10,000 entities, with one thing added at a time.

<!-- measured: features. Written by benchmarks/report/render.py, don't edit -->
| What happens | To how many | One step, ms | Per entity, ns | Against loops only |
| --- | ---: | ---: | ---: | ---: |
| Loops only | all | 0.072 | 7 | 1.0x |
| Timelines that end, started again by the game | all | 1.07 | 107 | 14.9x |
| Timelines that run into a next one | all | 0.564 | 56 | 7.8x |
| Timelines that hold their last tick for 30 steps | all | 1.11 | 111 | 15.5x |
| Timelines on a channel, replaced every 64 steps | all | 1.55 | 155 | 21.6x |
| An instance key on each playback, started again every 64 steps | all | 4.20 | 420 | 58.3x |
| Playbacks stopped and replaced on every step | 1% | 2.19 | 219 | 30.5x |
| Playbacks that pause 16 of every 64 steps | 10% | 0.317 | 32 | 4.4x |
| Playbacks that seek every 64 steps | 10% | 0.172 | 17 | 2.4x |
| Playbacks that run backward | 10% | 0.168 | 17 | 2.3x |
| Playbacks at 0.5x | 10% | 1.31 | 131 | 18.2x |
| Playbacks at 2x | 10% | 2.10 | 210 | 29.2x |
| The whole world runs backward 16 of every 64 steps | all | 0.102 | 10 | 1.4x |
| Timelines with clip start and end events | 10% | 0.192 | 19 | 2.7x |
| Timelines with an event on every tick of a clip | 10% | 0.750 | 75 | 10.4x |
| Timelines with markers | 10% | 0.157 | 16 | 2.2x |
| Entities that get a pulse from the game on every step | 1% | 0.138 | 14 | 1.9x |
| Entities with a clip value of their own | 1% | 0.322 | 32 | 4.5x |
| Every clip reads the entity's own components | all | 24.4 | 2,438 | 338.8x |
| One more kind that adds up | all | 0.276 | 28 | 3.8x |
| One more kind that applies every pulse by itself | all | 0.222 | 22 | 3.1x |
| One more kind with its own `Combine` | all | 0.839 | 84 | 11.7x |
| The library is replaced every 64 steps | all | 1.61 | 161 | 22.4x |
| 1% of all of these together | all | 1.37 | 137 | 19.0x |

Engine `37aa67a4`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/KindFeatures -c Release -- --quick --solo --time 1 --rounds 3 --shapes 10000x8 --features all`, the middle of 3 runs
<!-- /measured -->

A clip that reads the entity's own components costs by far the most. Its value is different for each entity, so it can't come from a shared table, and tl calls your code for every live clip of every entity. Give such a clip its value through `Apply` where you can: the clip says how much, and `Apply` multiplies it with the entity's own stat.

Three habits make tl slower whatever you play:

- Reading `players.View` on every step. It writes every packed entity back into its slots. `Find` only does so for one entity.
- Calling `Save` on every step. It does the same, and then copies everything. Use the rewind buffer.
- Loading a library in the middle of play. The first steps after it build the shared tables.

## Timelines without kinds

A `PlaybackTable` without a `KindStore` only moves timelines and reports events. It is not packed. With lazy ticks, the third argument of its constructor, it steps a timeline only when something happens on it. 10,000 entities play 40 loops each, on one core.

<!-- measured: lazy. Written by benchmarks/report/render.py, don't edit -->
| Length of the timelines | Without lazy ticks, ms | With lazy ticks, ms |
| --- | ---: | ---: |
| 4 ticks | 1.81 | 2.00 |
| 120 ticks | 1.11 | 0.139 |
| 600 ticks | 1.04 | 0.035 |
| 3,000 ticks | 1.08 | 0.007 |

Engine `37aa67a4`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Glide -c Release -- 120.tlib 10000 40 4 255 8192 256 4 auto`, the middle of 3 runs
<!-- /measured -->

Very short timelines gain nothing, because something happens on every other tick. The table notices and steps all of them. [Playback control](playback-control.md#lazy-ticks-without-kinds) has the rules.

## Unity

Unity runs the same rules. Each entity holds its timelines in a `Playback` buffer, 8 bytes each as in .NET, and its kinds in buffers of their own, all inside the entity's chunk. Which way a step takes depends on how your systems are scheduled:

- **`TimelineJobs.Fused`** packs entities the way .NET does. Only this way is fast.
- **`TlKindSystem`**, the system tl makes for kinds without a `[TimelineSystem]` struct, looks at every timeline of every entity on each step.

### Looping timelines in Unity

The same synthetic loops as [in .NET](#speed-of-looping-timelines), scheduled through `TimelineJobs.Fused`. The engine is a little older than the one in the .NET tables.

<!-- measured: unity-loops. Written by benchmarks/report/render.py, don't edit -->
| Entities x timelines on each | One step, main thread only | Per entity | One step, 11 workers | Per entity |
| --- | ---: | ---: | ---: | ---: |
| 10,000 x 40 | 0.116 ms | 11.6 ns | 0.080 ms | 8.0 ns |
| 20,000 x 2 | 0.168 ms | 8.4 ns | 0.121 ms | 6.0 ns |
| 20,000 x 4 | 0.174 ms | 8.7 ns | 0.093 ms | 4.7 ns |
| 50,000 x 100 | 0.778 ms | 15.6 ns | 0.216 ms | 4.3 ns |
| 1,000,000 x 2 | 10.6 ms | 10.6 ns | 2.05 ms | 2.1 ns |
| 1,000,000 x 4 | 11.5 ms | 11.5 ns | 2.21 ms | 2.2 ns |

Engine `545050a1`, AMD Ryzen 5 8500G, 6 cores, Linux, tl.unity `179c0bf`, Unity 7000.0.0b2 with Burst, up to 11 workers, 2026-12-22: `TL_BENCH_ROUNDS=5 bash eng/pure-bench.sh`
<!-- /measured -->

### Going back in time in Unity

The `TlRewind` component remembers the last ticks. This is a looping test, not a fight: the entities that play have 4 loops each, and the others play nothing. The ticks run on 11 workers, so don't compare the times with the .NET tables above, which use one core.

<!-- measured: unity-rollback. Written by benchmarks/report/render.py, don't edit -->
| Entities | Play timelines | Starts per tick | One tick, ms | Record it, ms | Stored for each tick | Buffer and ticks | Go back 40, ms | Return, ms | Go back 40 and play again, ms |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 10,000 | 500 | 100 | 0.185 | 0.191 | 80 KB | 159 MB for 2,001 | 0.239 | 0.155 | 13.6 |
| 10,000 | 10,000 | 100 | 0.174 | 0.217 | 149 KB | 296 MB for 2,001 | 0.237 | 0.134 | 18.9 |
| 100,000 | 5,000 | 1,000 | 1.22 | 1.17 | 778 KB | 786 MB for 1,001 | 1.53 | 0.984 | 119 |
| 100,000 | 100,000 | 1,000 | 1.19 | 1.83 | 1.5 MB | 1,484 MB for 1,001 | 2.73 | 1.59 | 151 |
| 1,000,000 | 10,000 | 0 | 1.90 | 3.64 | 1.3 MB | 476 MB for 301 | 8.64 | 7.07 | 257 |
| 1,000,000 | 50,000 | 10,000 | 12.8 | 11.4 | 12 MB | 1,615 MB for 151 | 16.9 | 11.6 | 1,285 |

Engine `68219cdd`, AMD Ryzen 5 8500G, 6 cores, Windows 11, tl.unity `2f83b4f`, Unity 7000.0.0b2 with Burst, up to 11 workers, 2026-12-24: `Unity -batchmode -nographics -quit -executeMethod RewindBench.Bench.Run -rewindWorkers 11`
<!-- /measured -->

The figures are the middle of three runs, and one run for a million entities. `TlRewind` adds nothing to the entities themselves. It takes about 150 bytes for each entity before the first tick, and then what each tick adds.

The speed and the memory of a fight in Unity, on a PC and on a phone, are not measured on this engine yet.

## Values on demand

`OnDemandTable` works a value out when you read it, instead of stepping every timeline. [On-demand values](on-demand.md#when-not-to-use-it) says when to choose it. The loops feed four kinds. `Health` is a plain sum. `Motion` is the slowest case to read, because on every tick the timeline with the highest priority sets the speed that is added.

<!-- measured: on-demand. Written by benchmarks/report/render.py, don't edit -->
|  | 10,000 x 40 | 50,000 x 100 | 1,000,000 x 2 |
| --- | ---: | ---: | ---: |
| A tick, `PlaybackTable` | 0.134 ms | 0.993 ms | 6.79 ms |
| A tick, `OnDemandTable` | 9 ns | 10 ns | 11 ns |
| A tick where 1% start and stop something, `PlaybackTable` | 0.715 ms | 5.69 ms | 26.2 ms |
| The same, `OnDemandTable` | 1.14 ms | 11.4 ms | 34.9 ms |
| Read `Health` of 1%, and of all | 0.050, 4.23 ms | 0.880, 88.1 ms | 0.510, 47.1 ms |
| Read `Motion` of 1%, and of all | 0.213, 11.3 ms | 2.11, 167 ms | 9.19, 227 ms |
| Save, go back 8 ticks and play them again, `PlaybackTable` | 38.9 ms | 459 ms | 556 ms |
| `Rewind` 8 ticks and play them again, `OnDemandTable` | 58 ns | 142 ns | 5,456 ns |
| The same when 1% change on every tick | 11.1 ms | 112 ms | 413 ms |
| Memory of the process, `PlaybackTable` | 33 MB | 100 MB | 149 MB |
| Memory of the process, `OnDemandTable` | 11 MB | 59 MB | 80 MB |
| **Reading `Health` costs a whole tick from** | **one in 32** | **one in 89** | **one in 7** |
| **Reading `Motion` costs a whole tick from** | **one in 159** | **one in 213** | **one in 135** |

Engine `37aa67a4`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project extensions/Tl.OnDemand.Bench -c Release -- --rows 10000 --active 40 --runs 5`
<!-- /measured -->

The last two rows say when the table stops paying: from that share of the entities on, reading them on every tick takes as long as a whole tick of a `PlaybackTable`, which has every value ready.

## Measure it yourself

```sh
python3 benchmarks/report/measure.py --machine "my PC"
python3 benchmarks/report/render.py
```

The first command measures every .NET table on this page, one after the other, in about an hour. It starts each test several times in turn and keeps the middle result, because a machine can be slow for a minute. It refuses to run when the engine has changes without a commit. `--only fight-bytes,fight-rollback` picks tables. The second writes them into this page and the README. [Benchmarks](../benchmarks/README.md) lists the tools behind it.

- Close other programs. A shared machine gives times up to twice as long from one run to the next.
- Compare two versions of tl only when both run on the same machine at the same time. `benchmarks/KindDuel/duel.py` does that.
- The memory tool runs on Linux only, because it asks the C library how large each block is.
