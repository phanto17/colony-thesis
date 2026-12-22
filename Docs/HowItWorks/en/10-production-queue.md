# 10 · Production queue

**In one sentence:** every factory has its own queue of orders, and its production slots make the items one after another: they take the inputs from storage when an item starts and put the outputs back when it is finished, as long as they fit in storage.

**Status:** prototype. The queue works in the main scene: the player clicks a factory, picks a recipe and a number of items, and the factory makes them. A level 1 factory makes one item at a time, a level 2 factory two, but upgrading does not exist yet, so in the game every factory is level 1. Without power all production stands still. The factory's crew is not checked yet, because there are no colonists (task T07). There is one placeholder recipe: Steel.

## Why we need it

The factory is the heart of the economy (GDD, section 9): mining drills extract resources (see 15), and the factory turns them into construction materials, components and Tools. Without it the player would only have what they dig up and could not build the more expensive buildings (e.g. the wind turbine, which needs steel).

The GDD describes what the player does: pick a recipe, set the number of items and add the order to the queue. Every item needs resources and time. A level 1 factory makes one item at a time, a level 2 factory two. So we need a rule that:

- remembers each factory's orders in the order they were added;
- every tick moves the items being made forward and starts the next ones;
- takes resources from and puts them into global storage (see 07);
- stops when the colony has no power (see 09).

## How it works

1. **One queue per factory.** When the player places a factory, the building registry (see 05) creates a production queue (`ProductionQueue`) for it and hands it to the production system (`ProductionSystem`), which runs it every tick. When the factory goes, its queue stops running. So each factory has its own orders, as in the GDD.
2. **Production slots.** The queue has as many production slots as the number of items the factory makes at once at its level. That number is in the building data (see 06): the factory has 1 at level 1 and 2 at level 2. A building has a queue only if it makes at least one item at level 1; so the code never checks whether a building "is a factory".
3. **Order.** The player adds an order: a recipe and a number of items, e.g. 3 × Steel. The order goes to the end of the queue. Nothing is taken from storage at this moment.
4. **One tick of a queue.** Every tick with power, each production slot in turn:
   1. if it is free, tries to start the next item of the **first** order: takes that item's inputs from storage (all or nothing, see 07) and takes one item off the order; an order with no items left to start leaves the queue;
   2. if it is making an item, moves it on by one tick;
   3. if the item is finished, puts all its outputs into storage, but only when all of them fit; then the slot starts the next item at once, in the same tick, so no tick is lost.
5. **Time in ticks.** A recipe has a duration in seconds (e.g. 10 s). The queue turns it into ticks when the item starts: 10 s with 0.1 s ticks is 100 ticks. The duration is rounded to the nearest tick, and a very short recipe takes at least 1 tick. The rounding is written once, in `TickDuration`, and mining uses the same code (see 15). Example: an order is added between ticks; on the first tick the item starts (Iron drops by 2), and on the hundredth tick the steel arrives in storage.
6. **Missing resources.** When storage does not hold the inputs of the first order, the slot stays free and nothing is taken. The queue then notes that it is **waiting for materials**, and the factory panel shows it. Later orders do not jump ahead of the first one: the queue goes strictly in order. When the resources arrive, the item starts on the next tick.
7. **Full storage.** When the finished outputs do not fit in storage, the item waits in its slot ("storage full") and nothing is lost. The slot is taken meanwhile. When space frees up in storage, the item goes in and the slot starts the next one. This answers the open question from storage, "what does production do with overflow" (decided 3 December 2026).
8. **No power.** Every tick the production system asks the energy balance (see 09) whether the colony has power. If not, no queue moves: progress does not change, nothing starts and nothing is delivered. Progress is not lost; when power returns, the item carries on. The production system is added to the simulation after the energy balance and after mining (see 15), so the tick in which energy runs out already stops production.
9. **Several factories.** Queues run in the order the factories were placed. When the resources are enough for only one item, the factory placed first gets them.
10. **Cancelling an order.** The player can cancel an order in the queue. The items not started yet disappear. An item already in a production slot is finished. There is nothing to give back, because items not started have taken nothing.
11. **Removing a factory.** When the player removes a factory, it goes together with its queue. The resources in items that were being made are lost, following the rule "nothing comes back on removal" (see 05).
12. **State for saving.** The queue is saved with its factory (see 05): the list of orders (recipe and items left to start) and every production slot (recipe or empty, ticks done and ticks needed). The ticks needed are saved, so an item started before a change to the recipe's duration finishes as it was started. `Restore` checks the whole state first (number of slots matching the factory's level, every order with a recipe and at least one item, ticks that make sense) and on an error changes nothing. The "waiting for materials" flag is not saved: it is worked out again on the next tick. The production system itself has no state of its own to save.

### Factory panel

The player left-clicks a standing factory (its base, as when removing, see 05). Instead of trying to place a building, the factory panel opens on the right of the screen (`FactoryPanelView`, see 08):

- a title with the name and level, e.g. "Factory · level 1", and a close button "×";
- one button for every recipe in the game database, e.g. "Steel: 2 Iron → 1 Steel · 10 s"; the chosen recipe has a green border;
- the number of items with "−" and "+" buttons (from 1 to 99; a limit of the panel, not a rule of the game) and an "Add order" button;
- a red warning: "No power: production paused" or "Waiting for materials"; no power comes first, because it stops everything;
- "Making now": one line per production slot, e.g. "Idle", "Steel 40%" or "Steel: storage full";
- "Queue": the orders in order, e.g. "Steel × 3", each with a "Cancel" button, or "No orders".

The panel only calls the queue's public methods (`AddOrder`, `CancelOrder`) and reads its state; the rules are in the queue. It reads the state every frame but rebuilds the text only when something has changed, like the HUD. Clicks on the panel do not reach the world behind it. When the factory is removed, its panel closes by itself.

### Placeholder values

- Factory: 1 item at a time at level 1, 2 at level 2 (`Factory.asset`, field group "Production").
- Steel recipe: 2 Iron make 1 Steel in 10 s (see 06).
- The factory uses 2 energy units per second (see 09), so without an energy source the colony loses power after half a second.

### Key classes

| Class | Job |
| --- | --- |
| `ProductionSystem` (in `Colony.Economy`) | Simulation system (`ISimulationSystem`): `CreateQueue`, `AddQueue`, `RemoveQueue`, `Tick`, `IsPaused`. Runs the queues of the standing factories while the colony has power. |
| `ProductionQueue` | The queue of one factory: `AddOrder`, `CancelOrder`, `Orders`, `Slots`, `IsWaitingForMaterials`, `CaptureState`, `Restore`. The rules of steps 4 to 7 are here. |
| `ProductionOrder` | One order: the recipe and the items left to start. |
| `ProductionSlot` | One production slot: recipe, ticks done and needed, status. |
| `ProductionSlotStatus` | The three states of a slot: `Idle` (free), `Working` (making an item), `WaitingForSpace` (finished, waiting for room in storage). |
| `ProductionQueueState`, `ProductionOrderState`, `ProductionSlotState` | The queue's state for saving. |
| `BuildingDefinition` (in `Colony.Data`) | `ProductionSlotsAtLevelOne`, `ProductionSlotsAtLevelTwo`, `GetProductionSlots(level)`, `HasProductionQueue` (see 06). |
| `PlacedBuilding`, `BuildingRegistry` (in `Colony.Building`) | A placed building has a level and, if it is a factory, a queue; the registry creates, starts, stops and saves it (see 05). |
| `FactoryPanelView`, `FactoryPanelText` (in `Colony.UI`) | The factory panel and its wording (see 08). |
| `BuildingPlacementController` (in `Colony.Game`) | A click on a factory opens the panel instead of placing a building. |

## Why this approach

| Option | Why not (or why) |
| --- | --- |
| One shared queue for the whole colony, with the slots of every factory | A simpler interface, but the GDD speaks of the factory's queue and the factory's level. The team chose a queue per factory (3 December 2026). |
| Full storage: the overflow is lost | That is what energy does (see 09), but the player would lose resources already spent on the inputs without knowing why. The team chose waiting: nothing is lost, and the player sees "storage full". |
| Full storage: do not start an item whose output does not fit now | The rule would check the future, and storage can change before the item is finished. Letting the finished item wait is simpler and always correct. |
| Take the inputs of all items when the order is added | An order of 50 items would lock up storage for a long time, and cancelling would need refunds. Taking them when each item starts is simpler and needs no refunds. |
| A later order jumps ahead when the first one is short of resources | The player could not tell what the factory will make next. A strict order is predictable and easy to explain; the player can cancel or re-order themselves. |
| Item time counted in fractional seconds | Adding 0.1 s a hundred times does not always give exactly 10.0 (see 09). Whole ticks are exact, and tests can check a specific tick. |
| A factory partly works on weak power | The energy balance only knows "power or no power" (see 09), so production behaves the same way. |
| The queue inside the building module (`Colony.Building`) | Production is economy, and the building module only places and removes. The queue is in `Colony.Economy`, and the building registry only creates and hands it over, as with the energy balance totals. |
| Level 2 without a field in the data, e.g. "always twice as many" | The GDD gives the factory's numbers, but other buildings might work differently one day. Two numbers in the data are clear, and a designer can change them without a programmer. |
| **A queue per factory, inputs taken at start, strict order, waiting for storage space, paused without power (chosen)** | Few rules, each can be explained in one sentence and checked by a test. |

## Where it lives

- `Assets/_Project/Scripts/Economy/`: `ProductionSystem`, `ProductionQueue`, `ProductionOrder`, `ProductionSlot`, `ProductionSlotStatus`, `ProductionQueueState`, `ProductionOrderState`, `ProductionSlotState`.
- `Assets/_Project/Scripts/Data/BuildingDefinition.cs`, `BuildingDefinitionCheck.cs`: the number of production slots at each level and its check.
- `Assets/_Project/Scripts/Building/`: `PlacedBuilding` (level and queue), `PlacedBuildingState`, `BuildingRegistry`.
- `Assets/_Project/Scripts/UI/FactoryPanelView.cs`, `FactoryPanelText.cs`; `Assets/_Project/UI/FactoryPanel.uxml`, `FactoryPanel.uss`: the factory panel.
- `Assets/_Project/Scripts/Game/BuildingPlacementController.cs`: the click on a factory; `GameBootstrap.cs`: creates the production system after the energy balance and the mining system.
- `Assets/_Project/Data/Buildings/Factory.asset`: the factory's number of production slots.
- `Main.unity`: the `Factory Panel` object (UI Document and `FactoryPanelView`), assigned to `Game Bootstrap`.
- `Assets/_Project/Tests/EditMode/Economy/ProductionQueueTests.cs`, `ProductionSystemTests.cs`, `ProductionTestColony.cs`; `Assets/_Project/Tests/EditMode/Building/BuildingRegistryProductionTests.cs`; `Assets/_Project/Tests/EditMode/Data/GameDatabaseBuildingRulesTests.cs`; `Assets/_Project/Tests/EditMode/UI/FactoryPanelTextTests.cs`: tests.

## How we know it works

Edit Mode tests (**Window > General > Test Runner > EditMode**), 112 for this document (1005 in the whole project). The tests move time with `Simulation.Step`. The Steel recipe in the tests takes 2 Iron and makes 1 Steel in 100 ticks.

- `ProductionQueueTests` (37): adding an order takes nothing; an order for 0 or −1 items, without a recipe or with a recipe lasting 0 or "not a number" throws; the first tick takes the inputs of one item; the tick before the end has no steel yet, and on the hundredth tick the steel is in storage and the slot is free; an order of 3 gives one steel every 100 ticks; two slots make two items at once; orders are made in the order added; a recipe shorter than a tick takes 1 tick, and 0.26 s takes 3 ticks; missing inputs take nothing and set "waiting for materials"; a later order does not jump ahead of the first; resources added later let the item start; an empty queue is not waiting for materials; full storage holds the finished item back with nothing lost, and when space frees up the item goes into storage and the next one starts on the same tick; cancelling removes the items not started, and the started one finishes; cancelling another queue's order or no order throws; capture and restore give the same queue; a state with a different number of slots, an order without a recipe or with fewer than one item, impossible ticks, or ticks in an idle slot is rejected; a restored finished item keeps waiting for space; an order cancelled after one of its items started disappears from the list while that item is still finished; a missing saved state, or one without orders or without slots, is an error.
- `ProductionSystemTests` (20): wrong constructor arguments; a queue with 1 and 2 slots, and one with 0 slots throws; a queue created but not added does not run; adding twice and removing one not added throws; a removed queue stops; with power production is not paused; without power progress stands still but is kept, and nothing starts; after power returns the item carries on from the same tick; with two factories the one added first gets the resources; adding or removing without a queue and an infinite tick length are errors.
- `BuildingRegistryProductionTests` (19) and `BuildingRegistryTests` (1): a placed factory has level 1 and an empty queue with one slot, other buildings have no queue; a placed factory's queue runs, and stops when the factory is removed; a saved factory holds its level and queue, another building holds no queue; a restored factory carries on with its item, and the old queue no longer runs; a factory at level 2 has two slots; level 0 and 3, level 2 for a building without upgrades, a factory without a queue, a queue on a building that makes nothing, and a queue with the wrong number of slots are rejected with nothing changed; `PlacedBuilding` itself rejects a missing queue, a wrong number of slots, a queue on an ordinary building and too high a level; a registry without a production system throws.
- `GameDatabaseBuildingRulesTests` (13 for this document): 1 and 2 slots with max level 2, and 1 slot with max level 1 are valid; a negative number of slots, level 2 slots on a building without upgrades, fewer slots at level 2 than at level 1, and slots only at level 2 each give one problem; `GetProductionSlots` returns the number for the level and throws for level 0 and 3; `HasProductionQueue` follows the number of slots at level 1.
- `FactoryPanelTextTests` (22): the title, a recipe with one and with several inputs, a fractional duration, the slot states, the percent rounded down, an order, the order of the warnings; an unknown slot status and a missing name are errors.

Manual check:

1. Open `Main.unity` and press Play. Place a Factory (key 3). After half a second "No power" appears on the HUD: the factory uses 2 energy units per second, and stored energy is empty.
2. Left-click the base of the factory. The panel "Factory · level 1" opens on the right, with the recipe "Steel: 2 Iron → 1 Steel · 10 s" and a red "No power: production paused".
3. Click "+" twice (count 3) and "Add order". The queue shows "Steel × 3", the slot shows "Idle", and Iron on the HUD does not change.
4. Place two Wind Turbines (key 6). "No power" disappears, Iron drops by 2 at once, and the slot line shows a rising percent. After 10 seconds Steel rises by 1, the queue shows "Steel × 1", and Iron drops by 2 again.
5. Click "Cancel" next to the order. The queue shows "No orders", and the item in the slot finishes, so Steel rises by 1 once more.
6. Remove the factory with a right click: the panel closes.
7. Stop the game, set Production Slots At Level Two to 0 in `Assets/_Project/Data/Buildings/Factory.asset` and press Play: the Console shows "Building 'Factory': it has 0 production slot(s) at level 2, fewer than the 1 at level 1.", and the game does not start. Set it back to 2.
8. Read the test `Tick_SpaceFreesUp_DeliversAndStartsTheNextItemOnTheSameTick` in `ProductionQueueTests.cs`: it shows waiting for storage space step by step.

## Likely questions

**When does the factory take the resources?** When an item starts, not when the player adds the order. An order of 10 items takes the inputs of one item at a time.

**What happens when steel storage is full?** The finished item waits in its slot until all its outputs fit. Nothing is lost, and the panel shows "storage full". The factory's other slots keep working.

**What if there is not enough iron?** The slot stays free, nothing is taken, and the panel shows "Waiting for materials". When iron arrives, the item starts on the next tick.

**Why does a later order not jump ahead of the first one when that is short of resources?** So that the queue is predictable: the factory makes things in the order the player asked for them. The player can cancel the first order if they want something else.

**What does level 2 do?** It gives a second production slot, so the factory makes two items at once. A single item does not get faster (GDD, section 9). Upgrading does not exist yet; the tests check level 2 by loading a state.

**Why does no power stop all production, not just one factory?** Because power is shared by the whole colony (see 09). The items' progress is not lost; it waits.

**Does cancelling give resources back?** It does not need to: only items not started yet are cancelled, and those took nothing. An item being made is finished.

**How long does an item take, and why in ticks?** As long as the recipe says, turned into ticks: 10 s is 100 ticks. Whole ticks are exact, while fractional seconds do not always add up to a round number (see 09).

**How does a factory know what it can make?** Every factory can make every recipe in the game database (see 06). When the laboratory starts unlocking recipes (Phase 3), this list will get shorter.

**Is production in the saved game?** Yes: each factory's queue, with the progress of every slot, is saved with the factory (see 05). In the save file the recipes are written as ids, and an idle slot has an empty id (see 12).

**Why does the factory's crew change nothing?** Because colonists are only a number for now (see 11) and cannot be assigned to buildings yet. Once assigning exists, production will also check that the factory has its crew.
