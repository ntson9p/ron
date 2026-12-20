# Graphics for a Windows RTS

*Engine and rendering decisions · 20 December 2026*

**My first choice is Unreal Engine 5.9 with a fixed orthographic camera.** Give the terrain and buildings the detail of a painted isometric illustration. Keep real 3D shapes wherever aircraft, soldiers, shadows, weapon fire and falling masonry must meet. Use 2D artwork for ground detail, wear, signs and distant scenery.

If buildings must be flat images, use the sprite workflow on page 2 in the same engine. Keep the original 3D model for the collapse. Both approaches support real 3D soldiers and aircraft.

## Engine ranking

| Rank and approach | Main advantage here | Main drawback here |
| --- | --- | --- |
| **1 · [Unreal Engine 5.9](https://www.unrealengine.com/news/unreal-engine-5-9-is-now-available)** with C++ | Niagara effects, skeletal animation and cached destruction work in one editor. Best fit for close views of battles. | Requires care with orthographic shadows, large crowds and GPU cost. |
| **2 · [Unity 6.7 LTS](https://unity.com/blog/unity-6.7-lts-is-now-available)** with C# and URP | Flexible for mixing flat art and 3D models. Strong tools for processing large groups of units. | More work to connect crowd animation, lighting and baked destruction. |
| **3 · [Godot 4.8](https://godotengine.org/download/archive/)** with Forward+ | Open source, good control of materials and animation. Attractive if the team can write shaders. | Large animated groups and collapse playback need more custom tooling. |
| **4 · Recoil** with Lua and C++ | Existing RTS systems, multiplayer and aircraft controls save gameplay work. | Higher risk for the finely animated human armies this game needs. |
| **5 · Custom C++** with a rendering library | Exact control over visibility, depth, batching and memory. | The team has to build and maintain the tools artists need across every era. |

## What would change my choice

For a small C# team or a wide range of Windows PCs, **Unity moves to first**. For an open-source project with a graphics programmer, start with Godot. If aircraft and mechanized warfare dominate over people, test Recoil early.

I ranked by the quality of the complete battle, then production risk across many eras. I assumed a fixed viewing direction, zoom, hundreds of visible troops and comparable engine experience. These are engineering judgments based on documentation and production accounts. No game build was benchmarked.

---

# How to get the classic isometric look

The original *Rise of Nations* team used 3D terrain and units with 2D buildings. Brian Reynolds describes that split in a [developer interview](https://game.watch.impress.co.jp/docs/20030212/ron2.htm) and discusses the camera tradeoff in the [Big Huge Games postmortem](https://www.gamedeveloper.com/game-platforms/postmortem-big-huge-games-i-rise-of-nations-i-). This evidence concerns the original game. It does not establish every detail of the Extended Edition renderer.

## Three rendering approaches, ranked

### 1 · Fixed orthographic view with real 3D depth

Build each roof, wall and tower as a simple volume. Bake the high-resolution model’s recesses, stonework and painted detail into textures. Use flat art for paths, vegetation accents and clutter. Leave strong directional shadows out of the color textures so the sun and weapon flashes can light surfaces consistently.

**Why it wins.** A soldier can pass behind a tower, a plane can skim above it and the roof can fall into the same street. One depth buffer handles their overlaps. The cost is producing convincing surfaces and controlling small details that shimmer when the camera moves.

### 2 · Flat building images with 3D terrain and units

Render a detailed building offline from the locked camera. Draw the image on a cutout plane. Export a mask for team colors, a normal map for lighting and either per-pixel depth or a simplified hidden building mesh for occlusion. Match its footprint and first collapse frame to a 3D version.

**Best for literal 2D buildings.** This gives the artist precise control over every pixel at the intended zoom. The risks are fixed viewpoints, texture memory, bright edges around cutouts and inconsistent shadows. A single depth value for a tall sprite fails when soldiers cross its corners. [Epic’s impostor baker](https://dev.epicgames.com/documentation/en-us/unreal-engine/impostor-baker-plugin-in-unreal-engine) illustrates which extra maps can be baked.

### 3 · Long-lens perspective with a fully 3D world

Use a narrow field of view and move the camera back to preserve the same framing. High aircraft grow slightly as they approach the camera. This helps depth perception and cinematic replays. Buildings change size across the battlefield, making exact tile alignment and a consistent illustrated look harder.

> **Choose the view before mass-producing assets.** Start at 45° yaw and 30° downward elevation for a 2:1 ground diamond. Try 35.26° for equal projected axis lengths. Compare the same house, infantry formation and aircraft at normal zoom.

---

# Engine tradeoffs that matter

## 01 · Unreal Engine 5.9

Use C++ for simulation and [MassEntity](https://dev.epicgames.com/documentation/unreal-engine/overview-of-mass-gameplay-in-unreal-engine) or compact arrays for groups of units. Use Blueprints for tuning and event presentation. [Niagara](https://dev.epicgames.com/documentation/en-us/unreal-engine/how-to-create-a-beam-effect-in-niagara-for-unreal-engine) and [Chaos caching](https://dev.epicgames.com/documentation/en-us/unreal-engine/destruction-overview) are the strongest reasons to choose it. Epic documents [orthographic limitations](https://dev.epicgames.com/documentation/en-us/unreal-engine/orthographic-camera-in-unreal-engine) around volumetrics and shadow tuning. Start with one sun, ambient fill and simple shadows. Test [Lumen](https://dev.epicgames.com/documentation/en-us/unreal-engine/lumen-performance-guide-for-unreal-engine) as a quality option. [Standard game royalties](https://www.unrealengine.com/license) are generally 5% on attributable lifetime gross revenue above US$1 million per product, subject to exclusions.

## 02 · Unity 6.7 LTS

Use the [Universal Render Pipeline](https://docs.unity.com/en-us/engine/6000.7/manual/render-pipelines/choose-a-render-pipeline/pipeline) with its 3D renderer. Choose Forward+ if using [Entities Graphics 6.7](https://docs.unity3d.com/Packages/com.unity.entities.graphics@6.7/manual/requirements-and-compatibility.html). Use [Burst and Jobs](https://unity.com/dots) for costly simulation loops. Add [Visual Effect Graph](https://docs.unity.com/en-us/engine/6000.7/manual/visual-effects/vfxgraph) for particles. Unity cites [Diplomacy is Not an Option](https://unity.com/blog/engine-platform/dots-bootcamp-resources) as a large-battle example. Consider HDRP only if close-up lighting justifies a higher hardware target. Budget for [paid seats](https://unity.com/products/unity-pro) as annual revenue and funding approach the US$200,000 threshold.

## 03 · Godot 4.8

Use [AnimationTree](https://docs.godotengine.org/en/stable/tutorials/animation/animation_tree.html) for close troops and [particle trails](https://docs.godotengine.org/en/stable/tutorials/3d/particles/trails.html) for fire. Split [MultiMesh](https://docs.godotengine.org/en/stable/classes/class_multimesh.html) batches by map region and mesh. A batch is culled as one object and ignores blend shapes. Independent army poses need an additional solution, such as shader playback. The [MIT license](https://godotengine.org/license/) offers broad control with attribution obligations.

## 04 · Recoil

Its [RTS facilities](https://recoilengine.org/articles/choose-recoil/) include pathfinding, targeting, synchronized play and replays. Its [Lua API](https://recoilengine.org/docs/lua-api/) exposes flight height, turn and bank settings. The [glTF guide](https://recoilengine.org/docs/guides/getting-started/blender-gltf-import/) flags unverified skinning and lacks embedded animation playback. Prove a walking, aiming and firing soldier before committing. Review the GPL terms for distribution.

## 05 · Custom engine

A framework such as [Diligent Engine](https://github.com/DiligentGraphics/DiligentEngine) provides Direct3D 11 and 12 rendering infrastructure. Choose this route only with existing tools or an engine team. A map editor, shader workflow, asset validation, animation preview and debuggers are major additional work.

---

# Smooth flight at every altitude

An orthographic camera keeps a plane the same size through a climb. A moving shadow gives a strong height cue, but the sun pushes it sideways. Place a small ring directly under a selected aircraft so the player knows its true ground position.

<!-- flight-figure -->

At 30° elevation, a 16 m climb shifts a plane about 111 pixels at a scale of 8 pixels per meter. A realistic cruising altitude could push it off screen. Choose a readable height range and map flight levels into it consistently for planes, shadows and visible projectiles.

## Flight model

1. **Plan the route.** Use connected curves with a minimum turn radius. Fly through approach, dive, firing pass, pull-up and return. Start a new order from the current position and velocity to avoid a sudden turn.
2. **Look ahead.** Sample upcoming terrain and tall obstacles. Climb early enough to clear them within the aircraft’s limits. Cap vertical acceleration and climb rate. Following the height of each ground tile makes a jet bounce.
3. **Bank through turns.** Point the nose along the flight path. Roll toward the turn in proportion to lateral acceleration, with a smooth return to level flight. Give helicopters a separate hover and braking model. See [Craig Reynolds on steering and banking](https://www.red3d.com/cwr/papers/1999/gdc99steer.pdf).
4. **Render between ticks.** Try 30 simulation updates per second and interpolate position and orientation at 60–144 displayed frames per second. Interpolating the last two states adds about one tick of visual delay. Keep weapons, trails and shadows on the same visual clock. See [Glenn Fiedler’s interpolation method](https://gafferongames.com/post/fix_your_timestep/).

> **At high altitude** preserve the plane’s silhouette, soften the shadow and show a short height guide on selection. Pick the visible aircraft with the cursor. Use its world position for range and interception. Test planes crossing a ridge and the top edge of the screen.

---

# Soldiers that move convincingly

In [PlaySide’s account of Age of Darkness](https://www.unrealengine.com/developer-interviews/age-of-darkness-is-an-rts-that-throws-thousands-of-undead-monsters-at-you?lang=en-US), the team kept the simulation in custom C++ arrays and stored animations in textures for GPU playback on instanced meshes. The developers also describe the resulting restrictions on artists. That tradeoff is useful even at smaller scales.

## Spend animation time where players can see it

| Apparent size | How to animate | Detail to preserve |
| --- | --- | --- |
| **Close or selected** | Skeletal animation with smooth blends, upper-body aiming, foot placement and weapon sockets. | Weight transfer, readable anticipation, recoil and recovery. |
| **Standard battle view** | Share poses or sample baked bone transforms on the GPU. Keep independent clip, phase, speed and facing per soldier. | A bow releases at the right instant, shields rise together and feet match movement speed. |
| **Distant formations** | Use simpler 3D meshes, fewer bones and cheaper shadows. Reduce pose evaluation frequency while interpolating movement. | Formation shape, team color, weapon class and direction. |

Use projected size and importance to choose quality. Give switching thresholds a margin to prevent flicker during zoom. Preserve clip time when switching. Vary walking phases, poses and equipment within limits. Keep a formation’s intentional volleys synchronized.

## What needs custom engineering

**Unreal.** Try the [Animation Budget Allocator](https://dev.epicgames.com/documentation/en-us/unreal-engine/animation-budget-allocator-in-unreal-engine) for skeletal characters. The [5.9 release notes](https://dev.epicgames.com/documentation/en-us/unreal-engine/unreal-engine-5-9-release-notes?application_version=5.9) label the new Mass layered animation on instanced skinned meshes experimental. Test it alongside a fallback.

**Unity.** Ordinary character rigs are a good baseline. The [Entities Graphics 6.7 deformation path](https://docs.unity3d.com/Packages/com.unity.entities.graphics@6.7/manual/mesh_deformations.html) is experimental. Verify animation sampling, skinning, culling, weapon attachments and shadows together before using it for the whole army.

> **Fallback for either engine.** Bake skeletal motion to a texture and let a vertex shader pose the 3D mesh for each instance. [NVIDIA’s worked example](https://developer.nvidia.com/gpugems/gpugems3/part-i-geometry/chapter-2-animated-crowd-rendering) explains the method. Budget for custom blending and attachment transforms. Keep full rigs for close combat where feet and hands must adapt.

---

# Falling buildings and laser battles

## Give each building a recognizable collapse

For *Age of Empires II: Definitive Edition*, [Virtuos used Houdini](https://www.sidefx.com/community/building-a-high-quality-procedural-effects-pipeline-with-houdini/) to generate fractures and material behavior. Artists adjusted the order of falling sections and exported the results for rendering. Reuse the destruction process while giving individual structures a distinct fall.

1. **Prepare four states.** Build intact, damaged, collapsing and rubble versions with identical foundations and pivots. Use damage masks, cracks, loose beams and smoke to show health before the final hit.
2. **Direct the motion.** A hide roof sags as its poles tip. A stone tower loses its crown, then a wall shears away. A future reactor vents, goes dark and folds inward. Match dust and debris to the moment each heavy section lands.
3. **Bake the expensive part.** Record two variations for common buildings. Play cached rigid pieces, a bone animation or [baked vertex motion](https://www.sidefx.com/tutorials/vertex-animation-textures-for-unreal/). A small team can start with hand-keyed chunks in Blender. At distance, use fewer pieces and a short dust burst. Reserve live physics for close, important structures if profiling permits.
4. **Keep gameplay reliable.** The simulation decides when the footprint opens or becomes rubble. Cosmetic fragments can expire independently. If debris changes routes, represent it explicitly on the movement grid.

## Make the shot legible before adding glow

| Weapon | Visual treatment | Keep under control |
| --- | --- | --- |
| **Pulse cannon** | Short moving bolt, nearly white core, colored edge, tapered trail and a tiny muzzle flash. | Projected width and travel time at maximum zoom-out. |
| **Sustained beam** | Connect weapon and impact in world space. Animate a thin inner pulse, outer glow and moving contact spark. | Stop at the first valid obstruction. Keep the core visible on snow. |
| **Heavy impact** | Brief surface flash, sparks, expanding ring and fading scorch. | Give only the most important hits a short local light. |

Fix exposure for the battlefield. Use selective bloom and depth-tested effects. Darken the surrounding terrain slightly before increasing brightness. Batch or pool repeated shots. Reduce overlapping smoke, optional lights and trail length first. [Niagara scaling guidance](https://dev.epicgames.com/documentation/unreal-engine/scalability-and-best-practices-for-niagara) explains how to control effect counts.

---

# A visual language across eras

Start with a single family of buildings and one military role. Make them easy to recognize at strategy zoom in three widely separated eras. Expand the roster after these designs work side by side.

| Constant gameplay role | Prehistory | Industrial age | Future era |
| --- | --- | --- | --- |
| **Headquarters** with a dominant central roof | Timber hall, hide canopy, fire pit | Brick civic hall, clock tower | Stepped command hub, illuminated crown |
| **Resource depot** with open bays | Woven stores and bone racks | Warehouse doors and rail spur | Cargo pods and loading arms |
| **Ranged soldier** with a clear firing pose | Sling and hide mantle | Long rifle and field pack | Energy carbine and shoulder cell |

## Give artists a repeatable process

**Design from the game camera.** Spend detail on roof outlines, weapon shapes, shadows and entrances. Keep the ground lower in contrast than troops. Use broad team markings and a second cue such as a crest or stripe pattern. Check silhouettes in grayscale on grass, desert and snow. See [Blizzard’s map art guidance](https://news.blizzard.com/en-gb/article/20097658/mapmaking-best-practices-in-art-and-performance).

**Reuse the foundation.** In Blender or Maya, maintain shared humanoid rigs, hand sockets and a library of movement clips. Give weapons their own attack timing. Build modular cultural sets of roofs, walls, props and materials. Store gameplay role, era, culture, appearance and destruction recipe separately.

**Automate review.** Export thumbnails at the three gameplay zooms and a short turn, attack and collapse preview. Check that pivots, scale, movement footprints, shadows, team masks and weapon origins stay consistent through upgrades. Use one texture and lighting reference across all artists.

## The cost of a sprite collapse

At [BC7’s 16 bytes per 4 × 4 texels](https://learn.microsoft.com/en-us/windows/win32/direct3d11/bc7-format), a 1,024 × 1,024 color image occupies 1 MiB at full resolution. A 24-frame collapse is about **32 MiB with mipmaps**. Four separately drawn directions bring that to **128 MiB** for color alone if all are resident.

That example excludes depth, normals and packing waste. Cropping, streaming and reusing the same sequence across many buildings reduce the cost. Doubling both dimensions multiplies it by four. Measure the working set of a mixed-era match before committing to this route.

---

# The test that should decide

Build one short playable encounter before starting the full civilization roster. Test the leading approach first. If a major risk fails, repeat the same encounter with the alternative. Keep assets, viewpoints, lights and timing identical for a fair comparison.

## A repeatable 60-second battle

| Time | Action | What to look for |
| --- | --- | --- |
| **0–15 s** | Pan from a prehistoric camp to a fortified town. March 300 visible troops between buildings. | Can you identify each side and troop type? Look for sliding feet, shimmer and sorting errors. |
| **15–30 s** | Send 12 planes across a ridge, down a street and back up behind a tower. Redirect one mid-turn. | Check bank, terrain clearance, projected shadow, selection and muzzle alignment. |
| **30–45 s** | Fire 100 visible bolts and several beams while six buildings collapse. | Check frame spikes, obstruction, dust, readable targets and rubble timing. |
| **45–60 s** | Zoom out to 1,000 visible soldiers. Return to a selected formation through fog of war. | Watch animation transitions, memory spikes and hidden enemy effects that reveal positions. |

## How to judge it

- **Picture.** Compare the same tower as a textured mesh and as a depth-correct sprite. Review stills and full-speed pans at 1080p and 1440p. Ask testers to identify the low aircraft and the unit being hit without pausing.
- **Performance.** On the weakest planned Windows PC and a typical one, test packaged builds. A provisional 60 fps target allows 16.7 ms per frame. Record median, 95th and 99th percentile frame times, GPU memory and visible versus simulated units. Repeat a cold run and three warmed runs. Separate simulation, rendering and GPU costs using [Unreal’s profiling counters](https://dev.epicgames.com/documentation/unreal-engine/stat-commands-in-unreal-engine) or the equivalent engine profiler.
- **Production.** Time how long it takes to add a second building, its damaged appearance and a collapse. Multiply by the planned unique structures. An attractive first asset can hide an unsustainable workflow.

> **Decision rule.** Choose Unreal if it delivers the desired battle at the target frame time with manageable authoring effort. Prefer Unity if the same art meets that bar with less engineering or on more target PCs. Choose flat buildings if they visibly improve the art and pass the overlap and memory tests.
