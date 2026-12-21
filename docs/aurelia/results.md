# Aurelia on Intel UHD Graphics 620

For this laptop, start at **1366 × 768 with full detail**. The windowed run averaged 105.9 FPS uncapped and 742 of 750 frames met the 60 FPS deadline. The normal game caps rendering at 60 FPS.

For a 1080p display, press **F11** and then **E** for economy mode. The benchmark averaged 65.8–71.1 FPS at that resolution with economy enabled. Dense moments still dropped below 60 FPS. Full detail averaged 52.9–55.4 FPS. Press **P** to compare during a match. The 75% render scale on **F10** looked softer and showed no consistent performance advantage here. Leave it at 100% on this GPU.

## Release measurements

| Output and settings | Mean FPS | Median ms | p95 ms | p99 ms | Longest ms | Frames over 16.67 ms out of 750 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1366 × 768 full | 105.9 | 9.15 | 12.24 | 16.89 | 22.57 | 8 |
| 1080p full A | 55.4 | 17.81 | 20.50 | 22.55 | 39.61 | 667 |
| 1080p full B | 52.9 | 18.29 | 25.27 | 29.32 | 36.29 | 595 |
| 1080p full at 75% A | 51.3 | 19.24 | 24.05 | 27.49 | 44.45 | 663 |
| 1080p full at 75% B | 52.9 | 18.10 | 24.79 | 27.82 | 47.91 | 592 |
| 1080p economy A | 71.1 | 13.44 | 19.70 | 22.36 | 41.34 | 105 |
| 1080p economy B | 65.8 | 14.47 | 20.61 | 24.03 | 45.07 | 220 |
| 1080p economy at 75% | 66.0 | 14.12 | 20.47 | 25.54 | 36.60 | 206 |

[All 6,000 frame intervals](frames.csv) · [Commands to reproduce the runs](../../README.md#verification)

The Windows x64 release ran on the local Intel Core i3-8130U laptop with 12 GB RAM, Intel UHD Graphics 620 and OpenGL driver 26.20.100.7870. The engine is Godot 4.7.2 .NET using the Compatibility renderer. Tests used a real GPU-rendered window positioned offscreen with VSync and the normal frame cap disabled. An image readback verified the output dimensions during warm-up. The 75% option requests a 1440 × 810 3D buffer for 1920 × 1080 output and leaves the interface at display resolution. Economy simplifies shading, cuts secondary details, and skips the fullscreen lighting pass.

Each trial warmed up for 60 frames and recorded the next 750 intervals using a monotonic clock. Simulation advanced by 1/60 second per rendered frame for repeatability. The test included two laser volleys, selecting and ordering the western riflemen, destroying 21 structures together and enabling reconnaissance fog. The starting deployment contained 300 infantry, ten tanks, five jets and 42 buildings. No screenshots were taken in the timed portion.

Mean FPS equals 1000 divided by mean frame time in milliseconds. The p95 time is the 95th percentile frame interval. Long intervals are visible as hitches even when mean FPS is high. The median and percentile columns use the recorded CSV samples. Godot's summary uses the same indices at full precision, which can round differently by 0.01 ms.

These are short repeatable tests. They exclude monitor presentation and physical speaker output. Other applications, power use, extended play, camera changes and drivers can change performance. Earlier development builds measured as low as 41.4 FPS at full detail in 1080p on this laptop. The added detail costs performance compared with [Azure Strait](../strait/results.md).

## Verification

- The [Aurelia release](checks.txt) passed 46 checks at 1920 × 1080. They cover controls, camera tracking, all three bridges, destruction and reconstruction, quality settings, support orders, capture, counterattack, victory and defeat. The isolated crossing checks use actual movement and routing with combat suspended.
- The full skirmish check started both armies with zero points and let them fight normally while issuing tank, reserve and barrage orders. The Eastern Guard won 100 to 64.5 after approximately 61 simulated seconds. The [result panel](result.png) shows whole points. The script clicked Free Play and verified the new state. It then restarted and tested the armor portrait and bridge banner.
- The Windows ZIP passed a full integrity check of 193 entries. A separate extraction passed [45 checks at 1280 × 720](zip-check.txt). The additional full HD assertion checks the framebuffer dimensions. The earlier [Azure Strait](strait.txt) and [Three Bridges](classic.txt) scenes passed 30 and 22 checks respectively at 1280 × 720.
- The audio tests used the dummy driver for unattended gameplay. The [gameplay tour](tour.mp4) contains the game's synthesized audio track. Its camera and orders are scripted. Godot's movie writer renders at a fixed 30 frames per second of game time, independently of benchmark throughput.
- A fresh launch of the extracted game received a normal Windows close request and shut down cleanly. Forcing a stop with Godot's `--quit-after` during combat bypassed the audio shutdown delay and produced an ObjectDB warning. The checks and benchmarks use their own exit sequence.

The 1920 × 1080 MP4 was encoded with FFmpeg from a 614-frame movie rendered by the Windows build. The audio level was raised 4 dB during encoding. Both streams decoded successfully. Physical speaker playback was not evaluated.

## In-game captures

[Command view](overview.png) · [Valley without interface](valley.png) · [Western town](oldtown.png) · [Tower strike](strike.png) · [Laser exchange](volley.png)

The PNGs are direct unedited captures from the full-detail Windows release. The art sheets and their prompts are listed in the [artwork notes](artwork.md).
