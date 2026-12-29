# Breach · Finance tower trial

**Recommendation.** Keep this method for buildings the player can zoom in on. Author a small description of each building's structure. Let the game decide where the holes and debris go. Before extending it to a city, test a second, differently shaped structure and measure a street with many buildings damaged at once.

[Compare the intact and damaged tower](gallery.html) · [Watch three impacts](breach.mp4) · [Controls](play.md)

## What changed

The original tower had one tall blue shell with trim, windows and bands on the outside. The original destruction shader ultimately moved every section. Simply reducing the explosion size would still leave a hollow model.

This trial keeps the original mesh and introduces an internal frame. Press **Z** to focus on it. Click a battleship if needed, then right-click a window. A shot cuts the glass, spandrels and nearby concrete to different depths. The rest stays in place. Press **L** to restore the port.

| Approach | Strength | Limitation for this prototype |
| --- | --- | --- |
| Local cutting with a generated frame | Accepts arbitrary impact positions and overlapping openings. Reuses the exterior and the frame generator. | Requires a credible floor plan for each building family. Geometry and rendering cost grow as the damage spreads. |
| Prebuilt damaged variants | Cheap to display and easy to art-direct for a known event. | Many variants are needed to cover arbitrary positions and successive hits. |
| Full structural simulation | Can represent load transfer, unsupported floors and cascading failure. | Needs joint strengths, connectivity, collision shapes and more tuning. Beyond this one-building visual trial. |

The engineering reference [Real-time fracturing in video games](https://link.springer.com/article/10.1007/s11042-022-13049-x) describes local cutting of planar geometry, giving the cut thickness, and the importance of constraints for larger structures. [Ubisoft's GDC rendering presentation](https://ubm-twvideo01.s3.amazonaws.com/o1/vault/gdc2016/Presentations/El_Mansouri_Jalal_Rendering_Rainbow_Six.pdf#page=17) discusses procedural floor and wall geometry and debris. For this trial the game cuts its own textured model in 3D and generates its own interior.

## Reusable work

* **Input.** The game locates the visible triangle and reconstructs the contact point in world coordinates. After a hit it indexes the surviving faces in isometric map space. A second shot can enter the opening.
* **Geometry.** A worker cuts against the combined volume of previous hits and the next hit while the missile flies. The original geometry is the source every time. Splitting long panels along their length keeps the number of tiny triangles down. The renderer uploads batches and swaps the completed mesh at impact.
* **Materials.** Glass breaks over a larger area than structural concrete. Surviving panels keep their original paint and lightmap coordinates. Irregular exposed edges, bent trim, reinforcing rods, scorch marks and glass cracks give the opening depth.
* **Movement.** The blast emits local pieces, sparks, dust and smoke. Analytic trajectories approximate gravity and a short bounce. Falling slabs and the piles below the breach are representative fragments. They do not each correspond to an individual polygon removed from the wall.
* **Persistence.** The port retains its cut geometry during the session. A hit also reduces resource output in proportion to the fraction of original surface area removed. That fraction includes concealed faces and does not estimate load-bearing capacity.

For another rectangular tower, start with the footprint, orientation, lobby height, floor spacing, number of floors and bays in `FramePlan`. Check that the generic interior lines up with its doors, windows and roof. Other layouts, such as a round lighthouse, a steel shed or a stone fortress, would need their own interior and material rules. The runtime cutting, picking, upload and effect code can be shared. The current trial stores a single damaged tower per city. A wider rollout needs per-site storage and budgets for visible debris and distant damaged geometry.

## Limits

Only the modern Finance tower uses this method. All other targets retain Breakwater's one-shot collapse. The tower does not automatically collapse at a damage threshold. Repeated hits may leave implausible unsupported sections. Individual fragments do not collide with surrounding buildings. The ground shadow is still baked. The seven latest breaches retain visible ground debris, while the cut openings persist after the debris is culled.

## Measured cost

No new paid tools, assets or services were purchased. I cannot measure billed AI tokens or assign a dollar figure for extending this to the whole city. The first trial includes the general cutting and rendering code, the tower frame, visual effects and the test harness. The next useful cost estimate would come from timing the work to adapt that code to a second building family.

On this PC the three-strike run at 1366 × 768 averaged 2.2 fewer frames per second than the intact view. The slowest measured frame in that run was 40.3 ms. I recommend this resolution with Economy enabled for smooth play. The full-detail view at 1080p was already slow with an intact tower.

| Resolution | Preset | Scenario | Avg FPS | Median ms | 95th ms | 99th ms |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| 1366 × 768 | Full | Intact | 39.9 | 24.65 | 27.49 | 28.87 |
| 1366 × 768 | Full | Three strikes | 37.7 | 26.73 | 28.65 | 31.80 |
| 1366 × 768 | Economy | Three strikes | 67.0 | 14.77 | 19.01 | 20.73 |
| 1920 × 1080 | Full | Intact | 20.3 | 48.88 | 52.26 | 54.47 |
| 1920 × 1080 | Full | Three strikes | 18.9 | 53.03 | 57.76 | 60.89 |

These are measurements of the complete close-up scene. The difference includes missile flight, particles, rubble, the damaged mesh and normal timing variation. A single run per configuration gives a first estimate. It cannot predict the cost of damaging many buildings at once.

The mesh created for the first opening had 30,185 triangles. After three hits it had 69,499. The earlier cutting pass produced 135,809 and 322,208 respectively for the same shots. Splitting long panels before cutting made the largest improvement to the geometry budget.

## How to reproduce the measurements

Windows release executable, Godot 4.7.2 .NET, Compatibility renderer, Intel UHD Graphics 620, OpenGL 3.3. The game rendered on the GPU with VSync off and dummy audio. The benchmark removes the normal frame cap and uses the Z camera with the carrier air battle disabled to isolate the tower. Each run used 60 warm-up frames and 450 measured wall-clock intervals. Simulation advanced by 1/30 second per frame. Orders went out on frames 65, 202 and 338 to the right wall, opposite wall and roof.

Run the following from the extracted game directory. Append `--peace` to keep the tower intact, `--economy` for the lower graphics preset or `--fullhd` for 1080p.

```powershell
.\Farwater.exe --disable-vsync --audio-driver Dummy --resolution 1366x768 -- --modern --clear --benchmark --tower
```

[Raw frame intervals in milliseconds](timings.csv) follow the table order from left to right, starting with the intact 1366 × 768 run.

## Verification

The executable extracted from the Windows ZIP passed all 369 checks across the five suites. The 34 breach checks also passed at 1920 × 1080. After one strike 96.8% of the source surface remained. A ray aimed at the same screen pixel hit material 24.15 map units deeper inside the building. Tests also covered independent wall and roof damage, production, pause, cancellation, changing ports during flight and restoration.

| Test argument | Checks passed |
| --- | ---: |
| `--breach-check` | 34 |
| `--strike-check` | 161 |
| `--flight-check` | 62 |
| `--bridge-check` | 28 |
| `--check` | 84 |
