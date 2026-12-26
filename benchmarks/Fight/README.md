# Fight

A whole fight on tl, the way an action game uses it, to see what tl costs in a normal game step. The other harnesses play loops that never touch each other. Here timelines start, chain, freeze and hurry because fighters hit each other.

Every fighter plays an idle or run loop, its action, its passive buffs, and what others put on it. One attack holds root motion, two or three animation layers, a blow with its active ticks, an input window per follow-up, a stamina cost, swing sounds, a weapon glow and super armor. Around the attacks there are dodges with invulnerable ticks, casts, heals, life steal, bleed, burn, poison, slow and haste, hit-stop, flinch, stagger, knockdown, death and respawn. The library holds eight classes with sixteen moves each, 12 shared effects and 24 passives. One step is 1/60 s.

| Shape | Fighters | What it stands for |
| --- | ---: | --- |
| `duel` | 2 | one against one, six passives each |
| `pack` | 24 | one hero against a pack |
| `arena` | 120 | five brawls of heroes and minions |
| `horde` | 500 | heroes in hordes of 50 |
| `raid` | 2,000 | ten against ten with 12 passives each, a hundred times |
| `battle` | 10,000 | five against five, a thousand times |

## Two versions of the same fight

- `Fight.csproj` writes its kinds the way game libraries do today: `Idle` for values that end with their clip, clip events for cues and input windows, a marker kind for footsteps, one automatic system. In Unity this version runs through `TlKindSystem`.
- `Fused/Fight.Fused.csproj` compiles the same files with `FIGHT_FUSED`. It has four `[TimelineSystem]` structs and uses only what `TimelineJobs.Fused` in com.tl.unity accepts: no `Idle`, no events, no markers, and a `Combine` on every span kind. The game clears those columns before the step instead.

Both give the same bytes, except for a fighter whose action plays faster than 1x. Such a step can cross two ticks. `Idle` then runs on the last one and clears a blow that was active on the first; a column that is cleared before the step keeps it. With `--without speed` the two versions match on every shape.

## Run it

```sh
dotnet run -c Release --project benchmarks/Fight -- measure
dotnet run -c Release --project benchmarks/Fight/Fused/Fight.Fused.csproj -- measure --shapes horde,battle --workers 4
dotnet run -c Release --project benchmarks/Fight -- verify --steps 3000 --workers 4
dotnet run -c Release --project benchmarks/Fight -- tracks --shapes battle --runs 3
```

- `measure` times each shape packed and with the per-slot rules (`exact`), in turn, and stops if they don't end in the same state. A run repeats the same fight, so the time of a step is its median over the runs. "Slowest step" is the highest of those, which is a step that really costs more; "slowest seen" is the highest single time and includes the noise of the machine. `--runs`, `--steps` and `--warm` set the length. `--json <file>` appends one object per shape with the printed figures, and `--out <folder>` writes one CSV per shape with every step.
- tl's cost is `send` (the requests of the game), `tick` and `systems` (all kinds, events included). `game code` is this fight's own decisions, hits and movement. Animation sampling and physics are not here at all: tl hands them values.
- No clip reads the components of its own entity, which is the most expensive thing a clip can do (`KindFeatures` measures it). The fight scales damage in game code instead. A game with such clips on its fighters pays more than this.
- `--between <MB>` touches that much memory between two steps, as the rest of a frame would. Without it the caches stay warm, which is kinder than a game is.
- `--pace 60` plays 60 steps a second and sleeps in between, as a game with little else to do. The processor clocks down and forgets, so a small fight costs several times more than back to back.
- `--without hitstop,speed,hits` leaves parts of the fight out, to see what each costs.
- `--without glow` leaves every track of one kind out of the library, and `--twice glow` adds a copy of each. The kinds are `animation`, `motion`, `impulse`, `blow`, `window`, `guard`, `harm`, `boon`, `cost`, `cue`, `glow` and `footstep`. A copy runs the same code, but it moves by nothing, pays nothing, or says what the first one says, so the fighters do exactly the same. Only sounds, footsteps and animations are then heard or asked for twice. Every mode takes both options, so `export --twice glow` gives tl.unity's `eng/fight` the same fight. Without `motion`, `impulse`, `blow`, `window`, `guard`, `harm`, `boon` or `cost` the fighters do something else, so that is another fight.
- `tracks` measures each kind that way, taking turns with the unchanged fight in one process. `twice` runs for every kind, `without` only for the kinds that no fighter looks at. It stops if a fighter does anything else than in the unchanged fight. The time is the average step, because a track that acts once per attack costs nothing in most steps. The row `none` compares the fight with itself and shows the noise. `--kinds glow,cue` picks kinds.
- `verify` runs the packed and the per-slot path in lockstep and compares every byte of every column after every step.
- `trace` prints a hash per column and step, and with `--show <step>` the requests and columns around it.
- `export --out <folder>` writes the library, the rules and the state hashes at a few steps. [`eng/unity/fight`](../../eng/unity/fight/README.md) plays the same fight from them in a Unity player, on a PC or a phone, and checks its states against them.
