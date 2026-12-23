# North Quay artwork and model pipeline

## Architecture

The buildings, walls, gates, radar, aerials, helipad, sheds, fuel tanks, rooftop machinery, crates, fences and additional roadside trees are original mesh designs. [quay.py](../../tools/quay.py) generates the geometry in one pass. Blender saves an editable scene with an orthographic camera, named mesh groups, pigments, sun and sky. The same source emits full precision geometry for [DockLight](../../tools/docklight/Program.cs). Runtime meshes come from this geometry. Manual edits to the Blender file stay in that file.

To rebuild from the repository root, run the following with Blender and the .NET 8 SDK on the path.

```powershell
blender --background --factory-startup --python-exit-code 2 --threads 3 --python tools/quay.py
dotnet run --project tools/docklight -c Release
```

The editable model is `build/quay-models/NorthQuay.blend`. Store any manual changes as a separate copy before regenerating it. For a game-only rebuild, `python tools/quay.py` also generates the intermediate `build/dock-cache/shell.raw` from a standard Python installation. The .NET tool converts it into `assets/dock/quay.dat`. No installation of Blender is needed for gameplay.

All distances use the same ground projection as the battle. One map unit spans a pixel horizontally at the reference width of 1344. The vertical map coordinate is horizontal depth times sin(0.59), minus elevation times cos(0.59). Each building stands on the ground plane in world space. The Blender scene uses 0.1 Blender unit per world unit.

The light baker projects the meshes from nine directions across a small sun disk and 36 directions across the upper hemisphere. The runtime mesh stores packed per-face lighting coordinates. A separate texture holds sun visibility and ambient occlusion for the terrain. The six inspection floors each have a separate light bake. Godot supplies glass reflections, metallic highlights, grime and rust procedurally. Blender uses simpler Principled materials. Its rendering will differ from the game.

## Terrain

The built-in **image_gen** tool edited [the previous field](../../assets/harbor/base.png), derived from the supplied reference, to give [the bare ground texture](../../assets/dock/terrain.png). The terrain includes roads, bridges, sandbags, riverbanks and distant vegetation. The new buildings and rubble are drawn in Godot. Unit meshes and combat effects carry over from Breakwater.

The terrain edit used this prompt.

> Precise object removal on this exact RTS landscape. This is a bare GROUND TEXTURE needed under new realtime 3D buildings. Remove EVERY building, wall and tower AND its shadow, leaving ONLY the flat land, paved roads with markings and crossings, city block sidewalks, lawns, grass, rocks, sandbags, scattered vegetation, river and the two river bridges, as if this is the site graded for construction before anything was built. Keep EXACT 16:9 framing, original camera angle, terrain lighting, warm color and fine detail. Do NOT move the roads or zoom. Retain asphalt, concrete paths, dirt road, concrete yards and the riverside bridges in EXACT same positions. Erase entire perimeter fortification across middle including gates and all towers, fences, razor wire. Restore continuous asphalt where roads pass through the gates, and natural grass where rest of wall was. Remove upper left buildings and chimneys. Remove all city buildings in upper right, all houses, tall skyscrapers, water and fuel tanks, masts, leaving islands of gray pavement surrounded by exact same roads. Remove all headquarters, helipads, radar station, warehouses, sheds, tents and buildings in lower half. Both the compound on the left and radar station on right and hangars in the middle should be flat empty weathered concrete foundations. Include no vertical structures except trees. NO vehicles, new buildings, text, UI or people. Bare open vacant lot for a game, full bleed high resolution. Keep same angle scale aspect composition and exact location of roads, retaining the surface grain of the ground.
