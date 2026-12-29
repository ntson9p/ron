# Add a destructible building

Start in [the catalog](../../tools/blueprints.json). A **pattern** describes the building. A **placement** gives one copy a position and orientation in a city. You can reuse a pattern in several ports. Each copy keeps its own damage.

[Compare 13 examples](gallery.html) · [Play guide](play.md) · [Measurements](results.md)

## Worked example · Quay granary

This exercise replaces one warehouse in Port Azure so you can use a plot with known clearance. It takes two edits to the JSON. It was tested in an isolated copy of the project. The shipped port still contains both warehouses.

1. Add the following entry inside `patterns`, just before `"bond"`. Include a comma between entries.

```json
"granary": {
  "name": "Quay granary", "width": 84, "depth": 60,
  "levels": [19, 16], "bays": 5,
  "wall": "brick", "facing": "cream", "frame": "oak",
  "roof": "hip", "rise": 14, "cover": "clay",
  "accent": "31565e", "use": "storage"
},
```

2. In `districts.Azure.inland`, replace `["bond",520,11,0]` with `["granary",520,11,0]`. Keep the second warehouse. The four values are the pattern key, local east and south coordinates in map units, and rotation in degrees. The entire district is rotated for the camera.

3. From the repository root, use Python 3.10+ and the .NET 8 SDK. These commands validate the catalog and rebuild Port Azure.

```powershell
python tools/blueprints.py
python tools/construct.py Azure
```

4. Run the source project in Godot 4.7.2 .NET. Press **3**, then **Y** until the panel shows Quay granary. Right-click the front wall, then the roof after the ship reloads. Check the opening and the neighboring plots. Press **L** to repair. Re-export Windows Desktop to distribute the change. The existing EXE loads its packaged assets. The gallery is a snapshot of the shipped designs.

You can also use `Saffron` or `Bellhaven` as the port name. Run `python tools/construct.py` without a port after changing a pattern shared by several eras. The tool compiles DockLight and stages the requested cities before replacing their files in `assets/tide`. Keep each numbered city and its corresponding `lots` file together.

## What the generator understands

| Field | Accepted values |
| --- | --- |
| name | Unique names help when testing. Up to 24 ASCII characters. |
| width, depth | 32–140 and 30–120 map units, respectively |
| levels | A list of 1–6 floor heights, each 14–38, starting at the ground floor |
| bays | 3, 5, 7, 9 or 11 front bays, with at least 10 units per bay |
| use | `home` (default) generates partitions. `storage` generates open spans and racks. |
| wall | `brick`, `stone`, `concrete` or `timber` |
| facing | `sand`, `cream`, `ochre`, `rose`, `brick`, `cement`, `white` or `plank` |
| frame | `oak`, `steel` or `concrete` |
| roof | `flat` or `terrace` omit rise and cover. `hip` or `gable` require rise of 6–30 and cover of `slate`, `clay` or `zinc`. |
| accent | Six RGB hex digits without a leading # |
| thickness | Optional wall thickness, 1.6–4.2, default 2.4 |
| unit, course | Optional masonry length 2–9 and row height 1–4. Omit or use 0 to choose defaults by material. |

To reuse an existing design, add a placement to the appropriate `inland` or `wharf` array. Check the footprint, sight lines, trees, roads and water in the game. Validation rejects duplicate coordinates. It cannot guarantee clearance or visibility. The stock naval regression suite checks for exactly 40 sites in the modern layout, so update that expectation in [TideSalvoTest.cs](../../src/TideSalvoTest.cs) when changing the total. The building test discovers placements automatically.

## Check your changes

```powershell
python -B tools/test_blueprints.py -v
```

The offline tests exercise the shipped examples and variants. Keep the sample keys used in the tests, or update the fixtures if you rename them. For a runtime check, run the built project with Godot's arguments `-- --modern --patterns-check`. The [test](../../src/TideArchitectureTest.cs) aims through the game input path, checks each placement, tries another hit per design and restores the city.

## Where to extend the system

- [blueprints.py](../../tools/blueprints.py) defines the allowed dimensions and materials. [tide.py](../../tools/tide.py) builds the visible surfaces in `shell_from_plan` and records where roof fixtures are supported.
- [DockLight](../../tools/docklight/Program.cs) bakes lighting and carries the plan, orientation, face count and fixture ranges into the city file. [TideArchitecture.cs](../../src/TideArchitecture.cs) checks that each plan matches its lot, then uses its dimensions to generate floors, supports and roof framing when damage exposes the interior.
- [TideBreach.cs](../../src/TideBreach.cs) cuts the mesh around each hit. [TideMasonry.cs](../../src/TideMasonry.cs) adds staggered brick or stone courses near the cut. [TideSpall.cs](../../src/TideSpall.cs) handles fragment effects.

The shared rules currently cover rectangular buildings. A dome, a round battlement or a building with several intersecting wings needs additional exterior and interior rules. Reuse the same parameters for both so the exposed structure aligns with the outside. An arbitrary imported model does not acquire an interior automatically.
