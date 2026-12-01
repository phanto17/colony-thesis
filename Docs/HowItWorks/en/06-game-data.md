# 06 · Game data: resources, build costs and the game database

**In one sentence:** every resource and every building is described in its own data file, buildings have a list of build costs, and the game database collects them all and checks before the game starts that the data is complete and consistent.

**Status:** the data exists and is checked every time the game starts. Costs are not taken when a building is placed yet: storage now exists (see 07), and task T04 adds paying from it.

## Why we need it

An economic game is largely numbers: what a building costs, how much storage holds, how long production takes. These numbers will change many times while the game is balanced, so they cannot be written into the code. Every change would then need a programmer and a new compile.

As data grows, mistakes are easy: two buildings with the same id, a cost with no resource chosen, an empty entry in a list. Such a mistake might only show after an hour of play or when a save is loaded. So all data is checked in one place before the game starts.

## How it works

1. **Resource.** Everything the colony keeps in storage is a resource. Each has its own data file (`ResourceDefinition`) with an id, a display name, a category and an icon (empty for now, because there is no art yet).
2. **Resource category.** One of four: items (`Item`: materials, components, Tools), food (`Food`), water (`Water`) and energy (`Energy`). The category serves rules that apply to a whole kind of resource, e.g. a silo will raise the storage capacity of every item (GDD, section 7). Each resource has its own capacity (see 07).
3. **Placeholder resources.** The prototype has five: Iron and Steel as items, plus Food, Water and Energy. The other materials in the GDD (coal, copper, silicon, oil, electronics, plastics, Tools) come with production and deposits.
4. **Build cost.** Each building type (`BuildingDefinition`) has, besides its id, name and footprint (see 05), a list of costs. One entry (`ResourceAmount`) is a resource and a whole number, for example "20 Iron". Placeholder costs: Silo 10 Iron, Residential Building 20 Iron and 5 Steel, Factory 30 Iron and 10 Steel.
5. **Game database.** One file, `GameDatabase.asset`, lists every resource and every building. The order of the buildings is the order of the selection keys: 1 is the Silo, 2 the Residential Building, 3 the Factory. A new building only needs to be added to this list.
6. **Checking the data.** `GameDatabase.Validate()` goes through both lists and returns a list of problems, one sentence per problem. An empty list means the data is valid. It checks that:
   - no entry in a list is empty;
   - every resource and building has an id and a display name;
   - no id repeats among resources or among buildings (a resource and a building may share one, because they are in separate lists);
   - each side of a building's footprint is at least 1 cell;
   - every cost entry has a resource chosen, that resource is in the database, it does not repeat within the same cost, and the amount is at least 1.
7. **Checking at start.** `GameBootstrap` (see 04) checks the database before it creates anything. If there are problems, it writes one error listing all of them and does not start the game. Example, when the Silo is given the Factory's id: "Building 'Factory': the id 'factory' is used more than once."
8. **Ids.** An id is a short, fixed piece of text, e.g. `iron` or `residential-building`. The player never sees it. It will be used for saving: the save file will say "a `silo` stands here", and on loading the database will find the building with that id.

### Key classes

| Class | Job |
| --- | --- |
| `ResourceCategory` | The four resource categories: `Item`, `Food`, `Water`, `Energy`. |
| `ResourceDefinition` | Data file of one resource: id, name, category, icon. **Create > Colony > Resource Definition**. |
| `ResourceAmount` | One list entry: a resource and a whole number. Used in build costs, and also in the storage capacities and starting stock (see 07). |
| `BuildingDefinition` | Data file of one building type; now also `BuildCost`, the list of costs. |
| `GameDatabase` | Lists of every resource and building, and `Validate()`. **Create > Colony > Game Database**. |
| `GameBootstrap` | At start calls `Validate()` and passes the building list to building placement. |

## Why this approach

| Option | Why not (or why) |
| --- | --- |
| Resources as an enumeration in code (`enum Resource { Iron, Steel }`) | Every new resource would need a code change. A data file can be added by a designer. |
| Costs written in the building's code | Balancing would need a programmer. Our rule: numbers for balancing the game live in data. |
| Saving through Unity's internal file ids (GUIDs) | They only work inside the Editor and are unreadable (32 hexadecimal characters). Our id is short, readable and independent of the file name. |
| A Unity `Resources` folder | Unity treats every folder with this name specially: it packs all of its contents into the finished game and lets files be loaded by name. We do not need that, because the database holds direct references. That is why our folder is called `ResourceTypes`. |
| Checking only in the Inspector (e.g. a field's minimum value) | The Inspector guards a single field, but it cannot notice a repeated id in two different files or an empty entry in a list. |
| Stopping at the first problem | Fixing data would take longer: after each fix another Play and another error. A list of all problems at once is faster. |
| **Data files, one database, checking at start and in tests (chosen)** | Designers change numbers without a programmer, and bad data shows up immediately, with an exact description. |

## Where it lives

- `Assets/_Project/Scripts/Data/`: `ResourceCategory`, `ResourceDefinition`, `ResourceAmount`, `BuildingDefinition`, `GameDatabase`.
- `Assets/_Project/Data/ResourceTypes/`: the resource files (Iron, Steel, Food, Water, Energy).
- `Assets/_Project/Data/Buildings/`: the building files, now with costs.
- `Assets/_Project/Data/GameDatabase.asset`: the game database, assigned to `Game Bootstrap` in `Main.unity`.
- `Assets/_Project/Tests/EditMode/Data/GameDatabaseTests.cs` and `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: the tests.

## How we know it works

Edit Mode tests (**Window > General > Test Runner > EditMode**), 23 for this document (161 in the whole project):

- `GameDatabaseTests` (22): valid data and an empty database give no problems; each kind of mistake from step 6 gives exactly one problem with the right description (empty entry, empty id including only spaces and no value, repeated resource id and building id, footprint 0 and below, cost without a resource, amount 0 and negative, resource outside the database, the same resource twice in one cost); an amount of 1 is valid; the same id for a resource and a building is allowed; the same resource in the costs of two buildings is allowed; several mistakes at once give several descriptions.
- `ProjectSetupTests.GameDatabaseAsset_ProjectData_IsValidAndHasBuildings`: the project's real `GameDatabase.asset` exists, has no problems and holds at least one building. So broken data shows up in the tests, even without pressing Play.

To check by hand:

1. Open `Main.unity` and press Play. The Console is empty, and keys 1–3 pick the Silo, the Residential Building and the Factory.
2. Select `Assets/_Project/Data/Buildings/Silo.asset` and change its id to `factory`. Press Play: the Console shows an error describing the problem, and the game does not start. Set it back to `silo`.
3. Select `GameDatabase.asset` and look at both lists in the Inspector.

## Likely questions

**Where does a designer change a building's cost?** In that building's file in `Assets/_Project/Data/Buildings/`, in the Inspector, in the Build Cost list. The code does not change.

**How do you add a new resource?** **Create > Colony > Resource Definition** in the `ResourceTypes` folder, fill in the id, name and category, then add it to the resource list in `GameDatabase.asset`. If the last step is forgotten and a building uses the resource, the data check reports it.

**Why a text id, when Unity links files by itself?** Unity's references work inside the Editor and the game. A save file, however, is plain text outside Unity and must point to a building with something lasting and readable. The id does not change, even when the display name or the file name changes.

**Why are costs whole numbers?** A build cost is pieces of material, and whole numbers are exact. There is no risk of 9.9999 Iron being left in storage after many operations.

**What happens if someone makes a mistake in the data?** The game does not start, and the Console lists each problem in one sentence with the file name or the position in the list. The project test reports the same mistake.

**Why does the game not start at all, instead of skipping the broken building?** A game with partly broken data could seem to work, and the mistake would show later, for example when a save is loaded. Stopping at once is safer and leads to the fix faster.

**Why is `ResourceAmount` a struct whose fields are not read-only?** Unity only saves and loads fields it is allowed to change. The fields are private, though, so the rest of the code can only read them.

**When will the cost actually be taken?** Storage already exists (see 07); the cost will be taken once building placement learns to use it (T04). Then a building is placed only if storage holds enough resources.
