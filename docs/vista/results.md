# Farwater Vista · Large city performance

[Compare screenshots](gallery.html) · [Play the city](play.md) · [Measurements](measurements.csv) · [Frame timings in ms](timings.csv)

At full detail, the 192-hit city used **682–701 MB of resident memory**, down from **1,166–1,212 MB** in the two main reference runs. Graphics buffers fell by about 71%. Average throughput improved in both large damaged-city comparisons. The machine still ran below 30 FPS in this view.

## Windows measurements

These are uncapped Windows x64 release runs of Godot 4.7.2 .NET in Compatibility mode on Intel UHD Graphics 620 at 1366 × 768. The baseline uses the Arc renderer and damage code with the same new city and measurement harness. The two runs marked B were taken during the same follow-up session, with Vista running from the extracted ZIP. These are individual observations on one PC. Thermal state and background work were uncontrolled. Compare both rounds before estimating a speedup.

| Full detail | FPS | Median ms | 95th percentile ms | 99th percentile ms | Resident MB | Buffer MB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 192 hits, baseline A | 25.1 | 39.34 | 43.66 | 45.06 | 1,166 | 424 |
| 192 hits, Vista A | 25.7 | 38.70 | 45.19 | 47.98 | 691 | 123 |
| 192 hits, baseline B | 21.6 | 46.98 | 53.06 | 56.35 | 1,212 | 420 |
| 192 hits, Vista B | 27.1 | 37.21 | 43.61 | 47.16 | 682 | 121 |
| 192 hits, final ZIP | 29.6 | 33.83 | 35.53 | 37.82 | 701 | 123 |
| Intact large city, baseline | 31.1 | 31.87 | 35.14 | 35.92 | 728 | 88 |
| Intact large city, Vista B | 33.7 | 29.33 | 34.93 | 36.52 | 603 | 88 |
| 28 hits, baseline | 37.2 | 26.75 | 29.17 | 30.87 | 785 | 143 |
| 28 hits, Vista B | 37.3 | 26.48 | 30.66 | 34.83 | 664 | 101 |

The large city contains 192 locally damageable properties and 13 civic landmarks. The benchmark hits each property once. It advances the simulation by 18 seconds per property, lets the city settle and records 450 frame intervals. The 28-hit case uses the original Bellhaven layout, excluding the multi-wing college. The intact case advances the same clock without firing. **These timings cover a settled overview.** The tests exercise all the impacts but exclude their setup time, and do not represent 192 simultaneous explosions or a moving camera.

The final ZIP run is a third verification after the HUD fix. Its screenshot matched the reference and its peak working set through the memory sample was 733 MB. There was no third paired reference run.

For the large damaged city, managed allocations during preparation dropped from 2.38 GB to 1.01 GB. Live managed memory fell from about 223 MB to 114 MB. Draw calls fell from 450 to 308. Both versions kept 2,252,165 damage triangles for picking and drew 507,875 of them in the overview. The peak Windows working set through the sampling point was 702–721 MB in Vista. A separate baseline run during other development activity appears as `baseline_192_extra` in the raw data.

Memory uses decimal units. The CSV records bytes. Resident and peak come from the Windows process working set. Private bytes, Godot graphics buffers, textures and managed memory measure different, overlapping resources. Do not add them together. Allocated bytes include reclaimed objects. The profiler requests a managed collection before sampling live memory, outside the timed intervals. Normal play does not request this collection.

### Active bombardment in Port Azure

This independent test fires three pairs of rounds at the Customs house and Finance tower over 450 measured frames. It includes cutting, uploads, falling pieces, dust and sunlight changes. Carrier sorties are disabled in both builds to isolate destruction. The zoom and shot sequence are fixed.

| Run | FPS | 95th percentile ms | 99th percentile ms | Slowest ms | Frames over 50 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Baseline A | 31.5 | 36.88 | 43.64 | 52.06 | 1 |
| Vista A | 29.9 | 42.55 | 64.38 | 129.78 | 11 |
| Baseline B | 34.3 | 33.02 | 36.54 | 93.60 | 1 |
| Vista B | 36.1 | 32.25 | 35.80 | 51.82 | 1 |

The long stall in Vista A did not recur in Vista B. The runs do not establish a consistent gain for active bombardment. The 28-hit test also shows longer tail frame times in Vista. Profiling the slower frames during sustained battle is still worthwhile.

**Economy** ran the 192-hit case at 66.1 FPS uncapped with a 16.44 ms 95th percentile and 624 MB resident. This preset changes graphics settings. It is excluded from the full-detail comparisons. Normal play caps at 60 FPS.

## What changed

- The loader streams compressed port data from the game pack in 64 KiB blocks. Each shell stores a single decoded normal and paint value per face in CPU memory. CPU depth rasters reuse pooled storage.
- Damage meshes use indices to share vertices with identical position, normal, texture coordinates, color and scorch. Picking stores the original positions and triangle order separately. Larger meshes can fall back to the uncompressed position list. A later strike still uses the complete damage surface.
- The sea reflection pass skips buildings whose projected reflection lies well inland. The existing overview calculation still preserves the union of detail for the main and reflected views. The water, lighting, texture resolution and anti-aliasing settings are unchanged.
- In districts with more than 48 catalog properties, the game retains the overview, the authored shell and the ordered hit positions. As the camera approaches, up to two worker jobs reproduce high detail. The renderer accepts one completed plot per frame, prioritizing the center. A wider retention margin and 45 cold frames prevent repeated rebuilds near the screen edge. Moving or zooming abruptly can briefly show the distant version until detail is ready. Stale returns from repaired or replaced properties are discarded.
- The high-detail cache is view dependent. It does not impose a fixed cap on total RAM. Large visible areas at high resolution, multiple damaged ports and long histories of repeated hits can still increase memory use. Support and lighting data stay available across city changes.
- The CPU recomputes the affected sunlight rectangle using both the old and new shadow footprints, including overlapping roofs. The GPU still receives a full texture update. The validation switch compares the incremental result with a complete rebuild.

## Image checks

The intact, 28-hit and 192-hit overviews matched the reference PNGs exactly. Of 12 additional views across three eras, 11 were identical. One pixel out of 1,049,088 changed in the Guild house falling-debris frame, at (771, 357). The largest RGB-channel difference was 10 out of 255. No settled comparison differed.

Four saved close-ups of the Mariners’ college matched the same build with every detailed mesh kept resident. These cover the initial breach, a second wing strike, eviction and return, and switching to another port and back. The automated tour also tests ship inspection with a colliding plot ID, hit testing after eviction and repair while a worker job is pending. The comparisons cover fixed simulation ticks on this graphics driver.

## Regression checks

The original cities passed 71 placements across 16 designs. With the large Bellhaven variant, the three ports passed 234 placements across 20 designs with the full shadow comparison enabled. The suite also passed three support scenes and 415 checks covering city management, naval combat, the carrier, aircraft, the Finance tower and the Customs house.

The expanded run exposed an overlap between numeric ship and building IDs in the HUD. The final export checks selection type before reading production or inspection data. After that fix, the expanded run, the cache tour and the 84 city checks passed again. One earlier run issued a Godot shutdown warning about two objects. It did not recur in verbose reruns of either the reference or the optimized build. Its cause remains unknown.

## Reproduce

From the project root, run `python -B tools/construct.py Capital` to rebuild the optional scenario after catalog changes. The baked files are included. The default city bake continues to generate the three original ports. Export the Windows Desktop preset to `build/vista/Farwater.exe`. To include the launcher in a fresh export, copy `tools/Grand Bellhaven.cmd` beside the executable.

Run `.\tools\measure-city.ps1 -CheckDetail` in PowerShell. Supply `-Game` to point at another Vista export. The script writes captures, logs and frame intervals to a new folder under `build/measurements`. The close-up comparison requires byte-identical PNGs on the same machine. For a manual test, run `.\build\vista\Farwater.exe -- --capital`.

The CSV header labels each test. A and B are chronological samples within a workload. The timings file has one row per measured interval. FPS is 1,000 divided by the mean interval in milliseconds. Percentiles use the engine's sorted frame indices 225, 427 and 445, counting from zero.
