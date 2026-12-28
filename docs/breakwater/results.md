# Breakwater on Intel UHD Graphics 620

## Cost

The new effects use the existing models, original procedural geometry and gas fields generated locally. No paid assets, new licenses, cloud renders or third-party generation services were purchased. The direct additional purchase cost was **US$0**. This excludes electricity, development time and any charges for using your assistant plan.

Compared with Open Horizon, the Windows runtime and game files grew by **435,448 bytes** (about 0.42 MiB), excluding notices and controls. The game data pack accounts for 397,560 bytes of that increase. The gallery and video are separate. The fracture geometry is generated in memory during a strike.

## Performance

| Resolution | Detail | Scenario | Avg FPS | Median ms | 95th ms | 99th ms | Longest ms |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| 1366 × 768 | Full | Reference | 53.0 | 18.59 | 21.05 | 22.20 | 24.40 |
| 1366 × 768 | Full | Four strikes | 49.0 | 19.99 | 23.10 | 25.68 | 28.45 |
| 1366 × 768 | Economy | Four strikes | 119.3 | 8.26 | 9.65 | 12.21 | 15.30 |
| 1920 × 1080 | Full | Reference | 28.3 | 34.96 | 38.43 | 39.33 | 41.92 |
| 1920 × 1080 | Full | Four strikes | 27.5 | 35.62 | 40.81 | 41.62 | 56.78 |

The reference and four-strike runs use the same fixed Port Azure camera at full detail with the interface hidden. The reference keeps the existing carrier battle, cloud cover, traffic, sea reflections and aircraft. Four-strike runs add naval attacks on the Finance tower, Foundry, City Center and Customs house. Economy disables several graphics options together. The [individual frame times](timings.csv) use milliseconds and the columns follow table order.

With the full preset, four strikes reduced average throughput by 4.0 FPS at 1366 × 768 and 0.8 FPS at 1920 × 1080. The largest improvement during development came from moving fracture work off the main thread and uploading the geometry in batches. At 1366 × 768, the longest frame during the first four-strike test took 152.62 ms. In the final test the longest frame took 28.45 ms.

One run per configuration on 28 December 2026 using the Windows x64 release, Godot 4.7.2 .NET, Compatibility renderer, OpenGL 3.3 and Intel driver 26.20.100.7870. The game rendered to a window positioned off screen with VSync and the usual 60 FPS limit disabled, using dummy audio. The reported rates measure rendering throughput. Each frame advances the simulation by 1/30 second. After 60 warm-up frames the game records 450 consecutive frame intervals. The order frames are 65, 169, 272 and 374. The average rate is 1000 divided by the mean frame interval in milliseconds. The 99th percentile describes a slow frame, and the last column records the single longest frame.

These short runs vary with background load and clock speeds. They measure the additional work of firing at the city in this release. They do not isolate the cost of the new features while idle, cover every zoom level or predict the cost of a larger RTS battle.

## How it works

The ports have **122 target sites**. Port Azure contains 13 civic sites and 27 additional structures. Saffron Bay and Bellhaven each have 13 civic sites and 28 additional structures. Each named civic complex acts as one target. Row houses, storehouses and individual tank lots have separate geometry. Trees, street furniture, the fleet and units are outside this system.

* **Selection.** The game projects building triangles onto the isometric map, resolves the frontmost hit and interpolates the 3D point. Press **V** to select a warship or click the ship itself.
* **Flight.** The missile starts on the moving vessel and follows an animated climb, cruise and descent to the chosen surface. The carrier and fighter sequences remain independent.
* **Breakup.** A background worker cuts the original textured triangles along shared oblique planes. The renderer uploads the pieces in batches while the projectile is in flight. The impact point controls the timing and direction of ejection. The Finance tower has 643 moving sections and the City Center has 864.
* **Lighting and smoke.** Six procedural density volumes supply the light, heat and opacity fields. A shader animates their expansion and cooling. A flash lights adjacent facades and the ground. Dust and small fires fade over time.
* **Settlement.** The moving mesh gives way to a smaller pile of rubble sampled from the original structure. Production, upgrades, the shipyard and customs income respond to the damage. **L** restores the buildings and leaves your fleet and treasury alone.

The falling sections use gravity, rotation and a timed failure sequence. They do not run a structural engineering simulation or collide independently with adjacent buildings. Each successful attack destroys a whole site. There are no persistent half-destroyed buildings or chain reactions. The sunlight mask approximates the removal of the original baked shadow.

## Verification

All **335 checks** passed at 1366 × 768 from a fresh extraction of the Windows ZIP. They covered 161 naval checks, 62 flight checks, 28 carrier checks and 84 port checks. The 161 naval checks also passed at 1920 × 1080. They exercise selection, both launchers, precise contact, staged geometry upload, pause, switching ports, production, restoration and destruction of every site. Accelerated checks advance the simulation directly. The 19-second video and 14 full-resolution stills were rendered separately from the release build.

From the project directory, run one command at a time in PowerShell.

```powershell
.\build\breakwater\Farwater.exe -- --modern --strike-check
.\build\breakwater\Farwater.exe -- --modern --bridge-check
.\build\breakwater\Farwater.exe -- --modern --flight-check
.\build\breakwater\Farwater.exe -- --check
.\build\breakwater\Farwater.exe --windowed --resolution 1366x768 --disable-vsync --audio-driver Dummy -- --modern --benchmark --peace
.\build\breakwater\Farwater.exe --windowed --resolution 1366x768 --disable-vsync --audio-driver Dummy -- --modern --benchmark --bombard
```

Append `--fullhd` or `--economy` to a benchmark command for the other configurations. Set `--out=PATH` to save a separate timing file per run.

[Watch the strikes](strike.mp4) · [Inspect the screenshots](gallery.html) · [Try the controls](play.md)
