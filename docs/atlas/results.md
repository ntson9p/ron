# Atlas · Destruction tests and cost

[Compare all 13 designs](gallery.html) · [Watch the three ports](atlas.mp4) · [Build a new design](building.md) · [Play guide](play.md)

## What the investment buys

The new generator supplies 68 independently damageable buildings from 13 designs. The earlier Customs house and Finance tower keep their special structures. Together that gives 70 targets with local damage among the 122 targets in the three ports. The other 52 use the earlier whole-building collapse.

| Port | Era | Catalog placements | City generation and lighting |
| --- | --- | ---: | ---: |
| Saffron Bay | Medieval | 28 | 12.8 s |
| Bellhaven | Enlightenment | 28 | 12.4 s |
| Port Azure | Modern | 12 | 13.2 s |

Times are for a complete port on this computer, excluding compilation of the lighting tool and Windows export. Rebuilding once after a batch of edits spreads that cost over all edits. The Windows folder grew from about 354.6 MB in Kiln to 358.1 MB in Atlas, including controls and notices. The new ZIP is 178.6 MB. No paid assets or services were purchased. These measurements do not include human design time or a charge for AI tokens.

**Test of adding a design.** In a separate copy I added the [Quay granary](building.md) and changed one placement in the JSON. Port Azure rebuilt in 12.7 seconds. The same game assembly passed the headless test for 68 placements and 14 patterns, including the extra granary. Its two hits left 95.6% and 92.7% of the original surface area. The shipped catalog keeps its original 13 patterns.

A typical new house or warehouse now takes a short description, placement and visual review. A castle with round towers or an imported cathedral still needs new rules. The largest saving comes from using each new shape or material rule many times.

## What changes at impact

The intact exterior and its structural description are generated together. The first impact computes a cut in the building's local coordinates. It exposes generated floors, beams, rooms or storage racks, and roof framing. Materials affect the cut, rim and flying chips. Brick and stone units are detailed near the breach. The rest of the wall can stay continuous. Further hits rebuild the affected building with its earlier cuts included, and picking follows the damaged geometry.

The table reports remaining original surface area including hidden faces, followed by triangle count on the damaged building. Surface area is a geometric measure. It does not measure structural safety, hit points or how much of the facade the camera sees.

| Example | Wall hit | Wall and roof hits |
| --- | ---: | ---: |
| [Caravan house](caravan-roof.png) | 96.0% · 11,371 | 88.5% · 17,679 |
| [Guild house](guild-wall.png) | 94.9% · 13,170 | 92.7% · 16,672 |
| [Bonded warehouse](bond-roof.png) | 96.0% · 15,006 | 93.1% · 20,383 |

## Performance on the Intel UHD Graphics 620

Godot 4.7.2 .NET, Windows x64 release, OpenGL 3.3 Compatibility, 1366 × 768, uncapped, with the Bellhaven overview and clear weather. The intact and damaged runs used the same camera and clock advances. Each damaged run fired once per catalog building and advanced time to let the effects settle. The resulting 28 meshes contained 315,307 triangles. After 60 warm-up frames, each run measured 450 consecutive wall-clock frame intervals with a fixed simulation step.

| Run in order | Average FPS | Median ms | 95th percentile ms | 99th percentile ms |
| --- | ---: | ---: | ---: | ---: |
| Intact | 49.5 | 20.09 | 21.89 | 22.83 |
| 28 damaged | 38.6 | 25.95 | 26.94 | 28.23 |
| 28 damaged | 38.0 | 26.16 | 28.41 | 30.04 |
| Intact | 50.1 | 19.81 | 22.24 | 22.83 |
| 28 damaged, Economy | 86.0 | 11.49 | 12.60 | 13.00 |

[Raw frame intervals in milliseconds](timings.csv) are in run order. The two standard runs averaged 49.8 FPS intact and 38.3 FPS damaged, about a 23% drop. Use **E** for Economy on this machine. The benchmark removes the normal 60 FPS cap. These numbers describe sustained drawing cost after explosions settle. They do not establish peak frame time during an impact or performance with hundreds of simultaneous ruins.

To repeat it from the Windows build folder, run the following command. Add `--peace` for the intact comparison or `--economy` for the lower preset. The street benchmark selects Bellhaven automatically.

```powershell
.\Farwater.exe --windowed --resolution 1366x768 --disable-vsync --audio-driver Dummy -- --modern --benchmark --clear --street
```

## Checks completed

- Four [offline tests](../../tools/test_blueprints.py) covered invalid inputs, deterministic generation, catalog coverage and 312 generated exteriors (24 variations per design). They checked coordinates, heights and roof attachment ranges. These variants were built individually.
- The extracted Windows build passed [all 68 placements](../../src/TideArchitectureTest.cs) with simulated tour and targeting input. First hits left 89.0–97.5% of original surface area for the tested points. Checks included real openings, fragments, additional hits on all 13 designs, distinct meshes, persistence across port switches and repair in all three ports.
- The same build passed 410 other checks. The breakdown was 41 Customs house, 34 Finance tower, 62 flight, 28 carrier, 161 naval and 84 city checks. The naval suite struck every target in all three ports.

## Remaining limits

The game tests local support for roof fittings and approximates fragment motion. There is no full structural load simulation. The original baked lighting and shadows can remain visible around an opening. Only the latest seven impacts retain long-lived rubble piles. Damage persists during port changes in the current session.

For a much larger city, the next performance step is to simplify damaged buildings at a distance, keeping detailed interiors and masonry close to the camera. Measure impact frame times separately before increasing the number of concurrent strikes.
