# The Trading Ports · Art and geometry

The seven references in `temp/concept/ron` informed the plan of the civic groups, roof colors, harbors and fleets. The two images in `temp/concept/aoe` informed the carved masonry, detailed tile work, coastal water and sail treatment. These screenshots remain in the local reference folder. The game uses original geometry and textures.

## Rebuilding

[The scene generator](../../tools/tide.py) builds all three cities using the geometric primitives and Blender writer in [quay.py](../../tools/quay.py). The capital, individual civic buildings, watercraft and scenery have named groups. Blender's camera and sun match the game projection. Blender uses simpler Principled materials. The moving water, fine surface detail, activity and rendered foliage are supplied by the Godot scene.

Run these commands from the project root with Blender and .NET 8 on the path.

```powershell
blender --background --factory-startup --python-exit-code 2 --threads 3 --python tools/tide.py
0..2 | ForEach-Object { dotnet run --project tools/docklight -c Release -- $_ }
```

This updates the editable scenes in `build/cities-models/` and writes lighting inputs to `build/cities-cache/`. Keep a separate copy of manual Blender changes when regenerating. The game geometry is built from the same Python source as the Blender files. Manual Blender edits remain in the edited file. Use `python tools/tide.py` for geometry inputs alone. An optional 0, 1 or 2 selects one port.

[DockLight](../../tools/docklight/Program.cs) bakes nine direct sun samples, 36 skylight directions, a per-face light atlas and ground illumination. The tree meshes cast shadows in the bake and are replaced with textured crowns in the game. The runtime reads compressed geometry, lighting and planting data from `assets/tide/0.dat`, `1.dat` and `2.dat`. The city shaders add surface grain, water ripples, waves, foam, glazing and patina. Six moving vessels share three meshes per city. The camera stays fixed in azimuth during play. The inspection camera rotates freely around the selected mesh.

## Generated assets

The built-in **image_gen** tool created two original atlases. The prompts are recorded below.

### [Ground and building surfaces](../../assets/tide/palette.png)

> A single square tileable photorealistic PBR color texture atlas for an isometric strategy game. Exactly a 3 column x 3 row arrangement of NINE equal-size square texture swatches. Edge to edge. No gaps, no margins, no text, no labels, no borders, no bevels. Perfect overhead orthographic camera, detailed tiny-scale textures from real life in warm clear daylight. All textures show the surface only, undistorted, very fine high frequency detail. No people, objects, buildings or skies. Each swatch is continuous to the edges and has fine variation without strong gradients.
> Top row from left to right: 1. lush varied spring meadow grass in olive and golden greens with a few tiny dry and bald flecks, as seen from 25 metres above. 2. sunlit brownish ochre dirt ground and scattered pebbles, tiny gravel and worn dust as seen from 15 metres above. 3. irregular historic limestone cobblestone street paving, warm pale gray tan, about 25 stones across with dark earth joints.
> Middle row from left to right: 4. Deep rich teal Mediterranean sea seen straight down from high above, intricate ripples and natural wavelets with small glints of sunlight, no coast. 5. Warm honey limestone wall with rectangular aged blocks in neat horizontal courses with subtle masonry joints, about 12 blocks across. 6. Weathered horizontal brown wood planks with grain grooves and nails, about 16 rows of boards.
> Bottom row from left to right: 7. Burnt orange clay barrel roof tiles 16 tiles across in even ridged rows. 8. Red brick wall with beige mortar in regular horizontal brickwork, 16 bricks across. 9. Mature dense deciduous forest green leaf canopy from directly overhead, deep and lively light and shade on the leaves with tan green highlights. Each of the nine patterns equally sized. Beautiful sharp detailed real life textures.

### [Foliage sprites](../../assets/tide/orchard.png)

> Square 2 by 2 grid sprite atlas of FOUR beautiful photoreal fully grown trees for an isometric historical RTS game. Transparent background. The four sprites are completely independent, one centered precisely in each quadrant with generous transparent margin on all sides, NO dividers or borders. No shadow on ground, no grass or ground, no base, no text. Show the WHOLE of each tree, from top to bottom including the trunk. Highly natural botanical realism with dense irregular airy edges and tiny sunlit clusters of leaves. Viewed from an isometric camera looking down at a 33 degree angle over the crowns. Strong warm direct sunlight FROM THE UPPER RIGHT, deep shadows on the left, highly detailed sunlit leaves and shaded areas. High-end game pre-rendered tree sprites.
> Top left quadrant: a grand European oak with a broad irregular dark green crown and visible gnarled brown trunk, olive highlights. Top right quadrant: a medium height sycamore tree with a dense airy yellow green crown and a rich brown visible trunk. Bottom left quadrant: a spectacular autumn maple with orange and amber colored leaves, somber red shadows, visible trunk. Bottom right quadrant: a tropical date palm with many long feathered arching lush dark green fronds and textured tall visible trunk. Keep the bottom of each trunk directly on the center line of its allotted quadrant, near its lower edge. No cutoffs. Absolutely NO other items.
