# Building with wings

The [catalog](../../tools/blueprints.json) supports both single rectangular buildings and assemblies. Each assembly has one placement and one damage history. It can contain two to eight adjoining sections. Each section borrows a pattern and overrides just the fields that differ. The original pattern stays available to other buildings.

For example, the following layout places a tower beside a hall. The hall is 66 units wide. Its right edge ends at 16. The tower begins at 17, leaving a one-unit seam for the trim.

```json
{
  "name": "Harbor hall",
  "parts": [
    {"base":"inn", "at":[-17,-15,0], "width":66, "depth":36, "bays":5},
    {"base":"guild", "at":[34,-8,0], "width":34, "depth":50,
     "levels":[21,17,17,17], "roof":"hip", "rise":22}
  ]
}
```

1. Give this object its own key under `assemblies`. Set the local center and rotation of each section in `at`. Use quarter turns within an assembly. The entire building can rotate freely.
2. Make the footprints meet along an edge with up to 1.5 map units of clearance. The validator checks for overlap and disconnected sections. Keep roof overhangs and doorways clear by eye.
3. Place the assembly key in a district, just like a [single building](../atlas/building.md). Check neighboring plots. Run `python -B tools/test_blueprints.py -v`, then rebuild the affected port with `python tools/construct.py Azure` or its equivalent. Use the source project to play the edited city.
4. Use `-- --modern --patterns-check` with the built project for the placement test. The naval suite now derives the expected target count from the catalog. Stock examples have a clear shot at each wing from the isometric view.

Each section gets its own transform, baked face range, internal frame, materials and roof supports. All sections are cut against the same world-space impact history, so hits can cross a seam. The game draws one detailed or simplified mesh per damaged lot. Section interiors can have separate walls and entrances. The generator does not merge adjoining rooms or design connecting doorways.

The first **Y** stop in each city shows an assembly. Try the roof of the tall section, then attack the lower wing. Press **Home** to see the distant representation. Zooming in restores the full detail. Picking always uses the full mesh.
