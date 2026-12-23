# Iron Meridian · Five eras on the river

[Watch the 20-second tour](tour.mp4) · [Battlefield and controls](overview.png) · [Bridge fight](crossing.png) · [Play and build](../../README.md)

The tour was recorded in the extracted Windows game at 1366 × 768 with a fixed 30 FPS time step. The linked 1920 × 1080 stills are direct game captures. Use **Space** to pause, **F2** to hide the interface, and the following keys to see the same locations in the game.

| Key | View | Designs on the map |
| --- | --- | --- |
| F3 | [Ancient](ancient.png) | Columned temple and triumphal arch |
| F4 | [Medieval](medieval.png) | Fortified citadel and watchtower |
| F5 | [Renaissance](renaissance.png) | Domed cathedral and arcaded palazzo |
| F6 | [Modern](modern.png) | Twin-stack power station and glass office block |
| F7 | [Future](future.png) | Arcology, mech hangar and rail battery |
| F8 | [Titan](titan.png) | Follow a selected friendly heavy mech or find one near the middle of the map |
| V | [Pulse volley](engage.png) | Demonstration attack from both armies. Resume the simulation to see it move. |

![Renaissance cathedral on the east bank](renaissance.png)

### Materials and motion

The buildings use original Blender geometry. The Cycles materials simulate worn stone, tile, brick, concrete, metal and glass. Eleven editable scenes are in `build/meridian-models/`. The release includes the baked artwork. Each design uses an 832 × 832 color image and height map, plus a projected shadow map. The renderer reconstructs depth at the fixed camera angle so mechs can walk behind pillars and terrain can hide debris. A building splits into seven sections when destroyed.

The two classes of walking machines are real-time 3D meshes. Each has articulated hips, knees, feet, a weapon platform and recoiling guns. The legs solve for the current ground height while the upper body turns to aim. The larger Titan carries twin cannons and a shoulder pod. The armor shader adds panel seams, varying reflectivity, abrasion and restrained team markings. At a distance, simpler meshes reduce the cost of animating the formation.

The default battle has 72 Lancers, 10 Titans and five patrol aircraft. Keeping more space between the mechs makes their legs and weapons easier to see. The optional `-- --stress` setting increases the Lancer count to 300. Both modes use the same 42 building sites.

### Windows performance

**Start at 1366 × 768 with full detail on this laptop.** The game normally caps rendering at 60 FPS. The benchmark removes that cap to measure how much work each frame takes. The 1080p options fall below 60 FPS on this machine.

| Output and mode | Units | Mean FPS | Median ms | 95th percentile ms | 99th percentile ms | Frames over 16.67 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1366 × 768, full | 87 | 65.4 | 15.07 | 18.22 | 21.52 | 176 |
| 1920 × 1080, full | 87 | 46.2 | 21.32 | 26.91 | 33.64 | 726 |
| 1920 × 1080, F10 at 75% | 87 | 49.0 | 20.33 | 24.10 | 28.19 | 710 |
| 1920 × 1080, E for economy | 87 | 47.2 | 21.00 | 25.93 | 29.33 | 713 |
| 1366 × 768, full stress test | 315 | 51.9 | 18.97 | 23.22 | 29.08 | 672 |

Each row represents one uncapped run of the Windows x64 release on Intel UHD Graphics 620, OpenGL driver 26.20.100.7870 and Godot 4.7.2 .NET Compatibility. A GPU-rendered window ran offscreen with VSync disabled and dummy audio. After 60 warmup frames the test recorded 750 real frame intervals. The sequence includes two volleys, a formation move, 21 simultaneous building collapses and a vision toggle. These measurements exclude monitor presentation and speaker output. They describe a short battle sequence. Close-up views, background work and laptop power settings can affect results.

[Frame times in milliseconds](frames.csv) · [Commands to reproduce the tests](../../README.md#verification)

### Verification

- [51 checks at 1080p](checks.txt) covered selection, orders, paths, flight, destruction, reconstruction, capture, both outcomes and restart. One automated skirmish ended after 77.5 simulated seconds with the West ahead 100 to 78.1.
- [Extracted Windows package](zip-check.txt) and [315-unit scenario](stress-check.txt) passed their gameplay checks at 1366 × 768. The two ZIP files passed archive integrity checks. Blender 5.3.1 opened all [eleven archived scenes](models.txt) and verified their cameras, materials, render dimensions and geometry.
- All 45,738 sampled positions on the rotated foundations were seated, with a minimum margin of 0.120 m. The smallest separating gap between plots was 0.539 m.
- The [GPU test](measurements.csv) rendered each intact building in isolation at a fixed test scale. The terrain and foundation hid zero of the 5,034,683 reference silhouette pixels. Raising the test plane by 0.5 m hid 600,724 pixels, confirming that the comparison detects clipping. Compare the [citadel on its actual foundation](citadel-31.png) with a [one-metre grid on the same plane](citadel-31-grid.png). Other buildings, trees and units were hidden for this measurement.

Run `godot --path . --script res://tools/probe_estates.gd` after building and importing the project to regenerate the test in `build/meridian-probe/`.

### Limits of this prototype

The five architectural periods coexist on one map. The match uses bridge capture and has no age advancement. The camera can pan, track and zoom at a fixed angle. Close views can reveal the resolution of the building renders and seams in the mech geometry. Dense formations can overlap at the crossings. The destructible sections follow prepared motion and the shadows approximate a single sun direction. The previous build remains in `build/estates/`.
