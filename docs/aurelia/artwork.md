# Aurelia artwork

I created six original sprite and material sheets for this build with the built-in OpenAI image generation tool (`image_gen`). Each filename below links to the delivered PNG in [assets/aurelia](../../assets/aurelia/). The prompts describe the intended layout. The engine selects regions of the resulting sheets and supplies the final scale, tint, shadows, animation and placement.

- **borgo** supplies the fortress, church, windmill and town facades.
- **canopy** supplies trees, shrubs and other details around the river valley.
- **command** and **regalia** supply the portraits, command icons and heraldic decorations.
- **earth** supplies ground materials and impact detail.
- **outpost** supplies military structures and small props.

The 3D units, bridges, terrain geometry, shader effects and sound synthesis are implemented in the project. The game also reuses [the previous project's original materials and effects](../strait/artwork.md). No reference game's assets are included. The finished game needs no generation service or network connection.

## Generation prompts

### [borgo.png](../../assets/aurelia/borgo.png)

```text
Use case stylized-concept. Make a transparent PNG atlas of six spectacular miniature 2:1 ISOMETRIC real time strategy building sprites. Mediterranean Italian river town, lovingly hand-painted AAA historical PC game art on physically rendered 3D models. 1536 x 1024 landscape. Strictly evenly spaced 3 columns x 2 rows of equal square cells. Place one unique complete building centered individually in each of the six cells with clear TRANSPARENT gutters between all, no cropping, no panels, lettering, labels or borders.
Camera for all: orthographic isometric, elevation 33 degrees, parallel lines, see two facades and the roof. Same dramatic warm late afternoon summer sun from upper LEFT, warm white highlights, deep cool soft shadows facing right, rich bounce light, realistic scale, incredibly crisp, no blur, no outlines. Weathered beige limestone, ochre stucco, brick, muted terracotta roofs with individual tiles, little wooden shutters with dark deep recesses, iron balconies and glints of glass. Tufts of ivy, vines, baskets, wooden details, timber, blue hanging swallows-tail banners. Readable shapes, high end zoomed-in 2D RTS game, extremely detailed and realistic. No modern skyscrapers.
Top left square: a formidable hilltop stone fortress, imposing crenellated round corner towers with red tile hats around a square keep flying a large royal blue swallowtail flag, entrance gatehouse with lowered drawbridge. Top center square: impressive medieval Italian Romanesque church, elegant domed central roof in patinated aqua copper, a tall square stone belfry with sharp terracotta spire on right, little trees at entrance. Top right square: rustic village cluster of three ADJOINING terrace houses with hipped and gabled terracotta roofs, plastered warm sand tone, chimneys, crowded windows and shutters, little street stalls with teal cloth awnings, hanging laundry.
Bottom left square: sunny ochre wheat farmstead, a tall cylindrical stone European windmill with four wooden sails and white cloth, tile roof, timber lean-to, hay wagon, fence, bales. Bottom center: beautiful old rural stone villa farmhouse cluster with wooden loggia, red tiles, brick chimney, grapevine pergola and stacked barrels, an olive tree at front. Bottom right: an old stone riverfront merchant's warehouse with a decorative tower and bell, peeling pale yellow plaster, arched passage, blue tile awnings and an open stall with baskets of produce, a full cart and crates.
No grass base, no platform, no roads, no large exterior shadows, no background whatsoever. Fit each entirely in its own 512px square tile with clean margins.
```

### [canopy.png](../../assets/aurelia/canopy.png)

```text
Use case stylized-concept. A hand-crafted sprite atlas for a high budget, classic isometric historical strategy game remaster. 1536 x 1024 landscape, actual transparent PNG. 6 incredibly detailed, dramatic nature landscape cutouts isolated on a totally TRANSPARENT background. Strictly equal square grid of 3 columns and 2 rows, one complete scene object centered per square with clear empty transparent perimeter around each. Never touch, never cropped. No drawn borders. Isometric elevated game camera looking down with bird's-eye angle of 33 degrees. Very carefully lit from upper LEFT in late afternoon sun, glowing golden leaves at left with rich deep blue-green shadow at right and in crevices, nuanced rim lighting, realistic sharp offline 3D render with meticulously painted texture. Tuscan and Alpine mountain foothills in late summer. Seen from above. Each cell filled by its own unique, complete, separate asset. Very different colors across cells.
Top LEFT a sumptuous stand of 4 varied tall deep green alpine fir trees with needle covered branches, angled warm light, bushes and fallen log nestled within roots. Top MIDDLE large gnarled oak tree canopy with bright lime sunlit highlights on yellow green summer foliage, small sapling and low ferns underneath. Top RIGHT two beautiful feathery golden orange and russet fall maples together dripping with leaves.
Bottom LEFT a tall imposing rocky mountain outcropping of rugged weathered smoke grey limestone cliffs, ledges, deep fissures, a couple pines growing out of cracks, mossy grassy top like a small crag. Bottom MIDDLE a low clump of several small pale river stones and thick green reeds and different heights of cattails and sedges with lush wild grass caressing rocks. Bottom RIGHT a tight clump of wild bushes, dark green fern and fine grasses with tiny wild white and yellow flowers.
No base, no outside shadow or ground plane, no water or dirt disc around the feet. No white edges. No cartoon, no outline, no pixel art, no text or icons, no sky.
```

### [command.png](../../assets/aurelia/command.png)

```text
Use case stylized-concept. Make a premium illustrated RTS command icon atlas EXACTLY three columns wide and TWO rows tall, landscape 3:2. Six equal square illustrations run full bleed and touch along exact borders of cells, absolutely no margins or panel frames, no separators, no stripes, no text or numbers anywhere. 1536x1024. Exquisite hand-painted heroic illustrated realism reminiscent of a high-budget historical grand strategy video game, top-tier collectible card artwork, bold readable silhouettes even at postage stamp sizes, raking golden sunlight from upper left through smoke, teal shadow and ultramarine details, painterly richness. Imagery is inspired by a modern army in an Italian mountain campaign. No national insignia, symbols, letters, or trademarks.
TOP LEFT dramatic close-up portrait of a handsome, determined 35 year old olive-skinned fictional male rifleman with realistic eyes and short dark stubble, steel-blue fabric helmet cover, olive modern army fatigues, blue scarf, in three-quarter profile looking right against smoky gold and teal sky, strong beams of rim light. TOP MIDDLE imposing modern army olive-gray battle tank with a bright cobalt painted stripe on turret, gun pointing upper right, complete tank, charging in dust at low angle. TOP RIGHT handsome sleek silver twin-tail military fighter jet with blue wingtip stripes banking right toward camera with clouds below and warm light on canopy.
BOTTOM LEFT lavish polished brass compass with dramatic red needle lying over an old parchment tactical map in warm amber light. BOTTOM MIDDLE extremely bold diagonal luminous orange-gold artillery rockets with white trails streaking down from upper right to lower left with brilliant orange explosion at point of impact on distant earth. BOTTOM RIGHT close-up of a rich sapphire blue silk long triangular pennant flag with embroidered golden sun emblem on fancy gold tipped flagpole flying to the right on the wind against a luminous sunrise over blue mountains.
Keep all action within each separate square, absolutely equal cells going to the very edges, central subjects, cohesive color palette with deep blacks, cool blues, complementary golden light. No typography or badges.
```

### [earth.png](../../assets/aurelia/earth.png)

```text
Use case stylized-concept. Create a 1536 x 1024 game environment diffuse ground material texture atlas for an exceptionally detailed high end classic historical RTS remaster. Six square texture tiles, in a precise grid of THREE columns by TWO rows. Each filled edge to edge with no gutters, no margins, no frames, NO LETTERS or text. Orthographic looking directly down at the ground, even diffuse lighting. Each square shows 12 metres by 12 metres of ground. Extremely detailed photographic textures finished with a touch of delicate hand-painted brushwork, crisp natural variation, complex realistic macro details appropriate for Italian countryside in the late summer. No tall objects, no cast shadows.
Upper left square: lush patchy short grassy meadow, soft warm rich and varied sage and olive green colors, even very fine detail of tiny grasses, many tiny specks of little white and yellow wildflowers in little clusters.
Upper center: dusty tan beige country road dirt, sunbaked light clay with many tiny sharp broken pebbles, tiny wisps of dry yellow grass and a few hairline wagon ruts. Upper right: tightly packed old worn pale beige gray irregular cobblestone street, little weeds poking through some of the darker cracks, weathered texture of rounded square warm grey road stones.
Lower left: mature rich golden wheat field with rows of plump wheat heads growing in a green-gold and honey yellow patchwork, natural variations, subtle parallel tram lines. Lower center: damp dark brown exposed forest floor, big and tiny angular rocks and leaf litter and moss blending. Lower right: shallow riverbed of many smooth rounded cobbles and pebbles of various sizes from small to medium, desaturated tan, cream, gray slate. Dry, no water. No buildings, no trees, no icons, no gradients, no vignettes, no cartoons.
```

### [outpost.png](../../assets/aurelia/outpost.png)

```text
Use case stylized-concept. 1536x1024 isometric game object SPRITE SHEET, strictly THREE columns by TWO rows, centered on fully TRANSPARENT background with clear margins on all sides, 6 beautiful and very highly detailed tiny dioramas for an AAA remastered classic PC real time strategy game. Orthographic camera elevated 32 degrees from ground, looking down from above at a corner of an object to see 2 facades and the roof. Strong warm afternoon sunlight from top LEFT, cool right side ambience and soft occlusion, realistic weathered materials with sophisticated fine hand painted color detailing, sharp edges. Italian countryside in late summer, war front.
Top left: Camouflaged military command field camp with pitched olive canvas tents, radio antenna with small BLUE triangular flag, military truck, crates, guard shack and sandbags, tight group.
Top middle: rugged stone Italian watchtower with parapets, one tall square crenellated tower of old stone with a small blue flag on top, aged wooden doors, ivy and moss among cracks, two cypress trees by base. Top right: low modern concrete military bunker artillery emplacement dugout with grey-green twin AA autocannon pointing to upper left, camouflage cloth, sandbags, blue ammo crates.
Bottom left: a corner of an old farmyard with several big round bales of golden straw, haystack, a broken rustic wooden fence and an old wagonwheel. Bottom middle: little wood-plank fishing pier platform in 3/4 isometric projection extending towards lower RIGHT, coils of rope, a small moored wooden rowboat to the right and wicker baskets, NO WATER underneath. Bottom right: compact cluster of varied fallen gray stone rubble with one piece of broken dark exposed stone wall, scorched timber beams, broken red tiles and scattered masonry on dark ashes. No smoke.
No ground planes or bases, no background, no external shadows, no water, no letters, no grid lines or dividers. No black outlines. Keep all objects separate. Complete and isolated in each of six 512px square tiles, no crops or touching edges.
```

### [regalia.png](../../assets/aurelia/regalia.png)

```text
Use case stylized-concept. Create a square texture atlas for an exquisitely crafted AAA historical PC strategy game HUD. 1024x1024, a precise grid of FOUR equal 512x512 square cells, 2 columns x 2 rows covering the image. No gutters. The four squares must have EXACTLY same size. Front facing orthographic flat graphical elements. Premium realistic forged metalwork, aged gold, deep lapis enamel, deep navy leather. No letters or words, no numbers.
TOP LEFT cell only: A superb heraldic shield crest with a dark blue sapphire enamel field on which a single large stylized shining golden eight-rayed sun and two pale silver wavy bars below are embossed in relief; a gilded rim around shield, laurel branches, absolutely symmetrical centered icon. Strong silhouette, beautiful rim highlights, isolated on dark navy-black.
TOP RIGHT cell only: a perfectly square ornate antique gold and bronze picture frame around a large EMPTY dark cobalt leather center. It fills this cell along all four very edges entirely; frame rim is rather thin ~25 pixels wide with beautiful shell-like engravings in the corners, very fine antique gold lines and delicate tiny rivets, 80% empty dark center. Border runs perfectly parallel to cell edges. No other subject, no crest.
BOTTOM LEFT cell only: a seamless swatch of the darkest navy charcoal hammered steel and distressed leather texture for a panel backdrop, subtle fine mottling, understated texture, even lighting with no objects, no border. Almost black.
BOTTOM RIGHT cell only: a square swatch of weathered finely engraved antique bronze and gold close up, fine horizontal grooves in the surface of brass, beautiful contrast, no border, flat and evenly lit.
All four perfectly square cells clear and distinct. No graphic outside its own cell. No text/logo or typography of any kind.
```
