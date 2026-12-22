# TimeAsMath

A prototype of a timeline engine in which a playback is never stepped. It is a timeline row, a rate and an origin (8 bytes), so its position at any world tick is `(rate * now + origin) >> 4`, and what it has added to an entity since it started is a lookup in a running-total table shared by every entity. It is an experiment on its own; nothing in `src/` uses it.

It runs the `KindPure` domain of `benchmarks/KindShape` (a `Sum` kind, a `Pick` kind with priorities, a summed pulse kind and an `Each` pulse kind) and is checked against the engine in `src/`.

## Two ways to get a value

| | `Crowd` | `Ahead` |
| --- | --- | --- |
| A world tick is | `now++` | `now++`, plus the next K ticks of 1/K of the entities |
| A value is computed | when it is read | K ticks before it is needed, for every tick |
| Reading one entity | sums its playbacks from the tables | one load |
| Use it for | entities read now and then, rollback, prediction | outputs that something reads every tick |
| Same bits as tl | yes for whole numbers; sums of fractions differ in the last digits, because the formula rounds once and tl rounds every tick | yes, always |

`Ahead` has two tile kinds. `Tiles.Outputs` stores finished positions and is the fastest. `Tiles.Totals` stores each kind's combined value and runs `Apply` every tick, so it also fits an `Apply` that clamps or reads a column that changes every tick.

## How each rule becomes a formula

- **Running totals.** A row is cut where a clip value changes or a pulse lands. A segment holds the total so far and the value per tick. A 64-bit word per 64 ticks and a population count find the segment in constant time, so a long timeline costs memory per clip, not per tick.
- **Loops.** `laps * total of one lap + total inside the lap`.
- **Priority picks.** Each row has one bit per tick for each (priority, value) pair. A read walks 64 ticks at a time: the highest priority takes its ticks, the next takes what is left, and the count of won ticks times the value is the distance. Ties go to the later slot, as in tl.
- **Pulses.** A pulse is a jump in the running total.
- **Start, stop, pause, speed, reverse.** Each rewrites that one playback's origin and adds a constant to the entity. Backward playback is forward playback on a mirrored row.
- **A stat that changes midway.** The accumulated part keeps the old stat and the rest uses the new one: `base += (old - new) * total`.
- **Rollback.** Nothing changes between edits, so going back is setting the clock and undoing the edits made since (`Journal`).
- **Prediction.** `WhenHealthReaches` searches the same formula in future ticks.

## Measured

One core of an Intel Xeon (Emerald Rapids) 2.1 GHz cloud VM, .NET 10, random starts, KindShape's timelines, milliseconds per step, mean of two processes' medians. Unity and Burst are unmeasured.

| Entities x active, timeline length | tl | `Ahead`, every output every tick | `Crowd`, 1% read per tick | `Crowd`, nothing read |
| --- | ---: | ---: | ---: | ---: |
| 10k x 40, 30 to 60 | 2.09 | 0.142 | 0.073 | 0.000006 |
| 50k x 100, 30 to 60 | 23.2 | 1.59 | 0.84 | 0.000006 |
| 1M x 2, 30 to 60 | 19.4 | 3.38 | 1.37 | 0.000006 |
| 1M x 4, 30 to 60 | 37.8 | 4.55 | 1.65 | 0.000006 |
| 10k x 40, 300 to 600 | 10.1 | 0.212 | 0.077 | 0.000007 |

Reading every output on demand every tick takes 5.4 ms at 10k x 40, slower than tl, so `Crowd` is for entities that are read less often than every 3 to 7 ticks. The last row is large partly because tl's fast path switches off when all timelines together exceed 32,767 ticks.

## Files

| File | What it holds |
| --- | --- |
| `Tables.cs` | Bakes the shared tables from a tl library |
| `Slots.cs` | The 8-byte playback and what each command does to it |
| `Crowd.cs`, `Formula.cs` | Values computed on read |
| `Ahead.cs` | Values computed K ticks ahead, along the time axis, with AVX2 |
| `Journal.cs` | Undo log for rollback |
| `Today.cs`, `Shape.cs` | The current engine and the shared test library |
| `Checks.cs`, `Bench.cs`, `Rewind.cs` | Differential checks and measurements |

## Run

```sh
dotnet run --project prototypes/TimeAsMath -c Release -- check
DOTNET_TieredCompilation=0 taskset -c 1 dotnet run --project prototypes/TimeAsMath -c Release -- bench --rows 10000 --active 40
dotnet run --project prototypes/TimeAsMath -c Release -- rewind
```

`bench` options: `--stretch N` multiplies every timeline length, `--repeat` uses KindShape's repeating starts instead of random ones, `--churn N` replaces a playback on N of every 10,000 entities per tick, `--reach 16|32|64` sets K, `--arms` picks from `today,idle,edits,watch1,lazy64,lazyall,lazyy,ahead,totals`. Arms alternate round by round in one process. Raw output of the reported runs is in `results/`.

## Limits

- The four outputs are written by hand here. In tl the generator would emit them from `[TimelineKind(Combine = ...)]`.
- A table row holds an entity's playbacks at a fixed capacity; there is no spill block, and `Start` returns false when it is full.
- Commands take effect at once. tl queues them until the next tick, so a value read between a command and the tick can already include a mid-clip start pulse.
- `Ahead` needs AVX2. There is no scalar or NEON path yet.
- Not built: seek, hold queries, `next` chains, channels, instance keys, parameters, library reload, event delivery, worker threads.
