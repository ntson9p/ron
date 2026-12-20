# Three Bridges on Intel UHD 620

**Start with full detail at 1080p.** The two final runs averaged about 75 FPS uncapped. The normal game caps rendering at 60 FPS. Press E for simpler models and fewer effects while keeping the same output resolution. A smaller window is another option if the machine is under load.

## Windows release measurements

Tested 20 December 2026 on Windows 11, Intel Core i3-8130U, Intel UHD Graphics 620 with driver 26.20.100.7870, and approximately 12 GB system RAM. Godot 4.7.2 .NET used the Compatibility renderer with OpenGL 3.3. Each row is a separate launch of the Windows executable.

| Setting | Mean FPS | Mean frame | 95th percentile | 99th percentile | Slowest frame |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1920 × 1080 full A | 75.2 | 13.29 ms | 15.29 ms | 19.14 ms | 44.26 ms |
| 1920 × 1080 economy A | 93.6 | 10.68 ms | 19.07 ms | 24.27 ms | 65.28 ms |
| 1920 × 1080 economy B | 100.2 | 9.98 ms | 14.96 ms | 18.51 ms | 51.70 ms |
| 1920 × 1080 full B | 75.4 | 13.26 ms | 16.74 ms | 22.79 ms | 73.72 ms |
| 1280 × 720 full | 108.9 | 9.18 ms | 12.45 ms | 16.53 ms | 57.69 ms |

A frame every 16.67 ms corresponds to 60 FPS. The averages comfortably cleared that target, but the 99th percentiles and maxima show occasional slow frames. Economy improved average throughput and had variable tail latency. This short test cannot establish sustained performance after the laptop heats up.

## What the test does

The test starts with 300 animated infantry, 10 tanks and five aircraft, spread across the map. The camera shows the central battlefield. Both sides trade fire. The script triggers two intense volleys, selects and commands the friendly infantry, destroys five structures simultaneously and enables fog of war. It runs the same fixed simulation sequence at both resolutions. Simulation advances by 1/60 second per rendered frame with 30 logic ticks per simulated second.

The process renders to an actual Windows GPU window positioned offscreen. Godot reads back its frame size during warmup. After discarding the first 60 intervals, the test samples 750 wall-clock intervals between rendered-game process callbacks with V-Sync and frame limiting disabled. These timings include CPU simulation and engine work and can reflect GPU queueing. They do not measure display latency. The screenshot test is separate because synchronously capturing and writing PNGs affects the FPS readout.

## What changed during testing

- The first build left blocked sites in a permanent rubble state. The simulation now reserves the footprint, moves occupants clear and rebuilds.
- A single ground and river surface keeps the animated water visible at distant zoom levels.
- Cached minimap markers, packed mesh updates and view-based scenery culling replaced much of the original per-object work.
- The first economy mode scaled 3D resolution to 75%. It ran slower on this laptop than full resolution. The released economy mode changes the vegetation, infantry detail and particles instead.

The [gameplay log](checks/gameplay.txt) records 23 successful assertions. The [timing samples](checks/frame-times.csv) contain 3,750 intervals. See the [controls and reproduction commands](../README.md) for how to rerun them.
