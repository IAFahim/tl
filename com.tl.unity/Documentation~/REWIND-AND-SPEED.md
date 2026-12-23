# Rewind and speed

## Rewind

One document covers going back in time, for .NET and Unity: [Go back in time](https://github.com/IAFahim/tl/blob/main/docs/rewind.md) in tl. It has the rewind buffer, rollback for shots that arrive late, backward play, which values come back, and what is different [in Unity](https://github.com/IAFahim/tl/blob/main/docs/rewind.md#in-unity).

## Speed

Speed is stored in sixteenths: 16 is 1x, 32 is 2x, 8 is half. A step crosses `(phase + n) / 16` ticks (1.5x crosses 1, 2, 1, 2).

- **Kinds and pulses match 1x:** A playback at any speed applies what 1x applies over the same ticks, forward and backward, across a handover, a loop and a foreign feeder (tests at 0.5x, 1.5x, 2x, 2.5x, 3x, 4x, and `tl run`, Unity and the IL2CPP and CoreCLR players give the same hashes for sped-up scenes).
- **Crossed boundaries in Unity:** `ITlTrack` event methods report the boundaries crossed within a step. A 2x step crossing ticks 7 and 8 reports starts at both ticks when both are authored.

Set the speed in the **Tl Panel** (`GameObject > Tl > Panel`), 0.25x to 4x, or in code with `TlRequests`, up to 15.9x, per timeline or per channel.
