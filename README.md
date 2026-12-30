# Farwater · Ember

Launch **build/ember/Ember.cmd** or extract **build/Farwater-Ember-Windows-x64.zip** and open **Ember.cmd** in the Farwater folder. The range starts with a short, loud crossfire demonstration with bright flashes. Press **C** to clear the range, choose **1**, **2** or **3**, and click a target. Use **Tab** for slow motion, **Space** to pause and **R** to replay. **Farwater.exe** alone starts the original cities.

![Sand, fuel and masonry explosions in the desert crossing](docs/ember/crossfire.png)

[Review the sequence](docs/ember/index.html) · [Watch the film](docs/ember/Ember.mp4) · [Controls](docs/ember/play.md) · [How the effects work and test results](docs/ember/effects.md)

## Earlier release · Vista

Run **build/vista/Grand Bellhaven.cmd** or extract **build/Farwater-Vista-Windows-x64.zip** and open **Grand Bellhaven.cmd** in the Farwater folder. The larger city has 192 independently damageable properties. **Farwater.exe** opens Port Azure and keeps the original three maps.

![Grand Bellhaven after one hit on each of its 192 properties](docs/vista/damaged.png)

[View the city](docs/vista/gallery.html) · [Controls](docs/vista/play.md) · [Measurements and reproduction](docs/vista/results.md)

Press **Y** to select a warship and frame a building. Right-click to fire, then try another wing. Press **Home** to zoom out. In large districts, the renderer keeps the distant model and restores detailed interiors from recorded impacts as you zoom back in. **L** repairs the city.

## Earlier release · Arc

Run **build/arc/Farwater.exe** or extract **build/Farwater-Arc-Windows-x64.zip**. Press **Y** to frame the first multi-wing building with a warship selected. Right-click near a corner, let the dust clear and aim at an adjacent support. Use **1**, **2** and **3** to switch cities. **L** repairs the current city.

![Bonded warehouse after two low corner strikes](docs/arc/bond-after.png)

[Compare scenes](docs/arc/gallery.html) · [Watch support failures](docs/arc/arc.mp4) · [Play guide](docs/arc/play.md) · [Build with wings](docs/arc/architecture.md) · [Performance and tests](docs/arc/results.md)

The three cities contain 71 catalog properties across 16 designs. Each property supports independent local damage. Two additional modern landmarks have custom interiors. The graphics panel under **G** includes **Breach sunlight**, which updates direct sunlight on exposed floors, walls and terrain. **Home** shows the distant geometry. Close views and inspection use the detailed mesh.

## Earlier release · Atlas

Launch **build/atlas/Farwater.exe** or extract **build/Farwater-Atlas-Windows-x64.zip**. Press **Y** to visit a generated building with a warship selected. Right-click a wall or roof. Use **1**, **2** or **3** to switch ports and **L** to repair the city.

![Bonded warehouse after two hits](docs/atlas/bond-roof.png)

[Compare 13 designs](docs/atlas/gallery.html) · [Watch three eras](docs/atlas/atlas.mp4) · [Controls](docs/atlas/play.md) · [Add a building](docs/atlas/building.md) · [Performance and tests](docs/atlas/results.md)

The catalog in [tools/blueprints.json](tools/blueprints.json) controls 68 properties. Run `python tools/construct.py` after editing it to regenerate the affected lighting, placements and structure data. The repository includes the baked assets. Two additional landmarks use the earlier bespoke plans.

## Earlier release · Kiln

Run **build/kiln/Farwater.exe** or extract **build/Farwater-Kiln-Windows-x64.zip**. Press **Q** to frame Port Azure’s Customs house with a battleship selected. Right-click the canopy above the columns. Aim through the opening to reach the interior. Press **Z** to switch to the Finance tower and **L** to restore the city.

![Port Azure after a hit to each building](docs/kiln/both.png)

[Compare the impacts](docs/kiln/gallery.html) · [Watch three strikes](docs/kiln/kiln.mp4) · [Controls](docs/kiln/play.md) · [Performance, implementation and tests](docs/kiln/results.md)

Both buildings use the shared cutting and picking code in `src/TideBreach.cs`. The Customs house uses `src/TideMasonry.cs` for the masonry lining, timber frame, attachment checks and material-specific fragments. Other buildings retain their earlier destruction behavior.

## Earlier release · Breach

Run **build/breach/Farwater.exe** or extract **build/Farwater-Breach-Windows-x64.zip**. Press **Z** to frame the Finance tower and select a battleship. Right-click a wall or the roof, then aim at the hole again. **L** restores the city.

![Finance tower after one strike](docs/breach/after.png)

[Compare before and after](docs/breach/gallery.html) · [Watch three hits](docs/breach/breach.mp4) · [Controls](docs/breach/play.md) · [Method, cost and tests](docs/breach/results.md)

The one-building trial uses `src/TideBreach.cs` and `src/TideSpall.cs`. The other targets retain their original collapse behavior.

## Earlier release · Breakwater

Run **build/breakwater/Farwater.exe** or extract **build/Farwater-Breakwater-Windows-x64.zip**. Select a ship with gold chevrons or press **V**. Right-click a roof or wall to fire. Right-click open water to move. **X** stops your vessel and **L** restores buildings.

![A missile hits the Finance tower](docs/breakwater/impact.png)

[Watch the three strikes](docs/breakwater/strike.mp4) · [Gallery](docs/breakwater/gallery.html) · [Controls](docs/breakwater/play.md) · [Performance and implementation](docs/breakwater/results.md)

The main changes are in `src/TideSalvo.cs`, `src/TideFracture.cs` and `assets/tide/`. All baked data is included. To regenerate the city geometry and matching lot boundaries use `python tools/construct.py`. Run `python tools/billows.py` with NumPy and SciPy to rebuild the gas fields.

## Earlier release · Open Horizon

Run **build/horizon/Farwater.exe** or extract **build/Farwater-Horizon-Windows-x64.zip**. Press **O** for the full sea chart. Right-click deep water inside the pale blue outline to move CV 72. **B** tracks the deck, **X** stops the ship and **J** follows a fighter. Double-click the carrier to inspect its model. **G** controls clouds and their shadows independently.

![Meridian underway](docs/horizon/wake.png)

[Go-around and return video](docs/horizon/sea.mp4) · [Gallery](docs/horizon/gallery.html) · [Controls](docs/horizon/play.md) · [Development and performance notes](docs/horizon/results.md)

The modern map now supports free panning and wider zoom. New navigation and flight code is in `src/TideBridge.cs` and `src/TideRecovery.cs`. See `tools/weather.py` and `src/TideSky.cs` for the procedural cloud data and runtime. The weather data is included, so rebuilding the game requires no Python packages.

## Earlier release · Carrier operations

Run **build/sortie/Farwater.exe** or extract **build/Farwater-Carrier-Windows-x64.zip**. Port Azure opens by default. Press **G** to adjust graphics. Press **K** to restart the launch and **J** to follow a fighter. Press **B** for a view of the flight deck. Click the carrier, a SAM site or a jet to inspect the model. **Home** restores the wide view.

![Port Azure aircraft carrier](docs/sortie/deck.png)

[Flight video](docs/sortie/flight.mp4) · [19 in-game views](docs/sortie/gallery.html) · [Controls](docs/sortie/play.md) · [Performance](docs/sortie/results.md) · [Model sources and techniques](docs/sortie/production.md)

The current scene uses `Cities.tscn`. The three city shortcuts are `--medieval`, `--bellhaven` and `--modern` after the Godot argument separator. The editable flight models are in `build/Meridian-Deck.blend`. The earlier Trading Ports and North Quay builds are preserved.

## Earlier release · The Trading Ports

Run **build/cities/Farwater.exe** or extract **build/Farwater-Trading-Ports-Windows-x64.zip**. Use **1** for medieval Saffron Bay, **2** for Enlightenment Bellhaven and **3** for modern Port Azure. Hold **Alt** to name civic sites. Press **C** to see the City Center, **F** for the flagship or **I** to orbit a selected model. **H** opens the controls.

![Saffron Bay](docs/tide/saffron-field.png)

[Compare the three ports](docs/tide/gallery.html) · [Watch the tour](docs/tide/tour.mp4) · [Controls](docs/tide/play.md) · [Windows performance](docs/tide/results.md) · [Artwork, prompts and rebuild](docs/tide/artwork.md)

The default Godot scene is `Cities.tscn`. The simulation and renderer are in `src/Tide*.cs` and `assets/tide/`. The three editable Blender scenes are in `build/cities-models/`. Run `Farwater.exe -- --quay` to open North Quay.

## Building the current game on Windows

Use Godot 4.7.2 .NET with the .NET 8 SDK and matching export templates. The prepared geometry is included.

```powershell
dotnet build Farwater.csproj
godot --headless --editor --path . --import
godot --path .
New-Item -ItemType Directory -Force build/breach
godot --headless --path . --export-release "Windows Desktop" build/breach/Farwater.exe
```

# Farwater · North Quay

Run **build/quay/Farwater.exe** on Windows x64 or extract **build/Farwater-North-Quay-Windows-x64.zip**. Press **I** to pause the battle and inspect the headquarters. Press **F3–F8** to change buildings, drag to orbit, scroll to zoom and press **Esc** to return. Press **E** during play to switch to economy rendering.

![North Quay opening battle](docs/dock/base.png)

[Interactive comparison](docs/dock/compare.html) · [In-game tour](docs/dock/tour.mp4) · [Game controls](docs/dock/play.md) · [Measurements](docs/dock/results.md) · [Artwork and rebuild](docs/dock/artwork.md)

The military scene is `Quay.tscn`. Buildings are original 3D meshes with baked daylight. The ground and bridges retain the fixed perspective of the reference. See `src/NorthQuay.cs` for the loader, `src/QuayViewer.cs` for inspection and `assets/dock` for the renderer and baked geometry. The editable model is `build/quay-models/NorthQuay.blend`.

Use `-- --breakwater` for the earlier scene. Run the other prototypes with `-- --meridian`, `-- --strait` or `-- --classic`.

# Farwater · Breakwater

Defend the riverside base and destroy the radio relay in the northwest. The earlier scene, `Harbor.tscn`, follows the supplied reference with a fixed isometric view, a fortified perimeter and a mix of infantry, armor, cavalry, aircraft and patrol boats.

![Opening engagement](docs/harbor/base.png)

[Controls and objectives](docs/harbor/play.md) · [Gameplay video](docs/harbor/tour.mp4) · [Release tests](docs/harbor/results.md) · [Artwork and prompts](docs/harbor/artwork.md)

Run **build/harbor/Farwater.exe** or extract **build/Farwater-Breakwater-Windows-x64.zip** and run the copy inside. Press **H** for the field manual, **Space** to pause and **Home** to restore the original framing.

The Breakwater code is in `src/Harbor*.cs` and `src/PortHud.cs`. The artwork and shaders are in `assets/harbor/`. The instructions below cover Iron Meridian. Use its earlier executable for the historical measurements.

# Farwater · Iron Meridian

Lead the Western Guard across an Italian river valley. Two armies of walking machines fight among temples, fortified towers, power stations and high-rise arcologies. Capture North Gate, Crown Bridge and Mill Ford to score one point per second for each crossing you hold. The first army to **100 points** wins.

![Heavy Titan and Lancer walkers on patrol](docs/meridian/titan.png)

[Battlefield](docs/meridian/overview.png) · [Watch the game](docs/meridian/tour.mp4) · [Five eras and test results](docs/meridian/results.md)

## Play on Windows

Open **build/meridian/Farwater.exe** in the workspace. For a portable copy, extract the entire Windows x64 ZIP and run **Farwater.exe** beside **Farwater.pck** and **data_Farwater_windows_x86_64**. The game runs offline with a 60 FPS cap. Use F11 for fullscreen and Alt+F4 to exit.

The match starts immediately. To inspect the artwork, pause with **Space** and hide the interface with **F2**. Press **F3** through **F7** to visit the five eras in order. **F8** follows a selected friendly Titan or finds one near the center. Press **Home** and **F2** to return to command view, then **Space** to resume.

Press **2**, then **5** to send your Titans to Crown Bridge. Each Titan counts as four Lancers when capturing a crossing. The flag keeps earning points after your mechs move away, until the enemy takes it. Press **Esc** to clear the selection, then **Q** to send reserves. Press **G** and left-click a group of red mechs to call in artillery. At the result screen, press **Enter** to keep playing with scoring disabled or **R** to restart.

| Control | Action |
| --- | --- |
| Left-click or drag | Select friendly troops. Hold Shift to add more. |
| Right-click | Move in formation, attack a visible enemy or building, or redirect aircraft. |
| Minimap | Left-click or drag to move the camera. Right-click to send a group. |
| 1 / 2 / 3 | Select Lancers, Titans or aircraft. |
| 4 / 5 / 6 or the A / B / C flags | Send the selection to a crossing. With no selection, center the camera on it. |
| X | Halt selected ground troops or center the selected aircraft patrols nearby. |
| Q | Redeploy up to 16 available Lancers. Recharges in 14 seconds. |
| G, then left-click | Order nine artillery rounds on a visible target. Recharges in 22 seconds. Right-click or press Esc to cancel targeting. |
| V | Trigger a mass laser volley from both sides. Recharges in six seconds. |
| B | Collapse the building under the pointer, falling back to a visible enemy building. |
| WASD, arrows or middle drag | Pan across the valley. |
| Wheel / Home | Zoom toward the pointer or return to the overview. |
| F3 / F4 / F5 / F6 / F7 | Visit the ancient temple, medieval citadel, Renaissance cathedral, modern power station or future arcology. |
| F8 | Follow a heavy Titan. |
| J / C | Visit the old town or toggle the aircraft camera. |
| F | Switch between observer vision and Western reconnaissance. |
| Space / Tab | Pause or cycle through 1×, 2× and 0.5× speed. |
| P | Show frame time, draw calls, effects and quality controls. |
| E | Switch between full detail and economy. Economy reduces geometry and scenery detail and simplifies screen effects. |
| F10 | Switch the 3D render scale between 100% and 75% per axis. The interface stays at display resolution. |
| M / H | Toggle sound or open the field manual. |
| F2 / F11 | Toggle the interface or fullscreen. |
| Esc / R | Cancel targeting, close a panel or deselect. R restarts the match. |

## The battlefield

- Each side starts with 36 Lancers and five heavy Titans. Three western fighters and two eastern fighters bank, climb and dive on patrol. To test larger armies, start Farwater.exe with the arguments `-- --stress` for 150 Lancers per side.
- The articulated 3D walkers aim independently of their legs. Their feet follow slopes, their guns recoil and wrecks crumple into the ground. Simulation runs at 30 Hz with interpolated poses.
- All five eras coexist across 42 destructible sites. Eleven original Blender models supply orthographic color, height and shadow maps. A depth shader places the architecture on 3D masonry foundations. The terrain and decks receive shadows.
- Each building can break into seven sections. Rubble opens to movement after two seconds. Rebuilding starts after the footprint clears. Destroyed units return as reinforcements. Both armies fight autonomously between orders.

This is a single-player graphics and performance prototype. The eras are architectural styles on one map. Age progression, gathering, construction orders, saves and multiplayer remain outside this build. The camera has a fixed angle. Some buildings repeat, units can crowd the bridges and targeting can continue outside the player's vision. Scripted strikes, automatic rebuilding and the **B** and **V** demonstration keys can change a match's outcome.

## Development

The Iron Meridian Windows release is in `build/meridian/`. Previous builds remain in `build/estates/`, `build/aurelia/`, `build/strait/` and `build/windows/`.

Use Godot **4.7.2 .NET**, the **.NET 8 SDK** and the Compatibility renderer. Open `Battle.tscn` and press F6 to launch Iron Meridian directly. The following commands also launch this scene.

```powershell
dotnet build Farwater.csproj
godot --headless --editor --path . --import
godot --path . -- --meridian
```

For the architecture, use the included renders or rebake them from the project root with Blender 5.3.1. The command regenerates the eleven editable scenes in `build/meridian-models/`, textures in `assets/meridian/` and model measurements in `src/Epochs.cs`. Back up any manually edited files there first. Import the new assets and rebuild the game afterwards.

```powershell
blender --background --factory-startup --threads 3 --python-exit-code 2 --python tools/epochs.py -- 0,1,2,3,4,5,6,7,8,9,10 15 832
```

## Verification

Run each command from the extracted build folder, allowing the previous test to exit. Use a fresh output folder for each run.

```powershell
.\Farwater.exe -- --catalog --fullhd --out=gallery
.\Farwater.exe -- --check --fullhd --out=checks
.\Farwater.exe -- --benchmark --fullhd --out=native
.\Farwater.exe -- --benchmark --fullhd --scaled --out=scaled
.\Farwater.exe -- --benchmark --fullhd --economy --out=economy
.\Farwater.exe --resolution 1366x768 -- --benchmark --out=windowed
.\Farwater.exe --resolution 1366x768 -- --benchmark --stress --out=mass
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

See [Iron Meridian artwork and release tests](docs/meridian/results.md), [the earlier foundation study](docs/estates/results.md), [the previous Aurelia tour](docs/aurelia/tour.mp4), [previous Aurelia results](docs/aurelia/results.md), [earlier artwork and prompts](docs/aurelia/artwork.md), [Azure Strait results](docs/strait/results.md), [Three Bridges results](docs/performance.md) and [the original design study](docs/windows-rts-graphics.md).

## Project layout

| Location | Purpose |
| --- | --- |
| `src/Battle.cs` | Main loop, camera, display options and input |
| `src/Simulation.cs` | Forces, navigation, flight, targeting and rebuilding |
| `src/Campaign.cs` | Capture, scoring, AI reserve deployment, support and skirmish checks |
| `src/Aurelia.cs` | Valley layout, terrain blending, original bridges, scenery and lighting |
| `src/Foundations.cs` and `src/Estates.cs` | Terrain grading, masonry, shadows, building poses, targeting and debris |
| `tools/epochs.py` and `tools/estates.py` | Blender geometry, surface materials, shadow passes and dimensions |
| `tools/probe_estates.gd` | GPU silhouette comparisons and alignment grid captures |
| `src/Walker.cs` and `src/Walkers.cs` | Walker geometry, foot placement, recoil and damage poses |
| `assets/meridian/` | Architecture, armor materials, shadows and lighting |
| `src/Modern.cs` | Patrol aircraft and earlier armored units |
| `src/Audio.cs` | Synthesized sound effects and playback pool |
| `src/CommandHud.cs` and `src/Hud.cs` | Command panel, field markers, minimap and overlays |
| `src/FieldView.cs` | Pose playback, pooled effects and visibility |
| `src/Coast.cs` and `src/Valley.cs` | Shared facade clips, culling, navigation and earlier scenes |
| `src/Shape.cs` and `src/Models.cs` | Procedural meshes and packed instance buffers |
| `src/Diagnostics.cs` | Scripted checks, timing capture and movie camera |
| `assets/aurelia/` | Original sheets and shaders for the valley, vegetation and earlier infantry |
| `assets/strait/` | Earlier town artwork, water and effects |
| `tools/bake.py` | Optional generator for earlier sheets. Requires Python, NumPy and Pillow. The assets are already included. |
