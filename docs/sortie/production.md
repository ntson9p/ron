# Port Azure · Rendering and aircraft

## Art direction

The air wing uses original meshes. The F-22A has a faceted nose, a single canopy, wide trapezoidal wings, canted tail fins and rectangular exhausts. The Su-30SME has tandem seating, foreplanes, a long tail spine, separated nacelles and circular exhausts. The models use length and span from the [US Air Force F-22 fact sheet](https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104506/f-22-raptor/) and the [UAC Su-30SME specification](https://uacrussia.ru/en/aircraft/lineup/lineup/su-30sme/).

| Mesh | Length | Span |
| --- | ---: | ---: |
| F-22A | 18.9 m | 13.6 m |
| Su-30SME | 21.9 m | 14.7 m |

These figures set the local model dimensions. Panel lines, internal shapes, markings, undercarriage, external stores and paint are artistic approximations. The scene uses fictional carrier adaptations of both aircraft. The carrier is an original design. Aircraft grow as they clear the ship so the silhouettes, wing trails and afterburners stay readable at strategy scale. The carrier stays on station.

The simulation drives each aircraft along a timed 3D spline. Changes of direction drive banking and the vertical velocity contributes to pitch. Separate landing gear meshes retract after launch. The landing sequence includes a deployed hook, moving cable, a tire puff, deceleration and taxi. Intercepts, cannon bursts, decoys and damage use scripted outcomes. Ground batteries recover between passes. Ground buildings remain intact. Models in the inspection view use the same meshes as the running game.

## Rendering

The water samples a second orthographic camera below the sea at 832 × 468, with refraction-like distortion and a selective layer for geometry near the coast. The surface shader supplies the color of the surrounding water. Every moving ship emits expanding water rings along its path. Pausing freezes simulation time. Water rings already in the sea decay as the ship stops.

The depth-of-field pass uses camera depth and a ten-tap disk. The camera adjusts the focal distance to the carrier deck or the tracked aircraft. Transparent effects render separately, and the interface stays sharp. A second screen pass handles warm evening color, daylight contrast, glow and edge darkening. The original baked daylight shadows remain fixed under both color treatments.

## Source and reproduction

The [geometry generator](../../tools/flight.py) shares primitives with [quay.py](../../tools/quay.py). Run these commands from the project root with Blender, Godot 4.7.2 .NET and .NET 8 installed. Regeneration overwrites the generated Blender file and air.dat. Keep manual edits in a separate file. The Blender scene lays out models for editing. The carrier and aircraft have different display scales in that file.

```powershell
blender --background --factory-startup --python-exit-code 2 --python tools/flight.py
dotnet build Farwater.csproj
godot --headless --editor --import --path .
godot --path . -- --modern
```

[Flight animation](../../src/TideAir.cs) · [Graphics panel and optics](../../src/TideLens.cs) · [Scene and tests](../../src/TideChecks.cs) · [Original port assets](../tide/artwork.md)

The playable release includes all three towns. Archived earlier builds retain their own controls. Build commands and prerequisites are in the [project overview](../../README.md).
