# North Quay · 3D building study

[Compare both versions](compare.html) · [Watch the tour](tour.mp4) · [Opening view](base.png) · [In combat](combat.png) · [Impact](strike.png) · [Aftermath](damage.png) · [Controls](play.md)

## What to look for

The everyday camera is the original isometric view. Look at the shadows from the observation towers, how the two gates span the roads and how a moving vehicle disappears behind a building. The 3D buildings now write their own depth. The game skips the 80 silhouette surfaces used by the previous scene.

Press **I** to inspect the headquarters. Each view uses the same mesh data as the battle. Drag to see the back, tilt down to see roof machinery or zoom in with the wheel. The isolated viewer keeps all facilities intact, even when the active battle has destroyed one. Use **Esc** to go back.

| Key | View | Detail |
| --- | --- | --- |
| F3 | [Headquarters](hq.png) | Communication dishes, roof rails, helipad and double entrance |
| F4 | [West gate](gate.png) | Guardrooms, supports, portcullis, wire and floodlights |
| F5 | [Coastal radar](radar.png) | Sweeping dish, two gallery levels and fenced perimeter |
| F6 | [Motor pool](hangar.png) | Three service bays, shelving, drums and roof vents |
| F7 | [Waterfront](city.png) | High-rise offices, aerial mast and residential streets |
| F8 | [Radio relay](relay.png) | Aerials, roof equipment and striped stack |

### Fidelity and tradeoffs

At the battle camera distance the 3D silhouettes and depth are convincing. The reference retains finer irregularity in its small-scale material detail. The concrete texture, glass reflections, repeated office façades and angular roadside trees look more stylized at viewer magnification. The roads, bridges, coastline, sandbags and some trees are part of a flat terrain image. Unrestricted rotation is available in the model viewer.

The [authoring pipeline](artwork.md) produced 17 mesh groups with 115,002 faces and 210,042 triangles including four rubble groups. The undamaged set has 183,898 triangles. The packed geometry and daylight maps allow a fixed time of day. Ground shading fades around each destroyed facility. Some small shadows are approximate, especially on moving parts and rubble. The four targets tilt and sink into a cloud of debris as the game switches to modeled wreckage. Other buildings remain intact.

### Validation

Godot 4.7.2 .NET ran the Windows x64 release on the laptop's Intel UHD Graphics 620, OpenGL driver 26.20.100.7870. The release passed 44 automated checks at 1920 × 1080. A freshly extracted copy passed the same checks at 1366 × 768. They cover camera alignment, model count, orbit and zoom, restoration of the battle camera, orders, both gates, aircraft, boats, strikes, destruction, support loss, restart, victory and defeat. Blender 5.3.1 reopened the saved file and confirmed the camera, material slots, 17 groups, four hidden wrecks and the triangle count. The gameplay tour uses Godot's movie recorder at 30 frames per second. It runs for 850 frames including startup and shutdown.

### Performance

The uncapped tests used a GPU-rendered window off the desktop with VSync disabled and dummy audio. Each run measures 750 frame intervals after a 60-frame warm-up. The battle starts with 101 units. The script orders a formation, calls an air strike, zooms in, returns to the full map and destroys the radar and motor pool. The two scenes share the same executable and combat sequence. Economy mode turns off multisample antialiasing and the final color and edge filter while keeping the meshes. FPS is the reciprocal of mean frame time. The 95th percentile measures how long the slower frames took.

| Scene | Display | Detail | Mean FPS by run | 95th percentile ms by run |
| --- | --- | --- | --- | --- |
| North Quay | 1366 × 768 | Full | 38.0, 38.9, 38.6 | 32.49, 29.18, 30.35 |
| Breakwater | 1366 × 768 | Full | 36.4, 38.3, 43.2 | 31.08, 30.04, 29.87 |
| North Quay | 1366 × 768 | Economy | 54.6, 52.5 | 25.95, 24.52 |
| North Quay | 1920 × 1080 | Full | 31.0 | 37.52 |

The median of the full-detail runs at 1366 × 768 was 38.6 FPS for North Quay and 38.3 FPS for Breakwater. The difference is within run-to-run variation. These measurements cover one scenario on one machine. For a similar force size I would keep the 3D approach, retain the fixed light bake and use 1366 × 768 for play. Press **E** for smoother scrolling or larger battles. For checking fine architectural detail, the 1080p captures and model viewer are useful.

To repeat the test from the game directory, run the following in PowerShell. The game writes frame intervals to the specified directory and closes automatically.

```powershell
.\Farwater.exe --windowed --resolution 1366x768 --disable-vsync --audio-driver Dummy -- --benchmark --out=measurements
```

Add `--breakwater`, `--economy` or `--fullhd` after the double dash for the other modes. Change `--benchmark` to `--check` for the functional test or `--catalog` to save screenshots.

The Windows ZIP SHA-256 is `71802dfa28aac838bfc458030febc4149d8cc7fc6ca64a2389cba6fea8720f97`.
