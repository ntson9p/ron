# Farwater

**Azure Strait** is the new default Windows RTS graphics demo. Two armies fight across three bridges in a modern Mediterranean town. Command the teal Western Guard or watch the battle unfold. The exercise starts immediately, reinforces casualties and rebuilds ruined structures so you can watch a long battle.

![A daytime crossing in Azure Strait](docs/strait/strait.png)

## Play on Windows

Extract the entire Windows ZIP into one folder. Run **Farwater.exe** alongside **Farwater.pck** and **data_Farwater_windows_x86_64**. The .NET runtime is bundled. The game opens in a resizable window with a 60 FPS cap. Press F11 for fullscreen or Alt+F4 to exit.

For a quick tour, press **J** to see the western neighborhood. Press **C** to follow a diving aircraft. Return with **Home**, point at a building and press **B**. Watch it collapse and the ground reopen. Press **2** and right-click across the river to move your tanks. Click the FPS button to see rendering statistics. Press **V** for a laser volley.

The separate release is in `build/strait/`. The original Three Bridges demo remains in `build/windows/`. Run `Farwater.exe -- --classic` in the new release for its legacy scene. The legacy scene uses the original procedural buildings, timber bridges and mixed energy weapons.

| Control | Action |
| --- | --- |
| Left-click or drag | Select friendly troops. Hold Shift to add more. |
| Right-click | Move in formation, attack a visible enemy or direct the selected aircraft patrol. |
| Left-click or drag on map | Center the camera. Right-click there to issue a move order. |
| 1 / 2 / 3 | Select friendly infantry, tanks or aircraft. |
| X | Halt selected ground units. Selected aircraft circle near the order. |
| WASD or arrows / middle drag | Pan across the map. |
| J | Visit the western town in Azure Strait. |
| Wheel / Home | Zoom toward the pointer or return to the overview. |
| C | Follow a friendly aircraft or release the camera. |
| F | Toggle Western reconnaissance and observer vision. |
| V | Trigger a pulse volley from both armies. Six seconds of simulation time to recharge. |
| B | Collapse the building under the pointer or the first visible enemy building. |
| Space / Tab | Pause or cycle through 1×, 2× and 0.5× speed. |
| P / E | Performance panel and economy mode. In Azure Strait, economy simplifies soldiers and water and reduces smoke, garden details and cast shadows at native resolution. |
| H / F1 | Show or close the field manual. |
| F2 / F11 | Hide the interface or switch fullscreen mode. |
| R / Esc | Restart the exercise or dismiss the current selection or overlay. |

## What is simulated

- Two forces start with 150 riflemen and five tracked tanks each. Three friendly and two opposing aircraft fly high and low on banking passes. Ground squads use 1 m navigation cells and three bridges. Manual orders override autonomous advances.
- Azure Strait contains 42 destructible sites, including homes, hangars, radar installations, refineries and port buildings. A two-second collapse uses seven independently falling sections per facade, loose masonry, dust and smoke. The site becomes passable, then units clear the foundation before a staged rebuild. Recurring artillery strikes exercise this automatically.
- The map includes animated water, road markings, parked vehicles, variable ground height, forests and gardens. A vertex shader animates the limbs of 3D soldiers. Tank turrets turn separately. Aircraft heading, pitch, roll, altitude and shadows follow their trajectories. Routine fire uses rifles, cannon shells and missiles.
- The code separates a fixed 30 Hz simulation from frame rendering. Mesh batches, view-based scenery culling, shared effect frames and a cached minimap keep CPU and GPU work down.

This is a repeatable graphics exercise. It has no campaign, resource economy, era transitions, audio, multiplayer, saves or victory condition. The armies use simple targeting and separation. Units can bunch on bridges, overlap scenery or disappear behind tall buildings. Reconnaissance controls what the player sees. The exercise AI can still engage outside player vision. Weapon hits use simulated targets, with no detailed ballistics or damage to individual floors. The camera angle is fixed. The town uses original AI-generated 2D sheets, shared rubble and approximate projected shadows. Soldiers, jets and armor use procedural 3D geometry and animation. The game runs offline.

![Radar installation under attack](docs/strait/strike.png)

## Development

Use Godot **4.7.2 .NET**, the **.NET 8 SDK** and the Compatibility renderer. Open `project.godot`, build the C# project and press F5. With the Godot .NET console executable available as `godot`, an alternative PowerShell workflow is

```powershell
dotnet build Farwater.csproj
godot --headless --editor --path . --import
godot --path .
```

For another Windows export, install the matching Godot .NET export templates, create `build/strait` and keep the generated data folder beside the executable. Use the Windows Desktop preset. Distribute the engine and runtime notices alongside the build.

```powershell
New-Item -ItemType Directory -Force build/strait
Set-Content -LiteralPath build/.gdignore -Value ''
godot --headless --path . --export-release "Windows Desktop" build/strait/Farwater.exe
```

## Verification

From the extracted build folder, run one test at a time. Each test exits on completion and stores its output in the requested folder. Use a separate output folder for each run.

```powershell
.\Farwater.exe -- --check --out=checks
.\Farwater.exe -- --benchmark --fullhd --out=native
.\Farwater.exe -- --benchmark --fullhd --economy --out=economy
.\Farwater.exe --resolution 1280x720 -- --benchmark --out=small
```

The check mode captures screenshots and verifies selection, orders, bridge routes, the aircraft camera, destruction, rebuilding and restart. The benchmark disables the frame cap, warms up for 60 frames, then records 750 real frame intervals. It advances the same scripted scene by 1/60 of a simulated second per frame. It includes two volleys, issuing orders to the infantry, simultaneous destruction and fog. The optional full HD flag verifies the rendered frame size.

See [Azure Strait results](docs/strait/results.md), [artwork and generation prompts](docs/strait/artwork.md), [Three Bridges results](docs/performance.md) and [the original design study](docs/windows-rts-graphics.md). The project now uses Godot.

## Project layout

| Location | Purpose |
| --- | --- |
| `src/Battle.cs` | Main loop, camera and input |
| `src/Simulation.cs` | Forces, navigation, flight, targeting and rebuilding |
| `src/Valley.cs` | Terrain, bridges, trees and scenery culling |
| `src/Coast.cs` | Azure Strait districts, terrain controls, viaducts and facade clips |
| `src/Modern.cs` | Modern infantry, tracked armor and aircraft |
| `assets/strait/` | New sheets, water and ground materials, cutout, shadow and fire shaders |
| `src/FieldView.cs` | Pose playback, building clips, pooled effects and visibility |
| `src/Shape.cs` and `src/Models.cs` | Procedural meshes and packed instance buffers |
| `src/Hud.cs` | Commands, tactical map and performance overlay |
| `src/Diagnostics.cs` | Scripted checks and timing capture |
| `assets/` | Shaders, original textures, effect atlas and icon |
| `tools/bake.py` | Optional offline asset generator. Requires Python, NumPy and Pillow. Generated assets are already included. |
