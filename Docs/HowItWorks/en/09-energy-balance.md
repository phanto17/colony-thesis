# 09 · Energy balance

**In one sentence:** every tick the standing buildings produce and use energy; the surplus goes into storage, a deficit is taken from it, and when storage is empty the whole colony loses power until energy has built up again.

**Status:** prototype. The balance runs in the main scene from the first tick. Solar panels produce only during the day, wind turbines follow a constant wind strength from the data (weather will change it in Phase 2). Without power, factory production (see 10) and mining in drills (see 15) stop; the dome will use it later.

## Why we need it

In our game energy is a resource like iron or water: it sits in global storage (GDD, section 7). It differs in that it changes all the time, not only when the player builds something. Buildings use it constantly, solar panels produce it only during the day (GDD, section 10), and turbines only when there is wind. So the player has to build up a reserve for the night and for calm weather. This is one of the game's main challenges (GDD, section 2: "managing energy").

We need one place that, every tick:

- works out how much energy the colony produced and how much it used;
- puts the surplus into storage or takes the deficit from it;
- knows when energy ran out, so other systems can stop working.

## How it works

1. **Totals from the buildings.** The energy balance (`PowerSystem`) keeps four numbers: the total use of all standing buildings, and the total production separately for each energy source (steady, sun, wind). When a building is placed, the building registry (see 05) adds its numbers to these totals, and when it goes, takes them off. The same happens when a save is loaded, so the totals always match the buildings on the map. This is the same rule as the silo's capacity bonus (see 07).
2. **Energy source in the building data.** Every building type has an `EnergySource` field (see 06): `Steady` (full output at all times), `Solar` (full output between sunrise and sunset, nothing at night) or `Wind` (output multiplied by the wind strength). The code never checks whether a building "is a panel"; only this field counts.
3. **Day and night.** Every tick the balance turns the day progress from the calendar (see 03) into an hour: progress × 24. Panels produce when the hour is at least the sunrise hour and less than the sunset hour. With the placeholder values (6 and 18) a panel produces from 06:00 to 17:59 and stops at 18:00. This is the same hour the player sees on the HUD (see 08). The balance reads the hour from the calendar every time it needs it and never remembers it, so the production the HUD shows is right at once after a load (see 12).
4. **Wind.** The wind strength is a percentage from 0 to 100 in the data (placeholder 50). A turbine that gives 3 units per second at full wind gives 1.5 at 50%. Until weather exists, the wind strength does not change.
5. **Energy pieces.** Storage counts energy in whole units (see 07), while buildings have an output in units per second. A tick lasts 0.1 s, and wind gives fractions. So the balance splits one unit of energy into 1000 pieces: 100 (because the wind strength is a percentage) times 10 ticks per second. Then one tick of any building at any wind strength is always a whole number of pieces. Example: a turbine of 3 units per second at 50% wind gives 3 × 50 = 150 pieces in one tick. After 7 ticks it has gathered 1050 pieces, so one whole unit goes into storage and 50 pieces wait for the next tick. All of these are whole numbers, so nothing is lost to rounding.
6. **One tick of the balance.** Every tick the balance:
   1. checks whether a colony without power can get it back (point 8);
   2. adds this tick's production to the waiting pieces and subtracts the use (only while the colony has power);
   3. moves whole units: puts the surplus into storage and takes the deficit from it. A remainder smaller than one unit waits for the next tick.
7. **Full storage and no energy.** A surplus that does not fit in storage is lost (task T05: "surplus capped by capacity"). When storage does not hold the whole unit needed, the balance takes nothing, forgives the debt and sets the state "no power" for the whole colony. From then on no building draws energy, and production (if any) fills storage.
8. **Power coming back.** A colony without power gets it back at the start of a tick when one of two conditions holds: storage holds at least the **restart amount** (placeholder 50 units), or production alone covers use (for example, the player placed a turbine). Without the restart amount the colony would switch on and off every few ticks: the first unit gathered would be used at once and power would be gone again.
9. **Change message.** Every change of the power state sends a `PowerStateChanged` message on the event bus (see 03) (whether the colony has power now). The HUD then shows or hides a red "No power" line (see 08). The mining system (see 15) and the production system (see 10) ask `IsPowered` every tick. They are added to the simulation after the energy balance, so they see the power state of the same tick. Future systems can listen to the message or ask the same way.
10. **A colony with no consumers.** When nothing uses energy, production always covers use (0), so the colony has power.
11. **Save state.** `CaptureState()` returns two things: whether the colony has power, and the waiting pieces (less than one unit either way). `Restore(state)` puts them back and rejects a remainder of one unit or more as an error. The totals of use and production are not saved, because they follow from the buildings, which are in the save (see 05). The energy itself is saved with storage (see 07).

### Energy settings

All numbers of the balance that do not belong to one building are in the file `Assets/_Project/Data/EnergySettings.asset` (**Create > Colony > Energy Settings**):

- **Energy Resource:** which resource is energy (must have the category `Energy`, see 06);
- **Sunrise Hour** and **Sunset Hour:** the hour of sunrise and sunset (6 and 18);
- **Wind Strength Percent:** the wind strength in percent (50);
- **Restart Energy Amount:** the restart amount in whole units (50).

`EnergySettings.Validate()` works like the game database check (see 06) and returns a list of problems, one sentence each: no energy resource, a resource missing from the database or of another category, sunrise not before sunset or outside 0 to 24, wind outside 0 to 100%, a restart amount below 1 or above the energy capacity of storage (then stored energy could never bring power back). `GameBootstrap` checks these settings with the rest of the data and does not start the game if there are problems.

### Placeholder values

- Solar Panel (`solar-panel`, key 5): 2 × 2 cells, 10 Iron, 5 energy units per second during the day.
- Wind Turbine (`wind-turbine`, key 6): 1 × 1 cell, 15 Iron and 5 Steel, 3 units per second at full wind, so 1.5 at the current 50%.
- Use: Residential Building 1, Mining Drill 1, Factory 2 units per second (see 06).
- Energy capacity of storage: 1000, starting stock: 0 (see 07).

All of these numbers are in data files and can be changed in the Inspector without a programmer.

### Key classes

| Class | Job |
| --- | --- |
| `PowerSystem` (in `Colony.Economy`) | The energy balance, a simulation system (`ISimulationSystem`): `AddBuilding`, `RemoveBuilding`, `Tick`, `IsPowered`, `UsePerSecond`, `ProductionPerSecond`, `CaptureState`, `Restore`. A plain C# class. |
| `PowerStateChanged` | Event bus message: the colony has lost or regained power. |
| `PowerSystemState` | The balance's save state: whether there is power, and the waiting pieces. |
| `EnergySettings` (in `Colony.Data`) | Data file: energy resource, sunrise and sunset, wind strength, restart amount, and `Validate()`. |
| `EnergySource` (in `Colony.Data`) | A building's three energy sources: `Steady`, `Solar`, `Wind`. |
| `GlobalStorage.Remove` | Takes an amount of one resource from storage, for example the energy used in a tick (see 07). |
| `BuildingRegistry` (in `Colony.Building`) | Adds a building to the balance's totals when it is placed and takes it off when it goes (see 05). |
| `GameBootstrap` | Checks the energy settings, creates the balance and adds it to the simulation as the first system. |

## Why this approach

| Option | Why not (or why) |
| --- | --- |
| A power ratio (every building gets, say, 60% of the energy it needs and works 60% slower) | Smooth, but harder to explain to the player, and every future system would have to work with fractions. The team chose the simpler "on or off" (3 December 2026). |
| A priority order (first the dome, then factories, until energy runs out) | The most realistic, but every building would need a priority in its data, and the GDD says nothing about it. It can be added later. |
| Power returns as soon as storage holds 1 unit | The colony would flicker: switch on, use that unit in a fraction of a second, and switch off. The restart amount stops the flicker. |
| Floating-point numbers instead of pieces | 0.1 cannot be stored exactly in a floating-point number; after 10 ticks the sum might be 0.9999 and the unit would not reach storage. Pieces are whole numbers, so the result is always exact and a test can check a precise number. |
| Rounding each tick's production to whole units | A building of 3 per second gives 0.3 per tick; rounded, it would give 0 and never produce anything. |
| The sun as a curve (strongest at noon) | Nicer, but one more formula to explain. The GDD only says panels work "during the day". The team chose "on or off" by hours in the data. |
| A `WindState` class driven by weather | There is no weather yet. For now a constant wind strength in the data is enough; weather (Phase 2) will replace the constant. |
| The balance listens to the building registry's events itself | The energy module (`Colony.Economy`) may not know the building module (`Colony.Building`), because buildings depend on the economy (see 02). So the registry calls the balance, as with the silo bonus. |
| Totals of use and production in the save | The same information would be in the save twice and could disagree with the buildings. We work them out from the buildings. |
| **A balance every tick in pieces, one power state for the whole colony with a restart amount (chosen)** | Simple rules, exact whole numbers, easy to test and to explain. |

## Where it lives

- `Assets/_Project/Scripts/Economy/`: `PowerSystem`, `PowerStateChanged`, `PowerSystemState`, `GlobalStorage` (the `Remove` method).
- `Assets/_Project/Scripts/Data/`: `EnergySettings`, `EnergySource`, `BuildingDefinition` (the `EnergySource` field).
- `Assets/_Project/Scripts/Building/BuildingRegistry.cs`: passes buildings to the balance.
- `Assets/_Project/Scripts/UI/HudView.cs`, `HudText.cs`: the energy line on the HUD (see 08).
- `Assets/_Project/Scripts/Game/GameBootstrap.cs`: creates the balance and adds it to the simulation.
- `Assets/_Project/Data/EnergySettings.asset`: the energy settings, assigned to `Game Bootstrap` in `Main.unity`.
- `Assets/_Project/Data/Buildings/SolarPanel.asset`, `WindTurbine.asset`: the buildings that produce energy.
- `Assets/_Project/Tests/EditMode/Economy/PowerSystemTests.cs`, `Assets/_Project/Tests/EditMode/Data/EnergySettingsTests.cs`, `Assets/_Project/Tests/EditMode/Building/BuildingRegistryTests.cs`, `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: tests.

## How we know it works

Edit Mode tests (**Window > General > Test Runner > EditMode**), 84 for this document (1005 in the whole project). The balance tests move time with `Simulation.Step` on a 240 s day, so sunrise is tick 600 and sunset tick 1800.

- `PowerSystemTests` (55): a steady surplus for one second stores exactly the output in units; half a unit does not reach storage yet; the surplus stops at capacity; use for half a second takes nothing yet, and for one second takes one unit; equal production and use leave storage unchanged; a panel gives nothing at night, nothing just before sunrise, full output at sunrise and just before sunset, nothing at sunset, and 10 units over one second of daylight; a turbine at 50% wind has an output of 1.5 and gives 3 units in two seconds, and nothing without wind; a night with no wind drains storage, and the colony has power while the reserve lasts; a deficit with no reserve switches power off; without power nothing is drawn and production fills storage; below the restart amount power does not return, at it it does, and when production covers use it returns at once; a colony with no buildings has power; losing and regaining power each send one message; the totals grow when a building is added and shrink when it is removed, and removing a building that was not added throws; splitting a unit into pieces at 10 and 4 ticks per second; wrong constructor arguments and a tick length at which one second is not a whole number of ticks throw; saving and loading keep the remaining pieces; loading an unpowered state sends a message, and a remainder of one unit or more is rejected and changes nothing; after the time is restored to daylight or to night the shown production follows at once, before the next tick; a building with an unknown energy source and a missing calendar are errors.
- `EnergySettingsTests` (23): valid settings give no problems; no resource, a resource missing from the database and a resource of another category; sunrise and sunset in the wrong order, equal, outside the day or not a number; wind of 0 and 100% is valid, −1 and 101% is not; a restart amount of 1 and equal to capacity is valid, 0, negative and above capacity is not; every number wrong at once gives three problems; a missing argument throws.
- `BuildingRegistryTests` (5 for this document): placing a building adds its use and production to the balance, a refused placement does not; removing takes them off; loading a save counts only the loaded buildings, also in a new registry with a new balance.
- `ProjectSetupTests.EnergySettingsAsset_ProjectData_IsValidForTheGameDatabaseAndStorage`: the real `EnergySettings.asset` exists and fits the game database and the storage settings.

Manual check:

1. Open `Main.unity` and press Play. The Console is empty. Under the resources on the HUD is the line "Power +0.0/s · use 0/s", and there is no "No power" line.
2. Place a Residential Building (key 2). The line changes to "Power +0.0/s · use 1/s". Storage holds no energy, so after about a second, when the building needs its first whole unit, the red line "No power" appears.
3. Place a Wind Turbine (key 6). The line shows "Power +1.5/s · use 1/s", and "No power" disappears at once, because production covers use. Stored energy grows by about half a unit per second.
4. Place a Solar Panel (key 5) before 06:00 on the HUD clock: production does not change. At 06:00 it rises by 5, and at 18:00 it drops back.
5. Select `Assets/_Project/Data/EnergySettings.asset` and set Restart Energy Amount to 2000. Press Play: the Console shows the error "more than the energy capacity of 1000", and the game does not start. Set it back to 50.
6. Read the test `Tick_TurbineAtHalfWindForTwoSeconds_StoresThreeUnits` in `PowerSystemTests.cs`: it shows the pieces with real numbers.

## Likely questions

**What does "no power" mean?** That storage had no energy for the buildings' use. Then the whole colony is without power at once: no building draws energy, and production builds up in storage. Factories then stand still: they start nothing, make no progress and hand over no products, but keep their progress (see 10). Drills stand still too and keep their progress as well (see 15). The dome will check `IsPowered` too.

**Why the whole colony at once, and not building by building?** It is the simplest rule to explain and to check. The team considered a power ratio and a priority order (table above) and chose it deliberately (3 December 2026).

**What is the restart amount for?** So the colony does not flicker. Without it, the first unit gathered would be used at once and power would be gone again. With it, the colony waits until a longer-lasting reserve has built up.

**What are energy pieces, and why 1000?** Smaller parts of one unit, so an output per second can be split into ticks without fractions. 1000 = 100 (wind percent) × 10 (ticks per second). The player never sees them; storage always holds whole units.

**Is energy lost to rounding?** No. A remainder smaller than one unit is not thrown away; it waits for the next tick and even goes into the save. The only places where energy disappears on purpose are the surplus when storage is full and the debt forgiven when power is lost.

**Why does a panel work from 06:00 to 18:00?** Those are placeholder values in `EnergySettings.asset`. The designers can change them in the Inspector. The hours come from the same day progress the HUD clock shows, so what the player sees matches the rule.

**How do turbines know whether there is wind?** For now from one constant number in the data (50%). When weather exists (Phase 2), it will change the wind strength during the game.

**Why is the balance a ticked system and storage is not?** Because energy changes every moment, even when the player does nothing. Storage does nothing over time by itself; other systems change it, and the energy balance is one of them.

**What happens to energy when a game is loaded?** The amount of energy comes back with storage (see 07), the power state and the remaining pieces with the balance, and the totals of use and production with the buildings (see 05). That is why buildings are restored before power when loading (see 12).

**Where does a designer change a panel's output or a factory's use?** In that building's file in `Assets/_Project/Data/Buildings/`, in the "Crew and energy" group of fields (see 06). The sun hours, the wind and the restart amount are in `EnergySettings.asset`.
