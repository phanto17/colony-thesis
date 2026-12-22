# 14 · Obstacles from the map

**In one sentence:** a command in the Unity Editor measures the map model cell by cell and writes into the map layout every cell where a building cannot stand, so the obstacles in the game data match the rocks, craters and high ground the player sees.

**Status:** done for today's map: 105 obstacle cells out of 2304, stored as 36 rectangles. The command has to be run again whenever the map model, the grid or the build level changes; a test reminds us when we forget.

## Why we need it

The building grid knows nothing about the terrain. It only knows a list of obstacle cells from the map layout (see 05 and 06). Until now that list held three made-up rectangles that matched nothing on the map, so a factory could be placed inside a rock.

Typing the real obstacles in by hand would mean comparing 2304 cells with the model by eye, and doing it again after every new version of the map from the artist. A person would make mistakes, and nobody could say why a given cell is blocked. A command that applies one written rule gives the same result every time, and the rule can be explained in one sentence.

## How it works

1. **The rule.** A cell is an obstacle in two cases. First: something in it, ground or rock, rises above the build level (3 m, see 05), so it would poke through the floor of a building. Second: the cell lies under crater ice, however low the ice is, because a building must not stand in a crater.
2. **What is measured.** The map model is made of **meshes**: surfaces built from triangles. The corners of the triangles are **vertices**. The command looks at every vertex of every mesh of the map: where it lies (X and Z) and how high it is (Y). It takes the position in the world, not the one in the model file, so a map that was moved or turned in the scene is measured where it stands.
3. **The highest point of each cell.** For each vertex the command finds the grid cell it lies in, with the same class the game uses (`BuildGridGeometry`, see 05), and remembers the highest point seen in that cell. Vertices outside the grid are skipped, because the map (about 1227 m across) is much larger than the grid (480 m).
4. **Always blocking materials.** A mesh drawn with a material from the "always blocking" list blocks every cell in which it has a vertex. Today the list holds one material: `MARS_Ice`, the ice in the craters (see 13).
5. **The answer for each cell.** When all meshes are measured, each cell gets its answer. It is an obstacle if a material blocked it or if its highest point lies above the build level. A point exactly at the build level does not block. A cell in which nothing was measured is free.
6. **Joining cells into rectangles.** The map layout stores rectangles, not single cells. The command goes through the grid row by row. At the first obstacle cell that is not taken yet, it stretches a rectangle along the row for as long as obstacle cells continue. Then it extends the rectangle over the following rows, for as long as that whole stretch is an obstacle in the next row too. A rock that covers six cells then takes one entry instead of six. Together the rectangles cover exactly the obstacle cells, none of them twice.
7. **Writing the result.** The rectangles replace the obstacle list in `MapLayout.asset`. The deposits are not touched. The file is saved at once, and the change is entered in the Editor's undo history.
8. **The report.** The Console shows one line, for example "105 obstacle cells in 36 rectangles written to Assets/_Project/Data/MapLayout.asset". Then the command checks the whole layout (`MapLayout.Validate`, see 06). If a deposit now lies on a new obstacle, the Console shows the problem and the deposit has to be moved by hand.
9. **The settings.** What the command works with is kept in a data file, `MapObstacleSettings.asset`: the map model, the always blocking materials, the grid settings, the map layout and the game database (needed for the check in step 8). The command finds the map in the open scene as the copy of that model, not by the name of the object, so renaming the object does not break it.
10. **Today's result.** On the map as of 2026-12-07, with a grid of 48 × 48 cells and a build level of 3 m: 105 obstacle cells out of 2304 (4.6 %). 29 of them are ground above the build level, 56 are rocks and 20 are crater ice.
11. **What the rule leaves free.** A rock lower than the build level does not block its cell: the floor of a building passes above it. About 70 cells hold such a rock, 1 to 3 m high. This is a decision (2026-12-07), not an oversight; see the questions below.

**When to run the command.** Open `Main.unity` and choose **Tools > Colony > Mark Obstacles From Map** after any of these: a new version of the map model, a change of the grid size or the cell size, a change of the build level, or moving the map in the scene.

### Key classes

| Class | Job |
| --- | --- |
| `MapHeightSurvey` | The notebook of the measurement: for each grid cell, the highest point seen and whether the cell is always blocked. `FindObstacleCells` answers which cells are obstacles for a given build level. Plain C#, needs no scene. |
| `ObstacleRectangles` | `Merge` joins obstacle cells into rectangles. |
| `MapObstacleFinder` | Goes through all meshes under the map object, hands their vertices to the survey and returns the rectangles. |
| `MapObstacleSettings` | The data file with the model, the materials, the grid settings, the layout and the database. `Validate()` lists what is not chosen. **Create > Colony > Map Obstacle Settings**. |
| `MapObstacleCommand` | The menu command: finds the settings and the map in the open scene, runs the finder, writes the layout and reports to the Console. |
| `MapLayout.ReplaceObstacleAreas` | Swaps the obstacle list of the layout. Only the tool's assembly can call it; the game cannot. |

All of this is in its own assembly, `Colony.EditorTools`, which exists only in the Unity Editor. It is not part of the built game. The tool knows the game data (`Colony.Data`) and the grid (`Colony.Building`); no game assembly knows the tool.

## Why this approach

| Option | Why not (or why) |
| --- | --- |
| Obstacles typed in by hand in the Inspector | 2304 cells to compare with the model by eye, again after every new version of the map. Slow, easy to get wrong, and nobody could justify each cell. |
| Checking the terrain while the game runs | The map would need collision shapes (see 13), and the placement rules would depend on the scene and on physics. Our rules are plain C# checked by tests without a scene (see 02); a list of cells is all they need. The terrain does not change during play, so measuring it once is enough. |
| Blocking every cell that holds any rock | It would also block the cells with rocks 1 to 3 m high (about 70), which fit under a floor. It needs no new code: adding the rock material to the always blocking list does it. We left it out until we see the building models on their piles (decided 2026-12-07). |
| Measuring whole triangles instead of vertices | The highest point of a triangle is always one of its corners, so vertices lose nothing in height. What they can miss is a triangle that crosses a cell without having a corner in it. On the ground the vertices lie about 1.2 m apart, about 70 in a 10 m cell, so that cannot happen there; only a large triangle of a rock could clip the corner of a neighbouring cell. Exact triangle-against-cell geometry would be much more code for that rare case. |
| Measuring the model file instead of the map in the scene | The model file does not know which material each part has: the materials are assigned to the copy in the scene (see 13). A measurement from the file missed cells with crater ice. The file also does not know where the map stands in the scene. |
| The tool inside the game's assemblies | Code that uses the Editor cannot be part of the built game. A separate Editor-only assembly keeps it out, and keeps the dependency one-way. |
| Extending the artist's Editor script | That script is the artist's tool and arrives with every map package (see 13). Our change would be lost with the next version. |
| A pop-up window with the result | The command writes to the Console instead, so it can also be run from the command line, without anyone clicking a window away. |

## Where it lives

- `Assets/_Project/Scripts/EditorTools/`: the five classes of the tool and `Colony.EditorTools.asmdef` (Editor only; uses `Colony.Data` and `Colony.Building`).
- `Assets/_Project/Data/MapObstacleSettings.asset`: the settings of the command.
- `Assets/_Project/Data/MapLayout.asset`: the file the result is written to.
- `Assets/_Project/Scripts/Data/MapLayout.cs`: `ReplaceObstacleAreas`.
- `Assets/underthedome_map/Models/MARS_MAP_TILES.fbx`: the map model that is measured.
- `Assets/_Project/Tests/EditMode/EditorTools/`: the tests of the tool.
- `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: the checks of the real files.

## How we know it works

Edit Mode tests (**Window > General > Test Runner > EditMode**), 45 for this document (1005 in the whole project):

- `MapHeightSurveyTests` (16): an empty survey leaves every cell free; a point above the build level marks its cell and no other; a point below the build level or exactly at it does not; of two points in one cell the higher one counts, whichever came first; points outside the grid are ignored; a blocked cell is an obstacle even with low ground, and blocking outside the grid is ignored; a height that is not a number and a grid or cell size of zero are programming errors. An infinite height is refused like one that is not a number.
- `ObstacleRectanglesTests` (10): no obstacles give no rectangles; one cell gives one rectangle; a run along a row and a full block give one rectangle each; an L shape gives two; cells that touch only at their corners give one rectangle each; a rectangle at the edge of the grid stays inside it; scattered shapes are covered exactly, every obstacle cell once and no free cell; the table that was passed in is left unchanged; a missing table is a programming error. The tests draw the cells as text, so the shape can be seen in the test itself.
- `MapObstacleFinderTests` (13): the tests build small meshes in memory. A map without meshes gives nothing; a mesh above the build level gives its cell and one below gives nothing; a mesh moved in the scene is measured where it stands; a low mesh with an always blocking material gives its cell, and with another material nothing; a missing map, grid settings or material list is a programming error; a mesh filter without a mesh is skipped, a low mesh without a renderer blocks nothing, and an empty entry in the list of always blocking materials is refused.
- `MapObstacleSettingsTests` (4): complete settings, and settings without any blocking material, have no problems; empty settings report every required reference; an empty slot in the material list is reported.
- `ProjectSetupTests` (2 for this document): the real `MapObstacleSettings.asset` has every reference; the obstacles stored in `MapLayout.asset` are equal to a fresh measurement of the map in the saved main scene. The second test loads `Main.unity` on the side (as a preview scene, without changing what is open in the Editor), measures the map and compares. It fails when the model, the grid, the build level or the place of the map changes and nobody has run the command again.

To check by hand:

1. Open `Main.unity` and choose **Tools > Colony > Mark Obstacles From Map**. The Console shows "Tools/Colony/Mark Obstacles From Map: 105 obstacle cells in 36 rectangles written to Assets/_Project/Data/MapLayout.asset." and no errors. `git status` shows no change in `MapLayout.asset`: the stored result was already current.
2. Press Play and choose a building. Move the preview over a tall rock, over a crater with ice and onto the slope at the edge of the basin: the preview is red and a click places nothing. On open ground it is green.
3. Find a low rock on open ground: the preview stays green there. This is point 11 above.
4. Exit Play. In `BuildGridSettings.asset` change the build level from 3 to 1 and run the test `MapLayoutAsset_ProjectData_ObstaclesMatchTheMapInTheMainScene`: it fails, because the stored obstacles were measured for 3 m. Set the build level back to 3; the test passes again.
5. Select `MapObstacleSettings.asset`, clear the Map Layout field and run the command: the Console shows "Map obstacle settings: the map layout is not chosen." and nothing is written. Put `MapLayout.asset` back.

## Likely questions

**Why are the obstacles stored in data and not worked out while the game runs?** The terrain does not change during play. So it is measured once, in the Editor, and the result is stored in the map layout. The game rules stay plain and fast, are checked by tests without a scene, and the map needs no collision shapes.

**What exactly makes a cell an obstacle?** One of two things: something in the cell, ground or rock, rises above the build level, or the cell lies under crater ice.

**Why can a building stand over a small rock?** A rock lower than the build level (3 m) fits under the floor of the building, which stands on piles. Only what would poke through the floor blocks. If it looks wrong with the final building models, adding the rock material to the always blocking list blocks every rock, without a change in the code.

**Why does the tool look at vertices and not at the whole surface?** The highest point of a triangle is always one of its corners, so no height is lost. On the ground the vertices lie about 1.2 m apart, so every 10 m cell holds dozens of them.

**What do we do when the artist sends a new map?** Unpack it, run the artist's material command (see 13), then run **Tools > Colony > Mark Obstacles From Map**, read the Console and commit the changed `MapLayout.asset`. If someone forgets, the test `MapLayoutAsset_ProjectData_ObstaclesMatchTheMapInTheMainScene` fails.

**Why does that test open the scene instead of measuring the model file?** Because the materials are assigned to the copy of the map in the scene. The model file alone does not say which parts are ice, so a measurement from the file misses the craters.

**Can the command spoil the deposits?** No. It replaces only the obstacles. If a new obstacle lands on a deposit, the layout check reports it in the Console, and the game would not start with such a layout (see 06), so it cannot go unnoticed.

**Why rectangles and not a list of single cells?** The map layout already stored rectangles (see 06). 36 entries are easier to read in the Inspector and in a git comparison than 105.

**Is the tool part of the finished game?** No. Its assembly exists only in the Unity Editor. The game gets only the result: the obstacle list in the map layout.

**Why is the edge of the basin blocked without a separate rule?** Where the slopes around the basin reach into the grid, the ground rises above the build level, so the same rule marks those cells. Outside the grid nothing can be built anyway.
