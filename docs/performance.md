# Performance and memory

What tl costs in time and memory, how it stores a timeline that plays, and what going back in time takes. [Go back in time](rewind.md) explains how to use the rewind buffer. This page only says what it costs.

Every table names its engine commit, machine and command. A script writes the tables from the measured files in `benchmarks/report/results`, so no number is typed by hand. The two .NET tables with 4 cores and the ones about [one more track](#what-one-more-track-costs) come from `60f8fdd8`, the engine of 5.0.0. The other .NET tables come from `caeed11d`, which differs from it only in how worker threads are woken, and one thread wakes none.

## In short

One step of a fight in .NET on one core. Attacks, combos from input windows, hits, hit stop, life steal and other buffs, damage over time, animation, root motion, impulses, footsteps, sounds and cooldowns all run on timelines. The time is everything tl does in the step: taking the requests of the game, moving the timelines, and running every kind and event. *At 60 steps a second* plays one step and then sleeps until the next frame, as a game does, so tl's data has left the caches by then. The other times on this page are from steps played back to back.

<!-- measured: in-short. Written by benchmarks/report/render.py, don't edit -->
| Fight | Fighters | Timelines on each | tl in one step | The same at 60 steps a second | tl's memory for them | Remember one step | Memory to go back 1,000 steps | Go back 40 steps and play them again |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `duel`: one against one | 2 | 8.5 | 0.002 ms | 0.039 ms | 12 KB | 0.004 ms | 674 KB | 0.649 ms |
| `pack`: a hero against a pack | 24 | 2.1 | 0.007 ms | 0.063 ms | 22 KB | 0.007 ms | 1.5 MB | 1.08 ms |
| `arena`: five brawls of heroes and minions | 120 | 2.6 | 0.043 ms | 0.162 ms | 47 KB | 0.015 ms | 5.8 MB | 4.29 ms |
| `horde`: ten hordes with two heroes each | 500 | 3.3 | 0.167 ms | 0.369 ms | 192 KB | 0.035 ms | 19 MB | 8.69 ms |
| `raid`: ten against ten with many buffs, a hundred times | 2,000 | 13.4 | 1.18 ms | 1.65 ms | 4.1 MB | 0.202 ms | 82 MB | 64.7 ms |
| `battle`: five against five, a thousand times | 10,000 | 3.6 | 3.37 ms | 3.30 ms | 2.9 MB | 0.664 ms | 287 MB | 145 ms |

Engine `60f8fdd8`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Fight -c Release -- measure --steps 600 --runs 1`, the middle of 5 runs

Engine `caeed11d`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Fight -c Release -- measure --steps 600 --runs 1 --pace 60`, the middle of 3 runs; `dotnet run --project benchmarks/Memory -c Release -- bytes --shapes all`

Engine `caeed11d`, Tl.Rewind `caeed11d`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory -c Release -- rollback --shapes all`, the middle of 5 runs
<!-- /measured -->

At 60 steps a second there are 16.7 ms for the whole game in a step, and 1,000 steps are 17 seconds of game. MB means 1,048,576 bytes. The memory leaves out the tables that every fighter shares. They are made once per library: [see below](#what-the-library-takes-once).

The same fight [in Unity on a PC and a phone](#the-fight-in-unity-on-a-pc-and-a-phone) is below.

- **Playing on is cheap, changing is not.** A timeline that only moves to its next tick costs almost nothing. A start, a stop, an end or another speed costs far more, and a fight is full of them. That is why a fight costs more per entity than the [looping test](#speed-of-looping-timelines), which is close to the best case.
- **Memory follows what is going on more than the number of fighters.** In the small fights, the lists of requests, events and pulses are the largest part. In the horde and the battle, those lists and the values waiting for a system are more than half. In the raid, with about 13 timelines on each fighter, values worked out ahead are three quarters.
- **Going back is cheap, and playing again is what takes time.** Going back 40 steps and playing them again costs about as much as 40 normal steps with `Record`, and more in a tiny fight.

## Speed of a fight

`benchmarks/Fight` plays whole fights with a library of eight classes. Fighters choose attacks, chain them inside input windows, hit each other, freeze in hit stop, bleed, heal, dodge, die and come back. One attack timeline holds its animation layers, root motion, the ticks on which the blade is active, input windows, a stamina cost, swing sounds and super armor. [Its README](../benchmarks/Fight/README.md) lists all of it. Sampling animation curves and simulating physics are the engine's work and are not in here. No clip in this fight reads the fighter's own components: [that costs much more](#what-makes-a-step-slower).

<!-- measured: fight. Written by benchmarks/report/render.py, don't edit -->
| Fight | Fighters | tl in one step, ms | The slowest of 100, ms | Per fighter, ns | Per playing timeline, ns | On 4 cores, ms | With nothing packed, ms | The game's own code, ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `duel`: one against one | 2 | 0.002 | 0.006 | 1,025 | 120 |  | 0.002 | 0.000 |
| `pack`: a hero against a pack | 24 | 0.007 | 0.024 | 276 | 130 |  | 0.006 | 0.001 |
| `arena`: five brawls of heroes and minions | 120 | 0.043 | 0.102 | 362 | 142 | 0.039 | 0.054 | 0.005 |
| `horde`: ten hordes with two heroes each | 500 | 0.167 | 0.306 | 333 | 101 | 0.226 | 0.323 | 0.020 |
| `raid`: ten against ten with many buffs, a hundred times | 2,000 | 1.18 | 1.55 | 592 | 44 | 0.917 | 2.59 | 0.068 |
| `battle`: five against five, a thousand times | 10,000 | 3.37 | 3.89 | 337 | 93 | 1.87 | 7.46 | 0.365 |

Engine `60f8fdd8`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Fight -c Release -- measure --steps 600 --runs 1`, the middle of 5 runs
<!-- /measured -->

- **More cores only help large fights.** On 4 cores the battle takes a little over half the time, and the raid as long as on one core or somewhat less. The horde takes longer than on one core, because sharing a short step costs more than it saves.
- **Packed** entities are the ones tl can step in a short form, [explained below](#how-a-playing-timeline-is-stored). *With nothing packed* steps every timeline one at a time. Below 64 playing entities nothing is packed, so `duel` and `pack` take the same time either way. From the arena on, packing makes a step faster: by about a quarter in the arena, and about twice in the larger fights.
- **The game's own code** is this fight's decisions, hit tests and movement. It is not in the other columns.

The table above plays the steps back to back, which is kinder than a game is. In a game the rest of the frame runs between two steps, or the processor sleeps, and tl's data has to come back into the caches. The same fights again, in both ways:

<!-- measured: fight-paced. Written by benchmarks/report/render.py, don't edit -->
| Fight | Back to back, ms | With cold caches, ms | At 60 steps a second, ms | The slowest of 100 at that pace, ms | At that pace with nothing packed, ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| duel, 2 | 0.002 | 0.019 | 0.039 | 0.088 | 0.039 |
| pack, 24 | 0.007 | 0.031 | 0.063 | 0.129 | 0.064 |
| arena, 120 | 0.043 | 0.084 | 0.162 | 0.290 | 0.185 |
| horde, 500 | 0.167 | 0.225 | 0.369 | 0.588 | 0.566 |
| raid, 2,000 | 1.18 | 1.43 | 1.65 | 2.36 | 3.14 |
| battle, 10,000 | 3.37 | 2.57 | 3.30 | 4.90 | 7.73 |

Engine `60f8fdd8`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Fight -c Release -- measure --steps 600 --runs 1`, the middle of 5 runs

Engine `caeed11d`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Fight -c Release -- measure --steps 600 --runs 1 --pace 60`, the middle of 3 runs
<!-- /measured -->

- **With cold caches** reads 16 MB of other memory between two steps, as the rest of a busy frame would.
- **At 60 steps a second** plays one step and sleeps until the next frame is due, as a game with little else to do. This is the figure to plan with. For a small fight it is several times the time back to back, and still a small part of a frame. For ten thousand fighters the difference is small, because their data doesn't fit in the fast caches anyway. It is smaller than what this shared machine varies by: the battle back to back measured from about 2 to 4 ms from run to run.

What costs the time, in the horde and in the battle:

<!-- measured: fight-parts. Written by benchmarks/report/render.py, don't edit -->
|  | horde, 500, ms | Packed | battle, 10,000, ms | Packed |
| --- | ---: | ---: | ---: | ---: |
| The whole fight | 0.118 | 89% | 2.45 | 83% |
| Without hit stop | 0.113 | 90% | 1.64 | 92% |
| Without fighters at another speed | 0.104 | 90% | 1.93 | 85% |
| Without both, and without hits | 0.069 | 97% | 1.08 | 99% |
| The whole fight, with kinds that don't use `Idle` or events | 0.087 | 95% | 1.26 | 94% |

Engine `caeed11d`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Fight -c Release -- measure --shapes horde,battle --steps 600 --runs 1`, the middle of 9 runs
<!-- /measured -->

*Packed* is the share of the fighters that tl could step in the short form. A fighter leaves it for a step when it starts or stops something or plays at another speed. While it is frozen in hit stop it stays out as long as one of its kinds has an `Idle`. The last row is the same fight written without `Idle` and without events: the game clears those columns itself before the step. If a kind only needs `Idle` to go back to zero, that is the faster way to write it. The other rows of the table come from the same command with `--without`, and the last one from `benchmarks/Fight/Fused`. In the horde most differences are close to what this shared machine varies by, so read the battle.

### What one more track costs

An attack holds several tracks. This is what happens to a step when every timeline that has a track of one kind gets a second one. The copy runs the same code, but it moves by nothing, pays nothing, or says what the first one says, so the fighters do exactly the same. Only a second sound, footstep or animation is also heard or asked for twice. Both libraries take turns in one process. These two tables are from a desktop PC, which is faster than the cloud machine of the tables above, so don't compare the two. *Noise* means that the difference is no larger than what the fight differs from itself, or that not all runs agree on its direction.

<!-- measured: fight-tracks. Written by benchmarks/report/render.py, don't edit -->
| One more track of | Such tracks playing on a fighter, battle | arena, ns per fighter | horde, ns per fighter | battle, ns per fighter | One such track that plays, battle, ns | Library file, KB | Shared tables, KB | Per fighter, battle, bytes |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Animation: asks for a clip when it starts and when it ends | 1.9 | +5.0 | +5.3 | +2.4 | +1.3 | +64.1 | +304 | +72 |
| Root motion: a curve that adds up on every tick | 0.7 | noise | noise | noise |  | +36.2 | +803 | 0 |
| Impulse: one push when it starts | 0.6 | noise | noise | noise |  | +6.8 | +19 | +9 |
| Blow: the strike that counts on every tick | 0.3 | noise | noise | noise |  | +16.5 | +56 | 0 |
| Input window: an event on every tick | 0.2 | noise | noise | +0.6 | +2.8 | +5.9 | +19 | 0 |
| Guard: flags on every tick | 1.8 | noise | noise | noise |  | +72.5 | +511 | 0 |
| Damage over time: a number on some ticks | 0.5 | noise | noise | noise |  | +1.6 | +52 | 0 |
| Buff: a change when it starts and when it ends | 0.2 | noise | noise | noise |  | +9.2 | +44 | +3 |
| Cost: one payment when it starts | 0.6 | noise | noise | noise |  | +9.4 | +28 | +4 |
| Sound: one event when it starts | 2.0 | noise | noise | noise |  | +22.3 | +74 | +24 |
| Glow: a curve that adds up on every tick | 2.3 | +9.6 | +7.4 | +13.9 | +6.1 | +46.5 | +974 | 0 |
| Footstep: a marker | 0.1 | noise | noise | noise |  | +0.8 | +2 | 0 |

| Leaving out | Such tracks playing on a fighter, battle | arena, ns per fighter | horde, ns per fighter | battle, ns per fighter | One such track that plays, battle, ns | Library file, KB | Shared tables, KB | Per fighter, battle, bytes |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Animation: asks for a clip when it starts and when it ends | 1.9 | -23.0 | -25.3 | -12.8 | -6.9 | -90.0 | -702 | -65 |
| Sound: one event when it starts | 2.0 | -3.0 | -2.9 | -3.6 | -1.8 | -78.2 | -274 | 0 |
| Glow: a curve that adds up on every tick | 2.3 | +56.5 | +62.3 | +34.0 | +14.8 | -98.8 | -658 | -8 |
| Footstep: a marker | 0.1 | -1.6 | noise | -1.0 | -7.6 | -1.0 | -237 | -5 |

One step of the whole fight, per fighter: arena 163 ns, noise 1.6 ns; horde 149 ns, noise 0.7 ns; battle 135 ns, noise 0.6 ns.

Engine `60f8fdd8`, Desktop PC, AMD Ryzen 5 8500G, Omarchy, .NET 10.0.15, 2026-12-25: `dotnet run --project benchmarks/Fight -c Release -- tracks --shapes arena,horde,battle --steps 600 --runs 3`, the middle of 7 runs
<!-- /measured -->

- **Most tracks cost next to nothing in time.** What a timeline adds on each tick is worked out once per library, and all fighters read the same tables. A second track of the same kind changes the numbers in the tables, not how often they are read. A track that acts once, such as a cost or an impulse, only counts in that step. Read anything below 1 ns as *at most 1 ns*, because the runs differ from each other by that much.
- **The first track of a kind costs more than the second.** Leaving out all sounds saves about 3 ns per fighter, and what a second sound adds is within the noise.
- **Animation and glow are the two that cost time.** An animation track sends the game a request when its clip starts and when it ends, and each one is handled by itself. Glow is a curve, as root motion is, but a second glow costs 7 to 14 ns and a second root motion stays within the noise. Why is not worked out yet.
- **Leaving out glow makes this fight slower.** That is a fault in how kinds share a lookup, not a gain from glow. The + in its row is time lost, not the price of a glow track. It is [reported with a fix](https://github.com/IAFahim/tl/pull/785#issuecomment-8041902752), and in a trial with that fix the fight without glow was the faster one.
- **The shared tables grow with every track that has a value on every tick**, once per library and not per fighter.
- Only four kinds can be left out, because no fighter looks at what they do. Without its blows or its guard, this would be another fight.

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

**A position for each playing timeline: 2 bytes.** Entities are handled in groups of 64, and a group holds as many positions for each entity as its busiest one needs. When tl can write everything an entity plays in a short form, the entity is *packed*: each timeline becomes 2 bytes (4 in a library with more than 65,536 ticks in all) that say where in the shared tables it stands against a clock that all entities share. A step only moves that clock. Nothing is written for the entity, and its 8-byte slots are brought up to date when somebody reads them. Two more bytes per entity say on which step something other than "one tick further" happens. Packing costs a little in every step, so tl does it only where it pays: when 64 of a table's entities play, and then in each group of 64 where 16 play.

**Values worked out ahead.** A group with 12 or more timelines on each entity adds up the values of the next 32 steps in one go and keeps them. That makes many timelines on one entity nearly free, and it costs memory: 64 bytes per entity for a few whole numbers that share one 16-bit word, and 128 bytes for each fraction that can't. With the four kinds of the loops that is 256 bytes, and with the ten kinds of the fight about 1,600.

**A part for each kind: under a byte while nothing waits on it.** A kind is a rule such as "add up the damage". Every entity pays for every kind in the store, whether it uses it or not, but only five bits each. A kind that only some entities reach takes 4 more bytes for each of those. A `KindStore` made without a list of kinds holds every kind of your program.

**Values waiting for a system.** What tl can't read from its tables, such as a pulse your game sent or one fired by an entity that isn't packed, waits until the system runs. A group of 64 entities takes memory when one of them gets its first value, only as much as is waiting. When nothing has waited there for 64 steps, the memory moves to another group, and what no group needs goes back to the system within 320 steps.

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
| Values waiting for a system | 122 | 103 | 96 | 0 | 0 | 0 | 0 | 0 |
| Other fixed parts | 22 | 21 | 21 | 17 | 17 | 17 | 17 | 17 |
| Requests, events and pulses on their way | 109 | 109 | 77 | 0 | 0 | 0 | 0 | 0 |
| **All of tl, per entity** | **393** | **2,145** | **302** | **62** | **679** | **1,278** | **31** | **61** |
| The game's own components, not tl's | 222 | 222 | 222 | 16 | 16 | 16 | 16 | 16 |

Engine `caeed11d`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory -c Release -- bytes --shapes all`; `dotnet run --project benchmarks/Memory/Loops -c Release -- bytes --shapes all`
<!-- /measured -->

The tool adds up every block that tl holds and compares the sum with what the system says was allocated. They differ by less than 0.5% in every column.

To guess the memory of your own game in bytes per entity, add these up:

- 8 for each slot, used or not
- 2 for the entity, and 2 for each timeline of the busiest entity in its group of 64
- under 1 for each kind, and 4 more for a kind that only some entities reach
- whatever waits for a system, about 20 bytes for each value of 4 bytes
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

Engine `caeed11d`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory -c Release -- bytes --shapes all`; `dotnet run --project benchmarks/Memory/Loops -c Release -- bytes --shapes all`
<!-- /measured -->

The size follows the number of timelines, their length and the number of kinds, not the number of entities. Earlier pages divided these tables by the number of entities and called the result bytes per entity. That made 10,000 entities with 40 timelines each look like 3,751 bytes per entity, which was mostly the shared tables.

## What going back in time costs

After each step, `RewindBuffer.Record` compares the game with how it was one step before and stores the old value of what changed. A timeline that only plays on stores nothing, because its place follows from the clock. A component is compared in pieces of 4 bytes, and a piece that didn't change stores nothing either. The buffer also holds one copy of the present to compare with. [Go back in time](rewind.md) describes all of it.

The fights keep all 11 components of the game, 222 bytes per fighter. The buffer holds the last 1,000 steps. A step here includes the game's own code.

<!-- measured: fight-rollback. Written by benchmarks/report/render.py, don't edit -->
|  | duel, 2 | pack, 24 | arena, 120 | horde, 500 | raid, 2,000 | battle, 10,000 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| One step without the buffer | 0.006 ms | 0.017 ms | 0.093 ms | 0.217 ms | 1.23 ms | 3.62 ms |
| One step with it | 0.006 ms | 0.018 ms | 0.094 ms | 0.238 ms | 1.21 ms | 3.58 ms |
| `Record` after each step | 0.004 ms | 0.007 ms | 0.015 ms | 0.035 ms | 0.202 ms | 0.664 ms |
| `Record`, the slowest of 100 | 0.019 ms | 0.031 ms | 0.059 ms | 0.118 ms | 0.420 ms | 1.31 ms |
| Stored for each step | 0.4 KB | 1.2 KB | 5.6 KB | 19 KB | 83 KB | 291 KB |
| The same per entity | 202.8 B | 52.9 B | 47.6 B | 39.4 B | 42.2 B | 29.8 B |
| Buffer that holds 1,000 steps | 674 KB | 1.5 MB | 5.8 MB | 19 MB | 82 MB | 287 MB |
| Go back 1 step from the present | 0.006 ms | 0.009 ms | 0.015 ms | 0.019 ms | 0.178 ms | 0.608 ms |
| Each of 100 steps back in a row | 0.003 ms | 0.006 ms | 0.010 ms | 0.026 ms | 0.150 ms | 0.647 ms |
| Go back 40 steps | 0.012 ms | 0.021 ms | 0.045 ms | 0.176 ms | 1.33 ms | 3.42 ms |
| Go back 1,000 steps | 0.017 ms | 0.031 ms | 0.065 ms | 0.173 ms | 1.15 ms | 4.01 ms |
| `Return` from 40 steps back | 0.003 ms | 0.005 ms | 0.017 ms | 0.048 ms | 0.489 ms | 1.00 ms |
| Go back 40 steps and play them again | 0.649 ms | 1.08 ms | 4.29 ms | 8.69 ms | 64.7 ms | 145 ms |

Engine `caeed11d`, Tl.Rewind `caeed11d`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory -c Release -- rollback --shapes all`, the middle of 5 runs
<!-- /measured -->

**What changes decides the cost, not how much there is.** Below, every entity plays 4 loops and moves on every step, and a share of the entities starts a timeline and stops another one on every step. That share decides how long a step, a jump back and a replay take. The components that move decide the memory.

<!-- measured: loops-rollback. Written by benchmarks/report/render.py, don't edit -->
|  | 10,000 x 4, 0.1% change | 10,000 x 4, 1% change | 100,000 x 4, 0.1% change | 100,000 x 4, 1% change |
| --- | ---: | ---: | ---: | ---: |
| One step without the buffer | 0.175 ms | 0.231 ms | 1.48 ms | 2.96 ms |
| One step with it | 0.203 ms | 0.283 ms | 1.45 ms | 3.14 ms |
| `Record` after each step | 0.084 ms | 0.147 ms | 0.771 ms | 2.36 ms |
| `Record`, the slowest of 100 | 0.246 ms | 0.473 ms | 1.85 ms | 6.09 ms |
| Stored for each step | 107 KB | 139 KB | 1.0 MB | 1.3 MB |
| The same per entity | 11.0 B | 14.2 B | 10.8 B | 14.0 B |
| Buffer that holds 1,000 steps | 105 MB | 136 MB | 1,036 MB | 1,342 MB |
| Go back 1 step from the present | 0.051 ms | 0.075 ms | 0.512 ms | 1.49 ms |
| Each of 100 steps back in a row | 0.057 ms | 0.202 ms | 0.859 ms | 2.73 ms |
| Go back 40 steps | 0.346 ms | 1.30 ms | 2.67 ms | 17.3 ms |
| Go back 1,000 steps | 1.80 ms | 1.76 ms | 20.6 ms | 30.5 ms |
| `Return` from 40 steps back | 0.111 ms | 0.503 ms | 0.898 ms | 6.89 ms |
| Go back 40 steps and play them again | 9.56 ms | 16.4 ms | 80.6 ms | 330 ms |

Engine `caeed11d`, Tl.Rewind `caeed11d`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory/Loops -c Release -- rollback --shapes 10000x4,100000x4 --edits 1`, the middle of 3 runs
<!-- /measured -->

- Ten times more changes make going back 40 steps four to six times slower, and going back and playing again two to four times slower. The memory grows by only a third, because most of it is the components that move on every entity.
- In a fight, going back 1,000 steps takes less than twice as long as going back 40, and sometimes less time. tl reads the log forward from the step you want and stops once every value is found, and a whole copy of a component ends that early.
- Stepping back again and again, as a replay viewer does, undoes only what changed between the step you see and the one before it. From the second step in a row on, the buffer keeps one more copy of each component for that, if `maxBytes` leaves room.
- Now and then one `Record` takes several times longer, because it stores a whole copy of a component. Those copies are what keeps a long way back fast.
- `rewindTicks` sets how far back you can go. `maxBytes` sets a limit, and the oldest steps are dropped to stay under it.

### Against a full snapshot

A snapshot copies everything on every step: `PlaybackTable.Save` for tl's part, and a copy of each component. It is simple, and right for a save file. For rollback it takes several times more memory.

<!-- measured: snapshot. Written by benchmarks/report/render.py, don't edit -->
| Fight | 1,000 steps in the buffer | 1,000 snapshots | Snapshots take | `Record`, ms | Save a snapshot, ms | Back 40 and again, ms | The same from a snapshot, ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| duel, 2 | 674 KB | 1.0 MB | 1.6x | 0.004 | 0.002 | 0.649 | 0.496 |
| pack, 24 | 1.5 MB | 7.7 MB | 5.1x | 0.007 | 0.003 | 1.08 | 0.801 |
| arena, 120 | 5.8 MB | 37 MB | 6.4x | 0.015 | 0.012 | 4.29 | 3.56 |
| horde, 500 | 19 MB | 161 MB | 8.4x | 0.035 | 0.061 | 8.69 | 9.73 |
| raid, 2,000 | 82 MB | 975 MB | 12.0x | 0.202 | 0.357 | 64.7 | 59.6 |
| battle, 10,000 | 287 MB | 2,948 MB | 10.3x | 0.664 | 0.969 | 145 | 159 |

Engine `caeed11d`, Tl.Rewind `caeed11d`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Memory -c Release -- rollback --shapes all`, the middle of 5 runs
<!-- /measured -->

In a tiny world the difference is small, because the buffer has a fixed part: 8 bytes per kept step for each component and each kind.

## Speed of looping timelines

This test is synthetic. Every entity plays loops of 30 to 60 ticks that never stop, with 16 tracks each, and nothing starts or ends. Every entity stays packed all the time. It shows how tl grows with the number of entities, and how fast it can be, not what a fight costs.

<!-- measured: loops. Written by benchmarks/report/render.py, don't edit -->
| Entities x timelines on each | One step, 1 core | Per entity | One step, 4 cores | Per entity |
| --- | ---: | ---: | ---: | ---: |
| 10,000 x 4 | 0.089 ms | 8.9 ns | 0.273 ms | 27.3 ns |
| 10,000 x 40 | 0.148 ms | 14.8 ns | 0.260 ms | 26.0 ns |
| 50,000 x 100 | 1.00 ms | 20.0 ns | 0.608 ms | 12.2 ns |
| 1,000,000 x 1 | 3.97 ms | 4.0 ns | 1.84 ms | 1.8 ns |
| 1,000,000 x 4 | 5.78 ms | 5.8 ns | 2.67 ms | 2.7 ns |

Engine `60f8fdd8`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/KindShape -c Release -- --domain pure --rows 10000 --active 40 --runs 3 --workers 1`, the middle of 5 runs
<!-- /measured -->

At a million entities most of the time goes to reading and writing the game's own components. With 10,000 entities a step is so short that sharing it between cores makes it slower.

### What makes a step slower

The same loops with 8 timelines on each of 10,000 entities, with one thing added at a time.

<!-- measured: features. Written by benchmarks/report/render.py, don't edit -->
| What happens | To how many | One step, ms | Per entity, ns | Against loops only |
| --- | ---: | ---: | ---: | ---: |
| Loops only | all | 0.153 | 15 | 1.0x |
| Timelines that end, started again by the game | all | 1.11 | 111 | 7.2x |
| Timelines that run into a next one | all | 1.11 | 111 | 7.2x |
| Timelines that hold their last tick for 30 steps | all | 1.97 | 197 | 12.9x |
| Timelines on a channel, replaced every 64 steps | all | 1.27 | 127 | 8.3x |
| An instance key on each playback, started again every 64 steps | all | 3.63 | 363 | 23.7x |
| Playbacks stopped and replaced on every step | 1% | 1.65 | 165 | 10.8x |
| Playbacks that pause 16 of every 64 steps | 10% | 0.157 | 16 | 1.0x |
| Playbacks that seek every 64 steps | 10% | 0.280 | 28 | 1.8x |
| Playbacks that run backward | 10% | 0.167 | 17 | 1.1x |
| Playbacks at 0.5x | 10% | 1.45 | 145 | 9.4x |
| Playbacks at 2x | 10% | 2.09 | 209 | 13.6x |
| The whole world runs backward 16 of every 64 steps | all | 0.154 | 15 | 1.0x |
| Timelines with clip start and end events | 10% | 0.325 | 32 | 2.1x |
| Timelines with an event on every tick of a clip | 10% | 0.949 | 95 | 6.2x |
| Timelines with markers | 10% | 0.207 | 21 | 1.4x |
| Entities that get a pulse from the game on every step | 1% | 0.144 | 14 | 0.9x |
| Entities with a clip value of their own | 1% | 0.356 | 36 | 2.3x |
| Every clip reads the entity's own components | all | 15.8 | 1,577 | 102.9x |
| One more kind that adds up | all | 0.152 | 15 | 1.0x |
| One more kind that applies every pulse by itself | all | 0.213 | 21 | 1.4x |
| One more kind with its own `Combine` | all | 0.715 | 71 | 4.7x |
| The library is replaced every 64 steps | all | 2.30 | 230 | 15.0x |
| 1% of all of these together | all | 1.01 | 101 | 6.6x |

Engine `caeed11d`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/KindFeatures -c Release -- --quick --solo --time 1 --rounds 3 --shapes 10000x8 --features all`, the middle of 3 runs
<!-- /measured -->

The loops-only step is so short that it varies by half from run to run on this machine, from 0.08 to 0.16 ms, so read the last column as rough.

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
| 4 ticks | 1.76 | 1.89 |
| 120 ticks | 1.72 | 0.233 |
| 600 ticks | 1.12 | 0.035 |
| 3,000 ticks | 1.33 | 0.006 |

Engine `caeed11d`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project benchmarks/Glide -c Release -- 120.tlib 10000 40 4 255 8192 256 4 auto`, the middle of 3 runs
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

That table is from before the buffer stored only the 4 bytes that changed. In the [fight](#speed-of-a-fight), with `automatic` and 1,000 steps kept, it now takes less than half the memory, and a rollback takes no longer:

| Fight | Fighters | Memory before | Memory now | Workers | Back 40 and play again before, ms | Now, ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `horde` | 500 | 57.5 MB | 22.5 MB | 0 | 14.6 | 14.5 |
| | | | | 3 | 8.66 | 8.51 |
| `raid` | 2,000 | 276 MB | 109 MB | 0 | 79.7 | 79.7 |
| | | | | 3 | 32.8 | 31.9 |
| `battle` | 10,000 | 1,123 MB | 425 MB | 0 | 328 | 314 |
| | | | | 3 | 120 | 120 |

Unity 7000.0.0b2 with Burst, IL2CPP player, Linux, 4 cores, 2026-12-31, the middle of three starts, tl `2fc27bd4` before and `ff350825` now. The jump back alone takes 22 to 49% longer than before, at most 1.2 ms more in the `battle`, and recording a step takes 7 to 12% less.

### The fight in Unity, on a PC and a phone

The same fight as [in .NET](#speed-of-a-fight), in a Unity player that first checks its state against .NET. `automatic` is what a library does by default. `fused` is for a game that writes its own systems, and its fight has no `Idle` and no events. Workers are job workers beside the main thread, so *no workers* is one core. A cell is the middle time of one step in ms, and in brackets the slowest of 100. The PC player was built with tl `ac7b62e6`, one change before the engine of the .NET tables. That change renames the count of an entity's slots to `SlotCountOf`, and `CountOf` now counts what plays. The phone player was built with tl `68d47e1e`, which is newer.

#### On a PC

At 60 steps a second, which is what a game sees:

<!-- measured: unity-pc-paced. Written by benchmarks/report/render.py, don't edit -->
| Fight | Fighters | `automatic`, no workers | `automatic`, 11 workers | `fused`, no workers | `fused`, 11 workers | `fused`, nothing packed, no workers | `fused`, nothing packed, 11 workers |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| duel | 2 | 0.039 (0.068) | 0.081 (0.310) | 0.049 (0.114) | 0.091 (0.177) | 0.048 (0.080) | 0.093 (0.209) |
| pack | 24 | 0.066 (0.116) | 0.103 (0.185) | 0.063 (0.111) | 0.106 (0.228) | 0.056 (0.106) | 0.095 (0.189) |
| horde | 500 | 0.449 (0.635) | 0.204 (0.317) | 0.283 (0.395) | 0.215 (0.369) | 0.277 (0.387) | 0.195 (0.377) |
| battle | 10,000 | 6.30 (7.59) | 1.25 (1.62) | 2.82 (3.78) | 0.711 (0.980) | 2.96 (4.42) | 0.711 (1.01) |

Engine `ac7b62e6`, AMD Ryzen 5 8500G, 6 cores and 12 threads, Windows 11, tl.unity `5ab2d6ff`, Unity 7000.0.0b2 with the CoreCLR player and Burst, 2026-12-24: `eng/fight` of tl.unity at `2b40d09d`, the middle of three stretches of 10 seconds
<!-- /measured -->

The same PC with the steps played back to back, which is kinder than a game is:

<!-- measured: unity-pc. Written by benchmarks/report/render.py, don't edit -->
| Fight | Fighters | `automatic`, no workers | `automatic`, 11 workers | `fused`, no workers | `fused`, 11 workers | `fused`, nothing packed, no workers | `fused`, nothing packed, 11 workers |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| duel | 2 | 0.008 (0.011) | 0.029 (0.045) | 0.010 (0.015) | 0.040 (0.049) | 0.010 (0.014) | 0.039 (0.050) |
| pack | 24 | 0.012 (0.018) | 0.040 (0.052) | 0.012 (0.018) | 0.044 (0.063) | 0.012 (0.017) | 0.041 (0.054) |
| arena | 120 | 0.042 (0.053) | 0.058 (0.080) | 0.039 (0.048) | 0.077 (0.095) | 0.028 (0.034) | 0.065 (0.078) |
| horde | 500 | 0.186 (0.213) | 0.094 (0.122) | 0.106 (0.128) | 0.111 (0.133) | 0.091 (0.109) | 0.089 (0.107) |
| raid | 2,000 | 1.25 (1.33) | 0.287 (0.339) | 0.570 (0.649) | 0.186 (0.219) | 0.611 (0.666) | 0.192 (0.229) |
| battle | 10,000 | 5.60 (6.42) | 0.950 (1.14) | 1.99 (2.39) | 0.491 (0.613) | 2.16 (2.48) | 0.477 (0.579) |

Engine `ac7b62e6`, AMD Ryzen 5 8500G, 6 cores and 12 threads, Windows 11, tl.unity `5ab2d6ff`, Unity 7000.0.0b2 with the CoreCLR player and Burst, 2026-12-24: `eng/fight` of tl.unity at `2b40d09d`, 5 runs of 1,200 steps
<!-- /measured -->

- **Small fights are faster without workers.** At 60 steps a second, 2 and 24 fighters take about half to two thirds of the time with no workers that they take with 11.
- **Large fights are faster with them.** At 500 fighters 11 workers take from under half to about three quarters of the time of none, and at 10,000 about a quarter or less. Back to back they start to pay later: up to 120 fighters they are slower than none, and at 500 they only make `automatic` clearly faster.
- **At 60 steps a second a step takes longer than back to back.** With no workers, about five times as long for 2 and 24 fighters, two and a half to three times for 500, and up to 1.4 times for 10,000. Plan with the first table.
- **Packing paid little in this fight.** On one core it made the raid and the battle less than a tenth faster, and the arena and the horde slower.
- **No managed memory** was allocated on the main thread during the steps that were played back to back, in any cell.

#### Against .NET on the same PC

One core each, the same rules and the same library. .NET is `benchmarks/Fight` with one thread, Unity has no workers.

<!-- measured: unity-pc-net-paced. Written by benchmarks/report/render.py, don't edit -->
| At 60 steps a second, ms | .NET | Unity `automatic` | .NET, no `Idle` or events | Unity `fused` |
| --- | ---: | ---: | ---: | ---: |
| duel | 0.033 | 0.039 | 0.030 | 0.049 |
| pack | 0.048 | 0.066 | 0.041 | 0.063 |
| horde | 0.267 | 0.449 | 0.219 | 0.283 |
| battle | 2.57 | 6.30 | 1.43 | 2.82 |

Engine `ac7b62e6`, AMD Ryzen 5 8500G, 6 cores and 12 threads, Windows 11, tl.unity `5ab2d6ff`, Unity 7000.0.0b2 with the CoreCLR player and Burst, 2026-12-24: `eng/fight` of tl.unity at `2b40d09d`. .NET is `benchmarks/Fight` on the same PC with .NET 10.0.15
<!-- /measured -->

<!-- measured: unity-pc-net. Written by benchmarks/report/render.py, don't edit -->
| Back to back, ms | .NET | Unity `automatic` | .NET, no `Idle` or events | Unity `fused` |
| --- | ---: | ---: | ---: | ---: |
| duel | 0.002 | 0.008 | 0.003 | 0.010 |
| pack | 0.010 | 0.012 | 0.008 | 0.012 |
| arena | 0.039 | 0.042 | 0.029 | 0.039 |
| horde | 0.153 | 0.186 | 0.101 | 0.106 |
| raid | 0.696 | 1.25 | 0.340 | 0.570 |
| battle | 2.10 | 5.60 | 0.988 | 1.99 |

Engine `ac7b62e6`, AMD Ryzen 5 8500G, 6 cores and 12 threads, Windows 11, tl.unity `5ab2d6ff`, Unity 7000.0.0b2 with the CoreCLR player and Burst, 2026-12-24: `eng/fight` of tl.unity at `2b40d09d`. .NET is `benchmarks/Fight` on the same PC with .NET 10.0.15
<!-- /measured -->

- **Unity takes longer, most of all with many fighters.** At 10,000 fighters `automatic` takes about two and a half times as long as .NET, and `fused` about twice as long. `automatic` also looks at every timeline on every step, where .NET packs them.
- At 2 fighters back to back Unity takes several times as long, but the times are a few thousandths of a millisecond. The player times empty jobs too, and one job that does nothing costs 0.003 ms on this PC.

#### What one more track costs in Unity

The same comparison as [in .NET](#what-one-more-track-costs), on the same desktop PC, with the route `automatic`: every timeline that has a track of one kind gets a second one, or loses the one it has. The numbers are ns per fighter for one step. The player checks each of these fights against .NET first. *Noise* means the same as there.

<!-- measured: unity-tracks. Written by benchmarks/report/render.py, don't edit -->
| One more track of | arena, no workers | arena, 11 workers | horde, no workers | horde, 11 workers | battle, no workers | battle, 11 workers |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Animation: asks for a clip when it starts and when it ends | noise | noise | +5.8 | noise | +5.5 | noise |
| Root motion: a curve that adds up on every tick | noise | noise | +4.3 | noise | +7.3 | noise |
| Impulse: one push when it starts | noise | noise | noise | noise | -2.6 | noise |
| Blow: the strike that counts on every tick | noise | noise | noise | noise | noise | noise |
| Input window: an event on every tick | noise | noise | noise | noise | noise | noise |
| Guard: flags on every tick | noise | noise | +4.9 | noise | +12.1 | noise |
| Damage over time: a number on some ticks | noise | noise | noise | noise | +4.2 | noise |
| Buff: a change when it starts and when it ends | noise | noise | noise | noise | noise | noise |
| Cost: one payment when it starts | noise | noise | noise | noise | noise | noise |
| Sound: one event when it starts | noise | noise | +2.1 | noise | +2.5 | noise |
| Glow: a curve that adds up on every tick | noise | noise | +6.6 | noise | +15.1 | +2.6 |
| Footstep: a marker | noise | noise | noise | noise | noise | noise |

| Leaving out | arena, no workers | arena, 11 workers | horde, no workers | horde, 11 workers | battle, no workers | battle, 11 workers |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Animation: asks for a clip when it starts and when it ends | -16.8 | noise | -19.2 | -4.6 | -29.1 | -4.0 |
| Sound: one event when it starts | noise | noise | -13.1 | noise | -28.1 | -4.5 |
| Glow: a curve that adds up on every tick | -39.7 | noise | -51.7 | -9.9 | -78.2 | -11.1 |
| Footstep: a marker | noise | noise | -3.9 | noise | -2.4 | noise |

One step of the whole fight, per fighter: arena with no workers 348 ns, noise 8.6 ns; arena with 11 workers 363 ns, noise 14.9 ns; horde with no workers 351 ns, noise 1.0 ns; horde with 11 workers 144 ns, noise 2.6 ns; battle with no workers 496 ns, noise 1.7 ns; battle with 11 workers 83 ns, noise 1.8 ns.

Engine `caeed11d`, Desktop PC, AMD Ryzen 5 8500G, Linux 7.3 Omarchy 4.6.1 64bit, tl.unity `611f16a5`, Unity 7000.0.0b2 with IL2CPP and Burst, 2026-12-25: `eng/fight` of tl.unity at `611f16a5`, `modes=tracks`, the middle of 5 runs of the player, each 3 times 600 steps
<!-- /measured -->

- **Glow costs the most here too.** Without workers one more glow adds 2 to 3 % to a step of the horde and the battle, and leaving out all glow saves 11 to 16 % of a step in all three fights.
- **In the battle a second guard or root motion costs time here, and not in .NET.** The likely reason is that `automatic` looks at every timeline on every step, where .NET packs them. It has not been checked.
- **The fight without glow is not slower.** The fault that .NET has there doesn't show in Unity.
- **With 11 workers** the same work is spread, so in the battle a track costs a fifth or less of what it costs without them. In the horde only leaving out glow or animation shows, and in the arena nothing does.
- Read less than 5 ns without workers as nothing. A second impulse can't make the battle faster, and still it measured 2.6 ns less.

#### On a phone

On an Android phone at 60 steps a second, which is what a game sees:

<!-- measured: unity-phone-paced. Written by benchmarks/report/render.py, don't edit -->
| Fight | Fighters | `automatic`, no workers | `automatic`, 4 workers | `fused`, no workers | `fused`, 4 workers | `fused`, nothing packed, no workers | `fused`, nothing packed, 4 workers |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| duel | 2 | 0.281 (0.520) | 0.281 (0.522) | 0.291 (0.573) | 0.299 (0.648) | 0.284 (0.505) | 0.293 (0.516) |
| pack | 24 | 0.380 (0.778) | 0.381 (0.780) | 0.377 (0.729) | 0.379 (0.735) | 0.345 (0.620) | 0.343 (0.630) |
| arena | 120 | 0.799 (1.27) | 0.812 (1.20) | 0.737 (1.21) | 0.692 (1.40) | 0.610 (1.03) | 0.609 (0.988) |
| horde | 500 | 2.07 (2.94) | 1.31 (4.19) | 1.74 (2.40) | 1.33 (4.89) | 1.41 (2.24) | 1.11 (5.41) |
| raid | 2,000 | 7.61 (9.38) | 3.30 (4.43) | 6.23 (7.64) | 2.71 (4.91) | 6.29 (7.67) | 2.90 (6.72) |
| battle | 10,000 | 15.6 (16.9) | 6.37 (8.44) | 10.8 (13.5) | 5.33 (9.21) | 10.5 (11.7) | 5.30 (7.44) |

Engine `68d47e1e`, OPPO CPH2819, 8 cores, Android OS 17, com.tl.unity `68d47e1e`, Unity 7000.0.0a23 with IL2CPP and Burst, 2026-12-28: `eng/unity/fight` of tl at `68d47e1e`, the middle of three stretches of 10 seconds
<!-- /measured -->

The same phone with the steps played back to back, which is kinder than a game is:

<!-- measured: unity-phone. Written by benchmarks/report/render.py, don't edit -->
| Fight | Fighters | `automatic`, no workers | `automatic`, 4 workers | `fused`, no workers | `fused`, 4 workers | `fused`, nothing packed, no workers | `fused`, nothing packed, 4 workers |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| duel | 2 | 0.027 (0.054) | 0.026 (0.055) | 0.032 (0.067) | 0.032 (0.064) | 0.031 (0.054) | 0.031 (0.057) |
| pack | 24 | 0.045 (0.075) | 0.045 (0.075) | 0.043 (0.073) | 0.043 (0.072) | 0.040 (0.063) | 0.039 (0.062) |
| arena | 120 | 0.152 (0.194) | 0.150 (0.190) | 0.127 (0.161) | 0.126 (0.160) | 0.109 (0.134) | 0.108 (0.133) |
| horde | 500 | 0.537 (0.686) | 0.296 (0.378) | 0.400 (0.487) | 0.257 (0.310) | 0.346 (0.419) | 0.223 (0.277) |
| raid | 2,000 | 4.11 (4.49) | 1.56 (1.74) | 3.15 (3.48) | 1.33 (1.50) | 2.91 (3.13) | 1.13 (1.26) |
| battle | 10,000 | 15.2 (16.0) | 5.04 (5.59) | 10.7 (11.5) | 3.85 (4.34) | 10.5 (11.1) | 4.07 (4.60) |

Engine `68d47e1e`, OPPO CPH2819, 8 cores, Android OS 17, com.tl.unity `68d47e1e`, Unity 7000.0.0a23 with IL2CPP and Burst, 2026-12-28: `eng/unity/fight` of tl at `68d47e1e`, 5 runs of 1,200 steps

| Fight | Route | Fighters | Steps | tl B per fighter | Game B per fighter | Managed B | Process B before | Process B after |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| duel | automatic | 2 | 300 | 1,384 | 166 | — | 234,049,536 | 243,503,104 |
| duel | fused | 2 | 300 | 602 | 166 | — | 243,503,104 | 246,386,688 |
| duel | fused-exact | 2 | 300 | 602 | 166 | — | 246,386,688 | 246,386,688 |
| pack | automatic | 24 | 300 | 1,155 | 166 | — | 246,386,688 | 246,874,112 |
| pack | fused | 24 | 300 | 373 | 166 | — | 246,874,112 | 252,416,000 |
| pack | fused-exact | 24 | 300 | 373 | 166 | — | 252,416,000 | 252,416,000 |
| arena | automatic | 120 | 300 | 1,378 | 166 | — | 252,416,000 | 254,611,456 |
| arena | fused | 120 | 300 | 596 | 166 | — | 254,611,456 | 255,164,416 |
| arena | fused-exact | 120 | 300 | 596 | 166 | — | 255,164,416 | 255,164,416 |
| horde | automatic | 500 | 300 | 1,251 | 166 | — | 255,164,416 | 256,745,472 |
| horde | fused | 500 | 300 | 469 | 166 | — | 256,745,472 | 256,356,352 |
| horde | fused-exact | 500 | 300 | 469 | 166 | — | 256,356,352 | 255,152,128 |
| raid | automatic | 2,000 | 300 | 1,469 | 166 | — | 255,152,128 | 254,226,432 |
| raid | fused | 2,000 | 300 | 687 | 166 | — | 253,956,096 | 257,871,872 |
| raid | fused-exact | 2,000 | 300 | 687 | 166 | — | 257,871,872 | 250,376,192 |
| battle | automatic | 10,000 | 300 | 1,357 | 166 | — | 248,537,088 | 270,364,672 |
| battle | fused | 10,000 | 300 | 575 | 166 | — | 270,385,152 | 264,548,352 |
| battle | fused-exact | 10,000 | 300 | 575 | 166 | — | 264,445,952 | 260,550,656 |

| Fight | Route | Fighters | Workers | Steps kept | Buffer B | B per step | Step off, ms | Step on, ms | Record, ms | Record p99, ms | Single step back, ms | Exact |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| duel | automatic | 2 | 0 | 500 | 464,145 | 513.3 | 0.080 | 0.092 | 0.084 | 0.254 | 0.031 | yes |
| duel | automatic | 2 | 4 | 500 | 496,913 | 513.3 | 0.066 | 0.087 | 0.118 | 0.351 | 0.037 | yes |
| duel | fused | 2 | 0 | 500 | 508,054 | 527.3 | 0.082 | 0.118 | 0.090 | 0.222 | 0.030 | yes |
| duel | fused | 2 | 4 | 500 | 516,246 | 543.7 | 0.059 | 0.076 | 0.099 | 0.335 | 0.041 | yes |
| pack | automatic | 24 | 0 | 500 | 1,632,574 | 2,755.4 | 0.080 | 0.095 | 0.071 | 0.190 | 0.043 | yes |
| pack | automatic | 24 | 4 | 500 | 1,632,574 | 2,755.4 | 0.069 | 0.085 | 0.089 | 0.250 | 0.059 | yes |
| pack | fused | 24 | 0 | 500 | 1,516,838 | 2,544.2 | 0.068 | 0.082 | 0.058 | 0.160 | 0.038 | yes |
| pack | fused | 24 | 4 | 500 | 1,516,838 | 2,544.2 | 0.061 | 0.074 | 0.074 | 0.200 | 0.052 | yes |
| arena | automatic | 120 | 0 | 500 | 7,566,016 | 14,444.5 | 0.196 | 0.218 | 0.126 | 0.298 | 0.101 | yes |
| arena | automatic | 120 | 4 | 500 | 7,566,016 | 14,444.5 | 0.196 | 0.223 | 0.129 | 0.411 | 0.124 | yes |
| arena | fused | 120 | 0 | 500 | 7,262,166 | 13,881.7 | 0.175 | 0.196 | 0.116 | 0.285 | 0.086 | yes |
| arena | fused | 120 | 4 | 500 | 7,262,166 | 13,881.7 | 0.175 | 0.204 | 0.144 | 0.366 | 0.108 | yes |
| horde | automatic | 500 | 0 | 500 | 30,482,542 | 59,620.8 | 0.679 | 0.848 | 0.583 | 0.903 | 0.461 | yes |
| horde | automatic | 500 | 4 | 500 | 30,466,126 | 59,588.0 | 0.457 | 0.573 | 0.345 | 0.522 | 0.315 | yes |
| horde | fused | 500 | 0 | 500 | 29,391,794 | 57,633.0 | 0.562 | 0.684 | 0.445 | 0.735 | 0.295 | yes |
| horde | fused | 500 | 4 | 500 | 29,391,794 | 57,633.0 | 0.440 | 0.529 | 0.290 | 0.433 | 0.206 | yes |
| raid | automatic | 2,000 | 0 | 500 | 147,253,530 | 289,951.5 | 4.89 | 5.15 | 3.38 | 4.04 | 3.46 | yes |
| raid | automatic | 2,000 | 4 | 500 | 147,368,442 | 290,181.4 | 2.33 | 2.48 | 1.43 | 2.16 | 1.70 | yes |
| raid | fused | 2,000 | 0 | 500 | 152,948,682 | 302,133.8 | 4.00 | 4.37 | 2.79 | 3.87 | 2.85 | yes |
| raid | fused | 2,000 | 4 | 500 | 152,932,266 | 302,101.0 | 2.37 | 2.57 | 1.43 | 2.32 | 1.40 | yes |
| battle | automatic | 10,000 | 0 | 500 | 596,741,289 | 1,176,191.1 | 19.5 | 19.9 | 15.5 | 25.4 | 17.7 | yes |
| battle | automatic | 10,000 | 4 | 500 | 596,708,457 | 1,176,125.5 | 9.40 | 9.23 | 5.65 | 7.45 | 7.22 | yes |
| battle | fused | 10,000 | 0 | 500 | 574,594,690 | 1,135,992.1 | 14.9 | 15.5 | 12.6 | 18.6 | 13.0 | yes |
| battle | fused | 10,000 | 4 | 500 | 574,529,026 | 1,135,860.8 | 7.66 | 7.68 | 4.62 | 7.48 | 5.58 | yes |

| Fight | Route | Fighters | Workers | Steps back | Back, ms | Return, ms | Replay, ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| duel | automatic | 2 | 0 | 1 | 0.080 | 0.049 | 0.289 |
| duel | automatic | 2 | 0 | 40 | 0.083 | 0.049 | 5.77 |
| duel | automatic | 2 | 0 | 500 | 0.067 | 0.040 | 43.8 |
| duel | automatic | 2 | 4 | 1 | 0.183 | 0.111 | 0.726 |
| duel | automatic | 2 | 4 | 40 | 0.232 | 0.124 | 6.87 |
| duel | automatic | 2 | 4 | 500 | 0.065 | 0.036 | 57.8 |
| duel | fused | 2 | 0 | 1 | 0.134 | 0.080 | 0.493 |
| duel | fused | 2 | 0 | 40 | 0.140 | 0.083 | 6.58 |
| duel | fused | 2 | 0 | 500 | 0.068 | 0.042 | 46.9 |
| duel | fused | 2 | 4 | 1 | 0.108 | 0.065 | 0.765 |
| duel | fused | 2 | 4 | 40 | 0.242 | 0.153 | 6.48 |
| duel | fused | 2 | 4 | 500 | 0.069 | 0.040 | 60.1 |
| pack | automatic | 24 | 0 | 1 | 0.097 | 0.061 | 0.306 |
| pack | automatic | 24 | 0 | 40 | 0.119 | 0.106 | 6.86 |
| pack | automatic | 24 | 0 | 500 | 0.073 | 0.044 | 64.1 |
| pack | automatic | 24 | 4 | 1 | 0.124 | 0.073 | 0.544 |
| pack | automatic | 24 | 4 | 40 | 0.130 | 0.066 | 6.84 |
| pack | automatic | 24 | 4 | 500 | 0.107 | 0.058 | 76.5 |
| pack | fused | 24 | 0 | 1 | 0.087 | 0.054 | 0.361 |
| pack | fused | 24 | 0 | 40 | 0.081 | 0.047 | 6.31 |
| pack | fused | 24 | 0 | 500 | 0.067 | 0.038 | 62.8 |
| pack | fused | 24 | 4 | 1 | 0.117 | 0.114 | 0.451 |
| pack | fused | 24 | 4 | 40 | 0.128 | 0.068 | 6.44 |
| pack | fused | 24 | 4 | 500 | 0.103 | 0.056 | 74.5 |
| arena | automatic | 120 | 0 | 1 | 0.119 | 0.078 | 0.659 |
| arena | automatic | 120 | 0 | 40 | 0.159 | 0.088 | 14.9 |
| arena | automatic | 120 | 0 | 500 | 0.166 | 0.094 | 173 |
| arena | automatic | 120 | 4 | 1 | 0.148 | 0.089 | 0.888 |
| arena | automatic | 120 | 4 | 40 | 0.339 | 0.101 | 15.5 |
| arena | automatic | 120 | 4 | 500 | 0.316 | 0.117 | 175 |
| arena | fused | 120 | 0 | 1 | 0.100 | 0.065 | 0.532 |
| arena | fused | 120 | 0 | 40 | 0.138 | 0.076 | 13.6 |
| arena | fused | 120 | 0 | 500 | 0.144 | 0.079 | 157 |
| arena | fused | 120 | 4 | 1 | 0.126 | 0.081 | 0.988 |
| arena | fused | 120 | 4 | 40 | 0.178 | 0.094 | 14.9 |
| arena | fused | 120 | 4 | 500 | 0.199 | 0.098 | 176 |
| horde | automatic | 500 | 0 | 1 | 0.395 | 0.242 | 2.98 |
| horde | automatic | 500 | 0 | 40 | 0.846 | 0.412 | 58.6 |
| horde | automatic | 500 | 0 | 500 | 0.896 | 0.443 | 716 |
| horde | automatic | 500 | 4 | 1 | 0.344 | 0.214 | 1.88 |
| horde | automatic | 500 | 4 | 40 | 0.511 | 0.311 | 38.7 |
| horde | automatic | 500 | 4 | 500 | 0.547 | 0.322 | 465 |
| horde | fused | 500 | 0 | 1 | 0.262 | 0.177 | 2.35 |
| horde | fused | 500 | 0 | 40 | 0.541 | 0.261 | 48.1 |
| horde | fused | 500 | 0 | 500 | 0.642 | 0.313 | 574 |
| horde | fused | 500 | 4 | 1 | 0.267 | 0.157 | 1.63 |
| horde | fused | 500 | 4 | 40 | 0.414 | 0.201 | 35.0 |
| horde | fused | 500 | 4 | 500 | 0.418 | 0.220 | 420 |
| raid | automatic | 2,000 | 0 | 1 | 3.78 | 2.63 | 18.1 |
| raid | automatic | 2,000 | 0 | 40 | 5.59 | 3.00 | 367 |
| raid | automatic | 2,000 | 0 | 500 | 6.02 | 3.04 | 4,280 |
| raid | automatic | 2,000 | 4 | 1 | 1.88 | 1.36 | 8.07 |
| raid | automatic | 2,000 | 4 | 40 | 2.56 | 1.50 | 168 |
| raid | automatic | 2,000 | 4 | 500 | 2.63 | 1.56 | 2,017 |
| raid | fused | 2,000 | 0 | 1 | 2.72 | 1.93 | 16.7 |
| raid | fused | 2,000 | 0 | 40 | 4.46 | 2.32 | 311 |
| raid | fused | 2,000 | 0 | 500 | 4.74 | 2.32 | 3,584 |
| raid | fused | 2,000 | 4 | 1 | 1.45 | 1.11 | 7.42 |
| raid | fused | 2,000 | 4 | 40 | 2.12 | 1.22 | 151 |
| raid | fused | 2,000 | 4 | 500 | 2.18 | 1.26 | 1,857 |
| battle | automatic | 10,000 | 0 | 1 | 17.7 | 11.9 | 69.8 |
| battle | automatic | 10,000 | 0 | 40 | 26.2 | 13.9 | 1,458 |
| battle | automatic | 10,000 | 0 | 500 | 27.9 | 14.2 | 19,349 |
| battle | automatic | 10,000 | 4 | 1 | 7.63 | 5.57 | 30.7 |
| battle | automatic | 10,000 | 4 | 40 | 10.6 | 6.26 | 649 |
| battle | automatic | 10,000 | 4 | 500 | 11.1 | 6.52 | 7,804 |
| battle | fused | 10,000 | 0 | 1 | 14.2 | 10.2 | 59.1 |
| battle | fused | 10,000 | 0 | 40 | 19.9 | 10.3 | 1,143 |
| battle | fused | 10,000 | 0 | 500 | 21.4 | 10.3 | 13,997 |
| battle | fused | 10,000 | 4 | 1 | 5.88 | 4.46 | 24.2 |
| battle | fused | 10,000 | 4 | 40 | 8.41 | 4.91 | 552 |
| battle | fused | 10,000 | 4 | 500 | 8.59 | 4.84 | 6,719 |

Engine `68d47e1e`, OPPO CPH2819, 8 cores, Android OS 17, com.tl.unity `68d47e1e`, Unity 7000.0.0a23 with IL2CPP and Burst, 2026-12-28: `eng/unity/fight` of tl at `68d47e1e`, — means unavailable
<!-- /measured -->

- **Small fights cost the same with and without workers.** With 2 and 24 fighters, the middle step with four workers and with none are within about 3 % of each other.
- **From 500 fighters on, workers help.** Four of them take a fifth to three fifths off the middle step at 60 steps a second. At 500 fighters they also make the slowest step of 100 take 1.4 to 2.4 times as long.
- **At 60 steps a second a step takes longer than back to back**: 8 to 11 times as long with 2 and 24 fighters, 4 to 6 times with 120 and 500, 1.9 to 2.6 times with 2,000, and up to 1.4 times with 10,000. Plan with the first table, not the second.
- **The `battle` with `automatic` and no workers did not keep 60 steps a second.** Its three stretches of 10 seconds held 502, 479 and 477 steps instead of 600. Every other row held at least 590.
- **Packing mostly does not pay in this fight on the phone.** In most cells `fused` took longer than `fused` with nothing packed, up to 24 % longer. With 4 workers packed was faster in the `raid` at 60 steps a second, by 7 %, and in the `battle` back to back, by 5 %. Without workers the `raid` at 60 steps a second took about the same both ways.
- **Rewind fits in memory.** The phone kept 500 steps of the `battle` in 569 MB (1 MB is 1,048,576 bytes). 1,000 steps were not tried there.
- **In the `battle`, rewind needs the workers to have time.** A step with the buffer plus `Record`, timed back to back, took 35.4 ms with `automatic` and 28.0 ms with `fused` without workers, and 14.9 and 12.3 ms with 4. A frame at 60 steps a second has 16.7 ms.
- **Small times move between launches.** A second launch with only `duel` and `pack` gave back to back times 18 to 33 % higher, while workers and none stayed within 2 % of each other in both launches. Compare rows of one launch.
- Allocations were not measured on the phone, because this player can't count them.

## Values on demand

`OnDemandTable` works a value out when you read it, instead of stepping every timeline. [On-demand values](on-demand.md#when-not-to-use-it) says when to choose it. The loops feed four kinds. `Health` is a plain sum. `Motion` is the slowest case to read, because on every tick the timeline with the highest priority sets the speed that is added.

<!-- measured: on-demand. Written by benchmarks/report/render.py, don't edit -->
|  | 10,000 x 40 | 50,000 x 100 | 1,000,000 x 2 |
| --- | ---: | ---: | ---: |
| A tick, `PlaybackTable` | 0.137 ms | 1.44 ms | 5.13 ms |
| A tick, `OnDemandTable` | 8 ns | 13 ns | 12 ns |
| A tick where 1% start and stop something, `PlaybackTable` | 0.582 ms | 5.02 ms | 22.8 ms |
| The same, `OnDemandTable` | 1.81 ms | 10.8 ms | 31.8 ms |
| Read `Health` of 1%, and of all | 0.046, 3.66 ms | 0.848, 84.9 ms | 0.566, 46.9 ms |
| Read `Motion` of 1%, and of all | 0.311, 13.2 ms | 2.23, 167 ms | 12.0, 380 ms |
| Save, go back 8 ticks and play them again, `PlaybackTable` | 41.4 ms | 472 ms | 456 ms |
| `Rewind` 8 ticks and play them again, `OnDemandTable` | 63 ns | 7,220 ns | 4,944 ns |
| The same when 1% change on every tick | 11.0 ms | 128 ms | 480 ms |
| Memory of the process, `PlaybackTable` | 78 MB | 567 MB | 274 MB |
| Memory of the process, `OnDemandTable` | 11 MB | 60 MB | 80 MB |
| **Reading `Health` costs a whole tick from** | **one in 27** | **one in 59** | **one in 9** |
| **Reading `Motion` costs a whole tick from** | **one in 227** | **one in 156** | **one in 234** |

Engine `caeed11d`, Tl.OnDemand `37aa67a4`, 4-core cloud VM, Intel Xeon at 2.1 GHz, Ubuntu 24.04.5 LTS, .NET 10.0.16, 2026-12-24: `dotnet run --project extensions/Tl.OnDemand.Bench -c Release -- --rows 10000 --active 40 --runs 5`
<!-- /measured -->

The last two rows say when the table stops paying: from that share of the entities on, reading them on every tick takes as long as a whole tick of a `PlaybackTable`, which has every value ready.

## Measure it yourself

```sh
python3 benchmarks/report/measure.py --machine "my PC"
python3 benchmarks/report/render.py
```

The first command measures every .NET table on this page, one after the other, in about two hours. It starts each test several times in turn and keeps the middle result, because a machine can be slow for a minute. It refuses to run when the engine has changes without a commit. `--only fight-bytes,fight-rollback` picks tables. The second writes them into this page and the README. [Benchmarks](../benchmarks/README.md) lists the tools behind it. The tables of the Unity fight come from the log of its player: `python3 benchmarks/report/player.py phone fight.log <tl commit> <date>` (or `pc`, with `--net` for the .NET runs on the same machine, or `tracks` with the logs of all runs), then `render.py`.

- Close other programs. A shared machine gives times up to twice as long from one run to the next.
- Compare two versions of tl only when both run on the same machine at the same time. `benchmarks/KindDuel/duel.py` does that.
- The memory tool runs on Linux only, because it asks the C library how large each block is.
