# 04 · Packages and main scene

**In one sentence:** the project has one main scene, `Main.unity`, in which one object, `GameBootstrap`, creates the simulation at start, moves it forward every frame, and reads the length of an in-game day from a data file.

**Status:** the main scene works and the simulation runs in it. It has no game rules that run over time yet; the passing of time is visible in the HUD (day and hour, see 08).

## Why we need it

The simulation core (see 03) is plain C#. On its own it does nothing: something has to create it and tell it every frame how much time has passed. That something is the scene. So we need one scene where the game starts, and one object in it that starts everything.

We also need a clear list of packages, the ready-made parts of Unity added to the project (for example keyboard and mouse input). Every package is code someone on the team must be able to explain, so we add only the ones we really use.

## How it works

1. **Packages.** The package list is in `Packages/manifest.json`. We use:
   - **Input System** (`com.unity.inputsystem`): reads keyboard and mouse through named actions ("move the camera", "place a building") instead of checking specific keys in code.
   - **URP** (`com.unity.render-pipelines.universal`): the way Unity draws the picture (lights, materials).
   - **Test Framework** (`com.unity.test-framework`): runs our Edit Mode tests. Unity 6.6 includes it by itself, which is why it is not in `manifest.json` but is still in the project.
   - **`com.unity.pipeline`**: an Editor-only package that lets command-line tools control the open Editor (for example to run the tests). It is not part of the finished game.
   - **Cinemachine** (`com.unity.cinemachine`, version 6.6.0): Unity's official package for driving the camera; it moves the game camera smoothly after a point the player moves (see 05). Added in task T09 (decided 2026-12-01). Unity added three packages that Cinemachine needs by itself: Splines, Mathematics and Settings Manager. The authors and licences of all four are recorded in `Docs/ThirdParty.md`.
   - **URP Volumetric Fog** (`com.cqf.urpvolumetricfog`, version 0.5.91, author Cristian Qiu, MIT licence): the only package that does not come from Unity. It draws the volumetric fog in the Mars atmosphere (see 13). It came from the artist together with the map and is an embedded package: its files lie in the folder `Packages/com.cqf.urpvolumetricfog/` and in the repository, and it is not in `manifest.json`. Added in task T13 (decided 2026-12-08) and recorded in `Docs/ThirdParty.md`.
   - The other packages come from the Unity project template (links to code editors and to Unity Version Control, the older uGUI interface system, built-in modules). One of the built-in modules is UI Toolkit, which we use for the player interface (see 08).
2. **Input setting.** In **Edit > Project Settings > Player > Active Input Handling**, **Input System Package** is selected. Unity's old input system is off, so every script must use the Input System. This gives the project one way of reading keys, not two.
3. **Main scene.** `Assets/_Project/Scenes/Main.unity` is the only scene in the game's scene list (**File > Build Profiles**, number 0), so the finished game starts with it. It holds a camera (`Main Camera`, with `Camera Focus` and `Isometric Camera` to drive it, see 05), a light, the Mars map `MARS_MAP_TILES` and the atmosphere object `MARS_Atmosphere` (see 13), the game objects `Game Bootstrap`, `Building Placement`, `Placed Buildings` and `Ground Features` (obstacles and deposits, see 05), and two interface objects: `Game UI` (the building picker bar) and `HUD` (see 08). It is the former prototype scene (`Prototype.unity`), moved and renamed in the Editor so every link between objects was kept.
4. **Game start.** When the scene loads, `GameBootstrap` first checks that every file and object it needs is assigned in the Inspector. If something is missing, it writes an error to the Console and starts nothing; the camera and building placement then also write an error and switch themselves off. If everything is there, it checks the game data, the simulation settings, the storage settings, the energy settings, the colonist settings, the grid settings and the map layout (see 05, 06, 07, 09 and 11); if they have mistakes, it lists them and also starts nothing. If the data is valid, it creates the simulation, then global storage with the starting stock (see 07), the energy balance, which it adds to the simulation as a system (see 09), the ground with its obstacles and deposits, the building grid, the controls and the placement parts (see 05). Last, it hands the picker bar the list of buildings, and the HUD the calendar, storage, the list of resources, the energy balance and the event bus (see 08).
5. **Day length from data.** The length of an in-game day (2880 s, which is 48 minutes; a placeholder, not yet confirmed) is stored in `Assets/_Project/Data/SimulationSettings.asset`. `GameBootstrap` reads it and passes it to the simulation. Designers can change it in the Inspector without touching code. The tick length (0.1 s) stays a constant in code, because it is a technical value, not a number for balancing the game. The same file holds the list of game speeds the player chooses on the HUD (1, 2 and 3; see 08). Before the game starts, `GameBootstrap` checks this list (`Validate`): it must contain normal speed 1, and the speeds must be positive and rising.
6. **Every frame.** Each frame, `GameBootstrap` tells the simulation how long the frame took in real time, and the simulation runs the ticks that fit into it (see 03). We use unscaled time (`Time.unscaledDeltaTime`): the frame time that Unity does not multiply by its own time scale. The simulation has its own pause and speed, so time must not be changed twice.

### Key classes

| Class | Job |
| --- | --- |
| `GameBootstrap` | The game's single entry point: at start it checks the game data, creates the simulation, storage, the energy balance and the other parts, every frame it calls `Simulation.Update`, when the scene closes it releases the controls. |
| `SimulationSettings` | Data file (ScriptableObject) with the length of an in-game day and the list of game speeds. Created with **Create > Colony > Simulation Settings**. |
| `Simulation` | The simulation core (see 03); here it is only created and updated. |

## Why this approach

| Option | Why not (or why) |
| --- | --- |
| A separate prototype scene next to a new, empty main scene | Two scenes to maintain, and `GameBootstrap` would have to work without the camera and the placement parts too. After the move there is one scene with one start object. |
| Several scenes loaded together (a separate start scene) | Useful in big games with many levels. Our game has one map, so it would be complexity without a benefit. A menu becomes its own scene only when it is needed. |
| Day length as a constant in code | Changing it would need a programmer and a new compile. Our rule: numbers for balancing the game live in data. |
| Plain frame time (`Time.deltaTime`) | It is multiplied by Unity's `Time.timeScale`. If anyone ever changed that value, the game would speed up or stop outside the simulation's control, and pause would work in two places at once. |
| Both input systems on at once | Unity allows it, but then some scripts could read keys the old way and the controls would behave differently in different places. |
| **One scene, one start object, day length in data, unscaled time (chosen)** | One place where the game starts, every balancing number in data, and pause and speed only in the simulation. |

## Where it lives

- `Assets/_Project/Scenes/Main.unity`: the main scene.
- `Assets/_Project/Scripts/Game/GameBootstrap.cs`: the start object.
- `Assets/_Project/Scripts/Data/SimulationSettings.cs` and `Assets/_Project/Data/SimulationSettings.asset`: the day length and the game speeds.
- `Assets/_Project/Tests/EditMode/Data/SimulationSettingsTests.cs`: tests of the speed list check.
- `Packages/manifest.json`: the package list.
- `Packages/com.cqf.urpvolumetricfog/`: the embedded package with the volumetric fog.
- `ProjectSettings/EditorBuildSettings.asset`: the game's scene list (changed in **File > Build Profiles**, not by hand).
- `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: tests of the project setup.

## How we know it works

Edit Mode tests (**Window > General > Test Runner > EditMode**), 4 for this document and 19 for the check of the simulation settings (1005 in the whole project):

- `SimulationSettingsAsset_ProjectData_CreatesSimulation`: the file `SimulationSettings.asset` exists, and a simulation can be created from the day length stored in it. The test fails if someone deletes the file or enters a day shorter than one tick.
- `SimulationSettingsAsset_ProjectData_IsValid`: the day length and the speed list in the file have no problems.
- `SimulationSettingsAsset_ProjectData_OffersNormalDoubleAndTripleSpeed`: the speed list in the file contains 1, 2 and 3.
- `SimulationSettingsTests`: a valid list has no problems, also only speed 1 and a speed slower than normal; an empty list, a speed that is zero, negative, infinite or not a number, a wrong order, a repeat and a missing speed 1 give one problem each; a day of exactly one tick is valid, and a day that is shorter, zero, negative, infinite or not a number gives one problem.
- `BuildScenes_ProjectSettings_MainSceneIsFirstAndOnly`: the game's scene list holds exactly one scene, `Main.unity`, and it is enabled.

To check by hand:

1. Open `Assets/_Project/Scenes/Main.unity` and press Play.
2. The Console (**Window > General > Console**) should show no errors or warnings.
3. Building placement works as described in document 05.
4. Select `SimulationSettings.asset`, set the day length to 0 and press Play: the Console shows an error that a day must last at least one tick, followed by messages that the camera and building placement were not started. Set it back to 2880.

Ticks run (checked in Play Mode: about 10 per second, a day = 28 800 ticks). The HUD shows it: the hour goes up by a minute about every 2 seconds (see 08).

## Likely questions

**Where does the game start?** In the scene `Main.unity`, the only one in the game's scene list. Its `Game Bootstrap` object creates the simulation and all other parts at start.

**Why does only one object create everything?** Because then the start order is always the same and can be read in one method. No script needs to search for another one or use a global object that Unity would keep between play sessions in the Editor.

**What happens if someone forgets to assign a file in the Inspector?** `GameBootstrap` writes an error to the Console naming the problem and starts nothing. The game does not start half-way with missing parts.

**Why do you use unscaled time?** The simulation has its own pause and game speed. If it received time already multiplied by Unity's time scale, the speed would be applied twice and pause could work in two places.

**Where do you change the day length?** In `Assets/_Project/Data/SimulationSettings.asset`, in the Inspector. The code does not change; the new value applies from the next press of Play.

**Why is Test Framework not in `manifest.json` if you use it?** In Unity 6.6 it is a built-in package, added automatically. It is visible in `Packages/packages-lock.json` and in the Package Manager.

**Why does one package lie in the `Packages/` folder and not in the list in `manifest.json`?** It is an embedded package: the volumetric fog from an outside author, which came together with the map. Its files are in our repository, so everyone on the team has the same version and nobody has to fetch it from the network. Unity finds such a package by itself and records it in `packages-lock.json` as "embedded".

**Why did you turn off the old input system?** So the project has one way of reading the keyboard and mouse. The Input System describes controls as actions, so keys can be changed later without changing game code.

**Why did the prototype scene become the main scene instead of a new one?** The prototype scene already had working links between the camera, building placement and the start object. Moving it in the Editor kept those links; a new scene would have needed everything set up again.
