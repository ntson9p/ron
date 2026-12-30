# Farwater Arc · Tests and performance

[Interactive comparisons](gallery.html) · [Recorded strikes](arc.mp4) · [Controls](play.md) · [Building with wings](architecture.md)

## What changed

**Distant detail.** The engine tests visibility against the isometric camera and the water reflection when a wall is cut. It uploads the union of the visible triangles as a compact mesh. Separate zoom thresholds prevent rapid toggling at the transition. Inspection and close views use the detailed model. The game keeps the full mesh for picking and subsequent shots, so there is a memory cost for keeping both versions. Any future rotating map camera would require another visibility strategy.

**Building sections.** Saffron court, the Mariners’ college and the Freight exchange each have three sections generated from [the catalog](../../tools/blueprints.json). A section can override its base pattern's dimensions, floor heights and materials. A single hit can cross the join between sections. The city baker records the geometry ranges and transformations and the game recovers them without a script for each new building. Generating and lighting each of the three cities took 12.7–13.5 seconds here, excluding tool compilation.

**Structural integrity.** A grid of vertical load paths tracks the facade and internal supports up through each floor. A damaged bay can transfer its load to another support, with a longer span allowed between opposing supports. Frame material affects the span and the resistance of the supports. Unsupported areas are split along irregular boundaries. Detached pieces keep the original positions, texture coordinates and materials, tip after a short delay, then fall and raise dust. The simulation uses approximate load paths, gravity and simplified debris landing. It does not solve forces between every brick or simulate collisions between every falling section.

**Lighting.** A height map viewed from the sun stores permanent scenery such as trees. Each hit updates the affected building's contribution using its full surviving geometry. Recombining contributions from the other buildings keeps overlapping shadows. The shader compares the original and surviving heights and filters visibility at the ground, walls and exposed rooms. It estimates indirect light near openings. The sun direction stays fixed. Lighting updates at the mesh change, so tumbling pieces and loose rubble have approximate shading. The original sky lighting remains baked.

## Three controlled cases

The support tests struck a low corner. The warehouse received a second shot on the adjacent wall when the first was bridged by the steel frame. Counts represent the simulation's support samples and groups of falling triangles. The retained area includes hidden faces. It is a fraction of the original mesh surface, independent of the building's hit points.

| Property | Hits | Lost support paths | Falling groups | Surface retained | Sun samples reaching deeper | Newly clear to ground |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| [Caravan house](caravan-after.png) | 1 | 4 | 19 | 84.4% | 598 | 383 |
| Guild house | 1 | 5 | 26 | 83.4% | 573 | 421 |
| [Bonded warehouse](bond-after.png) | 2 | 3 | 14 | 89.5% | 483 | 443 |

The sunlight counts compare the height maps before and after the cuts. They are samples in the sun's projection. They do not indicate a change in the brightness of the entire image.

## Measured overview performance

Windows release, Godot 4.7.2 .NET, OpenGL Compatibility, Intel UHD Graphics 620, 1366 × 768. The uncapped benchmark uses 60 warm-up frames and measures 450 wall-clock frame intervals for each run. The camera stays at the Bellhaven overview. To repeat the original Atlas workload it fires once at each of the original 28 properties and allows explosions to settle. The new college remains in view. All runs use the same city and simulation clock advances.

| Run in order | FPS | Median ms | 95th percentile ms | 99th percentile ms |
| --- | ---: | ---: | ---: | ---: |
| Full geometry 1 | 27.5 | 36.23 | 38.20 | 40.86 |
| Automatic detail 1 | 38.3 | 25.83 | 28.73 | 29.60 |
| Economy | 98.1 | 10.08 | 11.32 | 11.74 |
| Automatic detail with breach sunlight off | 42.4 | 23.42 | 26.20 | 26.98 |
| Automatic detail 2 | 39.6 | 25.19 | 27.27 | 28.96 |
| Full geometry 2 | 27.6 | 36.13 | 39.26 | 41.73 |
| Intact | 47.8 | 20.59 | 23.45 | 24.10 |

The automatic mesh drew **128,393 of 594,715 triangles** on the 28 damaged properties, a 78.4% reduction. Pooling the two runs of each mode yields 27.55 FPS at full geometry and 38.95 FPS at automatic detail, a 41% gain. The full geometry comparison forces detailed damaged meshes at the overview. It is distinct from the **Full detail** graphics preset, which still chooses geometry automatically. Economy also disables several other effects. The normal game caps the frame rate at 60 FPS.

[Raw overview timings in ms](timings.csv) follow the table order. Run the following command from the extracted Windows folder. Append `--full-ruins`, `--economy`, `--baked-only` or `--peace` to reproduce each comparison. Remove `--legacy-street` to include the college among the damaged buildings.

```powershell
.\Farwater.exe --windowed --resolution 1366x768 --disable-vsync --audio-driver Dummy -- --modern --benchmark --clear --street --legacy-street
```

## Live barrage

Two warships each fired three times at the Finance tower and Customs house in the same camera view. These 450-frame runs include launches, mesh preparation, impacts and blast effects. The intact comparison uses the same camera without firing. These are separate from the overview tests and use the two custom modern landmarks. The --clear switch keeps the aircraft battle out of these runs.

| Port Azure | FPS | Median ms | 95th percentile ms | 99th percentile ms | Slowest frame ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Intact | 41.6 | 23.82 | 26.07 | 27.78 | 30.24 |
| Six hits | 33.1 | 31.24 | 34.22 | 36.36 | 42.60 |
| Six hits, Economy | 68.8 | 14.25 | 19.45 | 22.76 | 28.61 |

[Raw barrage timings in ms](barrage.csv) use the same frame numbering as the overview. Replace `--street --legacy-street` with `--paired` in the command above. Use `--peace` to measure an intact scene or `--economy` for the low preset. Each condition has one run. None of the 1,350 measured intervals exceeded 50 ms.

## Coverage and remaining limits

- The 71 catalog properties (29 medieval, 29 Enlightenment, 13 modern) and two custom modern landmarks support local damage. The other 52 of 125 targets retain the older collapse effect.
- The compiled Windows game passed all placement checks, including shots at each section of the three assemblies, independent meshes, zoom switching, port changes and repairs. Three controlled collapse tests check actual motion, cleanup, shadow changes, city persistence and repair. The warehouse test verifies that the first hit leaves the span standing.
- The regression runs passed 41 Customs, 34 Finance, 164 naval, 84 city, 64 flight and 28 carrier checks. This includes targeting every property and switching the graphics options on and off. Five offline tests cover invalid designs, repeatability, layout connections, catalog coverage and 312 generated exterior variants.
- The ZIP contains 193 files matching the finished export, including controls and notices. The archive was extracted and byte-compared before the release tests. The build folder occupies 361.8 MB. The ZIP is 180.2 MB.
- The benchmark quantifies one district on this PC. It cannot establish how hundreds of simultaneously damaged buildings will perform. The game still spends CPU time cutting meshes, stores the detailed meshes and updates the city sun texture on impact. The seven most recent hits retain long-lived debris. Interrupted or repeated hits can replace an earlier falling section. Damage persists across port changes for the session.
- The builder supports adjoining rectangular wings and pitched or flat roofs. No rule yet generates a curved wall, merges a shared staircase or infers the inside of an arbitrary imported mesh.

To rerun the most relevant checks, use `python -B tools/test_blueprints.py -v` in the repository. In the game folder run `.\Farwater.exe -- --modern --patterns-check` or `.\Farwater.exe -- --modern --clear --support-check`. Capture the illustrated test with `--support-view` in place of `--support-check`. The full renderer is needed for the tests that read back graphics data.
