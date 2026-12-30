# Ember · Building the desert explosion test

[Watch and step through the sequence](index.html) · [Compare the smoke](smoke-comparison.mp4) · [Scene controls](play.md) · [Crossfire still](crossfire.png) · [Roof impact](roof.png) · [Frame measurements](frames.csv)

## What is known about Defilade

RBGames describes a custom three-dimensional particle generator and comparison with real explosion footage in [Defilade's Steam disclosure](https://store.steampowered.com/app/5246700/Defilade/). The developer also describes tuning a 3D render in [this development thread](https://www.reddit.com/r/RealTimeStrategy/comments/1wohq1d/adding_realistic_explosions_to_my_rts_game/). [The developer's demonstration](https://www.youtube.com/watch?v=M-q4i8NkcWQ) shows the effect in context.

The sources do not specify a public solver, particle counts, texture format, lighting equations or playback code. The implementation below is original to Farwater. It uses the uploaded desert image as a framing and color reference. The comparison was visual against the supplied screenshots. No footage or game assets were extracted.

## The bake

[EmberBake](../../tools/ember/Program.cs) advances seeded clusters of particles through space. Each stream expands quickly, slows and continues spreading while buoyancy lifts it. The smaller lobes turn through short arcs with independent directions and speeds. A multiscale noise field erodes their boundaries. Moving the sampling coordinates with each particle keeps fine detail attached to it. Narrow jets carry solids outward while a low layer spreads across the ground.

The generator splats the particles into a 512 × 512 × 304 density and heat grid aligned to the isometric view. It accumulates extinction along the sun direction, integrates emitted light and scattered sunlight toward the camera, and projects a separate shadow onto the terrain. This is a procedural optical simulation. It does not solve fluid pressure or structural forces.

Each family has 64 frames. The sample time in seconds for frame *i* is 0.021 × *i* + 0.0009 × *i*². Early frames capture the fast expansion. Later frames cover the slower dissipation. The three compressed assets total 23,964,827 bytes. At runtime the three RGBA sheets and three single-channel shadow sheets occupy about 194 MiB before driver overhead. This is the main memory tradeoff for avoiding live volume rendering. The assets load only in Ember.

## Smoke motion

The previous bake applied a common oscillation to streams on opposite sides of the blast. The whole plume narrowed and then widened in unison. The new bake keeps the outward component of each stream moving in one direction. The game applies wind to both the smoke and its ground shadow in map coordinates, so flipping an impact no longer reverses its drift. A burning wreck emits small, staggered parcels that rise and expand along the same path.

The [playback shader](../../assets/ember/volume.gdshader) estimates expansion and lift between samples, then lines up both neighbouring frames before blending their color, opacity and fine detail. This is an approximation of the overall motion. Individual eddies still come from the baked frames.

The [side-by-side recording](smoke-comparison.mp4) shows the same impacts at normal speed and then half speed. The table reports the largest decrease in smoke width from a previous peak during the main rise, measured on the baked frames.

| Effect | Previous | Revised |
| --- | ---: | ---: |
| Sand | 19.6% | 1.9% |
| Fuel | 11.9% | 0.6% |
| Masonry | 22.6% | 4.5% |

The check uses frames 16–48 (0.57–3.08 seconds), after the initial blast and before final dissipation. Width is the root mean square horizontal distance from each row’s own center, weighted by opacity. Centering each row separately keeps sideways drift and tilt from affecting the result. The `--verify` command checks that the center of opacity rises every frame and flags width losses above 6% during this interval. This tolerance is specific to the three baked effects and leaves room for small changes as their edges disperse.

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

The automated check disables the normal 60 FPS cap. It advances the same 11.8-second scene at fixed 1/30-second steps and measures real frame intervals, excluding startup and the subsequent interaction checks. The revised Windows release on Intel UHD Graphics 620 with 2× MSAA and the lens enabled averaged **54.6 FPS**, with 18.33 ms median, 20.70 ms 95th percentile, and 33.64 ms 99th percentile. The slowest frame took 72.07 ms. A fresh run of the previous release on the same machine averaged 53.9 FPS. These are single runs of the scripted sequence. They do not predict frame rate with ten simultaneous blasts, on a different GPU, or inside the large city.

The release checked scene setup, camera mapping, picking on roofs and roads, bounded history after 15 shots, cleanup and restart. It also checked that both orientations of an impact move together downwind and advance their animation at normal and slow time steps. The extracted archive also passed the standard 84 city checks. The capture mode `--ember-stills` writes eleven PNGs. The mode `--ember-film` writes 354 frames at 30 samples per second plus a stereo WAV. Both modes and the check accept an absolute `--out=...` path. Without it the output goes to `user://ember`.
