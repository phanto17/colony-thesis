# 06 · Game data: resources, buildings, recipes, deposits and the game database

**In one sentence:** every resource, building, recipe and kind of deposit is described in its own data file, the game database collects them all, the map layout says where obstacles and deposits lie, and all of it is checked before the game starts.

**Status:** the data exists and is checked every time the game starts. The build cost is taken from storage (see 07) when a building is placed (see 05), and placing a mining drill checks its required deposit (see 05). Energy is used by the energy balance (see 09), and recipes and production slots by the factory production queue (see 10). The extraction rate written in a deposit is used by mining (see 15). The other building data (crew, upgrade cost, placing outside the dome) is only described and checked for now. The rules that will use it (upgrades, the dome, colonists) come in later tasks.

## Why we need it

An economic game is largely numbers: what a building costs, how much storage holds, how long production takes, how much energy a factory uses. These numbers will change many times while the game is balanced, so they cannot be written into the code. Every change would then need a programmer and a new compile.

As data grows, mistakes are easy: two buildings with the same id, a cost with no resource chosen, a recipe that takes 0 seconds, a building with level 3 although the game only allows 2. Such a mistake might only show after an hour of play or when a save is loaded. So all data is checked in one place before the game starts.

We describe recipes, deposits and the new building fields now, before the rules that use them. Designers can then enter and correct numbers while the programming goes on, and each later rule gets ready, checked data.

## How it works

1. **Resource.** Everything the colony keeps in storage is a resource. Each has its own data file (`ResourceDefinition`) with an id, a display name, a category and an icon (empty for now, because there is no art yet).
2. **Resource category.** One of four: items (`Item`: materials, components, Tools), food (`Food`), water (`Water`) and energy (`Energy`). The category serves rules that apply to a whole kind of resource, e.g. a silo raises the storage capacity of every item (GDD, section 7). Each resource has its own capacity (see 07).
3. **Placeholder resources.** The prototype has five: Iron and Steel as items, plus Food, Water and Energy. The other materials in the GDD (coal, copper, silicon, oil, electronics, plastics, Tools) come with production and deposits.
4. **Build cost.** Each building type (`BuildingDefinition`) has, besides its id, name and footprint (see 05), a list of costs. One entry (`ResourceAmount`) is a resource and a whole number, for example "20 Iron". Placeholder costs: Silo 10 Iron, Residential Building 20 Iron and 5 Steel, Factory 30 Iron and 10 Steel, Mining Drill 15 Iron.
5. **Crew and energy.** A building also has three whole numbers, each at least 0:
   - crew (`CrewRequired`): how many colonists must be assigned for the building to work (GDD, section 6);
   - energy use per second (`EnergyUsePerSecond`): how many energy units the working building takes from storage every game second;
   - energy production per second (`EnergyProductionPerSecond`): how many energy units the building adds to storage every game second at full output, e.g. a solar panel in full sunlight.
   Use and production are two separate fields, not one signed number, because some buildings may do both. Placeholder values: Silo 0 crew and 0 energy, Residential Building 0 crew and 1 energy unit per second, Factory a crew of 2 and 2 energy units per second, Mining Drill a crew of 1 and 1 energy unit per second. Two placeholder buildings produce energy: the Solar Panel (5 units per second) and the Wind Turbine (3 units per second).
   A fourth field, the energy source (`EnergySource`), says what production depends on: `Steady` (constant, the default), `Solar` (daytime only) or `Wind` (depends on the wind strength). The Solar Panel has the source `Solar`, the Wind Turbine `Wind`. The sunrise and sunset hours, the wind strength and the restart amount live in a separate file, `EnergySettings.asset`; document 09 describes it.
   **Capacity bonus.** The `ItemCapacityBonus` field (in the Inspector under Storage, at least 0) says by how much the standing building raises the storage capacity for every item. The Silo has 200 (a placeholder), the other buildings 0. Document 07 describes how storage uses it.
   **Production slots.** Two fields in the Production group (both at least 0) say how many items the building makes at once at level 1 (`ProductionSlotsAtLevelOne`) and at level 2 (`ProductionSlotsAtLevelTwo`). A building with at least one slot at level 1 is a factory: it gets a production queue (see 10). The Factory has 1 and 2 (GDD, section 9), the other buildings 0 and 0.
6. **Building level and upgrade cost.** Every building has level 1 when placed. The `MaxLevel` field says whether it can be upgraded: 1 means "no", 2 means "yes, to level 2" (GDD, section 5: upgrades only up to level 2). A building with max level 2 has a list of upgrade costs (`UpgradeCost`), built like the build cost. Placeholder values: Silo 1 (the GDD does not mention upgrading the silo), Residential Building 2 with a cost of 20 Iron and 10 Steel, Factory 2 with a cost of 30 Iron and 20 Steel, Mining Drill 1.
7. **Where a building may stand.** Two fields:
   - required deposit (`RequiredDeposit`): the kind of deposit the building must stand on, e.g. a mining drill on an iron deposit (GDD, section 3). An empty field means "no deposit";
   - placeable outside the dome (`PlaceableOutsideDome`): whether the building may stand outside the dome. Off by default, because most of the colony stands under the dome (GDD, section 3); drills and turrets will have it on.
   The Silo, the Residential Building and the Factory need no deposit and may not stand outside the dome. The Mining Drill (placeholder footprint 2 × 2) needs an iron deposit and may stand outside the dome. Building placement checks the deposit rule (see 05). There is no dome yet, so the "outside the dome" field changes nothing for now.
8. **Deposit.** A kind of deposit (`DepositDefinition`) has an id, a display name, the resource a drill extracts from it, and the extraction rate: how many units one cycle gives (`AmountPerCycle`) and how many seconds of game time a cycle lasts (`CycleSeconds`). The data file describes a kind of deposit, not one place on the map: the map may have many iron deposits, and they all point to the same file. Placeholder deposit: Iron Deposit (`iron-deposit`), gives 1 Iron every 5 seconds (see 15).
9. **Recipe.** A recipe (`RecipeDefinition`) describes one item the factory can make (GDD, section 9): an id, a name, a list of inputs (what it takes from storage), a list of outputs (what it puts into storage) and a duration in game seconds. The duration may have a fractional part, because a designer may want e.g. 2.5 s; the production queue turns it into ticks (see 10). Placeholder recipe: Steel (`steel`), 2 Iron into 1 Steel in 10 s. According to the GDD, steel also needs coal, but there is no coal among the resources yet.
10. **Game database.** One file, `GameDatabase.asset`, lists every resource, deposit, recipe and building. The order of the buildings is the order of the selection keys: 1 is the Silo, 2 the Residential Building, 3 the Factory, 4 the Mining Drill, 5 the Solar Panel, 6 the Wind Turbine. A new item only needs to be added to the right list.
11. **Checking the data.** `GameDatabase.Validate()` goes through all four lists and returns a list of problems, one sentence per problem. An empty list means the data is valid. It checks that:
    - no entry in any list is empty;
    - every resource, deposit, recipe and building has an id and a display name;
    - no id repeats within one list (items in different lists may share one, e.g. the resource `steel` and the recipe `steel`);
    - every entry in a list of amounts (build cost, upgrade cost, recipe inputs and outputs) has a resource chosen, that resource is in the database, it does not repeat within the same list, and the amount is at least 1;
    - a deposit has a resource chosen and that resource is in the database;
    - a deposit gives at least 1 unit per cycle, and its cycle time is a number above 0;
    - a recipe takes more than 0 seconds and has at least one input and at least one output;
    - each side of a building's footprint is at least 1 cell;
    - a building's crew, energy use and energy production are not negative;
    - a building with the energy source `Solar` or `Wind` produces more than 0 energy per second (otherwise the source would mean nothing, and a zero is most likely a forgotten number);
    - the max level is 1 or 2; at level 2 the upgrade cost is not empty, and at level 1 it is empty;
    - the number of production slots at each level is not negative; a building that cannot be upgraded has no slots at level 2; level 2 has no fewer slots than level 1; a building with slots at level 2 also has slots at level 1;
    - the required deposit, if one is chosen, is in the database.
12. **Checking at start.** `GameBootstrap` (see 04) checks the database before it creates anything. If there are problems, it writes one error listing all of them and does not start the game. Example, when the Silo is given the Factory's id: "Building 'Factory': the id 'factory' is used more than once."
13. **Ids.** An id is a short, fixed piece of text, e.g. `iron` or `residential-building`. The player never sees it. It is used for saving: the save file says "a `silo` stands here" or "the factory is making `steel`", and on loading the database finds the item with that id (see 12).
14. **Map layout.** The file `MapLayout.asset` (`MapLayout`, **Create > Colony > Map Layout**) says where on the grid obstacles and deposits lie (decided 2026-12-03: the layout is fixed, not drawn at random). The deposits are laid out by hand in the Inspector. The obstacles are written by the command **Tools > Colony > Mark Obstacles From Map**, which measures the map model (see 14), so nobody types them in. The file holds two lists of rectangles of cells. A rectangle has four numbers: x is the first column, y the first row, then the width in columns and the height in rows. A deposit placement (`DepositPlacement`) also names the kind of deposit. `MapLayout.Validate()` works like the database check: it returns every problem, one sentence each. It checks that every rectangle has both sides at least 1 and lies inside the grid, that every deposit has a kind chosen from the database, and that no two entries (obstacles or deposits) cover the same cell. `GameBootstrap` checks the layout together with the database and the storage settings. Today's layout: 36 obstacle rectangles that cover 105 cells (tall rocks, crater ice and ground above the build level), and three placeholder iron deposits of 3 × 3 cells at (36, 26), (12, 31) and (24, 8), on open ground to the east, north-west and south of the centre of the 48 × 48 grid. Document 05 describes how the game uses the layout.

### Key classes

| Class | Job |
| --- | --- |
| `ResourceCategory` | The four resource categories: `Item`, `Food`, `Water`, `Energy`. |
| `ResourceDefinition` | Data file of one resource: id, name, category, icon. **Create > Colony > Resource Definition**. |
| `ResourceAmount` | One list entry: a resource and a whole number. Used in build and upgrade costs, in recipe inputs and outputs, and also in the storage capacities and starting stock (see 07). |
| `DepositDefinition` | Data file of one kind of deposit: id, name, extracted resource, amount per cycle and cycle time. **Create > Colony > Deposit Definition**. |
| `RecipeDefinition` | Data file of one recipe: id, name, inputs, outputs, duration in seconds. **Create > Colony > Recipe Definition**. |
| `BuildingDefinition` | Data file of one building type: id, name, footprint, build cost, crew, energy and its source, capacity bonus, max level, upgrade cost, required deposit, placeable outside the dome. |
| `GameDatabase` | Lists of every resource, deposit, recipe and building, and `Validate()`. **Create > Colony > Game Database**. |
| `MapLayout` | The map layout: obstacle rectangles and deposit placements on the grid, and `Validate()`. Its list of obstacles can be replaced as a whole, but only by the obstacle tool (see 14). **Create > Colony > Map Layout**. |
| `DepositPlacement` | One deposit in the map layout: the kind of deposit and a rectangle of cells. |
| `BuildingDefinitionCheck` | The checks for one building (everything except its id and name). Split out of `GameDatabase` so that class stays short. |
| `ResourceAmountListCheck` | The checks for one list of amounts; the same for costs, recipes and storage settings. |
| `RoleResourceCheck` | The checks for a resource that settings pick for a role (energy, food, water): it is set, it is in the database and it has the right category. Shared by the energy and the colonist settings. |
| `DefinitionListCheck` | Answers whether a definition is on a list; used wherever settings check that what they name is in the database. |
| `GameBootstrap` | At start calls `Validate()` on the database and the map layout and passes the building list to building placement. |

## Why this approach

| Option | Why not (or why) |
| --- | --- |
| Resources as an enumeration in code (`enum Resource { Iron, Steel }`) | Every new resource would need a code change. A data file can be added by a designer. |
| Costs written in the building's code | Balancing would need a programmer. Our rule: numbers for balancing the game live in data. |
| Saving through Unity's internal file ids (GUIDs) | They only work inside the Editor and are unreadable (32 hexadecimal characters). Our id is short, readable and independent of the file name. |
| A Unity `Resources` folder | Unity treats every folder with this name specially: it packs all of its contents into the finished game and lets files be loaded by name. We do not need that, because the database holds direct references. That is why our folder is called `ResourceTypes`. |
| Checking only in the Inspector (e.g. a field's minimum value) | The Inspector guards a single field, but it cannot notice a repeated id in two different files or an empty entry in a list. So the fields do have Inspector limits (e.g. level only 1 or 2), and `Validate()` still checks them again: a file may have been changed outside the Inspector, e.g. when branches are merged. |
| Stopping at the first problem | Fixing data would take longer: after each fix another Play and another error. A list of all problems at once is faster. |
| Energy as a number with a fractional part (e.g. 0.5 per second) | Storage keeps energy in whole numbers (see 07), so fractions would have to be rounded and some energy could get lost. Whole numbers are exact. How the energy balance spreads e.g. 3 units per second over 10 ticks is described in document 09 (energy pieces). |
| One signed energy number (negative = use) | A sign mistake is easy, and a building could not use and produce at the same time. Two named fields speak for themselves. |
| Accepting max level 1 with a non-empty upgrade cost | Such a cost could never be used, and it is most likely a mistake: a designer entered a cost and forgot to change the level. Better to report it at once. |
| Our own rectangle type in the map layout data | Unity's `RectInt` does the same, and the Inspector can show it (x, y, width, height). The game code turns it into its own area of cells in one place (`GridArea.FromRect`, see 05). |
| The map layout as part of the game database | The database describes the kinds of things that exist in the game; the map layout describes one particular place. A second map would have its own layout file and the same database. |
| **Data files, one database, checking at start and in tests (chosen)** | Designers change numbers without a programmer, and bad data shows up immediately, with an exact description. |

## Where it lives

- `Assets/_Project/Scripts/Data/`: `ResourceCategory`, `ResourceDefinition`, `ResourceAmount`, `DepositDefinition`, `RecipeDefinition`, `BuildingDefinition`, `BuildingDefinitionCheck`, `ResourceAmountListCheck`, `RoleResourceCheck`, `DefinitionListCheck`, `GameDatabase`, `MapLayout`, `DepositPlacement`.
- `Assets/_Project/Data/ResourceTypes/`: the resource files (Iron, Steel, Food, Water, Energy).
- `Assets/_Project/Data/Deposits/`: the deposit files (IronDeposit).
- `Assets/_Project/Data/Recipes/`: the recipe files (Steel).
- `Assets/_Project/Data/Buildings/`: the building files with costs, crew, energy and level.
- `Assets/_Project/Data/GameDatabase.asset`: the game database, assigned to `Game Bootstrap` in `Main.unity`.
- `Assets/_Project/Data/MapLayout.asset`: the map layout, also assigned to `Game Bootstrap`.
- `Assets/_Project/Tests/EditMode/Data/`: `GameDatabaseTests`, `GameDatabaseDepositTests`, `GameDatabaseRecipeTests`, `GameDatabaseBuildingRulesTests`, `MapLayoutTests` and the helper class `DataTestObjects`; also `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`.

## How we know it works

Edit Mode tests (**Window > General > Test Runner > EditMode**), 110 for this document (1005 in the whole project):

- `GameDatabaseTests` (22): valid data and an empty database give no problems; each kind of resource and building mistake (empty entry, empty id including only spaces and no value, repeated resource id and building id, footprint 0 and below, cost without a resource, amount 0 and negative, resource outside the database, the same resource twice in one cost) gives exactly one problem with the right description; an amount of 1 is valid; the same id for a resource and a building is allowed; the same resource in the costs of two buildings is allowed; several mistakes at once give several descriptions.
- `GameDatabaseDepositTests` (14): a valid deposit gives no problems; an empty entry, an empty and a repeated id, a deposit without a resource and a deposit with a resource outside the database give one problem each; two deposits of the same resource are allowed; a deposit with an amount of 1 and a short cycle is valid; an amount of 0 or −3 and a cycle time of 0, −5, "not a number" or infinite give one problem each.
- `GameDatabaseRecipeTests` (17): a valid recipe gives no problems; an empty entry, an empty and a repeated id, a duration of 0, negative, "not a number" and infinite, no inputs, no outputs, an input amount of 0 and an output outside the database give one problem each; a very short positive duration (0.001 s and 0.1 s) is valid; the same id for a recipe and a resource is allowed; the same resource as input and output is allowed.
- `GameDatabaseBuildingRulesTests` (35): a new building with default values (level 1, under the dome, energy source `Steady`) is valid; so is a building with every field set correctly; negative crew, negative energy use and negative energy production, a negative capacity bonus, levels 0, 3 and −1, level 2 without an upgrade cost, level 1 with an upgrade cost, an amount of 0 in the upgrade cost, a resource outside the database in the upgrade cost and a required deposit outside the database give one problem each; a `Solar` or `Wind` source with a production of 0 gives a problem, and with a production above 0 it does not; a negative number of production slots at level 1 or 2, slots at level 2 with a max level of 1, fewer slots at level 2 than at level 1, and slots only at level 2 give one problem each, while 1 and 2 slots, or 1 slot with a max level of 1, are valid; a building without slots has no queue, and one with slots has one; `GetProductionSlots` returns the slot count for level 1 and 2, and reports an error for any other level.
- `MapLayoutTests` (17): an empty layout, a valid layout and a rectangle touching the grid's far corner give no problems; a rectangle with width or height 0, one past the far edge, one starting at a negative row, a deposit without a kind, a deposit outside the database, an obstacle over a deposit and two overlapping deposits give one problem each; a rectangle outside the grid is not also reported as overlapping; a missing database or grid settings is a programming error; replacing the obstacles swaps the whole list, later changes to the list that was passed in do not reach the layout, and a missing list is a programming error.
- `ProjectSetupTests` (5 for this document): the project's real `GameDatabase.asset` exists, has no problems and holds at least one building, one recipe and one deposit; the real `MapLayout.asset` has no problems for that database and grid. So broken data shows up in the tests, even without pressing Play.

To check by hand:

1. Open `Main.unity` and press Play. The Console is empty, and keys 1–6 pick the Silo, the Residential Building, the Factory, the Mining Drill, the Solar Panel and the Wind Turbine.
2. Select `Assets/_Project/Data/Buildings/Silo.asset` and change its id to `factory`. Press Play: the Console shows an error describing the problem, and the game does not start. Set it back to `silo`.
3. Select `Assets/_Project/Data/Buildings/Factory.asset` and look at the field groups "Crew and energy", "Production", "Upgrade" and "Where it may stand" in the Inspector. The Max Level slider only allows 1 or 2.
4. In the same file set Max Level to 1 (the upgrade cost stays). Press Play: the Console shows "Building 'Factory': the max level is 1, so it cannot be upgraded, but it has an upgrade cost." Set it back to 2.
5. Select `Assets/_Project/Data/Recipes/Steel.asset` and set Duration Seconds to 0. Press Play: the Console shows a problem with the duration. Set it back to 10.
6. Select `GameDatabase.asset` and look at all four lists in the Inspector.
7. Select `MapLayout.asset` and set X of the first obstacle to 47. Press Play: the Console shows "Obstacle 1: the rectangle from column 47, row 2, 3 × 2 cells, reaches outside the 48 × 48 grid." and the game does not start. Set it back to 21.

## Likely questions

**Where does a designer change a building's cost?** In that building's file in `Assets/_Project/Data/Buildings/`, in the Inspector, in the Build Cost list. The upgrade cost is in the Upgrade Cost list of the same file. The code does not change.

**How do you add a new resource?** **Create > Colony > Resource Definition** in the `ResourceTypes` folder, fill in the id, name and category, then add it to the resource list in `GameDatabase.asset`. If the last step is forgotten and a building uses the resource, the data check reports it. A recipe and a deposit are added the same way, with their own menu and their own list.

**Why a text id, when Unity links files by itself?** Unity's references work inside the Editor and the game. A save file, however, is plain text outside Unity and must point to a building or recipe with something lasting and readable. The id does not change, even when the display name or the file name changes.

**Why are costs whole numbers?** A build cost is pieces of material, and whole numbers are exact. There is no risk of 9.9999 Iron being left in storage after many operations.

**Why is energy per second a whole number, but a recipe's duration is not?** Energy goes into storage, which counts in whole units, so fractions would have to be rounded somewhere. Fractions do appear (a turbine at half wind strength gives 1.5 units per second), but the energy balance counts them exactly in pieces (see 09), and the data stays in whole numbers. A recipe's duration does not go into storage; the production queue turns it into a number of ticks (e.g. 2.5 s is 25 ticks, see 10).

**Why check that a recipe's duration is a finite number?** A floating-point number can hold the special values "infinity" and "not a number". A recipe with such a duration would never finish or would break the calculations, so the check rejects them.

**What happens if someone makes a mistake in the data?** The game does not start, and the Console lists each problem in one sentence with the file name or the position in the list. The project test reports the same mistake.

**Why does the game not start at all, instead of skipping the broken building?** A game with partly broken data could seem to work, and the mistake would show later, for example when a save is loaded. Stopping at once is safer and leads to the fix faster.

**Why is `ResourceAmount` a struct whose fields are not read-only?** Unity only saves and loads fields it is allowed to change. The fields are private, though, so the rest of the code can only read them.

**When is the cost actually taken?** When the building is placed, exactly once (see 05). A building is placed only if storage (see 07) holds enough of every resource on the list. The upgrade cost is not taken anywhere yet, because upgrading does not exist yet.

**Is a deposit in the data a place on the map?** No. A deposit file describes a kind of deposit (e.g. "an iron deposit gives Iron"). Where deposits lie on the map is in the map layout (`MapLayout.asset`): each placement names a kind of deposit and a rectangle of cells. Whether a drill stands on a deposit is checked by the placement rule (see 05).

**Why is the map layout a separate file and not part of the game database?** The database describes the kinds of things that exist in the game. The map layout describes one particular place: where things lie on this map. A second map would have a second layout file and the same database.

**Can crew and energy differ at level 2?** Not yet: a building has one value for each of these numbers. The GDD says an upgrade increases efficiency, but not how. We will decide this together with the upgrade rule.
