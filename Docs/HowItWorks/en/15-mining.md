# 15 · Mining

**In one sentence:** every mining drill standing on a deposit counts an extraction cycle, and when the cycle ends it adds that deposit's amount of resource to global storage, as long as the whole amount fits and the colony has power.

**Status:** prototype. Mining works in the main scene: a drill placed on an iron deposit adds 1 Iron every 5 seconds of game time. Deposits do not run out. The drill's crew is not checked yet, because colonists cannot be assigned to buildings. Nothing new is on screen: the player sees mining by the rising Iron number on the HUD. There is one placeholder deposit: the iron deposit.

## Why we need it

The economy loop in the GDD (section 9) starts with drills: drills extract resources, the resources go to storage, and the factory turns them into materials. Until now a drill could be placed on a deposit (see 05), but it did nothing. So Iron could only go down: the player spent the starting stock on buildings and steel and got no new Iron.

We need a rule that:

- adds the resource of the deposit under a drill to storage, at the rate written in the data;
- knows what to do when storage is full;
- stops when the colony has no power (see 09);
- remembers its progress after saving and loading (see 12).

## How it works

1. **What a drill is.** A drill is any building whose data names a required deposit (`RequiredDeposit`, see 06). The code never checks the building's name. When a drill for an ice deposit is added one day, a new data file is enough.
2. **The rate is in the deposit's data.** A deposit kind (`DepositDefinition`) has two numbers: how many units of the resource one cycle gives, and how many seconds of game time a cycle lasts. The iron deposit gives 1 Iron every 5 seconds. So the rate depends on what the drill stands on, not on the drill itself.
3. **One extraction cycle per drill.** When the player places a drill, the building registry (see 05) creates an extraction cycle (`MiningCycle`) for it and hands it to the mining system (`MiningSystem`), which runs it every tick. A cycle is a counter: how many ticks have passed and how many are needed. When the drill goes, its cycle stops running.
4. **Time in ticks.** The seconds from the data are turned into ticks, like a recipe's duration in the factory (see 10): 5 s with 0.1 s ticks is 50 ticks. The time is rounded to the nearest tick, and a very short cycle takes at least 1 tick. The rounding is the same code as for recipes (`TickDuration`).
5. **One tick of a cycle.** Every tick with power, each cycle in turn:
   1. if it is not finished, moves on by one tick;
   2. if it is finished and the **whole** amount fits in storage, the amount goes into storage and the counter starts from zero. The cycle then reads the number of ticks needed from the deposit's data again.
   
   Example: a drill placed between ticks adds Iron on ticks 50, 100 and 150. The delivery and the start of the next cycle fall on the same tick, so no tick is lost and the rate is exactly 1 Iron per 5 seconds.
6. **Full storage.** When the amount does not fit, the cycle waits finished and nothing is lost. The drill does not extract "ahead" meanwhile: after a long wait it delivers one amount, not several. When space frees up in storage, the amount goes in on the next tick and a new cycle starts. The amount goes in whole or not at all: if the deposit gives 3 units and there is room for 2, the drill waits. This is the same rule as in the factory (see 10) and the answer to the question "what does a drill do with overflow" (decided 22 December 2026).
7. **No power.** Every tick the mining system asks the energy balance (see 09) whether the colony has power. If not, no cycle moves and nothing goes into storage. Progress is not lost; when power returns, the cycle carries on from the same tick. A drill uses 1 unit of energy per second.
8. **Order within a tick.** `GameBootstrap` adds the systems to the simulation in this order: energy balance, mining, production. So the tick in which energy runs out stops the drills at once, and Iron extracted in a tick can be used by a factory in that same tick.
9. **Several drills.** Each drill has its own cycle, so two drills give twice as much. Cycles run in the order the drills were placed. When storage has room for only one amount, the drill placed first delivers it.
10. **Removing a drill.** The drill goes together with its cycle. The progress of an unfinished cycle is lost, following the rule "nothing comes back on removal" (see 05).
11. **Save state.** A cycle is saved together with its drill (see 05 and 12): ticks done and ticks needed. After loading, the next Iron arrives after the same time that was left when saving. The ticks needed are saved, so a cycle started before the number in the data changed finishes as it started, and the next one follows the new data. `Restore` rejects a state that makes no sense (fewer than 1 tick needed, ticks done negative or greater than the ticks needed) and changes nothing then. The building registry also rejects a drill without a saved cycle and an ordinary building with one. The mining system itself has no save state of its own.

### Placeholder values

- Iron deposit: 1 Iron per cycle, a cycle lasts 5 s (`IronDeposit.asset`, field group "Extraction"). One drill feeds exactly one production slot making Steel (the recipe takes 2 Iron per 10 s, see 10).
- Mining drill: 1 unit of energy per second (`MiningDrill.asset`, field group "Crew and energy"). One solar panel (5 units per second by day) is enough for five drills.

### Key classes

| Class | Job |
| --- | --- |
| `MiningSystem` (in `Colony.Economy`) | A simulation system (`ISimulationSystem`): `CreateCycle`, `AddCycle`, `RemoveCycle`, `Tick`, `IsPaused`. Runs the cycles of standing drills while the colony has power. `CreateCycle` rejects a deposit with no resource, with a resource that storage does not hold, and with wrong numbers. |
| `MiningCycle` | One drill's cycle: `Deposit`, `TicksDone`, `TicksNeeded`, `CaptureState`, `Restore`. The rules of points 5 and 6 are here. |
| `MiningCycleState` | A cycle's save state: ticks done and ticks needed. |
| `DepositDefinition` (in `Colony.Data`) | `AmountPerCycle`, `CycleSeconds` (see 06). |
| `GameDatabase` | Before the game starts, checks that the amount is at least 1 and the cycle time is a number above 0. |
| `PlacedBuilding`, `BuildingRegistry` (in `Colony.Building`) | A placed drill has an extraction cycle; the registry creates it, starts it, stops it, saves it and restores it (see 05). |
| `SavedMiningCycle`, `SavedBuilding` (in `Colony.Persistence`) | The cycle in the save file (see 12). |
| `GameBootstrap` (in `Colony.Game`) | Creates the mining system and adds it to the simulation after the energy balance and before production. |

## Why this approach

| Option | Why not (or why) |
| --- | --- |
| The rate written in the drill's data | Every deposit would give the same, while the GDD says the resource depends on the deposit. Ice and iron could not have different rates without a second building. A faster level 2 drill can be added later, e.g. as a multiplier in the building data. |
| Full storage: the overflow is lost | Energy does this (see 09), but the player would lose Iron without seeing it. The team chose waiting, as in the factory: nothing is lost. |
| Full storage: add what fits and keep the rest | The drill would have to remember the rest of the amount, which is extra state in the save. "The whole amount or nothing" is one rule, the same as for the factory's outputs. |
| Continuous mining, a fraction per tick, like energy | Storage holds whole numbers. We would have to count "pieces of Iron", as we count energy pieces (see 09). A cycle in whole ticks is exact, easy to check with a test and works like an item in the factory. |
| Deposits that run out | The GDD does not describe it. Every deposit on the map would need a stock in the data, state in the save and a way to show it on the map. The team decided that deposits are endless for now (22 December 2026); it can be added as its own task. |
| Use the factory's production queue with a recipe that has no inputs | The queue has orders, item counts and a panel that a drill does not need, and a recipe with no inputs breaks the recipe data check. A separate, small cycle is simpler to explain. |
| A drill works without power | The player could never get stuck, but energy would stop mattering for mining (GDD, section 10: energy runs the infrastructure). The team chose a pause without power, as in the factory. |
| The cycle in the building (`Colony.Building`) | Mining is economy, and the building module should only place and remove. The cycle is in `Colony.Economy`, and the building registry only creates it and hands it over, like the production queue. |
| **Rate in the deposit's data, a cycle in ticks, the whole amount or waiting, a pause without power (chosen)** | Few rules, each can be explained in one sentence and checked with a test; a drill behaves like a factory, so the player and the team learn one rule. |

### Known limits

- A drill that waits for room in storage still uses 1 unit of energy per second, as an idle factory uses its 2. The energy balance counts standing buildings, not whether they are working (see 09).
- An amount larger than the resource's whole capacity would never fit and the drill would wait forever. The data check does not catch this; the same holds for recipe outputs today. With the current numbers (amount 1, capacity 500) there is no risk.
- When the colony has no power and there is not enough Iron for a solar panel or a turbine, the drills stand still and the player has no source of Iron. This is a deliberate decision; the starting stock (100 Iron) covers a panel (10) and a drill (15).

## Where it lives

- `Assets/_Project/Scripts/Economy/`: `MiningSystem`, `MiningCycle`, `MiningCycleState`.
- `Assets/_Project/Scripts/Data/DepositDefinition.cs`, `GameDatabase.cs`: the extraction rate and its check.
- `Assets/_Project/Scripts/Building/`: `PlacedBuilding` (the extraction cycle), `PlacedBuildingState`, `BuildingRegistry`.
- `Assets/_Project/Scripts/Persistence/`: `SavedMiningCycle`, `SavedBuilding`, `SaveFileConverter`, `SaveFile` (format version 3).
- `Assets/_Project/Scripts/Game/GameBootstrap.cs`: creates the mining system.
- `Assets/_Project/Data/Deposits/IronDeposit.asset`: the amount and the cycle time; `Assets/_Project/Data/Buildings/MiningDrill.asset`: the energy use.
- `Assets/_Project/Tests/EditMode/Economy/MiningSystemTests.cs`, `MiningTestColony.cs`; `Assets/_Project/Tests/EditMode/Building/BuildingRegistryMiningTests.cs`; `Assets/_Project/Tests/EditMode/Data/GameDatabaseDepositTests.cs`; the save tests in `Assets/_Project/Tests/EditMode/Persistence/`.

## How we know it works

Edit Mode tests (**Window > General > Test Runner > EditMode**), 62 for this document (1005 in the whole project). The tests move time with `Simulation.Step`. The deposit in the tests gives 1 Iron per 50 ticks, and Iron storage has a capacity of 10.

- `MiningSystemTests` (46): wrong constructor arguments; a new cycle starts at zero with the deposit's number of ticks; no deposit, a deposit with no resource, a resource outside storage, an amount of 0 or −1 and a cycle time that is negative, "not a number" or infinite throw; a cycle shorter than a tick takes 1 tick; a cycle created but not added does not run; adding no cycle, adding twice and removing one that was not added throw; a removed cycle stops mining; before the cycle ends storage does not change, and on the last tick it grows by the amount; three cycles give three amounts without a lost tick; a deposit that gives several units adds them together; two drills both deliver; full storage holds the finished cycle; when room appears, the amount arrives on the next tick; after a long wait only one amount arrives; an amount larger than the free space is not added at all; with room for one amount the drill added first delivers; with power mining is not paused; without power progress stands still but is not lost, and carries on when power returns; a save in mid-cycle holds the ticks; a restored cycle delivers after the ticks left, and one that waited for room on the next tick; a cycle saved with another length finishes as saved and the next one follows the deposit; a missing state and impossible ticks (51 of 50, 0 of 0, 0 of −5) are rejected with nothing changed; a cycle time between two ticks is rounded to the nearest one; removing without a cycle and an infinite tick length are errors.
- `BuildingRegistryMiningTests` (15) and `BuildingRegistryTests` (1): a placed drill has an extraction cycle at its start, and a building on no deposit has none; a drill extracts through `Simulation.Step`; a drill the colony could not afford starts nothing; a removed drill stops mining; a drill's save holds its progress, and another building's save holds no cycle; a restored drill carries on from the saved tick, and the cycle of a replaced drill no longer runs; a drill without a saved cycle, an ordinary building with a cycle and impossible progress are rejected and the colony does not change; `PlacedBuilding` itself rejects a drill without a cycle, with a cycle for another deposit, and an ordinary building with a cycle; a registry without a mining system throws.
- The check of the deposit's numbers is described in document 06 (`GameDatabaseDepositTests`), and saving the progress in document 12 (`SaveFileConverterTests`, `SaveFileJsonTests`, `ColonySaverTests`).

Manual check:

1. Open `Main.unity` and press Play. Press 4 and place a drill on a brown block (an iron deposit, see 05). Iron drops by 15. After about a second the HUD shows "use 1/s" and a red "No power", and Iron stands still: a drill without power does not extract.
2. By day, press 5 and place a solar panel. "No power" disappears and Iron grows by 1 every 5 seconds. Place a second drill on another spot of the same block: Iron grows by 2 every 5 seconds.
3. Press F5, wait until Iron has grown by 2, and press F9. Iron returns to the number from the moment of saving and keeps growing in the same rhythm.
4. Stop the game. In `Assets/_Project/Data/Deposits/IronDeposit.asset` set Amount Per Cycle to 100 and press Play. Place a solar panel and a drill: Iron grows by 100 every 5 seconds up to 475 and stops, because the next hundred does not fit in the capacity of 500. Place a silo (key 1): the capacity grows to 700 and the waiting amount arrives at once.
5. Stop the game, set Cycle Seconds to 0 and press Play: the Console shows "Deposit 'IronDeposit': a cycle lasts 0 seconds; it must be a number above 0." and the game does not start. Put back 1 and 5.
6. Read the test `Tick_AfterALongWait_DeliversOnlyOneAmount` in `MiningSystemTests.cs`: it shows waiting for room in storage step by step.

## Likely questions

**How does a drill know what it extracts and how fast?** From the data of the deposit its building type requires: the deposit kind says which resource it is, how many units a cycle gives and how many seconds it lasts. A drill on an iron deposit gives 1 Iron every 5 seconds.

**What happens when Iron storage is full?** The drill finishes its cycle and waits with the finished amount. Nothing is lost and nothing piles up ahead. When room for the whole amount frees up, it goes into storage on the next tick.

**Does a drill need energy?** Yes, 1 unit per second. When the colony has no power, all drills stand still, like factories, but keep their progress.

**Can a deposit run out?** Not for now. This is the team's decision of 22 December 2026: the GDD does not describe it, and running out would need a stock for every deposit, saving that state and showing it on the map.

**Why does mining count cycles instead of adding a little every tick?** Because storage holds whole numbers. One Iron per 50 ticks is 0.02 Iron per tick; we would have to remember fractions. A cycle in whole ticks is exact and works like an item in the factory.

**What does a second drill on the same deposit give?** As much again. Each drill has its own cycle, and a deposit does not split its rate between drills.

**Which drill delivers first when room is short?** The one placed first, because cycles run in the order the drills were placed.

**Is mining progress in the save?** Yes: each drill's ticks done and ticks needed are saved with it. That is why the save file has format version 3; older files do not have these numbers and the game refuses them (see 12).

**What happens when a designer changes the cycle time?** New cycles follow the new number at once. A cycle started earlier and loaded from a save finishes after the old number of ticks, and the next one takes the new number.

**Why does the drill's crew change nothing?** Because colonists are only a number for now (see 11) and cannot be assigned to buildings. The number 1 stays in the drill's data for the later task.

**Why does a waiting drill still use energy?** Because the energy balance adds up the use of standing buildings and does not ask whether they are working (see 09). It is the same with a factory that has no orders.
