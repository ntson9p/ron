# Open Horizon on Intel UHD Graphics 620

At full detail, **1366 × 768** gave the smoothest of the two tested resolutions with the new weather effects enabled. At 1080p the same sequence averaged about 30 FPS. For more headroom, press **E** for Economy and use **G** to re-enable individual effects.

| Resolution | Preset | Average FPS | Median ms | 95th percentile ms | 99th percentile ms |
| --- | --- | ---: | ---: | ---: | ---: |
| 1366 × 768 | Full detail | 56.1 | 18.17 | 20.08 | 21.21 |
| 1366 × 768 | Economy | 130.9 | 7.24 | 10.68 | 11.74 |
| 1920 × 1080 | Full detail | 29.9 | 33.73 | 37.05 | 38.21 |

## What was measured

One run per configuration on 28 December 2026 using the Windows x64 release, Godot 4.7.2 .NET, Compatibility renderer, OpenGL 3.3 and Intel driver 26.20.100.7870. The game rendered to a window positioned off screen with VSync and the usual frame limit disabled and dummy audio. Results reflect this short scene on this machine. Economy changes several graphics options together, including clouds and their shadows.

The benchmark starts a sailing order during final approach. The pilot climbs away. The camera follows the ship at frame 230 and returns to port at frame 360. Each frame advances the simulation by 1/30 second. After 60 warm-up frames the game measures 450 consecutive frame intervals using the wall clock. Average FPS is 1000 divided by the mean interval in milliseconds. The [raw frame times](timings.csv) are in milliseconds, with one column per run. The [video](sea.mp4) was captured separately at 30 FPS.

## Windows checks

All **174 checks** passed in a fresh extraction of the release ZIP at 1366 × 768. The 28 carrier checks also passed at 1920 × 1080.

| Suite | Passed | Includes |
| --- | ---: | --- |
| Bridge | 28 | Cloud drift, deck selection, chart orders, turning, wake, braking, repeated go-arounds, staggered recovery, both types of moving launch and port switching |
| Flight | 62 | Flight sequence, combat effects, graphics controls and landing |
| Ports | 84 | The three ports, ship orders, building upgrades and resets |

From the project directory, run each command separately in PowerShell.

```powershell
.\build\horizon\Farwater.exe -- --modern --bridge-check
.\build\horizon\Farwater.exe -- --modern --flight-check
.\build\horizon\Farwater.exe -- --check
.\build\horizon\Farwater.exe --windowed --resolution 1366x768 --disable-vsync --audio-driver Dummy -- --modern --benchmark --sailing
```

For the other benchmark runs append `--economy` or `--fullhd` to the final command. Use `--out=PATH` to redirect the timing file.

## Design and scope

The modern chart spans 2944 × 1656 map units, up from 1560 × 877.5. The blue outline marks the deep water where the ship can turn without crossing merchant traffic. A pilot on approach retracts the wheels and climbs when the carrier gets underway. Each jet holds independently. After the ship stops, one jet at a time turns onto the new approach. Aircraft already on deck travel with the ship through their launch roll. The combat sequence remains scripted.

The weather generator in `tools/weather.py` computes six cloud shapes from three-dimensional density fields and projects the sunlight passing through each one. The renderer moves 20 cloud banks with different heights and wind speeds. Their shadows move across both the port and the water. Precomputing the light and density keeps the per-frame work low. The clouds soften near the camera target to help keep the action visible.

[View the gallery](gallery.html) · [Try the controls](play.md)
