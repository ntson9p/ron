# The Trading Ports · Windows measurements

Tested on 27 December 2026 with the Windows x64 release, Godot 4.7.2 .NET, OpenGL Compatibility, Intel UHD Graphics 620 and graphics driver 26.20.100.7870.

## Frame times

| City | Resolution | 3D anti-aliasing | Average FPS | Median ms | 95th percentile ms | 99th percentile ms |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| Saffron Bay | 1366 × 768 | 2× MSAA | 80.8 | 11.97 | 13.76 | 14.48 |
| Bellhaven | 1366 × 768 | 2× MSAA | 88.6 | 11.08 | 12.49 | 13.26 |
| Port Azure, run 1 | 1366 × 768 | 2× MSAA | 74.0 | 13.10 | 17.09 | 21.25 |
| Port Azure, run 2 | 1366 × 768 | 2× MSAA | 68.2 | 14.07 | 18.79 | 22.63 |
| Port Azure, run 3 | 1366 × 768 | 2× MSAA | 67.8 | 14.76 | 18.51 | 20.40 |
| Saffron Bay | 1366 × 768 | Economy, off | 122.2 | 7.84 | 9.74 | 10.74 |
| Saffron Bay | 1920 × 1080 | 2× MSAA | 41.2 | 23.62 | 27.77 | 29.32 |

Each row represents one run with six ships, the interface and the active town. The test warms up for 60 frames and measures the next 450 wall-clock frame intervals. The simulation advances by 1/30 second per frame to keep motion reproducible. Frame 230 brings the City Center into view and frame 360 restores the overview. The window is offscreen with GPU rendering enabled, VSync disabled, a dummy audio driver and no frame cap. Ordinary play targets 60 FPS. Display presentation, sound, laptop power state, longer sessions and larger fleets can change performance. Press **P** for the live rate or **E** to disable 3D MSAA.

## Checks

The release passed all 84 [scripted checks](../../src/TideChecks.cs) at 1920 × 1080. The extracted Windows package passed the same set at 1366 × 768 and the earlier North Quay combat test. Coverage includes selecting buildings and vessels, upgrades, ship commissioning, orders, anchoring, switching cities, camera projection, orbiting meshes, pausing and resetting one port. The traffic test advances two simulated minutes per port with seven ships. Each hull uses five circles for spacing. Their closest measured overlap was 0.43 map units, within the 2.5-unit tolerance. Very tight traffic can still give small intersections.

Blender 5.3.1 reopened all three editable scenes. The [gallery](gallery.html) contains 24 full-HD captures from the exported game. The [tour](tour.mp4) is a 30 FPS fixed-step recording. The art is designed for the isometric view. Static sunlight and tree shadows are baked, and detailed foliage comes from textured cards. Inspecting a model at close range reveals simplified small details.

The updated Port Azure averaged 67.8 to 74.0 FPS across three runs. Saffron Bay and Bellhaven were measured earlier on the same hardware. Their assets and game code stayed unchanged through the Port Azure revision. This timing difference limits direct comparisons between towns.

[Frame times for all seven runs in milliseconds](timings.csv)

## Repeat a run

Run from the project root in PowerShell. Each benchmark saves a timings.csv in the specified output folder. Use a unique folder for each run.

```powershell
$game = (Resolve-Path build/cities/Farwater.exe).Path
$options = '--position -3000,-3000 --windowed --resolution 1366x768 --disable-vsync --audio-driver Dummy'
Start-Process -WindowStyle Hidden -FilePath $game -ArgumentList "$options -- --check --fullhd --out=checks" -Wait
Start-Process -WindowStyle Hidden -FilePath $game -ArgumentList "$options -- --benchmark --out=medieval" -Wait
Start-Process -WindowStyle Hidden -FilePath $game -ArgumentList "$options -- --benchmark --bellhaven --out=enlightenment" -Wait
Start-Process -WindowStyle Hidden -FilePath $game -ArgumentList "$options -- --benchmark --modern --out=modern" -Wait
Start-Process -WindowStyle Hidden -FilePath $game -ArgumentList "$options -- --benchmark --economy --out=economy" -Wait
Start-Process -WindowStyle Hidden -FilePath $game -ArgumentList "$options -- --benchmark --fullhd --out=fullhd" -Wait
```
