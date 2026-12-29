# Kiln · Port Azure Customs house

[Compare the openings](gallery.html) · [Watch three strikes](kiln.mp4) · [See both buildings](both.png) · [Controls](play.md)

## Decision

Keep the local mesh cutter. It transferred from the Finance tower to the Customs house without a library of prebuilt damaged models. The extra work went into the new building's construction, materials and attachment points. For the next expansion I would use a few parameterized building families, starting with the repeated storehouses, and measure a crowded street before planning the whole city.

The trial used the existing original building models and free tools. There were no purchases. AI billing and token counts are unavailable. Converting a new architectural family still requires modeling and visual testing. The masonry implementation is in one new source file, `src/TideMasonry.cs`, with shared changes to damage state, the shader, fragment rendering, input, tests and the HUD.

## What transferred

* The game picks the nearest surviving triangle under the cursor. A second missile can travel through an existing opening.
* While the missile is in flight, the same worker cuts the original mesh against the combined impact volumes for that building. The game uploads geometry in batches and swaps it at contact. It preserves the original texture and lightmap coordinates on surviving surfaces.
* The port stores the two damaged meshes separately by building ID. Picking, crown production, the inspector, switching ports and restoring the city use those meshes. One building's hits do not cut the other.
* The existing missile, flash, smoke and fire effects still operate at the contact point. The two designs use different damage radii and fragments.

## What required new work

The Customs house has two floors, a projecting stone portico, a hipped copper roof and a central cupola. Its new interior has a floor slab, cross walls, doorways, counters, joists and sloping rafters. The exposed masonry is generated in staggered courses near the breach. Cut edges vary by material. Some fractures follow the horizontal mortar joints. The roof has seams and weathered copper shading, and the exposed timber and masonry have different finishes.

The game samples up to 128 fresh cut edges per impact. These provide locations and materials for a mix of tumbling bricks, loose fill, stone blocks, wood and folded copper. The game uses instanced fragments and analytic flight paths, with a short bounce, dust and contact shadows. Fragments enter the scene at different times. Debris from the seven latest impacts stays visible while the underlying openings persist throughout the current session.

The cupola, chimneys and flagpoles have small support tests. When too few points around a supporting ring survive, the game removes the upper portion. This is a local visual rule. It does not calculate structural loads, debris collisions or progressive floor collapse. Repeated extreme damage can leave unsupported sections elsewhere. Ground lighting is still baked. Fragments represent the lost material and their shapes are approximate. Other targets keep their earlier whole-building collapse.

## Geometry results

| Shot sequence | Source surface retained | Triangles on the resulting Customs house |
| --- | ---: | ---: |
| [Canopy and front wall](after.png) | 96.0% | 19,907 |
| [Then side wall](pair.png) | 91.9% | 31,611 |
| [Then copper roof](three.png) | 87.7% | 40,355 |
| [Same spot twice, separate trial](repeat.png) | 94.5% | 21,285 |
| [Corner only](corner.png) | 96.4% | 17,645 |
| [Cupola only](cupola.png) | 97.4% | 14,473 |

The first hit moved the nearest visible surface at the same pixel 10.22 map units deeper into the building. The untouched side and roof stayed at their original depths. Surface retention measures the original model, including hidden faces, and affects production. It is not a measure of structural strength. Triangle counts include the newly exposed interior.

## Performance on this PC

Godot 4.7.2 .NET Windows release, Compatibility renderer, Intel UHD Graphics 620, OpenGL 3.3. The normal frame limit, VSync and audio output were disabled for measurement. Each run used 60 warm-up frames followed by 450 wall-clock frame intervals. The simulation advanced 1/30 second per frame. The air battle was off for the matched runs and captures. It remains available in the playable build.

| Customs close-up | Detail | Scenario | Average FPS | Median ms | 95th ms | 99th ms |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| 1366 × 768 | Full | Intact | 43.0 | 23.08 | 27.70 | 30.59 |
| 1366 × 768 | Full | Three strikes | 38.4 | 25.91 | 33.07 | 37.13 |
| 1366 × 768 | Economy | Three strikes | 78.6 | 12.49 | 18.07 | 21.02 |
| 1920 × 1080 | Full | Intact | 24.1 | 41.19 | 45.08 | 46.55 |
| 1920 × 1080 | Full | Three strikes | 22.2 | 45.06 | 48.47 | 52.15 |

Each close-up setting was tested once. The measurements include the entire scene, missile flight, particles, cutting, uploads and rubble. Run-to-run variation matters, especially for small differences. On this PC, 1366 × 768 with Economy enabled gives the most headroom.

### Both buildings in view

The wide view holds both buildings on screen at full detail, 1366 × 768. Two warships fire together three times, for a total of six strikes. Each run uses the same camera and shot timings. I reversed the order in the second pair because the first intact run was unusually slow.

| Run | Intact average FPS | Under fire average FPS |
| --- | ---: | ---: |
| 1 | 35.7 | 38.2 |
| 2 | 41.4 | 38.0 |
| 3 | 42.7 | 39.0 |
| Median of run averages | 41.4 | 38.2 |

The median difference is 3.2 FPS. The overlap between the two sets of measurements limits the precision of that estimate. A whole city of damaged buildings has not yet been tested.

## Reproducing the runs

Launch from the extracted Farwater folder with the following command.

```powershell
.\Farwater.exe --windowed --resolution 1366x768 --disable-vsync --audio-driver Dummy -- --modern --benchmark --clear --customs
```

Add `--peace` to suppress firing, `--economy` for the lower graphics setting or `--fullhd` for 1080p. Use `--paired` instead of `--customs` for the wider view. The test issues firing orders on frames 65, 202 and 338. The game checks that the expected number of hits landed before saving the results. [Raw frame intervals in milliseconds](timings.csv) contain the five close-ups in table order followed by the six wide-view runs in execution order.

## Verification

The Windows executable extracted from the ZIP passed 410 checks. The Customs checks cover two independent meshes, front, side and roof picking, material samples, repeated shots, resting debris height, production changes, separate attacks in flight during a port change, local support failure, restoring both buildings and cancelling orders. They also passed at 1920 × 1080. The [gallery](gallery.html) and [33-second recording](kiln.mp4) were captured in the release build. The movie was recorded at a fixed simulation rate of 30 FPS. The performance table was measured separately.

| Test arguments | Passed |
| --- | ---: |
| `--customs --breach-check` | 41 |
| `--breach-check` | 34 |
| `--strike-check` | 161 |
| `--flight-check` | 62 |
| `--bridge-check` | 28 |
| `--check` | 84 |
