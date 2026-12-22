# 13 · Map and terrain

**In one sentence:** the game world is one model of Martian terrain, split into 16 tiles, with three materials and our own shader, which lays sand, gravel and rock by position in the world instead of by a UV layout; above the terrain is the Mars atmosphere: a dusty sky, a low sun, fog and colour grading.

**Status:** the terrain is in the main scene and visible in the game. The building grid is fitted to it: the grid covers the flat floor of the basin, the build level lies above almost all of the ground there, and tall rocks, craters and high ground are obstacles taken from the model (see 05 and 14). The Mars atmosphere (sky, sun, fog, post-processing) is in the scene; its numbers for our camera are starting values from 2026-12-08, to be judged with the artist. The ground fog is switched off.

## Why we need it

The GDD (section 3) describes the game world as a square piece of a hostile planet with the colony in the middle. Until now a flat grey slab stood in for it. To judge whether the game looks and reads well we need the real terrain: the basin where the colony will stand, the mountains around it, rocks and craters.

The terrain is also the largest set of files in the project (the model is 30 MB, the images another 30 MB). So we must be able to explain where they come from, how they are stored and why they do not slow down work with the repository.

The terrain alone, under Unity's default blue sky and in white light, does not look like Mars. The atmosphere gives the scene colour and depth: the mountains fade into dust, and the low sun gives long shadows, which make the height of buildings and rocks easier to judge.

## How it works

1. **One model.** The team's artist (Oliwier) modelled the whole map in Blender. It comes into the project as one file, `MARS_MAP_TILES.fbx`. One unit in Unity is one metre, the Y axis points up, and the centre of the map is at (0, 0, 0).
2. **Sizes.** The map is about 1227 × 1227 m, and its height runs from about -6 m to 111 m. The part meant for play is a **basin** in the middle. Its flat floor is about 480 × 490 m (measured on the model on 2026-12-07; the artist's first note said 375 m) and lies around the middle of the world, so the grid needs no shift. The floor is not perfectly flat: its height runs from about -4.5 m to 4.2 m, and nine tenths of it lies between -2.2 m and 1.9 m. Mountain ranges around it close the view and mark the edge of the world.
3. **Tiles.** The map is cut into 16 **tiles** in a 4 × 4 layout, each about 307 m across. They are named `TILE_r0_c0` to `TILE_r3_c3` (r is the row, c is the column; rows are counted toward -Z, columns toward -X). Each tile is an empty object with its parts under it: a piece of terrain (`TERRAIN_...`), boulders and rock outcrops (`BOULDERS_...`, `OUTCROPS_...`), rock formations, and craters with a sheet of ice. Together that is 83 meshes and about 596 thousand triangles; the four middle tiles (the basin) are the most detailed.
4. **Three materials.** A material tells Unity how to draw a surface. The map has three: `MARS_Terrain` (ground), `MARS_Rock` (boulders, formations, crater rims) and `MARS_Ice` (ice in the craters). The first two use our shader, the third uses Unity's ordinary shader (URP Lit).
5. **The terrain shader.** A shader is a small program for the graphics card that works out the colour of every point on the screen. Ours is called "Beyond The Dome/Mars Triplanar" and does three things:
   - **It lays images by position in the world.** A model usually has a UV layout, a recipe saying which piece of an image goes on which triangle. For terrain more than a kilometre across, such a recipe would give seams and stretched images. Our shader does not use one: it asks where in the world (in metres) a point lies and repeats the image every few metres.
   - **It blends three layers.** On flat ground it lays sand, with patches of gravel here and there, and on steep slopes rock. It reads whether a place is steep from the slope of the surface.
   - **It projects rock from three sides.** On a vertical wall, an image laid from above would stretch into streaks. So the shader lays the rock separately along each of the three axes and blends the results by which way the wall faces. This is triplanar projection.
6. **Masks in the vertices.** The terrain pieces carry three numbers in their vertices, prepared in Blender: depressions, height and large patches. The shader uses them to darken depressions and shift the tint slightly, so the ground does not look the same everywhere. The rock material has this option off, because the rocks have no such numbers.
7. **Textures.** The images come from the Poly Haven library (CC0 licence, that is, public domain). There are four sets: sand, gravel, rock and snow. From each we use two images 2048 pixels across: the colour image and the normal map, which tells the light where the surface has small bumps. Authors and addresses are recorded in `Docs/ThirdParty.md`.
8. **Assigning the materials.** The model arrives from Blender with its own material names. The Editor script `BeyondDomeMapSetup` (menu **Tools > Beyond the Dome > Setup Map Materials**) goes through every part of the map in the scene and swaps them by name: "regolith" to `MARS_Terrain`, rocks ("ROCK", "sandstone", "basalt") to `MARS_Rock`, and ice and foam ("ICE", "foam") to `MARS_Ice`. It also keeps the import settings of the images right (normal map, repeating, filtering). The result is saved in the scene, so the script is run only when a new version of the model arrives. It works only in the Editor and is not part of the finished game.
9. **In the scene.** In `Main.unity` the map is the object `MARS_MAP_TILES` at (0, 0, 0), with no rotation and at scale 1. It replaced the flat placeholder ground.
10. **The game and the terrain.** The map has no collision shapes and the game does not need them. The mouse pointer is projected onto an invisible flat plane at the build level, not onto the terrain (see 05). The game does not read the terrain while it runs at all. Which cells are blocked by rocks, craters and high ground was measured from the model beforehand, in the Editor, and stored in the map layout (see 14).
11. **Large files.** The model and the images are stored through Git LFS (see 01): git history holds only a short reference, and the file itself is downloaded separately. Each file has a `.meta` file next to it with an identifier. Materials find the shader and the images by those identifiers, so the `.meta` files came with the package and must not be deleted or created anew.

### Atmosphere

The artist prepared the atmosphere together with the map. One Editor command sets it up, and we then changed five settings for our camera.

12. **Sky.** The background of the scene is drawn by our shader "Beyond The Dome/Mars Dusty Sky" (material `MARS_Sky`). It paints a blend from the colour of dust at the horizon to a darker one at the zenith and adds the sun's disc with a glow in the place the scene's directional light shines from. The horizon has the same colour as the fog, so the mountains pass into it smoothly.
13. **Sun.** It is the only light in the scene (`Directional Light`). It stands 28° above the horizon and has a warm colour, brightness 1.1 and soft shadows. A low sun gives long shadows.
14. **Ambient light.** Places in shadow are not black, because they get a weak light in three colours: of the sky, the horizon and the ground (Trilight mode in **Window > Rendering > Lighting > Environment**).
15. **Distance fog.** The farther a point lies from the camera, the more its colour is mixed with the colour of dust. Our fog starts 500 m from the camera and is full at 1800 m (URP's linear fog, set in the same window). With the camera at its start setting the whole view lies closer than 500 m, so the build area is clear and the mountains in the background fade.
16. **Effects profile.** The `MARS_Atmosphere` object in the scene is a global Volume, a container for effects that work in the whole scene. It points at the file `MARS_Atmosphere_Profile.asset`, which holds six effects:
    - **volumetric fog** (from the URP Volumetric Fog package): dust in the air in which shafts of sunlight show. It reaches from height 0 to 120 m and is computed up to 512 m from the camera, in 32 steps per pixel;
    - **tone mapping** (Tonemapping, ACES mode): turns very bright and very dark values into the range a screen can show, with a film-like contrast;
    - **colour grading** (Color Adjustments and White Balance): the picture is brighter (Post Exposure 0.5), has more contrast, less saturation and a warmer tint;
    - **bloom** (Bloom): very bright places glow gently;
    - **vignette** (Vignette): the corners of the picture are slightly darkened.
17. **Post-processing on the camera.** These effects are laid over the finished picture of a frame. They work only when the camera has Post Processing on, so `Main Camera` got a component with URP settings in which it is on. The camera now draws up to 2000 m (3000 m before), which still covers the whole map from the farthest zoom.
18. **Shadows.** URP draws shadows only up to a set distance from the camera (the shadow distance) and splits that distance into four bands of different precision (shadow cascades). The distance was 50 m and our camera is never closer to its focus point than 60 m, so no shadow was visible in the game. It is 500 m now, which covers the whole view with the camera at its start setting. This setting is in the file `PC_RPAsset.asset`.
19. **Extra renderer steps.** The renderer is a file (`PC_Renderer.asset`) with the list of steps in which URP draws a frame. The atmosphere added two steps to it (renderer features): `VolumetricFog`, which draws the volumetric fog, and `MarsGroundFog`, which is switched off.
20. **Ground fog (switched off).** The artist also prepared a thin layer of dense fog just above the ground. It follows the shape of the terrain thanks to a stored height map (`MARS_TerrainHeight.asset`). The layer is 0.8 m thick and is computed in 32 steps over at most 280 m. For a character standing on the ground that is enough. Our camera looks from about 170 m, so one step is several metres long and almost always misses the layer, and the effect ends in a line 280 m from the camera. The files are in the project, because the setup command needs them, but the renderer step is switched off so that it costs no drawing time. Whether to rework it for the view from above is a question for the artist.
21. **The setup command.** Everything above is set by the Editor script `BeyondDomeAtmosphere` (menu **Tools > Beyond the Dome > Setup Mars Atmosphere**). It changes the URP file and the renderer, the light, the sky and the fog, creates `MARS_Atmosphere` with its profile and turns post-processing on for the camera. Its numbers are chosen for a view from the ground, so after one run we changed five settings (table below). **Running the command again restores the artist's numbers**, because the script creates the profile anew and overwrites the scene settings. After such a run they must be set again from the table.

| Setting | Value from the script | Our value | Why |
| --- | --- | --- | --- |
| Shadow distance (`PC_RPAsset`) | 250 m | 500 m | At the start the top edge of the view sees ground 493 m from the camera. |
| Distance fog, start and end | 60 and 280 m | 500 and 1800 m | At the start the camera is 220 m from its focus point; with the script's numbers the middle of the view would be 73% hidden by fog. |
| Volumetric fog distance (profile) | 280 m | 512 m | The largest value the package allows. At the camera's farthest zoom (240 m, see 05) the light shafts reach past the middle of the picture, but not to its top edge, which sees ground about 550 m from the camera. |
| `MarsGroundFog` step (`PC_Renderer`) | on | off | A layer of 0.8 m is not visible from above (step 20). |
| Picture brightness, Post Exposure (profile) | -0.1 | 0.5 | In the artist's setup the fog close to the camera lightened the picture. Ours starts 500 m farther away, so without this change the start view was dark. |

These are starting values. The first four follow from the camera setting (pitch 50°, 220 m from the focus point at the start; see 05), and the brightness was chosen by eye. The numbers were chosen when the camera zoomed out to 600 m. Since 2026-12-08 it zooms out to 240 m at most, so that it does not show the empty space past the mountains (see 05), which means the fog and the shadow distance can still be tightened. The team judges the final look together with the artist.

### Key files

| File | Job |
| --- | --- |
| `MARS_MAP_TILES.fbx` | The model of the whole map: 16 tiles with terrain, rocks and craters. |
| `MarsTriplanar.shader` | The terrain and rock shader: images by position in the world, three layers, triplanar projection. |
| `MARS_Terrain.mat`, `MARS_Rock.mat`, `MARS_Ice.mat` | The map's three materials, with the shader settings and the images assigned. |
| `BeyondDomeMapSetup.cs` | The Editor script that assigns the materials to the parts of the map in a scene. |
| `MarsDustySky.shader`, `MARS_Sky.mat` | The sky shader and material: the colour of dust from horizon to zenith and the sun's disc. |
| `MARS_Atmosphere_Profile.asset` | The effects profile: volumetric fog, tone mapping, colour grading, bloom, vignette. |
| `BeyondDomeAtmosphere.cs` | The Editor script that sets up the atmosphere in the scene and in the render settings. |
| `PC_RPAsset.asset`, `PC_Renderer.asset` | The render settings for PC: the shadow distance and the list of renderer steps. |
| `MarsGroundFog.shader`, `MARS_GroundFog.mat`, `MARS_TerrainHeight.asset` | The ground fog (switched off) and the terrain height map it uses. |
| `Packages/com.cqf.urpvolumetricfog/` | The embedded package with the volumetric fog (author: Cristian Qiu, MIT licence). |

## Why this approach

| Option | Why not (or why) |
| --- | --- |
| Unity Terrain sculpted in the Editor | It describes the ground with one height per point, so it cannot show overhangs or vertical rock walls. The map was made in Blender, in the same program and at the same scale as the building models. |
| One mesh for the whole map | Unity skips objects the camera cannot see when drawing, but only whole objects. With one mesh it would always draw all 596 thousand triangles. Tiles outside the view are skipped, and each mesh can be described with shorter, 16-bit vertex numbers. |
| Ordinary image mapping through a UV layout | On terrain this large, seams show between tiles and images stretch on slopes. Position in the world gives one continuous pattern across the map. |
| One big image of the whole map | To be sharp up close it would need an enormous resolution. Small images repeated every few metres are sharp everywhere and take little memory. |
| The map folder in `Assets/_Project/Art/` | That is how we lay out our own assets, but the map package comes from the artist as a whole and his script knows the folder path. We leave `Assets/underthedome_map/` unchanged so later versions can be unpacked into the same place (decided 2026-12-07). |
| The artist's script rewritten to our code rules | It would be ours to maintain and would drift from later versions of the package. It stays unchanged as an art tool that works only in the Editor (decided 2026-12-07). |
| Tiles marked as Static | We store no precomputed light and no occlusion data, so it would only merge meshes at the cost of memory. We will come back to it if a frame rate measurement shows the need. |
| The roughness images from the Poly Haven sets | No material uses them, so they were not added to the project. |
| Our own volumetric fog instead of a package | Computing light in fog is a separate, hard shader. A ready package under the MIT licence does it at once, and the artist had already used and checked it. |
| The fog package fetched from a git address in `manifest.json` | Every computer that opens the project would need Git installed. An embedded package lies in the repository in exactly the version the artist used (decided 2026-12-08). |
| Changing the numbers in the artist's script | The script would drift from his next version, just like the materials script. We change the numbers in the settings files and record them in this document (decided 2026-12-08). |
| A copy of the URP file only for the atmosphere | Two more files and a change of quality settings for no gain: the game has one set of render settings on PC. |
| A shadow distance above 500 m | The shadow map has a fixed resolution, which is spread over the whole distance. The larger the distance, the less precise the shadows near the camera. |
| Ground fog switched on, with a thicker layer | It would need more steps per pixel, so it would cost drawing time, and could still show bands. It waits for the artist's decision (2026-12-08). |
| **One model in 16 tiles, a shader computed in world space, the package in its own folder (chosen)** | The map looks seamless, only what is visible is drawn, and a new version from the artist only needs unpacking. |

## Where it lives

- `Assets/underthedome_map/Models/MARS_MAP_TILES.fbx`: the map model.
- `Assets/underthedome_map/Materials/`: the three materials.
- `Assets/underthedome_map/Shaders/MarsTriplanar.shader`: the terrain and rock shader.
- `Assets/underthedome_map/Textures/`: four sets of images (colour and normal map).
- `Assets/underthedome_map/Editor/BeyondDomeMapSetup.cs`: the Editor script that assigns the materials.
- `Assets/underthedome_map/Shaders/MarsDustySky.shader` and `MarsGroundFog.shader`: the sky and ground fog shaders.
- `Assets/underthedome_map/Settings/`: the sky material, the effects profile, the ground fog material and the terrain height map.
- `Assets/underthedome_map/Editor/BeyondDomeAtmosphere.cs`: the Editor script that sets up the atmosphere.
- `Packages/com.cqf.urpvolumetricfog/`: the volumetric fog package with its licence file.
- `Assets/Settings/PC_RPAsset.asset` and `PC_Renderer.asset`: the shadow distance and the renderer steps.
- `Assets/_Project/Scenes/Main.unity`: the main scene with the `MARS_MAP_TILES` and `MARS_Atmosphere` objects, the light and the sky and fog settings.
- `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: tests of the material, renderer, profile and scene links.
- `Docs/ThirdParty.md`: sources, authors and licences of the images and the fog package.
- `.gitattributes`: the rules that send `.fbx` and `.jpg` files to Git LFS.

## How we know it works

Edit Mode tests (**Window > General > Test Runner > EditMode**), 12 for this document (1005 in the whole project):

- `MapMaterial_ProjectArt_UsesItsShader` (5 cases): the three map materials, the sky material and the ground fog material exist and each uses its shader. If the shader's `.meta` file were lost, the material would fall back to the error shader and the map would turn pink.
- `MapMaterial_ProjectArt_HasAllItsTextures` (4 cases): the ground and rock materials have 6 different images each (sand, gravel and rock, each with a colour image and a normal map), the ice material has 2, and the ground fog material has 1 (the terrain height map). The test fails if any image disappears or changes its identifier.
- `PcRenderer_ProjectSettings_HasNoMissingRendererFeature`: the renderer's list of steps holds no empty entry. Such an entry is left when the script of a step disappears, for example after the fog package is removed, and the effect silently stops being drawn.
- `AtmosphereProfile_ProjectArt_HasNoMissingEffect`: the effects profile exists and every effect in it can be loaded.
- `MainScene_ProjectScene_HasNoMissingScripts`: no object in the saved main scene has a component whose script has disappeared.

Manual check:

1. Open `Assets/_Project/Scenes/Main.unity` and press Play. Instead of the grey slab you see the red ground of Mars, and the Console shows no errors or warnings.
2. Zoom the camera out and turn it with Q and E: mountains stand around the basin, with rock instead of sand on their slopes.
3. Zoom the camera in to the ground: the sand is sharp, patches of gravel show here and there, and there are no seams between tiles.
4. Place and remove a building: it works as in document 05. The building stands on the build level (3 m), so its floor is above the ground. The gap below is for the slabs and piles of the building models; the placeholder boxes do not have them yet.
5. In a terminal, type `git lfs ls-files`: the list holds the model and the map's eight images.
6. In Play Mode the sky is rust-coloured, with no trace of blue, and the sun stands low.
7. Rocks and placed buildings cast long shadows.
8. Zoom the camera all the way out: the mountains fade into dust and the build area stays readable.
9. Select the `MARS_Atmosphere` object and switch it off in the Inspector: the picture loses its colour grading and light shafts. Switch it back on and do not save the scene.
10. In the Game window turn on **Stats** and read the frames per second. If the number is too low, the first move is to lower the number of volumetric fog steps in the profile (Max Steps).

## Likely questions

**Who made the map, and in what?** The team's artist, in Blender. The geometry, shader, materials and Editor script are the team's own work. From outside come the images from Poly Haven under the CC0 licence and the volumetric fog package under the MIT licence; both are recorded in `Docs/ThirdParty.md`.

**Why is the map cut into tiles?** Unity does not draw objects the camera cannot see. With 16 tiles it skips those outside the view; with one mesh it would always draw the whole map.

**What is a triplanar shader?** A shader that lays an image from three directions (along the X, Y and Z axes) and blends the results by which way the surface faces. That keeps rock on a vertical wall from stretching into streaks.

**Why does the terrain have no UV layout?** Because on a map more than a kilometre across it would give seams and stretching. The shader takes a point's position in the world in metres and repeats the image by it.

**How does the shader know where to put rock and where sand?** From the slope of the surface: flat places get sand and gravel, steep ones rock. The slope limits are sliders in the material.

**Do buildings stand on the terrain?** Not directly. They all stand on one build level (3 m), which lies above the ground almost everywhere on the basin floor, and the mouse points at a place on a flat plane at that height (see 05). Cells where the ground or a rock rises above that level, and the craters with ice, are obstacles (see 14).

**Why does the map have no collision?** The game does not use it: nothing walks on the terrain or bumps into it, and the pointed place is worked out from where a ray crosses a plane.

**Why is the map folder outside `Assets/_Project/`?** The package comes from the artist as a whole and his script knows its path. Left unchanged, it lets the next version be unpacked into the same place.

**What happens if someone deletes an image's `.meta` file?** Unity gives the image a new identifier, the material loses its reference to it, and part of the map changes its look. The test `MapMaterial_ProjectArt_HasAllItsTextures` catches this.

**How much memory do the map's images take?** Eight images 2048 pixels across. By the artist's measurement, about 30 to 35 MB of graphics card memory.

**What does the atmosphere consist of?** A sky drawn by our shader, one low sunlight, ambient light in three colours, distance fog in the colour of dust, and an effects profile: volumetric fog, tone mapping, colour grading, bloom and vignette.

**How does distance fog differ from volumetric fog?** Distance fog only mixes a point's colour with the colour of dust, the more strongly the farther the point lies from the camera; it is almost free. Volumetric fog computes how much sunlight the dust scatters on the way from the camera to the point, so shafts of light and shadows show in it; it costs 32 steps of computation for every pixel.

**Where does the volumetric fog come from?** From the URP Volumetric Fog package (author Cristian Qiu, MIT licence). It is the only part of the atmosphere the team did not write itself. The package lies in the `Packages/` folder as an embedded package, together with its licence file, and is recorded in `Docs/ThirdParty.md`.

**What is an embedded package?** A package whose files lie in the project's `Packages/` folder and in our repository instead of being fetched from the network. It is not in `manifest.json`; Unity finds it by itself. Everyone on the team has exactly the same version.

**Why did buildings cast no shadows before?** URP draws shadows only up to a set distance from the camera. It was 50 m, and the camera is at least 60 m from the place it looks at. The distance is 500 m now.

**Why did the artist's numbers have to change?** He chose them for a character walking on the ground: the fog thickened from 60 m and was full at 280 m. Our camera looks from above, 220 m from its focus point, so the same fog would hide almost the whole build area.

**Why is the ground fog switched off?** Its layer is 0.8 m thick, and the computation takes 32 steps along the way from the camera. From a height of about 170 m a step is several metres long and misses the layer, so the effect is almost invisible while it costs drawing time.

**What happens if someone runs Setup Mars Atmosphere again?** The script restores its own numbers: fog from 60 to 280 m, shadow distance 250 m, volumetric fog distance 280 m, the ground fog switched on and a darker picture (Post Exposure -0.1). The five values from the table in this document must then be set again.

**What is post-processing?** Corrections laid over the finished picture of a frame, like a filter on a photograph: contrast, tint, glow, darkened corners. The scene is first drawn as usual, and then the whole picture passes through these corrections.
