# 13 · Map and terrain

**In one sentence:** the game world is one model of Martian terrain, split into 16 tiles, with three materials and our own shader, which lays sand, gravel and rock by position in the world instead of by a UV layout.

**Status:** the terrain is in the main scene and visible in the game. The building grid is fitted to it: the grid covers the flat floor of the basin, the build level lies above almost all of the ground there, and tall rocks, craters and high ground are obstacles taken from the model (see 05 and 14). The Martian sky, fog and light are a separate, later task.

## Why we need it

The GDD (section 3) describes the game world as a square piece of a hostile planet with the colony in the middle. Until now a flat grey slab stood in for it. To judge whether the game looks and reads well we need the real terrain: the basin where the colony will stand, the mountains around it, rocks and craters.

The terrain is also the largest set of files in the project (the model is 30 MB, the images another 30 MB). So we must be able to explain where they come from, how they are stored and why they do not slow down work with the repository.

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

### Key files

| File | Job |
| --- | --- |
| `MARS_MAP_TILES.fbx` | The model of the whole map: 16 tiles with terrain, rocks and craters. |
| `MarsTriplanar.shader` | The terrain and rock shader: images by position in the world, three layers, triplanar projection. |
| `MARS_Terrain.mat`, `MARS_Rock.mat`, `MARS_Ice.mat` | The map's three materials, with the shader settings and the images assigned. |
| `BeyondDomeMapSetup.cs` | The Editor script that assigns the materials to the parts of the map in a scene. |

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
| **One model in 16 tiles, a shader computed in world space, the package in its own folder (chosen)** | The map looks seamless, only what is visible is drawn, and a new version from the artist only needs unpacking. |

## Where it lives

- `Assets/underthedome_map/Models/MARS_MAP_TILES.fbx`: the map model.
- `Assets/underthedome_map/Materials/`: the three materials.
- `Assets/underthedome_map/Shaders/MarsTriplanar.shader`: the terrain and rock shader.
- `Assets/underthedome_map/Textures/`: four sets of images (colour and normal map).
- `Assets/underthedome_map/Editor/BeyondDomeMapSetup.cs`: the Editor script that assigns the materials.
- `Assets/_Project/Scenes/Main.unity`: the main scene with the `MARS_MAP_TILES` object.
- `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: tests of the material links.
- `Docs/ThirdParty.md`: sources, authors and licences of the images.
- `.gitattributes`: the rules that send `.fbx` and `.jpg` files to Git LFS.

## How we know it works

Edit Mode tests (**Window > General > Test Runner > EditMode**), 6 for this document (778 in the whole project):

- `MapMaterial_ProjectArt_UsesItsShader` (3 cases): each of the three materials exists and uses its shader. If the shader's `.meta` file were lost, the material would fall back to the error shader and the map would turn pink.
- `MapMaterial_ProjectArt_HasAllItsTextures` (3 cases): the ground and rock materials have 6 different images each (sand, gravel and rock, each with a colour image and a normal map), and the ice material has 2. The test fails if any image disappears or changes its identifier.

Manual check:

1. Open `Assets/_Project/Scenes/Main.unity` and press Play. Instead of the grey slab you see the red ground of Mars, and the Console shows no errors or warnings.
2. Zoom the camera out and turn it with Q and E: mountains stand around the basin, with rock instead of sand on their slopes.
3. Zoom the camera in to the ground: the sand is sharp, patches of gravel show here and there, and there are no seams between tiles.
4. Place and remove a building: it works as in document 05. The building stands on the build level (3 m), so its floor is above the ground. The gap below is for the slabs and piles of the building models; the placeholder boxes do not have them yet.
5. In a terminal, type `git lfs ls-files`: the list holds the model and the map's eight images.

## Likely questions

**Who made the map, and in what?** The team's artist, in Blender. The geometry, shader, materials and Editor script are the team's own work. Only the images come from outside: Poly Haven, CC0 licence, recorded in `Docs/ThirdParty.md`.

**Why is the map cut into tiles?** Unity does not draw objects the camera cannot see. With 16 tiles it skips those outside the view; with one mesh it would always draw the whole map.

**What is a triplanar shader?** A shader that lays an image from three directions (along the X, Y and Z axes) and blends the results by which way the surface faces. That keeps rock on a vertical wall from stretching into streaks.

**Why does the terrain have no UV layout?** Because on a map more than a kilometre across it would give seams and stretching. The shader takes a point's position in the world in metres and repeats the image by it.

**How does the shader know where to put rock and where sand?** From the slope of the surface: flat places get sand and gravel, steep ones rock. The slope limits are sliders in the material.

**Do buildings stand on the terrain?** Not directly. They all stand on one build level (3 m), which lies above the ground almost everywhere on the basin floor, and the mouse points at a place on a flat plane at that height (see 05). Cells where the ground or a rock rises above that level, and the craters with ice, are obstacles (see 14).

**Why does the map have no collision?** The game does not use it: nothing walks on the terrain or bumps into it, and the pointed place is worked out from where a ray crosses a plane.

**Why is the map folder outside `Assets/_Project/`?** The package comes from the artist as a whole and his script knows its path. Left unchanged, it lets the next version be unpacked into the same place.

**What happens if someone deletes an image's `.meta` file?** Unity gives the image a new identifier, the material loses its reference to it, and part of the map changes its look. The test `MapMaterial_ProjectArt_HasAllItsTextures` catches this.

**How much memory do the map's images take?** Eight images 2048 pixels across. By the artist's measurement, about 30 to 35 MB of graphics card memory.
