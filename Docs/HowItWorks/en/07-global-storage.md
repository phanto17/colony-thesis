# 07 · Global storage

**In one sentence:** all of the colony's resources sit in one shared storage in which every resource has its own capacity; storage takes in only what fits and spends a cost in full or not at all.

**Status:** storage is created when the game starts and receives the starting stock. Building placement pays the build cost from it (see 05), and factories take materials from it and put products into it (see 10). Its contents are shown in the HUD (see 08). Every silo placed raises the capacity of items.

## Why we need it

Our game has no transport between buildings (GDD, section 7). A drill extracts iron, and that iron is immediately available to every construction and every factory. So we need one place that knows how much of everything the colony has and enforces three rules:

- the colony cannot hold more than storage fits;
- it cannot spend what it does not have;
- a construction cannot take half the cost and get stuck because the second resource ran out.

Almost every system will use storage: building placement (costs), production (materials and products), energy (reserves for the night, see 09) and colonists (daily food and water, see 11). So it must be reliable and well tested.

## How it works

1. **One pool.** Storage knows every resource from the game database (see 06) and keeps one whole number for each: how many units are in storage. At the start all of them are zero.
2. **Resource capacity.** Every resource has its own capacity, independent of the others. Example: iron fits up to 500 units and steel up to 400. A full iron store takes no room from steel. On top of that, every standing silo raises the capacity of every item (category `Item`, see 06) by the same fixed amount; the section "Capacity bonus (silos)" below describes this.
3. **Adding.** `Add(resource, amount)` puts in as much as fits into that resource's free space and returns the overflow: the units that did not fit. Example: storage holds 180 water out of 200, we add 25, so 20 go in and `Add` returns 5. A factory never lets it come to an overflow: it holds back its products until they fit (see 10).
4. **Checking a cost.** `CanAfford(cost)` answers whether storage holds every resource on the list in the required amount. It changes nothing, so building placement asks it every frame to colour the preview (see 05).
5. **Spending "all or nothing".** `TryRemove(cost)` first checks the whole list. If anything is short, it returns `false` and takes nothing. If everything is there, it takes every entry and returns `true`. Example: a factory costs 30 iron and 10 steel, and we have 100 iron and 4 steel. `TryRemove` returns `false`, and storage still holds 100 iron.
   The energy balance (see 09) needs simpler spending: every tick it takes at most a few units of one resource. That is what `Remove(resource, amount)` is for. It does not return `false`: the balance checks beforehand whether there is enough energy, so trying to take more than is there is a mistake in the code and ends with an exception. `Remove` builds no list, so it takes no memory every tick.
6. **A message after every change.** When the amount of a resource really changes, storage sends a `StoredAmountChanged` message through the event bus (see 03): which resource, and how much of it there is now. The HUD listens to it and refreshes only the changed resource, instead of checking storage every frame (see 08). When nothing changed (e.g. 0 was added, or the resource is already full), there is no message.
7. **Settings and starting stock.** The file `StorageSettings.asset` holds two lists: the capacity of every resource, and the starting stock, the resources a new game begins with. `GameBootstrap` (see 04) creates storage and calls `AddStartingStock()`. When a saved game is loaded, the starting stock is not added, because the storage contents come from the save.
8. **Checking the settings.** `StorageSettings.Validate()` works like the game database check (see 06): it returns a list of problems, one sentence each. Every resource in the database must have a capacity of at least 1, no entry may repeat, and the starting stock of each resource must fit within its capacity. `GameBootstrap` checks this together with the game database and does not start the game when there are problems.
9. **State for saving.** `CaptureState()` returns the list of resources with more than zero units, with their amounts (`GlobalStorageState`). `Restore(state)` does the reverse: it first checks the whole state (an unknown resource, a negative amount or the same resource twice is an error and nothing changes), then replaces the entire contents of storage. In the save file each resource is written as an id and an amount (see 12).
10. **More than capacity after loading.** If a save holds more of a resource than storage fits now (e.g. a designer lowered the capacity), `Restore` keeps the saved amount. The player loses nothing, and `Add` simply takes no more of that resource until its amount drops below capacity.
11. **Programmer mistakes.** An unknown resource, a negative amount or the same resource twice in one cost means a mistake in the code, not a situation in the game. Storage then throws an exception with a description instead of quietly guessing what was meant. "Not enough resources", on the other hand, is an ordinary game situation, so `TryRemove` returns `false`.

### Capacity bonus (silos)

The GDD (section 7) says that each silo raises the storage capacity for items by a fixed amount.

- **Where the number comes from.** Every building type has an `ItemCapacityBonus` field in its data, the capacity bonus (see 06). The Silo has 200, the other buildings 0. The code never checks whether a building "is a silo"; only this field counts. If another building should also enlarge storage, giving it a number in the Inspector is enough.
- **How storage counts.** `GlobalStorage` keeps one number: the total bonus for items. An item's capacity is the value from `StorageSettings.asset` plus this bonus. Food, water and energy are not affected. Example: iron fits 500 and steel 400. After two silos are placed, iron fits 900 and steel 800; water stays at 200.
- **Who changes the bonus.** The building registry (`BuildingRegistry`, see 05). When a building is placed, the registry calls `AddItemCapacityBonus` with that building's bonus, and when it goes, `RemoveItemCapacityBonus`. Placing, removing and loading a save all pass through these same two places, so the bonus always matches the buildings that really stand.
- **A message when capacity changes.** After every change of the bonus, storage sends a `StorageCapacityChanged` message (a resource and its new capacity) through the event bus, one for each item. The HUD shows the new capacity at once (see 08).
- **Taking a silo down when storage is full.** If, after a silo is removed, storage holds more than the new capacity, the amount stays (decided on 3 December 2026). Example: two silos stand, and storage holds 850 iron out of 900. The player removes one silo: capacity drops to 700, and there is still 850 iron. `Add` takes no more iron until its amount drops below 700. This is the same rule as when loading a save (point 10).
- **The bonus is not saved.** It follows from the buildings that stand, and the buildings are in the save (see 05). When loading, the registry first removes the old buildings (the bonus drops to 0), then places the saved ones (the bonus grows by theirs). If the bonus were saved separately, it could stop matching the buildings.
- **Programmer mistakes.** A negative bonus, or removing more bonus than was added, throws an exception. In a correct game this never happens, because the data check (see 06) does not let a negative value through.

### Placeholder values

Capacity: iron 500, steel 400, food 200, water 200, energy 1000. Starting stock: 100 iron, 20 steel, 50 food, 50 water, 0 energy. With the current costs (see 06) this is enough for a few buildings, after which resources run out; the hand check in document 05 uses exactly this. All the numbers are in `StorageSettings.asset` and can be changed in the Inspector without a programmer. Silo bonus: 200 for every item, in `Assets/_Project/Data/Buildings/Silo.asset`.

### Key classes

| Class | Job |
| --- | --- |
| `GlobalStorage` | The storage: `Holds`, `GetAmount`, `GetCapacity`, `GetFreeSpace`, `CanAfford`, `TryRemove`, `Remove`, `Add`, `AddItemCapacityBonus`, `RemoveItemCapacityBonus`, `AddStartingStock`, `CaptureState`, `Restore`. A plain C# class, without Unity. |
| `StoredAmountChanged` | Event bus message: a resource and its new amount. |
| `StorageCapacityChanged` | Event bus message: a resource and its new capacity. |
| `BuildingRegistry` (in `Colony.Building`) | Adds a building's bonus when it is placed or loaded, and takes it away when it is removed (see 05). |
| `GlobalStorageState` | The contents of storage at one moment, for saving the game. |
| `StorageSettings` | Data file: the capacity of every resource and the starting stock, plus `Validate()`. **Create > Colony > Storage Settings**. |
| `ResourceAmountListCheck` | Shared checking of "resource and amount" lists for build costs, capacities and the starting stock. |
| `GameBootstrap` | Checks the storage settings together with the game database, creates storage and adds the starting stock. |

## Why this approach

| Option | Why not (or why yes) |
| --- | --- |
| One shared capacity per category (e.g. 500 for all items together) | We considered this first. Then a lot of iron would take room from steel, and the player would have to watch the proportions. The team chose a separate limit for each resource: it is clearer on the resource bar and easier to balance. |
| The capacity stored in each resource's file (`ResourceDefinition`) | That would work too, but all the storage numbers are now in one file, `StorageSettings.asset`, so a designer changes them in one place. |
| Separate stores inside buildings, with transport | The GDD explicitly rules out transport. It would cost a lot of work (paths, vehicles) for little gain in an economic game. |
| Spending a cost entry by entry, without checking the whole list | If the second resource were short, the first would already be taken. It would have to be given back, which is easy to get wrong. "All or nothing" rules this problem out. |
| An exception when resources are short | Running short is a normal game situation, not an error. We keep exceptions for mistakes in the code; game situations get a result (`false`). |
| The HUD checks storage every frame | It would work, but it is needless work every frame. The message arrives only when something changes. |
| Fractional numbers (e.g. 9.5 water) | Whole numbers are exact, and units of material are whole anyway. Energy produced every tick does need fractions, but the energy balance counts them itself in pieces and hands storage only whole units (see 09). |
| Cutting down to capacity when loading | The player would silently lose resources. We keep the saved amounts and simply take in nothing more. |
| Storage counts silos, or checks for the id `silo` | Storage would have to know what a silo is, and text used as a condition in code is easily broken by a typo. A field in the building's data works for every building with no code change. |
| The bonus in `StorageSettings`, with a reference to the silo file | All the storage numbers would be in one file, but the silo would become a special case in the code. The team chose the field on the building (3 December 2026). |
| Saving the bonus in the storage state | The same information would be in the save twice (buildings and bonus) and could disagree. We work it out from the buildings. |
| Throwing away the excess, or forbidding a silo's removal when storage is full | Throwing it away would take resources from the player without warning. Forbidding would need a new message for the player. Keeping the amount is the simplest and matches the loading rule. |
| Storage listens to the building registry's events itself | The storage module (`Colony.Economy`) may not know the building module (`Colony.Building`), because buildings depend on storage, not the other way round (see 02). So the registry calls storage. |
| **One pool, a separate capacity for every resource, "all or nothing" spending, change messages (chosen)** | Simple rules that match the GDD, are easy to test and easy to explain to the player. |

## Where it lives

- `Assets/_Project/Scripts/Economy/`: `GlobalStorage`, `StoredAmountChanged`, `StorageCapacityChanged`, `GlobalStorageState`.
- `Assets/_Project/Scripts/Building/BuildingRegistry.cs`: adds and removes the capacity bonus.
- `Assets/_Project/Data/Buildings/Silo.asset`: the silo's bonus (the Item Capacity Bonus field).
- `Assets/_Project/Scripts/Data/`: `StorageSettings`, `ResourceAmountListCheck`.
- `Assets/_Project/Data/StorageSettings.asset`: capacities and starting stock, assigned to `Game Bootstrap` in `Main.unity`.
- `Assets/_Project/Scripts/Game/GameBootstrap.cs`: creates storage.
- `Assets/_Project/Tests/EditMode/Economy/GlobalStorageTests.cs`, `Assets/_Project/Tests/EditMode/Data/StorageSettingsTests.cs`, `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`, `Assets/_Project/Tests/EditMode/Building/BuildingRegistryTests.cs`: tests.

## How we know it works

Edit Mode tests (**Window > General > Test Runner > EditMode**), 94 for this document (1005 in the whole project):

- `GlobalStorageTests` (66): new storage is empty; storage is not created when a resource has no capacity; adding with free space, exactly up to capacity and beyond it (the overflow comes back); full iron does not block steel; free space is capacity minus amount; `CanAfford` with plenty, with exactly enough, one unit short and with an empty cost; `TryRemove` takes everything or nothing, and in the second case sends no messages; the message carries the right resource and the new amount, and adding 0 or to a full resource sends none; starting stock; saving and loading give the same amounts; loading above capacity keeps the amount; wrong data (unknown resource, negative amount, repeated resource, missing argument) throws an exception and changes nothing; the capacity bonus raises the capacity of every item and leaves other categories unchanged, two bonuses add up, after a bonus a full item takes more, every change sends one message per item (a bonus of 0 sends none), removing the bonus restores the base capacity and keeps stock above the new capacity, and a negative bonus or removing more bonus than was added throws an exception; `Remove` leaves the rest, taking everything leaves 0 and sends one message, taking 0 sends no message, and taking more than is there, a negative amount and an unknown resource throw an exception; `Holds` answers yes for a resource storage was created with and no for any other, and a missing resource is an error.
- `BuildingRegistryTests` (8 for this document): placing a silo raises capacity, two silos raise it twice; a building without a bonus and a refused placement leave it unchanged; removing the silo lowers it; loading a save counts the bonus only from the loaded buildings, also when others stood before, and an invalid save leaves it unchanged.
- `StorageSettingsTests` (19): every resource has its own capacity; a missing capacity and a missing resource throw an exception; valid data gives no problems; a resource without a capacity, capacity 0 and negative, a repeated capacity, a starting stock entry without a resource, a resource missing from the database, a repeated resource in the starting stock, amount 0 and starting stock larger than the capacity each give one problem; starting stock equal to the capacity is valid; `HasCapacity` answers yes for a listed resource and no for a missing one, and a missing argument is an error.
- `ProjectSetupTests.StorageSettingsAsset_ProjectData_IsValidForTheGameDatabase`: the real `StorageSettings.asset` exists and matches the game database.

Manual check:

1. Open `Main.unity` and press Play. The Console is empty. The HUD in the top left corner shows the starting stock with capacities, e.g. "Iron 100 / 500" (see 08).
2. Select `Assets/_Project/Data/StorageSettings.asset` and, in the Capacity Array list, set Water to 10. Press Play: the Console shows the error "the starting stock holds 50 'Water', more than its capacity of 10", and the game does not start. Set it back to 200.
3. Press Play and place a silo (key 1): the Iron and Steel rows in the HUD change to "90 / 700" and "20 / 600", and Food, Water and Energy stay the same. Remove the silo with the right mouse button: the capacities return to 500 and 400, and Iron stays at 90, because removing gives nothing back.
4. Read the test `TryRemove_OneResourceShort_ReturnsFalseAndRemovesNothing` in `GlobalStorageTests.cs`: it shows the "all or nothing" rule with numbers.

## Likely questions

**Why is there one storage for the whole colony?** That is what the game design assumes (GDD, section 7): there is no transport, and the player manages an economy, not logistics. One pool is also easy to show on the resource bar.

**Why does every resource have its own capacity instead of one shared capacity for items?** The team decided so (1 December 2026). The player sees each resource's own limit, and filling one does not block the others. A silo raises the limit of every item by the same amount.

**Does a silo also add room for food, water or energy?** No. The GDD speaks only of items. How food, water and energy capacity grows is still an open question.

**What happens when the player takes down a silo and storage is full?** Nothing disappears. Capacity drops, but the stock stays; storage simply takes in no more of that item until the player uses it below the new capacity.

**Why is the silo bonus not in the save file?** Because it follows from the buildings, which are already in the save. After loading, the registry places the buildings again, and each silo adds its bonus. One source of truth means the bonus and the buildings cannot drift apart.

**What happens when a resource is full?** `Add` takes as much as fits and returns the rest. Nothing disappears silently: whoever adds knows how much did not fit. A factory never causes an overflow: a finished item waits in its production slot until all its products fit in storage (`GetFreeSpace`), and only then hands them over (decided 2026-12-03, see 10). A mining drill does the same: its finished extraction cycle waits until the whole amount fits (decided 2026-12-22, see 15).

**Why can a construction not take part of the cost?** Because then, if the second resource were short, the colony would lose the first one without getting a building. `TryRemove` checks the whole list before taking anything.

**How does the HUD know that something changed?** From the `StoredAmountChanged` message on the event bus. Storage does not know the HUD exists; the HUD listens to it. This keeps the game logic independent of the interface.

**Why is storage not a ticked system?** It does nothing over time by itself. Other systems change it: production, the energy balance (which is itself ticked, see 09), colonists and building. So it is a plain class that those systems receive from `GameBootstrap`.

**Where does a designer change a capacity or the starting stock?** In `Assets/_Project/Data/StorageSettings.asset`, in the Inspector, in the Capacity Array and Starting Stock Array lists. A new resource must be added there with a capacity; if someone forgets, the game writes an error and does not start, and a project test reports it too.

**How does storage get into a save file?** `CaptureState()` returns a "resource and amount" list, and `Restore()` puts it back. When saving (F5), the resources are turned into ids (see 06) and written to the save file (see 12).

**Why do we not cut amounts down to capacity when loading?** The player would lose resources without warning, e.g. after a capacity change in a new version of the game or after a silo is taken down. It is better to keep the saved amounts and take in nothing more until there is room.
