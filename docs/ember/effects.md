# Ember · Building the desert explosion test

[Watch and step through the sequence](index.html) · [Compare the smoke](smoke-comparison.mp4) · [Scene controls](play.md) · [Crossfire still](crossfire.png) · [Roof impact](roof.png) · [Frame measurements](frames.csv)

## What is known about Defilade

RBGames describes a custom three-dimensional particle generator and comparison with real explosion footage in [Defilade's Steam disclosure](https://store.steampowered.com/app/5246700/Defilade/). The developer also describes tuning a 3D render in [this development thread](https://www.reddit.com/r/RealTimeStrategy/comments/1wohq1d/adding_realistic_explosions_to_my_rts_game/). [The developer's demonstration](https://www.youtube.com/watch?v=M-q4i8NkcWQ) shows the effect in context.

The sources do not specify a public solver, particle counts, texture format, lighting equations or playback code. The implementation below is original to Farwater. It uses the uploaded desert image as a framing and color reference. The comparison was visual against the supplied screenshots. No footage or game assets were extracted.

## The bake

[EmberBake](../../tools/ember/Program.cs) advances seeded clusters of particles through space. Each stream expands quickly, slows and continues spreading while buoyancy lifts it. The smaller lobes turn through short arcs with independent directions and speeds. A multiscale noise field erodes their boundaries. Moving the sampling coordinates with each particle keeps fine detail attached to it. Narrow jets carry solids outward while a low layer spreads across the ground.

The generator splats the particles into a 512 × 512 × 304 density and heat grid aligned to the isometric view. It accumulates extinction along the sun direction, integrates emitted light and scattered sunlight toward the camera, and projects a separate shadow onto the terrain. This is a procedural optical simulation. It does not solve fluid pressure or structural forces.

Each family has 64 frames. The sample time in seconds for frame *i* is 0.021 × *i* + 0.0009 × *i*². Early frames capture the fast expansion. Later frames cover the slower dissipation. The three compressed assets total 24,750,815 bytes. At runtime the three RGBA sheets and three single-channel shadow sheets occupy about 194 MiB before driver overhead. This is the main memory tradeoff for avoiding live volume rendering. The assets load only in Ember.

## Smoke motion

The scene assumes still air. Each explosion and its shadow have a fixed origin. The previous version translated both with a single wind offset. This carried the base away from the crater, even though the cloud kept its width. The sand jets also shared a sideways launch bias. Both effects have been removed.

Buoyancy increases along each stream. The head rises fastest, the lower smoke trails behind, and individual eddies roll outward. A burning wreck releases smaller clouds from several points close to the fire. The [playback shader](../../assets/ember/volume.gdshader) estimates expansion around a fixed pivot and aligns adjoining frames before blending. Fine texture rises faster near the top.

The [comparison](smoke-comparison.mp4) shows the same impacts at normal speed and then half speed. The vertical lines in the replay mark the impact positions. The table shows how far the center of the primary smoke moved horizontally during its main rise.

| Effect | Previous range | Revised range | Revised base range |
| --- | ---: | ---: | ---: |
| Sand | 52.2 px | 5.4 px | 5.0 px |
| Fuel | 50.6 px | 1.1 px | 3.5 px |
| Masonry | 53.5 px | 2.5 px | 8.6 px |

These are estimates projected from the baked alpha maps to 1366 × 768, including the previous wind offset for the old build. They use the sizes and orientations of the impacts at 6.44, 5.39 and 2.44 seconds respectively. Each range measures the difference between the leftmost and rightmost opacity-weighted center on frames 16–48 (0.57–3.08 seconds). The base measurement uses rows 333–393 near the impact. Separately drawn dust, flames, debris and later emissions are excluded.

The offline `--verify` check tracks horizontal motion at the base and across the whole plume. It also checks that the center of opacity rises and that the width stays within 6% of its preceding peak during the main rise. Width is the root mean square horizontal distance from each row’s own center, weighted by opacity. The measured maximum width losses were 1.9% for sand, 0.9% for fuel and 5.4% for masonry.

## The live scene

[EmberTown](../../src/EmberTown.cs) builds the settlement, armor, infantry, and date palms as real 3D geometry. The camera is orthographic. [EmberLight](../../src/EmberLight.cs) rasterizes the triangles from the camera, above the map and along the sun direction. A click can therefore select a particular roof or the open street in front of it. The reference frame is at 2.79 seconds.

[EmberEffects](../../src/EmberEffects.cs) combines the sheets with layered illumination, fragments that arc and bounce, dust from their landing points, smoke trails, ground shadows, scorch marks, and residual fire. The playback shader interpolates opacity and premultiplied color between samples. The lens pass adds a short expanding distortion and slower heat shimmer. **G** toggles this pass. [EmberSound](../../src/EmberSound.cs) generates the shock, report, tail and reflections from noise and transients. The preview and game share the same sound data.

The terrain and vehicles are fixed test targets. An impact changes their visible lighting and surface color. The test range has no structural damage calculation or tank AI. Flight paths use a simplified ground plane for debris collisions. Smoke is view-dependent, so it can intersect a nearby wall at close range. The three effects share assets between instances, with variations in scale, orientation, debris paths and timing. At most ten recent impacts persist and two fuel sources emit secondary flames at once. These effects are isolated from the existing city modes.

## Rebuild and measure

Use the included assets directly or run the following commands from the project root using .NET 8.

```powershell
dotnet build tools/ember/EmberBake.csproj -c Release
dotnet tools/ember/bin/Release/net8.0/EmberBake.dll 0 1 2
dotnet tools/ember/bin/Release/net8.0/EmberBake.dll --verify
```

The three numeric IDs are sand, fuel and masonry. Supply only one ID to regenerate that family. The generator uses two worker grids and needs roughly 1.3 GB of scratch memory plus the atlases and .NET overhead. The offline check rerenders four frames per effect and compares both color and shadow bytes to the baked sheets.

Open [Ember.tscn](../../Ember.tscn) directly in the Godot .NET editor or run the Windows Desktop export with `-- --ember`. The export preset targets `build/ember/Farwater.exe`. Copy [the launcher](../../tools/Ember.cmd) beside the exported program for double-click startup.

```powershell
.\build\ember\Farwater.exe --windowed --resolution 1366x768 --disable-vsync --audio-driver Dummy -- --ember --ember-check
```

The automated check disables the normal 60 FPS cap. It advances the same 11.8-second scene at fixed 1/30-second steps and measures real frame intervals, excluding startup and the subsequent interaction checks. The revised Windows release on Intel UHD Graphics 620 with 2× MSAA and the lens enabled averaged **58.4 FPS**, with 17.20 ms median, 18.89 ms 95th percentile, and 30.54 ms 99th percentile. The slowest frame took 68.24 ms. This single run of the scripted sequence does not predict frame rate with ten simultaneous blasts, on a different GPU, or inside the large city.

The release checked scene setup, camera mapping, picking on roofs and roads, bounded history after 15 shots, cleanup and restart. It also checked that all three effects advance at normal and slow time steps while keeping the smoke and shadow origins anchored in both orientations. The extracted archive also passed the standard 84 city checks. The capture mode `--ember-stills` writes eleven PNGs. The mode `--ember-film` writes 354 frames at 30 samples per second plus a stereo WAV. Both modes and the check accept an absolute `--out=...` path. Without it the output goes to `user://ember`.
