# Breakwater · Reference scene and Windows tests

[Watch the in-game tour](tour.mp4) · [Opening frame](base.png) · [Field close-up](field.png) · [Battle without interface](combat.png) · [Hangar hit](strike.png) · [After the attack](damage.png) · [Controls](play.md)

### From image to playable map

The opening view follows the supplied 16:9 image. The headquarters, two gates, hangar, radio relay, sandbags, radar installation, street network and river bridges anchor a 1344 × 756 coordinate system. The engine maps these screen positions onto a horizontal plane beneath an orthographic camera. Eighty additional depth surfaces let moving units pass behind walls and towers. A walkability grid covers the land and gate openings. Boats follow a separate water mask.

The [base scene](../../assets/harbor/base.png) and [damage scene](../../assets/harbor/rubble.png) were made using the built-in imagegen tool. The [prompt record](artwork.md) describes both edits. The lighting on the fixed scenery is baked into those images. Godot calculates warm directional light, cool ambient fill, surface variation, projected silhouettes and contact shading on the units. Moving flags, water, wakes, smoke and weapon effects run in the game. The radar, motor pool, headquarters and radio relay can independently switch to their damaged states beneath the smoke.

There are 101 units at the start. The nine classes are rifle infantry, mounted scouts, tanks, armored carriers, rocket trucks, supply trucks, helicopters, fighters and patrol boats. These use 3D meshes with batched rendering. The simulation steps at 30 Hz with interpolated positions, headings, wing bank, turret and gait animation. The command strip, minimap, targeting and resources respond to input.

This is a single skirmish with a fixed camera angle. It supports panning and zooming inside the pictured area. The unit positions and artwork approximate the source, and the interface uses live values. Close zoom reveals the finite resolution of the scenery. Vehicle paths use the center of each unit, so formations can overlap each other and scenery at tight turns. The map uses simplified collision and firing rules. Only the four mission facilities can be destroyed. The rest of the architecture is fixed.

### Release performance

Windows x64, Godot 4.7.2 .NET Compatibility, Intel UHD Graphics 620, OpenGL driver 26.20.100.7870. The game normally caps rendering at 60 FPS. Each uncapped run used an offscreen GPU-rendered window, VSync off, dummy audio, 60 warm-up frames and 750 measured intervals. The sequence issues a group order and a missile strike, zooms the camera, then destroys two facilities. A fixed simulation step makes the sequence repeatable. For the 1080p rows, the test copy used a native 1920 × 1080 viewport. In a resized 1366 × 768 viewport the engine's texture size report can include an extra scale factor. The FPS figure is the reciprocal of the measured mean frame interval.

| Output | Mode | Mean FPS | Median ms | 95th percentile ms | 99th percentile ms |
| --- | --- | ---: | ---: | ---: | ---: |
| 1366 × 768 | Full | 36.9 | 28.08 | 31.37 | 33.20 |
| 1366 × 768 | Economy | 50.8 | 19.13 | 26.87 | 27.66 |
| 1920 × 1080 | Full | 28.8 | 34.67 | 38.06 | 40.22 |
| 1920 × 1080 | Economy | 50.9 | 18.93 | 28.67 | 30.38 |

Full detail uses 2× MSAA and an additional color and edge smoothing pass. Press E for economy mode to disable them. These are short runs. Power state, other programs, audio and display presentation can change actual play performance.

[Frame timings](frames.csv) · [Extracted package checks](checks.txt) · [Full-detail rendering test](depth-full.txt) · [Economy rendering test](depth-economy.txt)

### Checks

- The Windows package passed ZIP integrity checks. The extracted game passed all 38 checks at 1920 × 1080. The checks cover camera alignment, pathfinding through both gates, water restrictions, selection, formation orders, minimap, flight, support costs, damage, loss, victory and restart.
- A scripted assault defeated the relay after 26.6 simulated seconds. With no player orders, two reinforcement waves arrived and the headquarters fell after 77.2 simulated seconds. This test exercises the rules and does not establish a balanced difficulty.
- In early runs on this GPU, the optional depth prepass intermittently left clear-color silhouettes over the buildings and units. Disabling that prepass resolved the problem in testing. A 36-second replay checked the rendered scene every 60 frames. Both full detail and economy passed all 18 samples. The final 550-frame H.264 video was decoded and scanned for the defect. It contains a scripted hangar hit and an interface toggle.
- The recording uses Godot's 30 FPS movie mode. Use the benchmark to measure performance.

### Reproduction

Run each command separately from the extracted game folder. Use the console build of Godot from the project root with the same arguments for detailed logs.

```powershell
.\Farwater.exe -- --check --fullhd --out=checks
.\Farwater.exe -- --catalog --fullhd --out=captures
.\Farwater.exe -- --tour --soak --out=depth
.\Farwater.exe -- --tour --soak --economy --out=depth-economy
.\Farwater.exe --resolution 1366x768 -- --benchmark --out=full
.\Farwater.exe --resolution 1366x768 -- --benchmark --economy --out=eco
.\Farwater.exe --write-movie tour.avi --fixed-fps 30 -- --tour
```

To reproduce the 1080p benchmark, use a separate copy of the game folder. Add an `override.cfg` beside the executable in that copy.

```ini
[display]
window/size/viewport_width=1920
window/size/viewport_height=1080
window/size/borderless=true
```

```powershell
.\Farwater.exe --resolution 1920x1080 -- --benchmark --fullhd --out=hd
.\Farwater.exe --resolution 1920x1080 -- --benchmark --fullhd --economy --out=hd-eco
```
