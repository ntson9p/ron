# Farwater · Building alignment

Press **J** for the hill town and **F2** for an unobstructed view. Pause with **Space** and use the wheel to inspect the tower stairs, the market awnings and the foot of the castle wall. Hover over a building, press **B** and unpause to watch the site clear and rebuild.

[Old town at 1080p](oldtown.png) · [Battlefield](overview.png) · [Watchtower strike](strike.png) · [Collapse](collapse.png)

## Testing the plane under each building

[Open the interactive comparison](inspect.html) in a local browser. Select the castle, basilica or tower and slide the divider across the threshold.

The grid is a horizontal 3D plane at the elevation of the deck, with one metre squares aligned to each design. The gold line follows the outer footprint. The right column restores the real terrain and foundation. Both views isolate one building and hide other scenery, projected shadows, color grading and the interface.

| Level reference | Actual terrain and foundation |
| --- | --- |
| ![Castle grid](castello-grid.png) | ![Castle base](castello-base.png) |
| ![Basilica grid](basilica-grid.png) | ![Basilica base](basilica-base.png) |
| ![Watchtower grid](tower-grid.png) | ![Watchtower base](tower-base.png) |

For each of 42 placements, [the probe](../../tools/probe_estates.gd) copies the exact instance transform from the running game and centers the orthographic camera on it. The render covers 512 pixels per square building texture in a 720 × 672 viewport. A white silhouette uses the production alpha cutoff and depth calculation. A second draw adds an opaque surface and counts the pixels it hides.

| Test across 42 buildings | Earlier Aurelia | Current build |
| --- | ---: | ---: |
| Unobstructed silhouette pixels | 6,565,430 | 4,909,497 |
| Hidden by a level plane at the intended foot | 364,567 | 0 |
| Hidden by terrain | 450,994 | 0 |
| Hidden by terrain plus stone foundations | — | 0 |
| Hidden by a plane deliberately raised 0.5 m | — | 553,393 |

The raised plane occluded the lower part of every design. The earlier and current silhouettes differ in shape and area. Compare the fraction hidden within each run. The former terrain hid 6.87% of the sampled pixels. The new test found no clipping in these views. A silhouette test alone cannot detect a floating building, so the independent ground checks also sample the deck and the wall below it.

[Earlier measurements](../../work/grounding/measurements.csv) · [Current measurements](grounding.csv) · [Release checks](checks.txt)

The exported game checked 33 × 33 positions per site, 45,738 in all. Every sample landed at the correct deck elevation, clear of bridges and water. Soil remained at least 12 cm inside the vertical span of the masonry. The smallest separation along a separating axis between two decks measured 53.9 cm. The farmhouse by Mill Ford, a riverside battery, an exchange and an eastern farmhouse moved to give the buildings room.

## Windows measurements

The 1080p Windows x64 release passed 51 checks. The extracted ZIP also completed the Aurelia, Azure Strait and Three Bridges test runs. This included all three river crossings, targeting, the watchtower strike, movement through cleared rubble, rebuilding, a complete skirmish and a restart.

On this laptop the best starting setting is **1366 × 768 with full detail**. Press **E** for economy mode when playing at 1080p. It averaged above 60 FPS, but 303 of the 750 frames took longer than 16.67 ms.

| Resolution and detail | Mean FPS | Median ms | p95 ms | p99 ms | Frames above 16.67 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1366 × 768 full | 83.0 | 11.06 | 17.20 | 21.22 | 61 |
| 1920 × 1080 full | 49.5 | 19.83 | 26.15 | 31.18 | 599 |
| 1920 × 1080 economy | 62.6 | 14.75 | 21.71 | 24.42 | 303 |

The tests ran on Intel UHD Graphics 620 using OpenGL 3.3, driver 26.20.100.7870 and Godot 4.7.2 .NET Compatibility. Each configuration used one offscreen GPU-rendered window, dummy audio, a 60-frame warmup and 750 measured frames. VSync and the normal 60 FPS cap were disabled. The sequence includes two volleys, an infantry order, 21 simultaneous demolitions and a fog toggle. These short runs exclude monitor presentation and physical audio. Frame rates are lower than in the [earlier Aurelia tests](../aurelia/results.md). The machine's other workloads and power state can affect the comparison.

[Frame intervals](frames.csv) · [Extracted game checks](zip-check.txt) · [Azure Strait](strait.txt) · [Three Bridges](classic.txt) · [Benchmark commands](../../README.md#verification)

## How the buildings work

- Eleven original Blender models supply the buildings. Cycles renders them with the same orthographic tilt as the game, 0.59 radians. Each model supplies a 768 × 768 cutout, a linear height map, a 320 × 320 shadow mask and a placement record. The baked roof, stairs, shutters, signs and awnings require no real-time model lighting.
- At runtime each building uses a camera-facing plane. The shader reconstructs the hit distance along the camera ray from the baked height. This lets passing units, the ground and overlapping facades share the depth buffer. A shape mask also keeps clicks on transparent corners from selecting a building.
- A shallow cut and fill grades the hillside. Each foundation has a horizontal deck, individual stone caps and a retaining wall extending below the soil. Shadows follow the terrain triangles and the deck separately. Ground queries interpolate the same triangle split as the terrain mesh.
- Navigation uses the rotated outline of each deck. Destruction retains the base and fades the shadow as seven sections fall. Rubble opens for movement after two seconds. Rebuilding reserves the same footprint and waits for ground troops to clear it.
- The main camera supports pan and zoom at a fixed angle. Changing the angle requires rebaking the views. The height map stores the front surface at eight-bit precision. Destruction uses animated sections, 3D debris and effect sheets. Thin details can alias at long range. Counts here cover intact buildings at the tested zoom.

## Reproducing the assets and tests

The checked-in textures and placement records are sufficient to play. Blender 5.3.1 portable on Windows generated the source scenes. The generator uses the bundled Python modules. Run from the repository root. These commands regenerate the assets and overwrite the generated scenes, so save manual changes separately.

```powershell
$blender = 'D:\tools\blender-5.3.1-windows-x64\blender.exe'
& $blender --background --factory-startup --threads 3 --python-exit-code 2 --python tools/estates.py -- 0,1,2,3,4,5,6,7,8,9,10 16 768
dotnet build Farwater.csproj
godot --headless --editor --path . --import
godot --path . --script res://tools/probe_estates.gd --audio-driver Dummy --disable-vsync
```

Use the Godot 4.7.2 .NET console executable for `godot`. The final three Blender arguments select the model indices, sample count and resolution. Zero samples regenerates the data maps from the scripted geometry. Editable scenes go to `build/blender/`, the textures to `assets/estates/` and the generated placement data to `src/Estate.cs`. The probe writes `build/probe/`. The game ZIP contains the playable assets and runtime. The Blender files are separate.
