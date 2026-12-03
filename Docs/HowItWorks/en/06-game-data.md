# 06 · Game data: resources, buildings, recipes, deposits and the game database

**In one sentence:** every resource, building, recipe and kind of deposit is described in its own data file, and the game database collects them all and checks before the game starts that the data is complete and consistent.

**Status:** the data exists and is checked every time the game starts. The build cost is taken from storage (see 07) when a building is placed (see 05). The other building data (crew, energy, level, upgrade cost, required deposit, placing outside the dome), recipes and deposits are only described and checked for now. The rules that will use them (energy, factory production, upgrades, deposits on the map, colonists) come in later tasks.

## Why we need it

An economic game is largely numbers: what a building costs, how much storage holds, how long production takes, how much energy a factory uses. These numbers will change many times while the game is balanced, so they cannot be written into the code. Every change would then need a programmer and a new compile.

As data grows, mistakes are easy: two buildings with the same id, a cost with no resource chosen, a recipe that takes 0 seconds, a building with level 3 although the game only allows 2. Such a mistake might only show after an hour of play or when a save is loaded. So all data is checked in one place before the game starts.

We describe recipes, deposits and the new building fields now, before the rules that use them. Designers can then enter and correct numbers while the programming goes on, and each later rule gets ready, checked data.

## How it works

1. **Resource.** Everything the colony keeps in storage is a resource. Each has its own data file (`ResourceDefinition`) with an id, a display name, a category and an icon (empty for now, because there is no art yet).
2. **Resource category.** One of four: items (`Item`: materials, components, Tools), food (`Food`), water (`Water`) and energy (`Energy`). The category serves rules that apply to a whole kind of resource, e.g. a silo raises the storage capacity of every item (GDD, section 7). Each resource has its own capacity (see 07).
3. **Placeholder resources.** The prototype has five: Iron and Steel as items, plus Food, Water and Energy. The other materials in the GDD (coal, copper, silicon, oil, electronics, plastics, Tools) come with production and deposits.
4. **Build cost.** Each building type (`BuildingDefinition`) has, besides its id, name and footprint (see 05), a list of costs. One entry (`ResourceAmount`) is a resource and a whole number, for example "20 Iron". Placeholder costs: Silo 10 Iron, Residential Building 20 Iron and 5 Steel, Factory 30 Iron and 10 Steel.
5. **Crew and energy.** A building also has three whole numbers, each at least 0:
   - crew (`CrewRequired`): how many colonists must be assigned for the building to work (GDD, section 6);
   - energy use per second (`EnergyUsePerSecond`): how many energy units the working building takes from storage every game second;
   - energy production per second (`EnergyProductionPerSecond`): how many energy units the building adds to storage every game second at full output, e.g. a solar panel in full sunlight.
   Use and production are two separate fields, not one signed number, because some buildings may do both. Placeholder values: Silo 0 crew and 0 energy, Residential Building 0 crew and 1 energy unit per second, Factory a crew of 2 and 2 energy units per second. None of the three buildings produces energy.
   **Capacity bonus.** The `ItemCapacityBonus` field (in the Inspector under Storage, at least 0) says by how much the standing building raises the storage capacity for every item. The Silo has 200 (a placeholder), the other buildings 0. Document 07 describes how storage uses it.
6. **Building level and upgrade cost.** Every building has level 1 when placed. The `MaxLevel` field says whether it can be upgraded: 1 means "no", 2 means "yes, to level 2" (GDD, section 5: upgrades only up to level 2). A building with max level 2 has a list of upgrade costs (`UpgradeCost`), built like the build cost. Placeholder values: Silo 1 (the GDD does not mention upgrading the silo), Residential Building 2 with a cost of 20 Iron and 10 Steel, Factory 2 with a cost of 30 Iron and 20 Steel.
7. **Where a building may stand.** Two fields:
   - required deposit (`RequiredDeposit`): the kind of deposit the building must stand on, e.g. a mining drill on an iron deposit (GDD, section 3). An empty field means "no deposit";
   - placeable outside the dome (`PlaceableOutsideDome`): whether the building may stand outside the dome. Off by default, because most of the colony stands under the dome (GDD, section 3); drills and turrets will have it on.
   None of the three current buildings needs a deposit, and none may stand outside the dome.
8. **Deposit.** A kind of deposit (`DepositDefinition`) has an id, a display name and the resource a drill extracts from it. The data file describes a kind of deposit, not one place on the map: the map may have many iron deposits, and they all point to the same file. Placeholder deposit: Iron Deposit (`iron-deposit`), gives Iron.
9. **Recipe.** A recipe (`RecipeDefinition`) describes one item the factory can make (GDD, section 9): an id, a name, a list of inputs (what it takes from storage), a list of outputs (what it puts into storage) and a duration in game seconds. The duration may have a fractional part, because a designer may want e.g. 2.5 s; the production rule will turn it into ticks. Placeholder recipe: Steel (`steel`), 2 Iron into 1 Steel in 10 s. According to the GDD, steel also needs coal, but there is no coal among the resources yet.
10. **Game database.** One file, `GameDatabase.asset`, lists every resource, deposit, recipe and building. The order of the buildings is the order of the selection keys: 1 is the Silo, 2 the Residential Building, 3 the Factory. A new item only needs to be added to the right list.
11. **Checking the data.** `GameDatabase.Validate()` goes through all four lists and returns a list of problems, one sentence per problem. An empty list means the data is valid. It checks that:
    - no entry in any list is empty;
    - every resource, deposit, recipe and building has an id and a display name;
    - no id repeats within one list (items in different lists may share one, e.g. the resource `steel` and the recipe `steel`);
    - every entry in a list of amounts (build cost, upgrade cost, recipe inputs and outputs) has a resource chosen, that resource is in the database, it does not repeat within the same list, and the amount is at least 1;
    - a deposit has a resource chosen and that resource is in the database;
    - a recipe takes more than 0 seconds and has at least one input and at least one output;
    - each side of a building's footprint is at least 1 cell;
    - a building's crew, energy use and energy production are not negative;
    - the max level is 1 or 2; at level 2 the upgrade cost is not empty, and at level 1 it is empty;
    - the required deposit, if one is chosen, is in the database.
12. **Checking at start.** `GameBootstrap` (see 04) checks the database before it creates anything. If there are problems, it writes one error listing all of them and does not start the game. Example, when the Silo is given the Factory's id: "Building 'Factory': the id 'factory' is used more than once."
13. **Ids.** An id is a short, fixed piece of text, e.g. `iron` or `residential-building`. The player never sees it. It will be used for saving: the save file will say "a `silo` stands here" or "the factory is making `steel`", and on loading the database will find the item with that id.

### Key classes

| Class | Job |
| --- | --- |
| `ResourceCategory` | The four resource categories: `Item`, `Food`, `Water`, `Energy`. |
| `ResourceDefinition` | Data file of one resource: id, name, category, icon. **Create > Colony > Resource Definition**. |
| `ResourceAmount` | One list entry: a resource and a whole number. Used in build and upgrade costs, in recipe inputs and outputs, and also in the storage capacities and starting stock (see 07). |
| `DepositDefinition` | Data file of one kind of deposit: id, name, extracted resource. **Create > Colony > Deposit Definition**. |
| `RecipeDefinition` | Data file of one recipe: id, name, inputs, outputs, duration in seconds. **Create > Colony > Recipe Definition**. |
| `BuildingDefinition` | Data file of one building type: id, name, footprint, build cost, crew, energy, capacity bonus, max level, upgrade cost, required deposit, placeable outside the dome. |
| `GameDatabase` | Lists of every resource, deposit, recipe and building, and `Validate()`. **Create > Colony > Game Database**. |
| `BuildingDefinitionCheck` | The checks for one building (everything except its id and name). Split out of `GameDatabase` so that class stays short. |
| `ResourceAmountListCheck` | The checks for one list of amounts; the same for costs, recipes and storage settings. |
| `GameBootstrap` | At start calls `Validate()` and passes the building list to building placement. |

## Why this approach

| Option | Why not (or why) |
| --- | --- |
| Resources as an enumeration in code (`enum Resource { Iron, Steel }`) | Every new resource would need a code change. A data file can be added by a designer. |
| Costs written in the building's code | Balancing would need a programmer. Our rule: numbers for balancing the game live in data. |
| Saving through Unity's internal file ids (GUIDs) | They only work inside the Editor and are unreadable (32 hexadecimal characters). Our id is short, readable and independent of the file name. |
| A Unity `Resources` folder | Unity treats every folder with this name specially: it packs all of its contents into the finished game and lets files be loaded by name. We do not need that, because the database holds direct references. That is why our folder is called `ResourceTypes`. |
| Checking only in the Inspector (e.g. a field's minimum value) | The Inspector guards a single field, but it cannot notice a repeated id in two different files or an empty entry in a list. So the fields do have Inspector limits (e.g. level only 1 or 2), and `Validate()` still checks them again: a file may have been changed outside the Inspector, e.g. when branches are merged. |
| Stopping at the first problem | Fixing data would take longer: after each fix another Play and another error. A list of all problems at once is faster. |
| Energy as a number with a fractional part (e.g. 0.5 per second) | Storage keeps energy in whole numbers (see 07), so fractions would have to be rounded and some energy could get lost. Whole numbers are exact; how to spread e.g. 3 units per second over 10 ticks is for the energy rule to decide. |
| One signed energy number (negative = use) | A sign mistake is easy, and a building could not use and produce at the same time. Two named fields speak for themselves. |
| Accepting max level 1 with a non-empty upgrade cost | Such a cost could never be used, and it is most likely a mistake: a designer entered a cost and forgot to change the level. Better to report it at once. |
| **Data files, one database, checking at start and in tests (chosen)** | Designers change numbers without a programmer, and bad data shows up immediately, with an exact description. |

## Where it lives

- `Assets/_Project/Scripts/Data/`: `ResourceCategory`, `ResourceDefinition`, `ResourceAmount`, `DepositDefinition`, `RecipeDefinition`, `BuildingDefinition`, `BuildingDefinitionCheck`, `ResourceAmountListCheck`, `GameDatabase`.
- `Assets/_Project/Data/ResourceTypes/`: the resource files (Iron, Steel, Food, Water, Energy).
- `Assets/_Project/Data/Deposits/`: the deposit files (IronDeposit).
- `Assets/_Project/Data/Recipes/`: the recipe files (Steel).
- `Assets/_Project/Data/Buildings/`: the building files with costs, crew, energy and level.
- `Assets/_Project/Data/GameDatabase.asset`: the game database, assigned to `Game Bootstrap` in `Main.unity`.
- `Assets/_Project/Tests/EditMode/Data/`: `GameDatabaseTests`, `GameDatabaseDepositTests`, `GameDatabaseRecipeTests`, `GameDatabaseBuildingRulesTests` and the helper class `DataTestObjects`; also `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`.

## How we know it works

Edit Mode tests (**Window > General > Test Runner > EditMode**), 62 for this document (340 in the whole project):

- `GameDatabaseTests` (22): valid data and an empty database give no problems; each kind of resource and building mistake (empty entry, empty id including only spaces and no value, repeated resource id and building id, footprint 0 and below, cost without a resource, amount 0 and negative, resource outside the database, the same resource twice in one cost) gives exactly one problem with the right description; an amount of 1 is valid; the same id for a resource and a building is allowed; the same resource in the costs of two buildings is allowed; several mistakes at once give several descriptions.
- `GameDatabaseDepositTests` (7): a valid deposit gives no problems; an empty entry, an empty and a repeated id, a deposit without a resource and a deposit with a resource outside the database give one problem each; two deposits of the same resource are allowed.
- `GameDatabaseRecipeTests` (17): a valid recipe gives no problems; an empty entry, an empty and a repeated id, a duration of 0, negative, "not a number" and infinite, no inputs, no outputs, an input amount of 0 and an output outside the database give one problem each; a very short positive duration (0.001 s and 0.1 s) is valid; the same id for a recipe and a resource is allowed; the same resource as input and output is allowed.
- `GameDatabaseBuildingRulesTests` (14): a new building with default values (level 1, under the dome) is valid; so is a building with every field set correctly; negative crew, negative energy use and negative energy production, a negative capacity bonus, levels 0, 3 and −1, level 2 without an upgrade cost, level 1 with an upgrade cost, an amount of 0 in the upgrade cost, a resource outside the database in the upgrade cost and a required deposit outside the database give one problem each.
- `ProjectSetupTests` (2 for this document): the project's real `GameDatabase.asset` exists, has no problems and holds at least one building, one recipe and one deposit. So broken data shows up in the tests, even without pressing Play.

To check by hand:

1. Open `Main.unity` and press Play. The Console is empty, and keys 1–3 pick the Silo, the Residential Building and the Factory.
2. Select `Assets/_Project/Data/Buildings/Silo.asset` and change its id to `factory`. Press Play: the Console shows an error describing the problem, and the game does not start. Set it back to `silo`.
3. Select `Assets/_Project/Data/Buildings/Factory.asset` and look at the field groups "Crew and energy", "Upgrade" and "Where it may stand" in the Inspector. The Max Level slider only allows 1 or 2.
4. In the same file set Max Level to 1 (the upgrade cost stays). Press Play: the Console shows "Building 'Factory': the max level is 1, so it cannot be upgraded, but it has an upgrade cost." Set it back to 2.
5. Select `Assets/_Project/Data/Recipes/Steel.asset` and set Duration Seconds to 0. Press Play: the Console shows a problem with the duration. Set it back to 10.
6. Select `GameDatabase.asset` and look at all four lists in the Inspector.

## Likely questions

**Where does a designer change a building's cost?** In that building's file in `Assets/_Project/Data/Buildings/`, in the Inspector, in the Build Cost list. The upgrade cost is in the Upgrade Cost list of the same file. The code does not change.

**How do you add a new resource?** **Create > Colony > Resource Definition** in the `ResourceTypes` folder, fill in the id, name and category, then add it to the resource list in `GameDatabase.asset`. If the last step is forgotten and a building uses the resource, the data check reports it. A recipe and a deposit are added the same way, with their own menu and their own list.

**Why a text id, when Unity links files by itself?** Unity's references work inside the Editor and the game. A save file, however, is plain text outside Unity and must point to a building or recipe with something lasting and readable. The id does not change, even when the display name or the file name changes.

**Why are costs whole numbers?** A build cost is pieces of material, and whole numbers are exact. There is no risk of 9.9999 Iron being left in storage after many operations.

**Why is energy per second a whole number, but a recipe's duration is not?** Energy goes into storage, which counts in whole units, so fractions would have to be rounded somewhere. A recipe's duration does not go into storage; the production rule will turn it into a number of ticks (e.g. 2.5 s is 25 ticks).

**Why check that a recipe's duration is a finite number?** A floating-point number can hold the special values "infinity" and "not a number". A recipe with such a duration would never finish or would break the calculations, so the check rejects them.

**What happens if someone makes a mistake in the data?** The game does not start, and the Console lists each problem in one sentence with the file name or the position in the list. The project test reports the same mistake.

**Why does the game not start at all, instead of skipping the broken building?** A game with partly broken data could seem to work, and the mistake would show later, for example when a save is loaded. Stopping at once is safer and leads to the fix faster.

**Why is `ResourceAmount` a struct whose fields are not read-only?** Unity only saves and loads fields it is allowed to change. The fields are private, though, so the rest of the code can only read them.

**When is the cost actually taken?** When the building is placed, exactly once (see 05). A building is placed only if storage (see 07) holds enough of every resource on the list. The upgrade cost is not taken anywhere yet, because upgrading does not exist yet.

**Is a deposit in the data a place on the map?** No. A deposit file describes a kind of deposit (e.g. "an iron deposit gives Iron"). Placing deposits on the map and checking that a drill stands on one is a separate grid rule.

**Can crew and energy differ at level 2?** Not yet: a building has one value for each of these numbers. The GDD says an upgrade increases efficiency, but not how. We will decide this together with the upgrade rule.
