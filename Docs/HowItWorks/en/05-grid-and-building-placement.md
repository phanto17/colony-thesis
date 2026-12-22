# 05 · Grid and building placement

**In one sentence:** the colony's ground is divided into invisible square cells, every building covers a whole number of them, and all buildings stand at one fixed height called the build level.

**Status:** prototype. Buildings are shown as plain boxes. Placing a building takes its build cost from global storage (see 07), and the right mouse button removes a building. A building is chosen with a key or a button on the bar at the bottom of the screen (see 08), and the Cinemachine package drives the camera. Holding Q or E moves the camera to the left or right along a circle around the place it looks at. The grid covers the flat floor of the basin on the Mars map (see 13). Obstacles are marked from the terrain by an Editor tool (see 14), deposits are placed by hand in the map layout, and a mining drill stands only on a deposit. Placed buildings are written to the save file with the F5 key and loaded with F9 (see 12). A left click on a placed factory opens its panel with the production queue (see 08 and 10). Buildings cannot be rotated.

## Why we need it

Buildings must not overlap (GDD §3), and each one has a fixed size. Checking this with free positions and model shapes would be slow and unpredictable. A grid turns the question "do these two buildings collide?" into "is any of these cells already taken?", which is a simple lookup.

The terrain is not flat, but our buildings are modelled on concrete slabs and piles. So that every model fits everywhere, all buildings stand at exactly the same height. The slab or piles of the model reach down to the uneven ground below.

The map is not empty. Some cells hold obstacles that nothing can stand on, others hold resource deposits. A mining drill extracts a resource only while it stands on a deposit (GDD §3), so the placement rules must know what lies under a building.

Building must also cost something: otherwise the player would not need to plan, and the whole economy (mining, production, storage) would have no purpose. So placing a building takes resources from global storage.

## How it works

1. **The grid.** The playable area is 48 × 48 cells, each 10 m × 10 m (480 m × 480 m in total). It covers the flat floor of the basin on the Mars map (see 13; decided 2026-12-07). The grid is centred on the middle of the map. Cell (0, 0) is the corner with the lowest X and Z; columns run along X, rows along Z. The grid is never drawn: the player only sees the building preview jump from cell to cell.
2. **Footprint.** Each building type says how many cells it covers, for example 2 columns × 2 rows. This is its footprint. A Silo is 1 × 1, a Residential Building 2 × 2, a Factory 3 × 2 (placeholder sizes).
3. **Snapping.** When the player points at the ground, we look for the footprint whose centre is nearest to the pointer. A 1 × 1 building is centred in the cell under the pointer. A 2 × 2 building is centred on the nearest corner where four cells meet. Each axis is snapped on its own, so a 3 × 2 building is centred in a cell along X and on a cell border along Z.
4. **Ground under the grid.** Under the grid lies the ground (`GroundMap`), which remembers for each cell whether it holds an obstacle (for example a rock), a deposit or nothing. Obstacles and deposits come from the map layout (`MapLayout`, see 06): two lists of rectangles of cells. Deposits are placed there by hand. Obstacles are written there by an Editor tool that measures the terrain (see 14). The ground is built once, when the game starts, and placing or removing buildings does not change it. No building may stand on an obstacle. A mining drill (a building with a required deposit) must have every footprint cell on a deposit of the right kind (decided 2026-12-03). Other buildings may stand on a deposit: a deposit matters only to drills.
5. **Checking.** The spot is checked in five steps: first, are all the footprint's cells inside the grid; second, is none of them an obstacle; third, is every one of them free; fourth, if the building needs a deposit, does every cell lie on that kind of deposit; fifth, does storage hold the whole build cost. The answer is one of six values: allowed, outside the grid, obstacle, occupied, not on the required deposit, not enough resources. The cells are checked before the cost, so when the spot is occupied and resources are short too, the answer is "occupied": the player learns first that nothing can stand there anyway.
6. **Placing.** If the answer is "allowed", the build cost is taken from storage exactly once, the cells remember which building took them, the building is added to the list of placed buildings, and an event announces it so the scene can show it. Every building gets level 1. A factory (a building with production slots, see 06) also gets its own empty production queue, which the registry hands to the production system (see 10). Taking the cost is "all or nothing" (see 07): if even one resource is short, nothing is taken and nothing is placed.
7. **Which building stands on this cell.** Each cell remembers not only that it is taken but also by which building. So the question "what stands on cell (12, 30)?" is one read from a table, not a search through the list of all buildings.
8. **Removing.** Removing a building frees exactly its cells, takes it off the list and announces it with an event so the scene removes its box. Storage gets nothing back: there is no refund (decided 2026-12-01). Removing a factory also stops its production queue; materials taken for items already started are lost.
9. **State for a saved game.** `CaptureState()` copies the list of buildings: for each one, its type, the cell its lowest corner stands on and its level; for a factory also the state of its production queue, and for a mining drill the state of its extraction cycle (see 15). The other cells follow from this, because the footprint comes from the type. `Restore(state)` does the opposite. First it checks the whole saved state on a separate, empty grid standing on the same ground. If any entry is empty, reaches outside the grid, stands on an obstacle, overlaps another, is a mining drill off its deposit, has a level its building type does not have, or has a wrong production queue (a factory without a queue, a queue on a building that makes nothing, or a queue that cannot be restored) or a wrong extraction cycle (a drill without a cycle, a cycle on a building that requires no deposit, or a cycle with impossible progress), nothing changes and an error is reported. Only when everything is valid does it remove the current buildings and place the saved ones. It does not take the cost again, because the player paid it before saving. In the save file the building type and the queue's recipes are written as ids (see 12).
10. **Build level.** A position on the grid has only two numbers (X and Z). The height is not part of it: it is one value for the whole map, kept in the grid settings. Nothing in the rules can give a building a different height. The build level is 3 m now (decided 2026-12-07; a placeholder until we know how long the piles under the building models are). The ground on the basin floor lies between -4.5 m and +4.2 m, most of it below 2 m, so at 3 m a floor stands above the ground almost everywhere. Where the ground or a rock rises higher, the cell is an obstacle (see 14).

Example: the pointer is 1 m east and 1 m north of the map centre. For a Silo (1 × 1) the result is cell (24, 24), whose centre is 5 m east and 5 m north of the map centre. For a Residential Building (2 × 2) the result is cells (23, 23) to (24, 24), centred exactly on the map centre.

Example with costs: at the start storage holds 100 Iron and 20 Steel, and a Residential Building costs 20 Iron and 5 Steel (placeholder values, see 06 and 07). After four Residential Buildings, 20 Iron and 0 Steel are left. The fifth cannot be placed: the preview is red because Steel is short, and a click takes nothing. A Silo (10 Iron, no Steel) can still be placed. Removing a Residential Building gives back no Iron or Steel.

Example with a deposit: one of the iron deposits covers cells (36, 26) to (38, 28), so 3 × 3. A Mining Drill has a 2 × 2 footprint, so it fits on that deposit in four places, for example on cells (36, 26) to (37, 27). Moved one cell east, onto cells (38, 26) to (39, 27), it has two cells off the deposit, so the answer is "not on the required deposit". A Silo on the same deposit is allowed.

### Key classes

| Class | Job |
| --- | --- |
| `BuildGridSettings` (data) | Cell size, number of columns and rows, height of the build level. |
| `BuildingDefinition` (data) | One building type: id, name, footprint in cells, build cost and the other building data (see 06). The list of buildings to choose from comes from the game database (`GameDatabase`). |
| `MapLayout` (data) | The hand-placed map layout: rectangles of obstacles and deposits (see 06). |
| `GridCell` | Address of one cell: column and row. |
| `GridArea` | A rectangle of cells: the footprint of a building at a given place. `FromRect` turns a rectangle from data into such an area. |
| `GroundMap` | The ground under the grid: for each cell an obstacle, a deposit or nothing. Answers whether an area has an obstacle and whether all of it lies on a given kind of deposit. |
| `GroundPoint` | A position on the build level in metres (X and Z only). |
| `BuildGridGeometry` | Converts metres to cells (snapping, the cell under a point) and cells back to metres. |
| `BuildGrid` | Stands on the ground (`GroundMap`) and remembers which building covers each cell; answers allowed / outside the grid / obstacle / occupied; takes and frees a building's cells. |
| `PlacementResult` | The answer to "may the building stand here?": allowed, outside the grid, obstacle, occupied, not on the required deposit, not enough resources. |
| `BuildingRegistry` | The list of placed buildings; the only way to add or remove one; checks the deposit rule for drills; takes the cost from storage (`GlobalStorage`) when placing; adds a building's capacity bonus to storage when the building is placed and takes it away when the building goes (a silo, see 07); in the same way adds the building's energy use and production to the energy balance (`PowerSystem`, see 09) and takes them off; creates a factory's production queue, hands it to the production system (`ProductionSystem`, see 10) and takes it away on removal; in the same way creates a drill's extraction cycle and hands it to the mining system (`MiningSystem`, see 15); raises `OnBuildingPlaced` and `OnBuildingRemoved`; copies and restores its state. |
| `PlacedBuilding` | One building on the grid: its type, its cells, its level and (factories only) its production queue. |
| `BuildingRegistryState`, `PlacedBuildingState` | State for a saved game: the list of buildings, each as a type, a corner cell, a level and (factories only) the state of its production queue. |

All of these except the three data classes are plain C# with no connection to the scene, so they can be tested without pressing Play (see 02).

### In the scene: pointing, preview and camera

1. **Where the mouse points.** We draw an imaginary straight line (a ray) from the camera through the mouse pointer. We do not ask where this line hits the terrain. We ask where it crosses a flat, horizontal, invisible plane at the height of the build level. This is the whole "height lock": hills and holes in the terrain cannot change the result, and the terrain needs no collision shape for building.
2. **Preview.** The crossing point is snapped to cells (step 3 above), and a preview box is shown there, standing on the build level. It is green when the rules answer "allowed" and red otherwise (outside the grid, obstacle, occupied, not on the required deposit, or not enough resources).
3. **Placing.** A left click asks the rules to place the selected building. If they agree, the cost leaves storage and a grey box appears in its place. A building is chosen in two ways that always agree: number keys 1 to 4 (Silo, Residential Building, Factory, Mining Drill) or a click on a button of the bar at the bottom of the screen. The button of the chosen building has a green border. A click on the bar never places or removes a building behind it: while the pointer is over the bar, the preview disappears (details of the bar in 08). A left click on a placed factory does not place a new building; it opens that factory's panel (see 08 and 10). Like the bar, the panel stops clicks: a click on the panel does not reach the buildings behind it.
4. **Removing.** A right click finds the cell under the pointer (with the same ray to the build level) and removes the building covering it. Its box disappears. A right click on an empty cell does nothing. Note: what counts is the cell on the build level, so point at the base of a box, not its roof, because the roof of a tall box hides the cells behind it.
5. **Camera.** The camera looks down from a fixed angle (50° below the horizon, turned by 45°) at an invisible focus point (the `Camera Focus` object) on the build level. W, A, S, D or the arrow keys move that point; the mouse wheel changes the camera's distance from it (60 to 240 m, 220 m at the start). The point cannot leave the grid. The camera itself is placed by the Cinemachine package: our virtual camera (the `Isometric Camera` object) follows the focus point at the set distance, with light smoothing (damping) of its movement, and the Cinemachine brain (`CinemachineBrain`) on the real camera (`Main Camera`) copies its position every frame. Our script only says where the point is and how far away the camera should be; Cinemachine does the smooth move there.

   **View limits.** The map ends behind the mountain ring, and past it there is nothing: only the plain colour of the sky shows. The farther the camera is, the more ground it shows, so from far away it would look past the mountains. That is why the camera has two limits. First, it does not move farther away than 240 m. Second, its **pan range** shrinks with the distance: up to 160 m the focus point can reach every edge of the grid (240 m from the map centre), beyond that the range shrinks evenly, and at the farthest zoom it is 80 m from the centre. Example: at the start distance of 220 m the point can move 120 m from the centre. When the player zooms out while looking at the edge of the grid, the view slides towards the centre by itself. The range never drops to zero, so W, A, S, D move the view at every distance. The numbers 160, 240 and 80 m come from a measurement on the terrain heights for a 16:9 screen (see "How we know it works"): with larger values the empty space past the map edge enters the picture. The farthest zoom shows about 70% of the grid at once; the player sees the rest by panning or zooming in.
6. **Turning the camera.** While the player holds Q, the camera moves to the left, and while they hold E, to the right, along a circle around the focus point. Letting go of the key stops it, anywhere on the circle (decided 2026-12-07). The camera keeps looking at the same place, only from another side, so the ground on the screen turns the opposite way to the camera. This works in two steps. The key moves only the target angle, by 90° per second (a full circle in 4 seconds). The camera's real angle follows the target like a weight on a spring (`Mathf.SmoothDamp`, smoothing time 0.3 s): when the key is pressed it starts gently and speeds up, and during the turn it stays a little behind the target. When the key is released the target stops, and the camera catches up gently and slows down, just as the camera catches up with the focus point after a W, A, S, D move. When less than 0.01° is left, the turn ends. A short tap of the key turns the camera by only a few degrees. The camera can keep turning forever; so that the angle numbers do not keep growing, both angles are moved together by a full 360° when the current one leaves the 0–360° range. The gap between them does not change, so nothing shows on the screen. The downward angle (50°) does not change. W, A, S, D always move the view relative to the screen: W moves it up the screen at every camera angle. The turn is timed with Unity's unscaled clock, as panning is, so the camera also turns while game time stands still (for example after the colony is lost, see 11). The grid does not turn: building footprints still run along the X and Z axes, and the screen only shows them from another side. Placing and removing needed no change, because the pointing ray (step 1) always starts at the real camera, wherever it is at that moment. The camera angle is not written to the save file (decided 2026-12-05): after a load the camera looks the way it did before.
7. **Obstacles and deposits.** Obstacles get no marker of their own: they are the tall rocks, the craters and the high ground the player already sees on the terrain. At the start `GroundFeaturesView` draws every deposit as a brown block. Its flat top lies at the build level, where a drill's floor will stand, and it reaches 10 m down, so the terrain hides its lower part. A thin tile will not do: the game does not know how high the terrain is, so it could not lay the tile on the ground. The blocks are drawn once, because deposits do not change during a game.
8. **Who connects what.** One object in the scene, `GameBootstrap`, checks the data (the map layout too) and creates storage, the ground, the grid, the energy balance, the production system, the rules and the controls when the scene starts. It hands storage, the energy balance and the production system to the placement rules, the building list to the picker bar, the recipes to the factory panel, and everything together to the camera, the placement controller and the view. The controller listens for clicks on the bar. No script searches for another one.

| Class (in `Colony.Game` unless noted) | Job |
| --- | --- |
| `GameBootstrap` | Creates everything at scene start and connects the parts. |
| `PrototypeControls` | The keys and mouse buttons of the prototype, read through Unity's Input System. `TurnDirection` says whether Q, the camera to the left (-1), or E, the camera to the right (1), is held right now, or neither or both (0). |
| `BuildSite` | The build level in the scene: pointer on the screen → a footprint or a single cell, and cells → position in the world. |
| `BuildingPlacementController` | Remembers the chosen building (from a key or from the bar). Every frame: skips the world while the pointer is over the bar or the factory panel, removes a building on a right click, opens the panel on a left click on a factory, finds the cells under the pointer, shows the preview, places on a left click. |
| `BuildingPlaceholder` | A box standing in for a model: a building (sized to the footprint, 8 m tall) or a deposit (at a given height). It is drawn with the material the view creating it passes in; in the scene all three views have the same `PlaceholderBox` material linked. The code gives each box its colour. |
| `GroundFeaturesView` | Draws the deposits of the map layout as placeholder blocks, once, at the start. |
| `PlacedBuildingsView` | Listens for `OnBuildingPlaced` and `OnBuildingRemoved`: creates a box for each placed building and destroys the box of a removed one. |
| `IsometricCameraRig` | Sets the angle of the Cinemachine virtual camera, moves the focus point (pan), changes the camera's distance (zoom) and turns the camera. It keeps two turn angles: the current one and the target. A held Q or E moves the target by 90° per second, and every frame the current angle moves closer to the target as if on a spring (`Mathf.SmoothDamp`), with a turning speed the class also keeps. Every frame it also asks `CameraPanRange` for the pan range at the current distance and keeps the focus point inside it. |
| `CameraPanRange` | The camera pan range: says how far from the map centre the focus point may lie at a given camera distance. Up to the full-range distance (160 m) it gives the whole grid, at the farthest zoom (240 m) the range that is meant to be left there (80 m), and in between it shrinks the range evenly. It is a plain struct with one function (`GetLimitMetres`) and no access to the scene, so it has its own tests. All three numbers are saved in the scene, on the `Isometric Camera` object. |
| `BuildingPickerView` (in `Colony.UI`) | The bar of building buttons: reports clicks, highlights the chosen building, answers whether the pointer is over the bar (see 08). |
| `FactoryPanelView` (in `Colony.UI`) | The factory panel: the production queue of one factory, recipe and order buttons; answers whether the pointer is over the panel (see 08 and 10). |

## Why this approach

| Option | Why not (or why) |
| --- | --- |
| Free placement, collision checked with Unity physics | Positions are unlimited, so buildings end up almost touching or slightly rotated; the check depends on colliders in the scene and cannot be tested without Play Mode. |
| Hexagonal grid (as in *Surviving Mars*) | Fits round domes well, but footprints, model sizes and the maths are harder; our buildings are rectangular. |
| Visible grid lines while building | Decided against by the team: the preview snapping to cells is enough feedback and keeps the view clean. |
| Buildings follow the terrain height | Every model would need to fit every slope; buildings next to each other would stand at different heights. |
| Flattening the terrain under each building | Needs terrain editing at run time and changes the artist's terrain. |
| **Square hidden grid, one build level (chosen)** | Overlap is a table lookup, sizes are whole cells, every model fits everywhere, and the rules are plain code that tests can check. |
| Finding the pointed spot with a physics raycast against the terrain | Needs a collision shape for the whole terrain (expensive for a detailed mesh) and returns the terrain's height, which we do not want. A ray against a flat plane is one small calculation. |
| A cell remembers only "taken / free", and the building is searched for in the list | Removing would have to search every building, and two pieces of information (table and list) could disagree. Keeping the building in the cell gives the answer at once and frees exactly the cells that building took. |
| A separate `PlacementValidator` class (it was in the task plan) | The same rules would live in two places. The grid already checks bounds and overlap, and the registry adds the cost; a third class would add nothing (decided 2026-12-01). |
| Check `CanAfford` first, then take the cost | `TryRemove` in storage is "all or nothing" by itself, so one call is enough. `CanAfford` is used only to colour the preview, because it changes nothing. |
| Refunding part of the cost on removal | The game design does not say. The team decided: no refund for now, because it is the simplest rule and has nothing to tune. If that changes, the refund percentage goes into data. |
| Restoring a save building by building, stopping at the first error | An error halfway would leave half a colony. Checking the whole state on a separate grid before changing anything guarantees that loading either succeeds completely or changes nothing. |
| Our own script that places the camera itself (as in the prototype before T09) | It worked, but any smoothing, limits or later camera rotation (T09b) would have to be written and tested by us. |
| Random deposits at the start of a game (GDD section 8) | Not yet: it needs a generator, the random seed or the deposit positions in the save, and tests with a fixed seed. A hand-placed layout is data, so it needs no saving. Random placement can later fill the same `GroundMap` (decided 2026-12-03). |
| A drill only needs to touch its deposit with one cell | Easier to place, but the rule would be harder to read. "Whole footprint on the deposit" is visible at once (decided 2026-12-03). |
| Deposits kept for drills only | The GDD does not ask for it; the player decides whether to build over a deposit (decided 2026-12-03). |
| Obstacles as "buildings" in the registry | The player could remove them with a right click, and the save would have to skip them. An obstacle is part of the terrain, not a building. |
| **A separate ground (`GroundMap`) under the building grid (chosen)** | The grid keeps one job (which building covers a cell) and the ground has another (what lies underneath). The check when loading builds its trial grid on the same ground, so the obstacle and deposit rules apply there too. |
| **Cinemachine camera package (chosen, decided 2026-12-01)** | It is Unity's official package: smoothing, distance to the target and lens settings are ready and proven. Our script only moves the focus point and changes the distance. The cost: a new package in the project (recorded in `Docs/ThirdParty.md`) and one new reference in `Colony.Game`. |
| Turning the camera in one jump, 90° at once | The simplest, but the player easily loses their bearings: the picture changes in one frame and it is not clear which way the world turned. A smooth turn shows it clearly (decided 2026-12-05). |
| Turning at a constant speed (360° per second, a quarter of a second per turn) | This was the first version of T09b. Tymoteusz tried it in the game: the turn started and stopped abruptly, so it looked almost like a jump and did not match the gentle camera pan. A spring starts and stops gently (decided 2026-12-07). |
| 90° per key press (the second version of T09b) | The player could look from only four sides, and to turn the camera further they had to press the key many times. Tymoteusz decided that holding the key should turn the camera without a break (decided 2026-12-07). |
| After the key is released, moving on to the nearest of four views | It would keep four fixed views, and a short tap would still give 90°. Tymoteusz chose stopping where it is: the player sets the angle from which hidden buildings are best seen (decided 2026-12-07). |
| Cinemachine's orbit component (`CinemachineOrbitalFollow`) | It does the same: the camera circles its target. But it would need the virtual camera in the scene to be rebuilt and a new way of setting the distance, while the current setup only needed the angle to change. |
| **Turning by holding Q (camera to the left) or E (camera to the right), 90° per second, stopping anywhere, smoothed like a spring (chosen, decided 2026-12-05 and 2026-12-07)** | It works like moving the camera: hold the key and the camera moves, let go and it stops gently. The player chooses the angle. Any angle breaks nothing, because placing buildings works with the camera in any position (step 1). Q and E lie next to W, A, S, D, which the player already uses to move the camera. |
| A camera that zooms out to 600 m, with panning over the whole grid at every distance (as it was until 2026-12-08) | From far away the camera showed the empty space past the mountains: the map is 1227 m wide and the camera at 600 m sees farther. From the edge of the grid the empty space was visible from about 190 m already. |
| Only a smaller farthest zoom (180 m), panning unchanged | One number would be enough instead of a rule, but 180 m is closer than the start view (220 m), so the player would see a smaller part of the colony at once. |
| Keeping 600 m and waiting for the artist to add ground around the map | The empty space would stay visible until then, and a larger terrain means more work for the artist and more to draw in every frame. Once the surroundings exist, the camera numbers in the scene are all that has to change. |
| A camera that tilts further down as it zooms out | A camera looking more from above sees less far, so it could move farther away (at an angle of 80° to about 470 m, with almost the whole grid in the picture). But it changes the look of the game at far zoom and needs more code; the simpler rule was chosen. |
| Farthest zoom 270 m and a pan range that shrinks to zero (the first version of 2026-12-08) | The empty space was not visible, but at the farthest zoom the camera stood pinned to the map centre, and one step closer only 44 m of movement was left. Tymoteusz tried it in the game: it looked as if W, A, S, D had stopped working. |
| **Farthest zoom 240 m and a pan range that shrinks from 160 m down to 80 m (chosen, decided 2026-12-08)** | The empty space never enters the picture, from close up the player still reaches every edge of the grid, and panning works at every distance. The rule is four numbers and one simple function, which tests check. The price: the farthest zoom shows about 70% of the grid at once, not all of it. |

Why the cell size and the build level are in a data asset and not in the code: they are design values the team may change (GDD numbers are not final). Changing them is an edit in the Inspector, not a code change.

## Where it lives

- `Assets/_Project/Scripts/Building/`: `GridCell`, `GridArea`, `GroundPoint`, `GroundMap`, `PlacementResult`, `BuildGrid`, `BuildGridGeometry`, `PlacedBuilding`, `BuildingRegistry`, `BuildingRegistryState`, `PlacedBuildingState`.
- `Assets/_Project/Scripts/Data/`: `BuildGridSettings`, `BuildingDefinition`, `MapLayout`, `DepositPlacement`.
- `Assets/_Project/Data/BuildGridSettings.asset`: the grid values.
- `Assets/_Project/Data/MapLayout.asset`: the obstacles and deposits on the map.
- `Assets/_Project/Data/Buildings/`: one asset per building type.
- `Assets/_Project/Tests/EditMode/Building/`: the tests.
- `Assets/_Project/Scripts/Game/`: `GameBootstrap`, `PrototypeControls`, `BuildSite`, `BuildingPlacementController`, `BuildingPlaceholder`, `PlacedBuildingsView`, `GroundFeaturesView`, `IsometricCameraRig`, `CameraPanRange`.
- `Assets/_Project/Tests/EditMode/Game/CameraPanRangeTests.cs` and `Assets/_Project/Tests/EditMode/Project/CameraViewTests.cs`: the tests of the camera view limits.
- `Assets/_Project/Art/Materials/PlaceholderBox.mat`: the material of every box (URP's Lit shader, white).
- `Assets/_Project/Tests/EditMode/Game/BuildingPlaceholderTests.cs` and the test `PlaceholderBoxView_MainScene_HasLitBoxMaterial` in `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: the tests of the box material.
- `Assets/_Project/Scripts/UI/BuildingPickerView.cs` and `Assets/_Project/UI/`: the building picker bar (see 08).
- `Assets/_Project/Scenes/Main.unity`: the main scene (see 04) (the `Main Camera` with `CinemachineBrain`, the `Isometric Camera` virtual camera, the `Camera Focus` point, light, the Mars map `MARS_MAP_TILES` (see 13), `Game Bootstrap`, `Building Placement`, `Placed Buildings`, `Ground Features`, `Game UI`, `Factory Panel`).

## How we know it works

Edit Mode tests (**Window > General > Test Runner > EditMode**), 175 in the `Building` folder:

- `BuildGridGeometryTests`: snapping for odd and even footprints, a pointer exactly on a cell border, a pointer outside the grid, and that the snapped centre is never more than half a cell from the pointer; the cell under a point, also on a cell border and outside the grid.
- `BuildGridTests`: a footprint touching the grid edge is allowed, one cell past it is refused; overlapping one taken cell is refused; standing next to a building is allowed; a footprint over one obstacle cell gets the answer "obstacle", and standing next to it is allowed; a footprint both outside the grid and over an obstacle gets "outside the grid"; vacating a building frees exactly its cells, and vacating a building that does not stand there is an error; finding the building on a taken cell, a free cell and a cell outside the grid.
- `BuildingRegistryTests`: a registry is not created without an energy balance or without a production system; placing adds the building, raises the event once and takes the cost exactly once; with a cost equal to what storage holds the building is placed and storage is empty; one unit short and the building is not placed and nothing changes; a second building on the same cells is refused and takes no cost; a spot that is both occupied and too expensive answers "occupied"; a building is found from any of its cells; removing frees the cells, raises the event once and gives nothing back; removing the same building twice, or a building from another registry, is an error; a copied state restored into a new registry gives the same buildings without taking the cost; a state with overlapping buildings, a building outside the grid or an empty entry is rejected and changes nothing; placing, removing and loading a silo changes storage capacity by its bonus (details in 07); placing, removing and loading a building changes the energy balance totals, and a refused placement leaves them unchanged (details in 09).
- `BuildingRegistryProductionTests`: a placed factory has level 1 and an empty queue with one slot, which runs in the production system, and a silo has no queue; removing a factory stops its queue; saving and loading give back the level and the queue, and the old queue of a replaced factory stops running; a factory loaded at level 2 has two slots; loading a level the building does not have, a factory without a queue, a queue on a building that makes nothing, or a broken queue is rejected and changes nothing; `PlacedBuilding` rejects a factory without a queue, a queue with the wrong number of slots and a level above the maximum.
- `GroundMapTests`: obstacles and deposits cover exactly their cells; an obstacle or deposit outside the grid or on cells that already hold something is rejected; an area wholly on a deposit, one cell past it, on another kind of deposit and across two touching deposits of the same kind; ground built from a map layout.
- `BuildingRegistryGroundTests`: a drill wholly on its deposit is placed and pays once; a drill half on its deposit, on another kind of deposit and on plain ground is refused and pays nothing; a drill on its deposit over another building gets "occupied"; a drill off its deposit with storage short gets "not on the required deposit" first; an ordinary building may stand on a deposit; a building over an obstacle is refused and pays nothing; loading a drill off its deposit or a building on an obstacle is rejected and changes nothing.
- `GridAreaTests`: a footprint with zero or negative size is rejected; `FromRect` reads the column, row, width and height.

The camera view limits have 12 tests in two other folders:

- `CameraPanRangeTests` (the `Game` folder, 11 tests): the whole pan range up to the full-range distance; at the farthest zoom and beyond it the range that is meant to be left there (also zero, if set so); between the two the range shrinks evenly, separately along X and Z; the range at the farthest zoom cannot be larger than the full one; when both distances are equal, the whole range holds up to the farthest zoom.
- `CameraViewTests` (the `Project` folder, 1 test): takes the camera numbers saved in the main scene, the grid size and the terrain heights (the height image made for the ground fog, see 13). It places the camera at every 10 m of distance, at the centre, the sides and the corners of the allowed area, from 24 sides, and follows rays from 63 points of the picture until they meet the terrain. The test fails if even one ray leaves the map without meeting the ground. We checked that the test catches the mistake: with the old value of 600 m it fails.

The box material has 4 tests:

- `BuildingPlaceholderTests` (`Game` folder, 1 test): a box cannot be created without a material. A missing material gives an error at once, instead of a pink box only in the built game.
- `PlaceholderBoxView_MainScene_HasLitBoxMaterial` (`Project` folder, 3 cases): in the saved main scene each of the three views that create boxes (`BuildingPlacementController`, `PlacedBuildingsView`, `GroundFeaturesView`) has a material with URP's Lit shader. We checked that the test catches the fault: before the material was linked in the scene, it failed.

The rest of the scene part (pointer, preview, removing, bar, camera movement, obstacles and deposits) has no automated tests; it is checked by hand:

1. Open `Assets/_Project/Scenes/Main.unity` and press Play.
2. Move the mouse over the ground: a green box follows it in steps of one cell.
3. Left click: a grey box stays. Point at it again: the preview turns red and a click does nothing.
4. Press 2 and place four Residential Buildings. The fifth preview is red even on free ground, because Steel ran out (20 Steel at the start, 5 per building), and a click places nothing. Press 1: a Silo can still be placed.
5. Point at the base of a grey box and right click: the box disappears and a building can be placed there again. No Steel comes back (no refund), so a fifth Residential Building is still red. A right click on empty ground does nothing.
6. Press 3: the preview changes to 3 × 2 cells, and the "3. Factory" button on the bar gets the green border.
7. Click the "1. Silo" button on the bar: the preview changes to 1 × 1, the border moves to that button, and nothing is placed behind the bar. Move the pointer over the bar: the preview disappears.
8. Move with W, A, S, D and zoom with the mouse wheel: the camera reaches its new place smoothly, not in a jump. Zoom stops at its limits (60 and 240 m). Zoom out all the way and hold E for a full circle: nowhere in the picture is the empty space past the map edge (the plain colour of the sky) visible. At the farthest zoom move the view with W, A, S, D in every direction as far as it goes: the view moves (up to 80 m from the map centre) and the empty space still does not show. Zoom in, move the view to the edge of the grid and zoom out: the view slides back towards the map centre by itself. Move the preview past the edge of the ground: it turns red.
9. Select any placed box in the Hierarchy: its Y position is always 7 (build level 3 plus half of the 8 m box height), wherever it stands.
10. Stop, change `Build Level Height Metres` in `BuildGridSettings.asset` to 5, press Play: every box and every deposit block now stands 2 m higher. Set it back to 3.
11. Press Play and zoom out with the mouse wheel (the camera starts above the map centre): three brown blocks (iron deposits) stick out of the ground about 140 m from the centre, to the east, the north-west and the south.
12. Press 4 (Mining Drill). On plain ground the preview is red. On a brown block it turns green only when all four cells lie on the block: each block (3 × 3) has four such places. Click: the drill is placed and Iron drops by 15. What the drill does next is described in document 15.
13. Press 1 and point at a brown block: the Silo preview is green, because ordinary buildings may stand on a deposit.
14. Point any building at a tall rock, at a crater with ice and at the foot of the mountains by the edge of the grid: the preview is red and a click places nothing. On a low rock the preview stays green: the rock is lower than the build level, so it fits under the floor.
15. Press 3, place a factory and left click it: the "Factory · level 1" panel opens on the right, and nothing new is placed where you clicked. Clicks on the panel do not place buildings behind it. Remove the factory with a right click: the panel closes. The queue itself is checked with the steps in 10.
16. Hold E: the camera moves to the right along a circle around the middle of the screen, and the ground turns to the left. It starts gently and keeps turning while you hold the key, about a quarter circle per second. What it looked at stays in the middle. Let go of E: the camera slows down gently and stops where it got to, not in a jump. Hold Q: the camera moves to the left.
17. Tap Q briefly: the camera turns by only a few degrees. Hold E for more than 4 seconds: the camera goes full circle and carries on without a jerk.
18. At several different camera angles hold W: the view always moves up the screen. A, S and D also work relative to the screen.
19. At several different camera angles (also crooked ones, for example after a short tap of Q) place a 3 × 2 building (key 3): the preview is exactly under the pointer, and the building appears where the preview was. Remove it with a right click on its base.
20. When the colony is lost ("Colony lost", game time stands still, see 11), hold E: the camera still turns.
21. Build the game for Windows (**File > Build Profiles**, **Build**) and run it: the preview, placed buildings and deposit blocks have the same colours as in the Editor. No box is pink.

## Likely questions

**Why is there no visible grid if the game uses one?** The grid is a rule, not a picture. The player feels it because the preview moves in steps of one cell. Drawing lines was a design choice we decided against.

**How do you check that two buildings do not overlap?** Each cell remembers which building covers it. A new building is allowed only if none of its cells is taken. We never compare buildings with each other.

**Why do all buildings stand at the same height when the terrain is uneven?** The models are built on slabs and piles that bridge the gap to the ground. A single height means every model fits everywhere and neighbouring buildings line up.

**How does the game know where the mouse points if it ignores the terrain?** It draws a line from the camera through the pointer and calculates where that line crosses a flat plane at the build level. No terrain data is involved.

**What is `GameBootstrap` for?** It is the single place where the parts of the game are created and connected when the scene starts. Because of it, no script needs a global object or a search by name to find another script.

**What happens at the edge of the map?** A footprint that reaches past the last column or row gets the answer "outside the grid" and cannot be placed.

**Why does a 2 × 2 building snap to a corner and a 1 × 1 to the middle of a cell?** The centre of an even footprint lies on the line between cells, the centre of an odd one in the middle of a cell. We always pick the footprint whose centre is nearest to the pointer.

**Why are cell size and footprints not written in the code?** They are balance values. In a data asset a designer can change them in the Inspector, and the tests still run with their own fixed numbers.

**What happens when resources are short?** The registry asks storage for the whole cost at once. Storage takes all or nothing, so when even one resource is short, the building is not placed and storage does not change. The preview is red.

**Can the cost be taken twice?** No. The cost is taken only in `TryPlace`, once, and only when the cells are free. The check (`CheckPlacement`) that runs every frame only asks and takes nothing. A test checks that after a failed second attempt storage has lost one cost, not two.

**Do you get resources back when you remove a building?** No. The team decided this for the prototype; if it changes, the refund percentage goes into data.

**How does the game know which building to remove?** The ray from the camera points at a cell on the build level, and that cell remembers which building covers it. That whole building is removed, even if we pointed at only one of its cells.

**What if a saved game is damaged, e.g. two buildings on the same cells?** `Restore` first checks the whole save on a separate, empty grid. At the first problem it reports an error with the entry number and changes nothing in the game. So there is no "half loaded" game.

**Why are costs not taken when loading?** The player paid them before saving, and storage has its own saved state (see 07). Taking them again would subtract the resources twice.

**Why Cinemachine, when one script was enough before?** Cinemachine gives ready, smooth camera movement and is Unity's official package. Our script now does less: it moves the focus point and changes the distance, and how the camera gets there is set in the Inspector. Thanks to that, turning the camera (T09b) only needed the virtual camera's angle to change; the rest, placing the camera behind the focus point at the same distance, is still done by Cinemachine.

**How is a virtual camera different from the real one?** The real camera (`Main Camera`) renders the picture. The virtual camera (`Isometric Camera`) is only a description of where the camera should be and how it should look. The Cinemachine brain on the real camera applies that description to it every frame.

**Why does a click on the bar not place a building behind it?** Every frame the controller first asks the bar whether the pointer is over it. If so, it hides the preview and does nothing else that frame.

**How does the game know where deposits and obstacles are?** From the file `MapLayout.asset`, which holds rectangles of cells. A designer lays out the deposits in it in the Inspector. The obstacles are written into it by an Editor tool that measures the terrain (see 14). At the start the game checks the layout (see 06) and builds the ground from it.

**Why must a drill stand on its deposit with its whole footprint?** The team decided so: the rule is simple and visible on screen at once. If even one cell is off the deposit, the preview is red.

**Can something other than a drill stand on a deposit?** Yes. A deposit matters only to buildings that require it, so the player may build over a deposit if they choose to.

**Are obstacles and deposits in the saved game?** They do not need to be. They come from a data file that is part of the game, so they are the same after loading. If they are ever placed at random, the random seed or their positions will have to be saved.

**Do hills in the terrain block building too?** Yes, since the grid was fitted to the map. A cell where the ground or a rock rises above the build level (3 m) is an obstacle. The game does not check this while it runs: an Editor tool measures the terrain once and writes the obstacles into the map layout (see 14). The placement rules still know nothing about height; they only see obstacle cells.

**Why 48 × 48 cells and a build level of 3 m?** We measured the terrain. The flat floor of the basin is about 480 m across and centred on the middle of the map, so 48 cells of 10 m cover it. Its ground lies between -4.5 m and +4.2 m. At 3 m the ground pokes through a floor in only about 1 cell in 100, and the deepest gap under a floor is about 7.5 m, which the piles of the models must bridge. Both numbers are data and can change when the piles are known.

**Why does a building have a level if it cannot be upgraded?** A level 2 factory makes two items at once (see 10), so the number of production slots depends on the level. The level is already saved and checked on load, so upgrading, which comes in a later task, will not need to change the save. For now every building is level 1.

**How does the game know a factory was clicked and not a building being placed?** Before placing, the controller checks the cell under the pointer. If a building with a production queue stands there, it opens that building's panel and places nothing in that frame.

**Can a placed building be rotated or saved to a file?** Saved, yes: F5 saves the buildings with the rest of the colony, and F9 loads them (see 12). Rotated, no. Rotating buildings is not in any planned task. The Q and E keys only move the camera.

**Will a building land in the right place after the camera turns?** Yes, and nothing had to change for that. The game does not convert the mouse position by the camera's angle. It casts a ray from the real camera, wherever it is, through the pointer, and finds where it crosses the build level. The same ray works at every angle.

**Why does W move the view up the screen, and not always to the north of the map?** The pan direction is turned by the camera's current angle. If W always led north, after a 180° turn W would move the view down the screen, which confuses the player.

**What happens when the player holds Q for longer than one full circle?** The camera keeps turning. When the angle passes 360°, both angles (current and target) are moved back together by a full 360°. The gap between them does not change, so the movement on the screen is the same, and the numbers do not grow forever.

**What happens when the player lets go of Q during a turn and holds E straight away?** The target starts moving the other way. The camera, still moving left, brakes gently and turns back, because the spring remembers its speed, instead of reversing in a single frame.

**Why does the turn start and stop gently?** The team decided so after trying the first version: a turn at a constant speed looked almost like a jump. The key moves only the target angle, and the camera follows it through `Mathf.SmoothDamp`, which works like a spring: at the start the speed grows from zero, and when the target stops it falls back to zero. Cinemachine's damping behaves the same way when the camera pans, so both moves look alike.

**Why can the camera not zoom out farther?** The map ends behind the mountains. A camera looking at the very centre of the map would show the empty space past its edge from more than about 280 m. We stop it earlier, at 240 m, so that at the farthest zoom 80 m are still left for panning. The limits come from a measurement on the terrain heights, not from a judgement by eye.

**Why can I not move the view to the edge of the grid from far away?** A camera far away sees more ground. If it also looked at the edge of the grid, the empty space past the mountains would enter the picture. That is why the pan range shrinks with the distance: up to 160 m it covers the whole grid, and at 240 m it reaches 80 m from the map centre. To look at the edge, zooming in is enough.

**Why does the pan range not shrink to zero?** It did in the first version: the camera zoomed out to 270 m and stood there pinned to the map centre. In the game it looked like broken controls, because W, A, S, D did nothing. So the farthest zoom is smaller now, and in return the view can always be moved.

**Why does the farthest zoom not show the whole grid?** At an angle of 50° the whole grid fits in the picture only from about 600 m, and from there the empty space past the mountains is visible too. The view without empty space was chosen: from 240 m about 70% of the grid is visible at once.

**How do we know the camera never shows the empty space?** The test `CameraViewTests` checks it: it places the camera at the outermost allowed positions, from every side, and follows rays through the picture to the terrain. If someone changes the farthest zoom, the grid size or the terrain so that a ray leaves the map, the test stops passing.

**Do the view limits work on every screen?** The numbers were chosen for a 16:9 screen. Narrower screens see less to the sides, so they are safe too. On a wider screen (21:9) thin slivers of empty space can appear in the corners of the picture, from about 170 m when looking from the edge of the allowed area. Making the limits depend on the screen shape is possible later.

**What has to change when the map gets ground around it?** Three numbers on the `Isometric Camera` object in the scene: the farthest zoom, the full-range distance and the range at the farthest zoom. The test `CameraViewTests` will tell whether the new values still keep the empty space out of the picture; before that, the terrain height image has to be refreshed with the artist's command (see 13).

**Why is the camera angle not in the save file?** The save holds the state of the colony, and the camera is only a way of looking at it. Saving the camera's position and angle is on the list of possible later tasks, if the team decides it is needed.

**Why were the boxes pink in the built game but not in the Editor?** A box is made while the game runs, with Unity's `GameObject.CreatePrimitive`, which gives it URP's default material. URP provides that material only in the Editor. In the built game it does not exist, so the box got Unity's old material, which URP cannot draw. Pink is the colour Unity uses for a surface without a working shader. The fix: the boxes use our own `PlaceholderBox` material, linked in the scene. Unity puts everything the scene refers to into the built game, so the material always gets there. A test makes sure the link is not lost.
