# Farwater — The Aurelia Campaign

Command the blue Western Guard in a single-player skirmish across an Italian river valley. North Gate, Crown Bridge and Mill Ford each earn one point per second for the side that holds them. The first army to **100 points** wins.

![The town on the western hill](docs/estates/oldtown.png)

[Battlefield](docs/estates/overview.png) · [Interactive foundation comparison](docs/estates/inspect.html) · [Watchtower strike](docs/estates/strike.png) · [Graphics and performance checks](docs/estates/results.md)

## Play on Windows

Extract the entire Windows x64 ZIP into one folder. Run **Farwater.exe** beside **Farwater.pck** and **data_Farwater_windows_x86_64**. The runtime is bundled. The game runs offline with a 60 FPS cap. Use F11 for fullscreen and Alt+F4 to exit.

The battle starts immediately. Press **Space** to pause while giving orders. Press **2**, then **5** to send the tanks to Crown Bridge. Press **Esc** to clear the selection. Press **Q** to send reserves to a nearby crossing, then **G** and left-click a group of red troops. Resume with **Space**.

Keep a stronger ground force near a bridge to fill its flag meter. A tank counts as four riflemen. The flag keeps earning points even if the troops move away, until the enemy takes it. Aircraft support the fight from the air. At the result screen, press **Enter** to keep playing with scoring disabled or **R** to restart.

For a closer look, press **J** to see the old town, **C** to track a fighter and **Home** to return to the battle. Press **F2** to hide the interface. **B** and **V** are demonstration shortcuts that can change the outcome of a match.

| Control | Action |
| --- | --- |
| Left-click or drag | Select friendly troops. Hold Shift to add more. |
| Right-click | Move in formation, attack a visible enemy or building, or redirect aircraft. |
| Minimap | Left-click or drag to move the camera. Right-click to send a group. |
| 1 / 2 / 3 | Select riflemen, tanks or aircraft. |
| 4 / 5 / 6 or the A / B / C flags | Send the selection to a crossing. With no selection, center the camera on it. |
| X | Halt selected ground troops or center the selected aircraft patrols nearby. |
| Q | Redeploy up to 16 available riflemen. Recharges in 14 seconds. |
| G, then left-click | Order nine artillery rounds on a visible target. Recharges in 22 seconds. Right-click or press Esc to cancel targeting. |
| V | Trigger a mass laser volley from both sides. Recharges in six seconds. |
| B | Collapse the building under the pointer, falling back to a visible enemy building. |
| WASD, arrows or middle drag | Pan across the valley. |
| Wheel / Home | Zoom toward the pointer or return to the overview. |
| J / C | Visit the old town or toggle the aircraft camera. |
| F | Switch between observer vision and Western reconnaissance. |
| Space / Tab | Pause or cycle through 1×, 2× and 0.5× speed. |
| P | Show frame time, draw calls, effects and quality controls. |
| E | Switch between full detail and economy. Economy simplifies the units, water, shadows, smoke and vegetation and skips the lighting pass. |
| F10 | Switch the 3D render scale between 100% and 75% per axis. The interface stays at display resolution. |
| M / H | Toggle sound or open the field manual. |
| F2 / F11 | Toggle the interface or fullscreen. |
| Esc / R | Cancel targeting, close a panel or deselect. R restarts the match. |

## The battlefield

- Each army opens with 150 riflemen and five tanks. Three western fighters and two eastern fighters bank, climb and dive on patrol. The simulation advances at 30 Hz with interpolation between poses. Infantry use articulated 3D meshes and a simpler model at a distance.
- Forty-two destructible structures use eleven original building designs. Each facade can break into seven independent sections. Rubble opens to movement after two seconds. Rebuilding starts after the footprint clears. Casualties return as reinforcements after eleven seconds.
- The command panel and field flags show capture progress. Hover over a unit or building to see its health. The opposing side reinforces crossings periodically. Both armies fight autonomously between your orders.
- Each building sits on a level 3D foundation. Blender supplies orthographic color, height and shadow maps. The game recovers depth for the walls and roof and projects shadows onto the stonework and nearby terrain. The ground, foliage, water and effects use shared texture sheets.

This build is a graphics and performance prototype with one playable objective. The map combines historical architecture and modern forces. Era progression, resource gathering, construction orders, saves and multiplayer are outside this build. The camera angle is fixed. Some facades repeat, units can bunch at crossings or overlap scenery, and targeting can continue outside the player's vision. The exercise includes scripted strikes and automatic rebuilding. It is not balanced for competition.

## Development

The default Windows release is in `build/estates/`. The earlier Aurelia, Azure Strait and Three Bridges releases remain in `build/aurelia/`, `build/strait/` and `build/windows/`. The new executable also accepts `-- --strait` and `-- --classic` for the last two scenes.

Use Godot **4.7.2 .NET**, the **.NET 8 SDK** and the Compatibility renderer. Open `project.godot`, build the C# project and press F5. With the Godot .NET console executable available as `godot`, the following PowerShell commands launch the project.

```powershell
dotnet build Farwater.csproj
godot --headless --editor --path . --import
godot --path .
```

For a Windows export, install the matching Godot .NET export templates. Keep the data folder, resource pack, controls and engine and runtime notices alongside the executable.

```powershell
New-Item -ItemType Directory -Force build/estates
Set-Content -LiteralPath build/.gdignore -Value ''
godot --headless --path . --export-release "Windows Desktop" build/estates/Farwater.exe
```

## Verification

Run each command from the extracted build folder, allowing the previous test to exit. Use a fresh output folder for each run.

```powershell
.\Farwater.exe -- --check --fullhd --out=checks
.\Farwater.exe -- --benchmark --fullhd --out=native
.\Farwater.exe -- --benchmark --fullhd --scaled --out=scaled
.\Farwater.exe -- --benchmark --fullhd --economy --out=economy
.\Farwater.exe --resolution 1366x768 -- --benchmark --out=windowed
.\Farwater.exe --write-movie tour.avi --fixed-fps 30 -- --tour
```

The checks exercise selection and orders, all three bridges, flight, destruction, rebuilding, graphics controls, capture, counterattack, support abilities and match results. During the benchmark the game renders an identical sequence each time and records real frame intervals. The movie writer uses a fixed timestep for smooth capture.

For a 1080p movie, use a separate copy of the exported folder. The movie writer reads the initial viewport size before window resizing. In the copy, put the following in a new `override.cfg` beside the executable and append `--fullhd` after `--tour` in the movie command.

```ini
[display]
window/size/viewport_width=1920
window/size/viewport_height=1080
window/size/borderless=true
[editor]
movie_writer/mjpeg_quality=0.96
```

See [building bakes, grounding tests and release measurements](docs/estates/results.md), [the previous Aurelia tour](docs/aurelia/tour.mp4), [previous Aurelia results](docs/aurelia/results.md), [earlier artwork and prompts](docs/aurelia/artwork.md), [Azure Strait results](docs/strait/results.md), [Three Bridges results](docs/performance.md) and [the original design study](docs/windows-rts-graphics.md).

## Project layout

| Location | Purpose |
| --- | --- |
| `src/Battle.cs` | Main loop, camera, display options and input |
| `src/Simulation.cs` | Forces, navigation, flight, targeting and rebuilding |
| `src/Campaign.cs` | Capture, scoring, AI reserve deployment, support and skirmish checks |
| `src/Aurelia.cs` | Valley layout, terrain blending, original bridges, scenery and lighting |
| `src/Foundations.cs` and `src/Estates.cs` | Terrain grading, masonry, shadows, building poses, targeting and debris |
| `tools/estates.py` | Blender model generator and baker for `assets/estates/` and `src/Estate.cs` |
| `tools/probe_estates.gd` | GPU silhouette comparisons and alignment grid captures |
| `src/Guard.cs` and `src/Modern.cs` | Articulated infantry, tracked armor and aircraft |
| `src/Audio.cs` | Synthesized sound effects and playback pool |
| `src/CommandHud.cs` and `src/Hud.cs` | Command panel, field markers, minimap and overlays |
| `src/FieldView.cs` | Pose playback, pooled effects and visibility |
| `src/Coast.cs` and `src/Valley.cs` | Shared facade clips, culling, navigation and earlier scenes |
| `src/Shape.cs` and `src/Models.cs` | Procedural meshes and packed instance buffers |
| `src/Diagnostics.cs` | Scripted checks, timing capture and movie camera |
| `assets/aurelia/` | Original sheets and shaders for the new map, soldiers and lighting |
| `assets/strait/` | Earlier town artwork, water and effects |
| `tools/bake.py` | Optional generator for earlier sheets. Requires Python, NumPy and Pillow. The assets are already included. |
