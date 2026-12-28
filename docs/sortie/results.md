# Port Azure · Windows measurements

The December 28, 2026 test used the Intel UHD Graphics 620 in this PC, OpenGL driver 26.20.100.7870 and the Windows x64 release of Godot 4.7.2 .NET in Compatibility mode.

| Resolution | Preset | Average FPS | Median ms | 95th percentile ms | 99th percentile ms |
| --- | --- | ---: | ---: | ---: | ---: |
| 1366 × 768 | Full detail | 54.0 | 17.83 | 20.73 | 21.89 |
| 1366 × 768 | Economy | 129.6 | 7.10 | 9.66 | 10.20 |
| 1920 × 1080 | Full detail | 28.6 | 34.46 | 40.29 | 42.62 |

For this PC, use the default 1366 × 768 window for play. **G** opens individual controls. **E** switches the preset. **P** shows the live frame rate. Full detail enables the reflection view, 2× MSAA, ship ripples, glints, depth of field, daylight contrast, bloom and vignette. Sunset is optional. Economy keeps ripple effects. The air battle is active in both presets.

Each row comes from one run with an offscreen rendered window, VSync off and dummy sound. The test discards 60 warmup frames and measures 450 real frame intervals. Simulation advances 1/30 second per frame. The test starts at the harbor overview, zooms to the City Center on frame 230 and restores the overview on frame 360. The sample includes the opening launches and attacks. The [flight video](flight.mp4) uses fixed-step recording and includes the full landing sequence. Interactive play caps output at 60 FPS. Other applications, battery state and sustained temperatures can affect results.

[Raw frame times in milliseconds](timings.csv) · [Test code](../../src/TideChecks.cs)

## Checks

The flight suite checks model dimensions, graphics switches and presets, camera selection, flight path continuity, launch and recovery positions, gear and afterburner states, airborne and ground effects, and switching scenarios. The port suite covers selection, production, ship commissioning, trading, orders, orbit inspection, pausing, reset and ship spacing. The original 84 checks and 58 new checks passed at 1920 × 1080. The port checks used the development build and the flight checks also passed in the export.

Both suites passed again after extracting the distributed Windows ZIP to a fresh folder at 1366 × 768. The archive contains the executable, game data, .NET runtime files, controls and notices.

## Repeating the measurements

Run from the project root with the Windows release present. Each command writes its own timings.csv. Use `--flight-check` or `--check` in place of `--benchmark` to run the scripted checks. For the city suite omit `--modern` to start in Saffron Bay.

```powershell
$game = (Resolve-Path build/sortie/Farwater.exe).Path
$flags = '--position -3000,-3000 --windowed --resolution 1366x768 --disable-vsync --audio-driver Dummy'
Start-Process -WindowStyle Hidden -FilePath $game -ArgumentList "$flags -- --modern --benchmark --out=standard" -Wait
Start-Process -WindowStyle Hidden -FilePath $game -ArgumentList "$flags -- --modern --benchmark --economy --out=low" -Wait
Start-Process -WindowStyle Hidden -FilePath $game -ArgumentList "$flags -- --modern --benchmark --fullhd --out=hd" -Wait
```
