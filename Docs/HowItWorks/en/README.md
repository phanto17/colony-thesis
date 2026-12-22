# How it works

Plain-language explanations of every system, tool and technique in this project, written so every team member can explain the project at the thesis defence, not only the person who built a given part.

The main version is in Polish: [Jak to działa](../pl/README.md). This English version says the same thing, document for document.

Each document answers the same questions, in this order:

1. **In one sentence:** what it is.
2. **Why we need it:** the problem it solves in our game.
3. **How it works:** step by step, without code first, then the key classes.
4. **Why this approach:** the alternatives we considered and why we did not choose them.
5. **Where it lives:** files and classes.
6. **How we know it works:** tests and how to check it by hand.
7. **Likely questions:** questions a reviewer might ask, with short answers.

## Contents

| # | Topic | Covers |
| --- | --- | --- |
| 01 | [Repository and teamwork](01-repository-and-teamwork.md) | Git, Git LFS, branches, pull requests, protected `main`, meta files, merging scenes |
| 02 | [Code architecture](02-code-architecture.md) | Simulation separate from presentation, assemblies, data in ScriptableObjects |
| 03 | [Simulation core](03-simulation-core.md) | Fixed ticks, clock with pause and speed, calendar and days, messages between modules |
| 04 | [Packages and main scene](04-packages-and-main-scene.md) | Packages in use, an embedded package, input setting, main scene, `GameBootstrap` as the single entry point, day length in data |
| 05 | [Grid and building placement](05-grid-and-building-placement.md) | Hidden square grid, footprints, snapping, overlap check, the grid fitted to the basin of the map, obstacles and deposits under the grid, mining drills only on a deposit, one build level for all buildings, taking the build cost, removing buildings, state for saving, Cinemachine camera, camera view limits |
| 06 | [Game data: resources, buildings, recipes, deposits and the game database](06-game-data.md) | Resources and their categories, build and upgrade costs, building crew and energy, max level, factory recipes, kinds of deposit, the game database, the map layout with obstacles from the map and deposits placed by hand, checking the data before the start |
| 07 | [Global storage](07-global-storage.md) | One pool of resources, a separate capacity for every resource, capacity bonus from silos, overflow, "all or nothing" spending, starting stock, state for saving |
| 08 | [Player interface](08-player-interface.md) | UI Toolkit, layout in UXML and look in USS, scaling to the screen, the building picker bar, clicks on the bar that do not reach the world, the HUD with day, hour, resources and power, pause and game speed buttons |
| 09 | [Energy balance](09-energy-balance.md) | Energy production and use every tick, surplus into storage and deficit from storage, colony-wide loss of power and the restart amount, solar panels by day, turbines by wind strength, energy pieces instead of fractions |
| 10 | [Production queue](10-production-queue.md) | Each factory's queue of orders, production slots by level, inputs taken when an item starts, time in ticks, strict order, waiting for storage space, paused without power, the factory panel, state for saving |
| 11 | [Colonists, food and water](11-colonists-food-and-water.md) | The number of colonists, daily upkeep when a day starts, the food budget from food and water, starvation, losing the colony and the pause, the colonists line in the HUD, save state |
| 12 | [Saving and loading](12-saving-and-loading.md) | Quick save (F5) and quick load (F9), the colony snapshot, ids instead of Unity assets, a JSON file with a format version, writing through a temporary file, the order in which systems are restored, load rollback, the message in the HUD |
| 13 | [Map and terrain](13-map-and-terrain.md) | The Mars map model in 16 tiles, the basin and the mountains with their measured sizes, three materials, the terrain shader computed in world space, triplanar projection, textures from Poly Haven, assigning materials with an Editor script, large files in Git LFS, the Mars atmosphere: sky, sun, distance fog and volumetric fog, post-processing, shadow distance, the setup command and the numbers changed for our camera |
| 14 | [Obstacles from the map](14-obstacles-from-the-map.md) | The Editor command that measures the map model, the rule for an obstacle cell (above the build level, or crater ice), highest point per cell, joining cells into rectangles, the settings file, the Editor-only assembly, the test that compares the stored obstacles with the map |
| 15 | [Mining](15-mining.md) | Each drill's extraction cycle, the rate in the deposit's data, time in ticks, the whole amount or waiting for room in storage, the pause without power, the order of systems in a tick, endless deposits, state for a saved game |

New documents are added as systems are built (residential buildings and summoning colonists, weather, dome, grass, raids, expeditions, tutorial).

## Glossary

| Term | Meaning |
| --- | --- |
| Ambient light | A weak light that reaches everywhere, also into shadow, so that places without sun are not black. Ours has three colours: of the sky, the horizon and the ground. |
| Assembly | A separately compiled piece of the code. Each of our modules is one assembly. |
| Basin | The flat hollow in the middle of the map, ringed by mountains. Its flat floor is about 480 × 490 m, and the building grid covers it. It is the part of the map meant for play; the colony will stand here. |
| Build cost | The list of resources and amounts that must be spent to place a building, e.g. 20 Iron and 5 Steel. |
| Build level | The single height at which every building stands, whatever the terrain below looks like. |
| Building level | How far a building is developed: 1 when placed, 2 after an upgrade. Not every building can be upgraded; its max level (1 or 2) says so. In code: level, `MaxLevel`. |
| Built game | The game packed by Unity into a separate program that runs without the Editor, for us `colony-thesis.exe` for Windows. It contains only what the game's scenes refer to (plus what Unity always includes), and parts that exist only in the Editor do not work in it. In Unity: a build or player. |
| Camera pan range | The largest distance from the map centre to which the player can move the focus point. It shrinks as the camera moves away (the whole grid up to 160 m, 80 m from the map centre at the farthest zoom, 240 m), so that the empty space past the mountains does not enter the picture. In code: `CameraPanRange`. |
| Capacity bonus | The amount by which a standing building raises the storage capacity for every item. The silo has one (200, a placeholder value); other buildings have 0. When the building goes, the bonus goes too. In code: `ItemCapacityBonus`. |
| Colonist | An inhabitant of the colony. For now colonists are only a number that the population system remembers; each one eats and drinks a daily share. In code: colonist, `PopulationSystem.ColonistCount`. |
| Colony lost | The end of the game when starvation leaves as many colonists as the number in the data or fewer (placeholder 0, meaning "nobody is left"). The HUD then shows "Colony lost" and time stops. In code: `ColonyLost`, `IsLost`. |
| Colony snapshot | The state of the whole colony at one moment: the number of ticks and the save states of all systems (storage, buildings, power, colonists). It is made when saving and restored when loading. In code: `ColonySnapshot`. |
| Commit | A saved snapshot of changes in git, with a message describing them. |
| Crew | The number of colonists that must be assigned to a building for it to work (GDD, section 6). In code: `CrewRequired`. |
| Damping | Smoothing of the camera's movement: instead of jumping to a new place, the camera reaches it smoothly within a fraction of a second. |
| Deposit | A place on the map with one resource, e.g. an iron deposit. A mining drill placed on it extracts that resource at the rate written in the deposit's data (see 15). A deposit data file describes a kind of deposit, not one place. In code: `DepositDefinition`. |
| Distance fog | Fog that mixes a point's colour with the colour of dust, the more strongly the farther the point lies from the camera. Ours starts 500 m from the camera and is full at 1800 m. It is set in **Window > Rendering > Lighting > Environment**. |
| Dome | The electromagnetic protective dome over the centre of the colony, produced by the Command Center (GDD, section 4). Most buildings must stand under it; the `PlaceableOutsideDome` field of a building's data says so. |
| Edit Mode test | An automated test that runs inside the Unity Editor without pressing Play. |
| Editor tool | Code that runs only in the Unity Editor and helps prepare the game's data. It is not part of the built game. Ours are in the assembly `Colony.EditorTools`. |
| Effects profile | A file with the list of post-processing effects and their settings. A Volume object in the scene points at the profile and says where the effects work; ours work in the whole scene. In Unity: Volume Profile, here the file `MARS_Atmosphere_Profile.asset`. |
| Embedded package | A package whose files lie in the project's `Packages/` folder and in the repository instead of being fetched from the network. It is not in `manifest.json`. Ours is the volumetric fog package. |
| Energy balance | The rule that, every tick, sets the energy produced by standing buildings against the energy they use: it puts the surplus into storage and takes the deficit from it. In code: `PowerSystem`. |
| Energy piece | A thousandth of an energy unit (with 0.1 s ticks). The energy balance counts in pieces so that fractions, e.g. 1.5 units per second from a turbine, are not lost to rounding; only whole units go into storage. |
| Energy source | What a building's energy production depends on: constant (`Steady`), daytime only (`Solar`) or the wind strength (`Wind`). In code: `EnergySource`. |
| Event | A message one part of the game sends ("the dome was activated") that other parts can react to. |
| Extraction cycle | One drill's countdown: how many ticks have passed and how many are needed for the next amount of resource. When the cycle ends and the whole amount fits in storage, the amount goes into storage and the cycle starts again. In code: `MiningCycle`. |
| Factory panel | The window on the right of the screen that opens when the player clicks a factory: picking a recipe and a number of items, adding and cancelling orders, the progress of the production slots. In code: `FactoryPanelView`. |
| Focus point | An invisible point on the build level that the camera looks at. The player moves it with W, A, S, D, and the camera follows it. Q and E move the camera left and right along a circle around it. In the scene: the `Camera Focus` object. |
| Food budget | The number of colonists that the stock in storage can feed and serve water to at the start of a day: the smallest of three numbers (colonists alive, how many the food can feed, how many the water can serve). Colonists outside the budget die that day. |
| Footprint | The rectangle of grid cells a building covers, for example 2 × 2. |
| Format version | A number at the start of the save file that says which layout the file was written in (now 3). The game reads only files of its own version and rejects others with an explanation. In code: `SaveFile.CURRENT_FORMAT_VERSION`. |
| Frame | One picture drawn on the screen. Frames take a varying amount of time; ticks do not. |
| Game database | One data file listing every resource, deposit, recipe and building in the game. Before the game starts, it checks that the data is complete and consistent. In code: `GameDatabase`. |
| Game hour | One twenty-fourth of an in-game day. It exists only on the screen (the clock in the HUD); the game rules count ticks. With the current day length it lasts 2 minutes of real time. |
| Game speed | How many times faster than normal the rules run. It changes how many ticks run per real second, not what a tick does. The player chooses it with the "1×", "2×" and "3×" buttons on the HUD; the available speeds are in `SimulationSettings`. |
| Global storage | One shared pool of all the colony's resources, with no transport between buildings. In code: `GlobalStorage`. |
| Grid cell | One square of the invisible building grid (10 m × 10 m). |
| HUD | A fixed panel over the game picture with the most important information: the day, the hour, the resources in storage, the energy balance (with a "No power" label while the colony has no power) and the number of colonists (with a "Colony lost" label after the loss), and for a few seconds after saving or loading a short message. For now it only shows them. In code: `HudView`. |
| Id | A short, fixed piece of text naming a resource, deposit, recipe or building in the data and in save files, e.g. `iron`. The player never sees it. |
| In-game day | A fixed number of ticks (28 800, which is 48 minutes of play at normal speed; to be confirmed). Daily rules run when a new one starts. |
| JSON | A simple text format for storing data: field names in quotes, values after a colon, lists in square brackets. Both a computer and a person can read it. The save file is in this format. |
| LFS | Git Large File Storage: keeps big binary files (models, textures, audio) outside normal git history. |
| Load rollback | Putting back the colony from before the load when one of the systems refuses its part of the save. Thanks to it a load either succeeds completely or changes nothing. In code: `ColonySaver.Apply`. |
| Map layout | A data file that says where on the grid obstacles and deposits lie (rectangles of cells). The deposits are laid out by hand in the Inspector; the obstacles are written by the command that measures the map (see 14). In code: `MapLayout`. |
| Map tile | One of the 16 parts the map model is cut into (about 307 × 307 m). Unity skips tiles the camera cannot see when drawing. In the scene: the objects `TILE_r0_c0` to `TILE_r3_c3`. |
| Material | A Unity asset that says how to draw a surface: with which shader, which textures and which settings. |
| Mesh | A surface of a 3D model, built from triangles. The map consists of 83 meshes. |
| Mining | The rule by which drills standing on deposits add their deposit's resource to storage every so often (iron deposit: 1 Iron every 5 seconds, a placeholder). It stops without power. In code: `MiningSystem`. |
| Mining drill | A building that extracts a resource from the deposit it stands on (GDD, section 3). |
| Normal map | An image that stores, instead of colour, the direction each point of a surface faces. Light worked out from it shows small bumps without extra triangles. |
| Obstacle | Grid cells no building may stand on, for example a rock. A cell is an obstacle when the ground or a rock in it rises above the build level, or when it lies under crater ice. Obstacles are stored in the map layout; the game draws no marker for them, because the rocks and craters themselves are visible. |
| Order | The player's instruction to a factory: a recipe and a number of items, e.g. 3 × Steel. The inputs of each item are taken only when that item starts. In code: `ProductionOrder`. |
| Overflow | The part of an added amount that did not fit into storage because the resource reached its capacity. Storage does not take it; it only reports how much it was. |
| Package | A ready-made part of Unity added to the project, for example the Input System for keyboard and mouse. The package list is in `Packages/manifest.json`. |
| Placeholder | A simple stand-in (a plain box) used until the real model exists. |
| Post-processing | Corrections laid over the finished picture of a frame, like a filter on a photograph: tone mapping, colour grading, bloom, vignette. They work only on a camera with Post Processing on. |
| Power | The state of the whole colony: it has power or it does not. The colony loses power when storage cannot cover an energy deficit, and gets it back at the restart amount or when production alone covers use. |
| Production queue | One factory's list of orders, in the order they were added, together with the production slots where items are made. Every factory has its own. In code: `ProductionQueue`. |
| Production slot | A place in a factory where one item is made at a time. A level 1 factory has one, a level 2 factory two. A slot is free, making an item, or holding a finished item that has no room in storage yet. In code: `ProductionSlot`. |
| Pull request | A request to merge a branch into `main`, where changes are reviewed first. |
| Quick save and quick load | Saving the colony to one file with one key (F5) and loading it back with another (F9), without a menu. A new save replaces the previous one. |
| Ray | An imaginary straight line from the camera through the mouse pointer, used to find what the player points at. |
| Recipe | A description of one item the factory can make: what it takes from storage (inputs), what it puts into storage (outputs) and how many game seconds it takes. In code: `RecipeDefinition`. |
| Renderer feature | An extra step added to the list of steps in which URP draws a frame, for example drawing the volumetric fog. The list is in the renderer file (`PC_Renderer.asset`). |
| Resource | Anything the colony keeps in storage: items (e.g. Iron, Steel), food, water and energy. |
| Resource category | The kind of resource: items, food, water or energy. Rules for a whole kind use it, e.g. a silo raises the capacity of every item. |
| Restart amount | The amount of energy in storage at which a colony without power gets it back (placeholder 50). It keeps power from flickering on and off. In code: `RestartEnergyAmount`. |
| Save file | A JSON text file on the player's disk that holds the saved colony (`colony-save.json`). Resources, buildings and recipes are written in it as ids. In code: `SaveFile`, `SaveFileStore`. |
| Save state | A copy of one system's data at one moment, from which the system can be put back when a game is loaded, e.g. the list of placed buildings or the contents of storage. Restoring checks the whole state first and changes nothing on an error. In code: classes ending in `State`, e.g. `BuildingRegistryState`, and the methods `CaptureState` and `Restore`. |
| Scene | A Unity file holding the objects of one place in the game (camera, light, ground, game objects). Our game has one main scene, `Main.unity`. |
| ScriptableObject | A Unity asset that stores data (e.g. a building's cost) editable in the Inspector. |
| Serialization | Turning data in the game's memory into text (or another written form) that can be kept in a file, and turning the text back into data. For us, `JsonUtility`, a tool built into Unity, does it. |
| Shader | A small program for the graphics card that works out the colour of every point of a drawn surface. The map's terrain and rocks are drawn by our `MarsTriplanar` shader. |
| Shadow cascades | The bands into which URP splits the shadow distance: near the camera shadows are more precise, farther away less. We use four. |
| Shadow distance | The distance from the camera up to which URP draws shadows. Ours is 500 m, set in the file `PC_RPAsset.asset`. |
| Simulation | The part of the code that holds the game rules and state, independent of what is drawn on screen. |
| Snapping | Moving a pointed position to the nearest allowed one, here to whole grid cells. |
| Solar panel | A building that produces energy only in daytime, from sunrise to sunset (GDD, section 10). |
| Starting stock | The resources storage receives when a new game starts, e.g. 100 Iron. They are not added when a saved game is loaded. |
| Starvation | The death of the colonists outside the food budget. It happens once a day, at the start of the day (GDD, sections 6 and 15). |
| Storage capacity | The largest amount of one resource storage can hold, e.g. 500 Iron. Every resource has its own. |
| Sunrise and sunset | The hours between which solar panels produce energy (placeholders 6:00 and 18:00). Set in `EnergySettings.asset`. |
| Texture | An image laid on a model, e.g. a photograph of sand. The map's textures come from the Poly Haven library. |
| Tick | One fixed step of the simulation (0.1 s of game time). |
| Triplanar projection | Laying a texture from three directions (along the X, Y and Z axes) and blending the results by which way the surface faces. It keeps the texture from stretching on steep walls. |
| UI Toolkit | Unity's system for building the player interface (buttons, bars, windows). The layout is described in UXML files and the look in USS files. |
| Unscaled time | Frame time that Unity does not multiply by its own time scale. The simulation receives this time because it has its own pause and speed. In code: `Time.unscaledDeltaTime`. |
| Upgrade cost | The list of resources and amounts that must be spent to upgrade a building to level 2. Only buildings with max level 2 have one. |
| Upkeep | The colonists' daily use of food and water, taken from storage at the start of every day. |
| USS | A file with the look of an interface in UI Toolkit: colours, sizes, spacing. It works like CSS on web pages. |
| UXML | A file with the layout of an interface in UI Toolkit: which elements are on the screen and what sits inside what. It works like HTML on web pages. |
| Vertex | A corner point of a triangle in a 3D model. The obstacle tool measures the map by its vertices. |
| Virtual camera | A description of where the camera should be and how it should look, without drawing a picture. The Cinemachine package applies this description to the real camera every frame. In code and in the scene: `CinemachineCamera`, the `Isometric Camera` object. |
| Volumetric fog | Fog that computes how much light the dust scatters on the way from the camera to a point, so shafts of sunlight show in it. It comes from the external URP Volumetric Fog package. |
| Wind strength | The share of full output that wind turbines give, in percent from 0 to 100 (placeholder 50). Fixed in the data for now; weather will change it in phase 2. |
| Wind turbine | A building that produces energy depending on the wind strength, by day and by night (GDD, section 10). |
