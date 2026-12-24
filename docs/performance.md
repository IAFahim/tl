# Performance and memory

What tl costs in time and memory, how it stores a timeline that plays, and what going back in time takes. [Go back in time](rewind.md) explains how to use the rewind buffer. This page only says what it costs.

Every table names its engine commit, machine and command. A script writes the tables from the measured files in `benchmarks/report/results`, so no number is typed by hand.

## In short

One step of a fight in .NET on one core. Attacks, combos from input windows, hits, hit stop, life steal and other buffs, damage over time, animation, root motion, impulses, footsteps, sounds and cooldowns all run on timelines. The time is everything tl does in the step: taking the requests of the game, moving the timelines, and running every kind and event. *At 60 steps a second* plays one step and then sleeps until the next frame, as a game does, so tl's data has left the caches by then. The other times on this page are from steps played back to back.

<!-- measured: in-short. Written by benchmarks/report/render.py, don't edit -->
| Fight | Fighters | Timelines on each | tl in one step | tl's memory for them | Remember one step | Memory to go back 1,000 steps | Go back 40 steps and play them again |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `duel`: one against one | 2 | 8.5 | 0.007 ms | 13 KB | 0.004 ms | 674 KB | 0.714 ms |
| `pack`: a hero against a pack | 24 | 2.1 | 0.009 ms | 25 KB | 0.006 ms | 1.5 MB | 1.44 ms |
| `arena`: five brawls of heroes and minions | 120 | 2.6 | 0.042 ms | 144 KB | 0.016 ms | 5.8 MB | 4.72 ms |
| `horde`: ten hordes with two heroes each | 500 | 3.3 | 0.133 ms | 568 KB | 0.040 ms | 19 MB | 8.88 ms |
| `raid`: ten against ten with many buffs, a hundred times | 2,000 | 13.4 | 1.12 ms | 5.0 MB | 0.275 ms | 85 MB | 64.6 ms |
| `battle`: five against five, a thousand times | 10,000 | 3.6 | 2.83 ms | 7.4 MB | 0.547 ms | 285 MB | 153 ms |

Engine `babfac92`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Fight -c Release -- measure --steps 600 --runs 1`, the middle of 5 runs; `dotnet run --project benchmarks/Memory -c Release -- bytes --shapes all`

Engine `3467712f`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory -c Release -- rollback --shapes all`
<!-- /measured -->

At 60 steps a second there are 16.7 ms for the whole game in a step, and 1,000 steps are 17 seconds of game. MB means 1,048,576 bytes. The memory leaves out the tables that every fighter shares. They are made once per library: [see below](#what-the-library-takes-once).

- **Playing on is cheap, changing is not.** A timeline that only moves to its next tick costs almost nothing. A start, a stop, an end or another speed costs far more, and a fight is full of them. That is why a fight costs more per entity than the [looping test](#speed-of-looping-timelines), which is close to the best case.
- **Most of a fight's memory is room kept ready.** tl reserves it for the hits, footsteps and costs an entity could get in one step, for values worked out ahead, and for requests. After a step nearly all of the room for pulses is empty.
- **Going back is cheap, and playing again is what takes time.** Going back 40 steps and playing them again costs about as much as 40 normal steps with `Record`.

## Speed of a fight

`benchmarks/Fight` plays whole fights with a library of eight classes. Fighters choose attacks, chain them inside input windows, hit each other, freeze in hit stop, bleed, heal, dodge, die and come back. One attack timeline holds its animation layers, root motion, the ticks on which the blade is active, input windows, a stamina cost, swing sounds and super armor. [Its README](../benchmarks/Fight/README.md) lists all of it. Sampling animation curves and simulating physics are the engine's work and are not in here. No clip in this fight reads the fighter's own components: [that costs much more](#what-makes-a-step-slower).

<!-- measured: fight. Written by benchmarks/report/render.py, don't edit -->
| Fight | Fighters | tl in one step, ms | The slowest of 100, ms | Per fighter, ns | Per playing timeline, ns | With cold caches, ms | On 4 cores, ms | With nothing packed, ms | The game's own code, ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `duel`: one against one | 2 | 0.007 | 0.018 | 3,677 | 432 | 0.031 |  | 0.003 | 0.000 |
| `pack`: a hero against a pack | 24 | 0.009 | 0.033 | 364 | 171 | 0.049 |  | 0.007 | 0.001 |
| `arena`: five brawls of heroes and minions | 120 | 0.042 | 0.107 | 352 | 138 | 0.118 |  | 0.058 | 0.004 |
| `horde`: ten hordes with two heroes each | 500 | 0.133 | 0.240 | 266 | 80 | 0.285 | 0.333 | 0.316 | 0.017 |
| `raid`: ten against ten with many buffs, a hundred times | 2,000 | 1.12 | 1.74 | 561 | 42 | 1.16 | 0.925 | 2.67 | 0.066 |
| `battle`: five against five, a thousand times | 10,000 | 2.83 | 4.30 | 283 | 78 | 2.94 | 2.13 | 8.93 | 0.311 |

Engine `babfac92`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Fight -c Release -- measure --steps 600 --runs 1`, the middle of 5 runs
<!-- /measured -->

- **More cores only help large fights.** Sharing a short step between cores costs more than it saves.
- **Packed** entities are the ones tl can step in a short form, [explained below](#how-a-playing-timeline-is-stored). *With nothing packed* steps every timeline one at a time. In fights of fewer than about 100 fighters that is the faster way, by a few hundredths of a millisecond at most, because packing has a fixed cost that they don't earn back.
- **The game's own code** is this fight's decisions, hit tests and movement. It is not in the other columns.

The table above plays the steps back to back, which is kinder than a game is. In a game the rest of the frame runs between two steps, or the processor sleeps, and tl's data has to come back into the caches. The same fights again, in both ways:

<!-- measured: fight-paced. Written by benchmarks/report/render.py, don't edit -->
<!-- /measured -->

- **With cold caches** reads 16 MB of other memory between two steps, as the rest of a busy frame would.
- **At 60 steps a second** plays one step and sleeps until the next frame is due, as a game with little else to do. This is the figure to plan with. For a small fight it is several times the time back to back, and still a small part of a frame. For ten thousand fighters the difference is small, because their data doesn't fit in the fast caches anyway.

What costs the time, in the horde and in the battle:

<!-- measured: fight-parts. Written by benchmarks/report/render.py, don't edit -->
|  | horde, 500, ms | Packed | battle, 10,000, ms | Packed |
| --- | ---: | ---: | ---: | ---: |
| The whole fight | 0.133 | 89% | 2.83 | 83% |
| Without hit stop | 0.125 | 90% | 2.17 | 93% |
| Without fighters at another speed | 0.126 | 90% | 2.69 | 85% |
| Without both, and without hits | 0.115 | 97% | 1.90 | 99% |
| The whole fight, with kinds that don't use `Idle` or events | 0.098 | 94% | 2.24 | 95% |

Engine `babfac92`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Fight -c Release -- measure --steps 600 --runs 1`, the middle of 5 runs
<!-- /measured -->

*Packed* is the share of the fighters that tl could step in the short form. A fighter leaves it for a step when it starts or stops something or plays at another speed. While it is frozen in hit stop it stays out as long as one of its kinds has an `Idle`. The last row is the same fight written without `Idle` and without events: the game clears those columns itself before the step. If a kind only needs `Idle` to go back to zero, that is the faster way to write it.

## How a playing timeline is stored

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

The fights give each fighter 4 to 16 slots, which is enough for most of them. A fighter that plays more timelines than that gets a block of its own. The loops play the same number on every entity, all the time.

<!-- measured: entity-bytes. Written by benchmarks/report/render.py, don't edit -->
| Bytes for one entity | horde | raid | battle | 10,000 x 4 | 10,000 x 40 | 50,000 x 100 | 1,000,000 x 1 | 1,000,000 x 4 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Timelines playing | 4.8 | 16.0 | 4.9 | 4.0 | 40.0 | 100.0 | 1.0 | 4.0 |
| Kinds they reach | 10 | 10 | 10 | 4 | 4 | 4 | 4 | 4 |
| Playback slots, used or not | 65 | 259 | 55 | 32 | 320 | 800 | 8 | 32 |
| Positions and due ticks | 42 | 47 | 21 | 10 | 83 | 202 | 4 | 10 |
| Values worked out ahead | 33 | 1,606 | 32 | 2 | 259 | 258 | 2 | 2 |
| Room for pulses | 397 | 468 | 463 | 0 | 0 | 0 | 0 | 0 |
| A fixed part per kind | 115 | 112 | 112 | 48 | 48 | 48 | 48 | 48 |
| Other fixed parts | 22 | 21 | 21 | 17 | 17 | 17 | 17 | 17 |
| Requests, events and pulses on their way | 490 | 109 | 77 | 0 | 0 | 0 | 0 | 0 |
| **All of tl, per entity** | **1,163** | **2,623** | **780** | **110** | **727** | **1,326** | **79** | **109** |
| The game's own components, not tl's | 222 | 222 | 222 | 16 | 16 | 16 | 16 | 16 |

Engine `babfac92`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory -c Release -- bytes --shapes all`

Engine `3467712f`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory/Loops -c Release -- bytes --shapes all`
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

Engine `babfac92`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory -c Release -- bytes --shapes all`

Engine `3467712f`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory/Loops -c Release -- bytes --shapes all`
<!-- /measured -->

The size follows the number of timelines, their length and the number of kinds, not the number of entities. Earlier pages divided these tables by the number of entities and called the result bytes per entity. That made 10,000 entities with 40 timelines each look like 3,751 bytes per entity, which was mostly the shared tables.

## What going back in time costs

After each step, `RewindBuffer.Record` compares the game with how it was one step before and stores the old value of what changed. A timeline that only plays on stores nothing, because its place follows from the clock. A component is compared in pieces of 4 bytes, and a piece that didn't change stores nothing either. The buffer also holds one copy of the present to compare with. [Go back in time](rewind.md) describes all of it.

The fights keep all 11 components of the game, 222 bytes per fighter. The buffer holds the last 1,000 steps. A step here includes the game's own code.

<!-- measured: fight-rollback. Written by benchmarks/report/render.py, don't edit -->
|  | duel, 2 | pack, 24 | arena, 120 | horde, 500 | raid, 2,000 | battle, 10,000 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| One step without the buffer | 0.009 ms | 0.022 ms | 0.086 ms | 0.251 ms | 1.09 ms | 3.00 ms |
| One step with it | 0.010 ms | 0.022 ms | 0.082 ms | 0.184 ms | 1.25 ms | 3.04 ms |
| `Record` after each step | 0.004 ms | 0.006 ms | 0.016 ms | 0.040 ms | 0.275 ms | 0.547 ms |
| `Record`, the slowest of 100 | 0.016 ms | 0.023 ms | 0.038 ms | 0.127 ms | 0.579 ms | 1.33 ms |
| Stored for each step | 0.4 KB | 1.3 KB | 5.6 KB | 19 KB | 86 KB | 289 KB |
| The same per entity | 202.8 B | 53.6 B | 47.6 B | 38.8 B | 44.0 B | 29.6 B |
| Buffer that holds 1,000 steps | 674 KB | 1.5 MB | 5.8 MB | 19 MB | 85 MB | 285 MB |
| Go back 1 step | 0.006 ms | 0.007 ms | 0.017 ms | 0.032 ms | 0.186 ms | 0.756 ms |
| Go back 40 steps | 0.012 ms | 0.025 ms | 0.084 ms | 0.274 ms | 1.66 ms | 5.32 ms |
| Go back 1,000 steps | 0.018 ms | 0.045 ms | 0.120 ms | 0.163 ms | 1.22 ms | 4.49 ms |
| `Return` from 40 steps back | 0.004 ms | 0.007 ms | 0.030 ms | 0.086 ms | 0.810 ms | 0.885 ms |
| Go back 40 steps and play them again | 0.714 ms | 1.44 ms | 4.72 ms | 8.88 ms | 64.6 ms | 153 ms |

Engine `3467712f`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory -c Release -- rollback --shapes all`
<!-- /measured -->

**What changes decides the cost, not how much there is.** Below, every entity plays 4 loops and moves on every step, and a share of the entities starts a timeline and stops another one on every step. That share decides how long a step, a jump back and a replay take. The components that move decide the memory.

<!-- measured: loops-rollback. Written by benchmarks/report/render.py, don't edit -->
|  | 10,000 x 4, 0.1% change | 10,000 x 4, 1% change | 100,000 x 4, 0.1% change | 100,000 x 4, 1% change |
| --- | ---: | ---: | ---: | ---: |
| One step without the buffer | 0.121 ms | 0.294 ms | 1.09 ms | 2.65 ms |
| One step with it | 0.141 ms | 0.251 ms | 1.12 ms | 3.67 ms |
| `Record` after each step | 0.073 ms | 0.214 ms | 0.724 ms | 2.20 ms |
| `Record`, the slowest of 100 | 0.208 ms | 0.458 ms | 1.76 ms | 6.25 ms |
| Stored for each step | 107 KB | 139 KB | 1.0 MB | 1.3 MB |
| The same per entity | 11.0 B | 14.2 B | 10.8 B | 14.0 B |
| Buffer that holds 1,000 steps | 105 MB | 136 MB | 1,036 MB | 1,342 MB |
| Go back 1 step | 0.073 ms | 0.138 ms | 0.512 ms | 1.86 ms |
| Go back 40 steps | 0.457 ms | 1.79 ms | 3.37 ms | 14.2 ms |
| Go back 1,000 steps | 1.20 ms | 1.62 ms | 18.8 ms | 19.8 ms |
| `Return` from 40 steps back | 0.155 ms | 0.985 ms | 1.42 ms | 4.72 ms |
| Go back 40 steps and play them again | 7.37 ms | 17.4 ms | 77.5 ms | 246 ms |

Engine `3467712f`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory/Loops -c Release -- rollback --shapes 10000x4,100000x4 --edits 1`
<!-- /measured -->

- Ten times more changes make a jump back and a replay two to four times slower. The memory grows by only a third, because most of it is the components that move on every entity.
- Going back 1,000 steps can be faster than going back 40. tl reads the log forward from the step you want and stops once every value is found, and a whole copy of a component ends that early. Near the present there may be no such copy yet.
- Now and then one `Record` takes several times longer, because it stores a whole copy of a component. Those copies are what keeps a long way back fast.
- `rewindTicks` sets how far back you can go. `maxBytes` sets a limit, and the oldest steps are dropped to stay under it.

### Against a full snapshot

A snapshot copies everything on every step: `PlaybackTable.Save` for tl's part, and a copy of each component. It is simple, and right for a save file. For rollback it takes several times more memory.

<!-- measured: snapshot. Written by benchmarks/report/render.py, don't edit -->
| Fight | 1,000 steps in the buffer | 1,000 snapshots | Snapshots take | `Record`, ms | Save a snapshot, ms | Back 40 and again, ms | The same from a snapshot, ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| duel, 2 | 674 KB | 1.3 MB | 2.0x | 0.004 | 0.003 | 0.714 | 0.618 |
| pack, 24 | 1.5 MB | 8.3 MB | 5.5x | 0.006 | 0.007 | 1.44 | 1.54 |
| arena, 120 | 5.8 MB | 41 MB | 7.2x | 0.016 | 0.027 | 4.72 | 4.82 |
| horde, 500 | 19 MB | 169 MB | 8.9x | 0.040 | 0.117 | 8.88 | 14.5 |
| raid, 2,000 | 85 MB | 1,172 MB | 13.8x | 0.275 | 0.475 | 64.6 | 59.4 |
| battle, 10,000 | 285 MB | 3,313 MB | 11.6x | 0.547 | 1.18 | 153 | 166 |

Engine `3467712f`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory -c Release -- rollback --shapes all`
<!-- /measured -->

In a tiny world the difference is small, because the buffer has a fixed part: 8 bytes per kept step for each component and each kind.

## Speed of looping timelines

This test is synthetic. Every entity plays loops of 30 to 60 ticks that never stop, with 16 tracks each, and nothing starts or ends. Every entity stays packed all the time. It shows how tl grows with the number of entities, and how fast it can be, not what a fight costs.

<!-- measured: loops. Written by benchmarks/report/render.py, don't edit -->
| Entities x timelines on each | One step, 1 core | Per entity | One step, 4 cores | Per entity |
| --- | ---: | ---: | ---: | ---: |
| 10,000 x 4 | 0.092 ms | 9.2 ns | 0.113 ms | 11.3 ns |
| 10,000 x 40 | 0.128 ms | 12.8 ns | 0.161 ms | 16.1 ns |
| 50,000 x 100 | 1.02 ms | 20.5 ns | 0.664 ms | 13.3 ns |
| 1,000,000 x 1 | 4.13 ms | 4.1 ns | 2.35 ms | 2.3 ns |
| 1,000,000 x 4 | 5.88 ms | 5.9 ns | 2.76 ms | 2.8 ns |

Engine `3467712f`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/KindShape -c Release -- --domain pure --rows 10000 --active 40 --runs 7 --workers 1`
<!-- /measured -->

At a million entities most of the time goes to reading and writing the game's own components. With 10,000 entities a step is so short that sharing it between cores makes it slower.

### What makes a step slower

The same loops with 8 timelines on each of 10,000 entities, with one thing added at a time.

<!-- measured: features. Written by benchmarks/report/render.py, don't edit -->
| What happens | To how many | One step, ms | Per entity, ns | Against loops only |
| --- | ---: | ---: | ---: | ---: |
| Loops only | all | 0.082 | 8 | 1.0x |
| Timelines that end, started again by the game | all | 1.15 | 115 | 14.1x |
| Timelines that run into a next one | all | 1.09 | 109 | 13.3x |
| Timelines that hold their last tick for 30 steps | all | 1.13 | 113 | 13.8x |
| Timelines on a channel, replaced every 64 steps | all | 1.67 | 167 | 20.4x |
| An instance key on each playback, started again every 64 steps | all | 4.55 | 455 | 55.6x |
| Playbacks stopped and replaced on every step | 1% | 2.41 | 241 | 29.5x |
| Playbacks that pause 16 of every 64 steps | 10% | 0.235 | 23 | 2.9x |
| Playbacks that seek every 64 steps | 10% | 0.162 | 16 | 2.0x |
| Playbacks that run backward | 10% | 0.185 | 18 | 2.3x |
| Playbacks at 0.5x | 10% | 1.35 | 135 | 16.5x |
| Playbacks at 2x | 10% | 2.23 | 223 | 27.2x |
| The whole world runs backward 16 of every 64 steps | all | 0.104 | 10 | 1.3x |
| Timelines with clip start and end events | 10% | 0.204 | 20 | 2.5x |
| Timelines with an event on every tick of a clip | 10% | 0.736 | 74 | 9.0x |
| Timelines with markers | 10% | 0.157 | 16 | 1.9x |
| Entities that get a pulse from the game on every step | 1% | 0.092 | 9 | 1.1x |
| Entities with a clip value of their own | 1% | 0.426 | 43 | 5.2x |
| Every clip reads the entity's own components | all | 17.4 | 1,735 | 212.1x |
| One more kind that adds up | all | 0.149 | 15 | 1.8x |
| One more kind that applies every pulse by itself | all | 0.226 | 23 | 2.8x |
| One more kind with its own `Combine` | all | 0.798 | 80 | 9.8x |
| The library is replaced every 64 steps | all | 1.64 | 164 | 20.0x |
| 1% of all of these together | all | 1.02 | 102 | 12.5x |

Engine `3467712f`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/KindFeatures -c Release -- --quick --solo --time 1 --rounds 5 --shapes 10000x8 --features all`
<!-- /measured -->

A clip that reads the entity's own components costs by far the most. Its value is different for each entity, so it can't come from a shared table, and tl calls your code for every live clip of every entity. Give such a clip its value through `Apply` where you can: the clip says how much, and `Apply` multiplies it with the entity's own stat.

Three habits make tl slower whatever you play:

- Reading `players.View` on every step. It writes every packed entity back into its slots. `Find` only does so for one entity.
- Calling `Save` on every step. It does the same, and then copies everything. Use the rewind buffer.
- Loading a library in the middle of play. The first steps after it build the shared tables.

## Timelines without kinds

A `PlaybackTable` without a `KindStore` only moves timelines and reports events. It is not packed. With lazy ticks, the third argument of its constructor, it steps a timeline only when something happens on it. 10,000 entities play 40 loops each, on one core.

<!-- measured: lazy. Written by benchmarks/report/render.py, don't edit -->

Being measured.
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

Being measured.
<!-- /measured -->

The last two rows say when the table stops paying: from that share of the entities on, reading them on every tick takes as long as a whole tick of a `PlaybackTable`, which has every value ready.

## Measure it yourself

```sh
python3 benchmarks/report/measure.py --machine "my PC"
python3 benchmarks/report/render.py
```

The first command measures every .NET table on this page, one after the other, in about half an hour. It starts each test several times in turn and keeps the middle result, because a machine can be slow for a minute. It refuses to run when the engine has changes without a commit. `--only fight-bytes,fight-rollback` picks tables. The second writes them into this page and the README. [Benchmarks](../benchmarks/README.md) lists the tools behind it.

- Close other programs. A shared machine gives times up to twice as long from one run to the next.
- Compare two versions of tl only when both run on the same machine at the same time. `benchmarks/KindDuel/duel.py` does that.
- The memory tool runs on Linux only, because it asks the C library how large each block is.
