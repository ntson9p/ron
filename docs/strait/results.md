# Azure Strait on Intel UHD 620

The two full-detail 1080p runs averaged **71.4 and 74.5 FPS**. For this computer I would start with full detail and the normal 60 FPS cap. Economy mode offers more headroom. It simplifies infantry, water, smoke, gardens and shadows while retaining the output resolution.

## Release benchmark

The Windows x64 executable ran locally on an Intel Core i3-8130U laptop with 12 GB RAM and Intel UHD Graphics 620, using Godot 4.7.2 .NET and Compatibility OpenGL. Each trial used a real GPU-rendered window positioned offscreen. VSync and the frame cap were disabled. A frame readback during warm-up verified the rendered resolution. The benchmark ran without screenshot capture in the measured portion.

| Render size and quality | Mean FPS | Median ms | p95 ms | p99 ms | Max ms | Frames over 16.67 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1920 × 1080 full A | 71.4 | 13.74 | 15.59 | 16.68 | 29.36 | 9 / 750 |
| 1920 × 1080 full B | 74.5 | 13.31 | 15.06 | 16.85 | 25.67 | 8 / 750 |
| 1920 × 1080 economy A | 85.7 | 11.33 | 13.33 | 21.73 | 26.97 | 9 / 750 |
| 1920 × 1080 economy B | 90.8 | 10.84 | 12.48 | 14.66 | 30.66 | 6 / 750 |
| 1366 × 768 full | 132.5 | 7.40 | 8.49 | 12.39 | 17.89 | 2 / 750 |

Each run warmed up for 60 frames, then recorded 750 real frame intervals with a monotonic clock. FPS is 1000 divided by mean frame time in milliseconds. The p95 column is the frame time at or below which 95% of frames finished. The script advances simulation by 1/60 second per frame so each configuration draws the same sequence. It triggers two mass laser volleys, selects the western infantry, issues a group order, destroys 21 sites at once and switches to reconnaissance view. The scene starts with 300 riflemen, 10 tanks, five aircraft and 42 buildings.

Across the two full-detail 1080p runs, 17 of 1,500 frames exceeded the time budget for 60 FPS. These short runs measure the exercise on this machine. Sustained play, power settings, other programs, display presentation, driver changes and larger battles can all affect frame times. The fixed sequence does not measure every possible zoom level, camera move or worst-case movement pattern.

## Group selection

In an earlier build the first frame following selection of the infantry took 50.39 to 97.82 ms across five trials. The HUD now draws cached ellipse textures for repeated selection rings. The corresponding interval in the final trials ranged from 9.39 to 17.92 ms. The two full-detail 1080p samples were 14.33 and 17.92 ms. See the [selection intervals](selection.csv) and [all 3,750 final intervals](frames.csv).

## Gameplay checks

The release passed [31 checks at 1080p](checks.txt). The [original scene](classic.txt) also passed its 22 checks at 1280 × 720. They cover the two armies, all three crossings, unit selection and orders, aircraft tracking, destruction and rebuilding, quality switching, reset and a traversal. Additional checks for the modern map cover site placement, art identifiers, town camera, targeting, effects and navigation through rubble.

The release ZIP passed an integrity check of all 193 entries. A fresh extraction launched normally for 390 frames, then passed [30 checks at 1280 × 720](zip-check.txt). The extra assertion in the 1080p run checks the exact full HD framebuffer size.

The following are direct captures from the Windows build. Automated screenshot capture can lower the FPS shown by the HUD.

[Battlefield](strait.png) · [Old town](oldtown.png) · [Radar strike](strike.png) · [Laser volley](volley.png)

## Reproduce

Extract the complete ZIP and run each command separately in PowerShell from the folder with the executable. Use a fresh output directory for each trial.

```powershell
.\Farwater.exe -- --check --fullhd --out=qa
.\Farwater.exe -- --benchmark --fullhd --out=full
.\Farwater.exe -- --benchmark --fullhd --economy --out=lite
.\Farwater.exe --resolution 1366x768 -- --benchmark --out=windowed
.\Farwater.exe --resolution 1280x720 -- --classic --check --out=legacy
```
