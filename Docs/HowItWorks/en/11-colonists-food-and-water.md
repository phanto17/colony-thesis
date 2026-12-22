# 11 · Colonists, food and water

**In one sentence:** at the start of every day the colonists eat and drink from global storage; the stock is enough for only part of them (the food budget), every colonist outside the budget dies that day, and when nobody is left the colony is lost.

**Status:** prototype. Colonists, daily upkeep, starvation and losing the colony work in the main scene, and the HUD shows the number of colonists. There are no residential buildings with room for colonists yet, no summoning of new colonists from the mothership and no assigning of colonists to buildings (crew); these are separate, later tasks. Nothing produces food or water yet, so the starting stock runs out in the end.

## Why we need it

Colonists are one of the colony's main resources (GDD, section 6). To survive they need food and water, and a lack of food and drink is the only way to lose the game (GDD, section 15). This rule gives the game constant pressure: the player has to look after the stock, not only build.

We need one place that:

- remembers how many colonists are alive;
- once a day takes their food and water from storage;
- decides who starves, and when the colony is lost;
- can be saved and loaded with the rest of the game.

## How it works

1. **The number of colonists.** The population system (`PopulationSystem`) remembers one number: how many colonists are alive. A new game starts with the number from the data (placeholder 10). Colonists are not separate characters; for now they are just a number.
2. **Once a day, not every tick.** Nothing happens to colonists between days, so the population system does not run every tick like the energy balance (see 09). Instead it listens to the calendar's "a new day has started" event (`GameCalendar.OnDayStarted`, see 03). The colonists first eat at the start of day 2 in the HUD (day 1 in code, because the code counts days from 0). On the first day they arrive fed.
3. **The food budget.** At the start of a day the system works out how many colonists the stock can feed: the food in storage divided by one colonist's share, with the remainder dropped. It does the same with water. The budget is the smallest of three numbers: the colonists alive, how many the food can feed, and how many the water can serve. So whichever there is less of decides. Example: 10 colonists, 6 food, 50 water, 1 each per colonist. Food is enough for 6, water for 50, so the budget is 6.
4. **Eating.** The colonists in the budget eat and drink their shares: budget × food share and budget × water share leave storage (`GlobalStorage.Remove`, see 07). In the example from step 3, 6 food and 6 water go. 0 food and 44 water are left. Colonists outside the budget take nothing.
5. **Starvation.** Every colonist outside the budget dies that same day. In the example 4 die and 6 are left. This is what the GDD says: "each day, colonists outside the food budget die" (confirmed by the team on 4 December 2026). The next day the calculation starts again, from 6 colonists.
6. **A share of 0.** When the food or water share in the data is 0, colonists do not need that resource and it does not limit the budget. This is useful in tests and when tuning the game.
7. **Losing the colony.** After eating, the system checks whether at most as many colonists are alive as the lost-at number in the data (placeholder 0, meaning "nobody is left"). If so, the colony is lost: `IsLost` becomes true, and from then on upkeep stops. Nothing is eaten and nobody else dies, even if food appears in storage again.
8. **Messages.** Every upkeep sends a `DailyUpkeepDone` message over the event bus (see 03): which day, how many colonists ate and how many died. When someone died, `ColonistCountChanged` with the new number goes too. When the colony is lost, one `ColonyLost` message goes.
9. **What the player sees.** The HUD (see 08) has a "Colonists 10" line below the energy line, updated on the `ColonistCountChanged` message. On the `ColonyLost` message a red "Colony lost" label appears. `GameBootstrap` receives the same message and pauses the simulation clock (see 03). Time stops, so the label stays over a frozen colony. The pause and speed buttons then turn grey and Space does nothing (see 08), so the player cannot switch the pause off; they can only load a save (F9).
10. **Save state.** `CaptureState()` returns the number of colonists and whether the colony is lost. `Restore(state)` puts them back and sends `ColonistCountChanged`, so the HUD shows the loaded number. It rejects a negative number of colonists as an error and then changes nothing. Loading does not run upkeep for days that have already passed (see 03). Both fields go into the save file (see 12).

### Example with the placeholder values

At the start there are 10 colonists, 50 food and 50 water, and each colonist eats 1 food and drinks 1 water a day.

| Day in the HUD | Before eating (food / water) | Ate | Died | After eating |
| --- | --- | --- | --- | --- |
| 1 | 50 / 50 | nobody (arrival) | 0 | 50 / 50, 10 colonists |
| 2 | 50 / 50 | 10 | 0 | 40 / 40, 10 colonists |
| 3–6 | 40 / 40 … 10 / 10 | 10 each day | 0 | … 0 / 0, 10 colonists |
| 7 | 0 / 0 | 0 | 10 | 0 colonists, **Colony lost** |

With a 48-minute day the stock lasts a little under 5 hours of play. Nothing produces food yet (the greenhouse comes later), so in the prototype this ending is certain. The numbers can be changed in the data.

### Population settings

All the colonist numbers are in the file `Assets/_Project/Data/PopulationSettings.asset` (**Create > Colony > Population Settings**):

- **Food Resource** and **Water Resource:** which resource is food and which is water (they must have the category `Food` and `Water`, see 06);
- **Starting Colonist Count:** the number of colonists at the start of a new game (10);
- **Food Per Colonist Per Day** and **Water Per Colonist Per Day:** one colonist's daily share, in whole units (1 and 1);
- **Lost At Colonist Count:** the colony is lost when this many colonists or fewer are left (0).

`PopulationSettings.Validate()` works like the game database check (see 06) and returns a list of problems, one sentence each: a missing food or water resource, a resource outside the database or with another category, a starting number below 1, a negative share, a negative lost-at number, and a lost-at number not smaller than the starting number (then the colony would be lost at once). `GameBootstrap` checks these settings with the rest of the data and does not start the game if there are errors.

### Key classes

| Class | Job |
| --- | --- |
| `PopulationSystem` (in `Colony.Population`) | The population system: `ColonistCount`, `IsLost`, daily upkeep on `OnDayStarted`, `CaptureState`, `Restore`. A plain C# class. |
| `DailyUpkeepDone` | Event bus message: the colonists have eaten; which day, how many ate, how many died. |
| `ColonistCountChanged` | Event bus message: the number of colonists has changed. |
| `ColonyLost` | Event bus message: the colony is lost. Sent once. |
| `PopulationState` | The population's save state: the number of colonists and whether the colony is lost. |
| `PopulationSettings` (in `Colony.Data`) | Data file: food, water, starting number, shares, lost-at number, and `Validate()`. |
| `GlobalStorage.Remove` | Takes an amount of one resource from storage (see 07). |
| `HudView`, `HudText` (in `Colony.UI`) | The "Colonists" line and the "Colony lost" label in the HUD (see 08). |
| `GameBootstrap` | Checks the population settings, creates the population system, hands it to the HUD and pauses the game when the colony is lost. |

## Why this approach

| Option | Why not (or why yes) |
| --- | --- |
| One colonist dies per day while food is short | Gentler and gives the player time, but the GDD says plainly that colonists outside the budget die. The team chose the literal reading of the GDD (4 December 2026). |
| A hungry colonist survives one day and dies only the next | Adds a "hungry" state that has to be remembered and saved. Too much for the prototype. |
| Eating a little every tick | More work every tick and a harder calculation for the player. The GDD talks about a daily budget, and the project rules say daily rules listen to `OnDayStarted`. |
| The population system as a ticked system (`ISimulationSystem`) | Every tick it would only check "is it a new day yet?". The calendar already knows and announces it with an event, so the population system simply listens. |
| When short, they eat what there is and nobody dies | Then a lack of food would have no effect, and it is the only way to lose the game (GDD, section 15). |
| The game ends at a threshold other than 0 | Possible without changing code: just change Lost At Colonist Count in the data. The team kept 0, meaning "nobody is left" (4 December 2026), because the threshold is not decided yet. |
| The game keeps running after the loss | The player would see "Colony lost" over a colony where time still passes and factories still work. The pause shows clearly that the game is over. |
| The population module pauses the game itself | A game rule should not control the clock; it is a decision about how the game runs, not about colonists. So `GameBootstrap`, which connects all the parts anyway, pauses it. |
| **Once a day, a budget from food and water, everyone outside it dies, loss at a number from the data (chosen)** | A simple rule that matches the GDD, easy to explain and to test, and the numbers can be tuned in the data. |

## Where it lives

- `Assets/_Project/Scripts/Population/`: `PopulationSystem`, `PopulationState`, `DailyUpkeepDone`, `ColonistCountChanged`, `ColonyLost`.
- `Assets/_Project/Scripts/Data/PopulationSettings.cs`: the population settings.
- `Assets/_Project/Scripts/UI/HudView.cs`, `HudText.cs`, `Assets/_Project/UI/Hud.uxml`, `Hud.uss`: the colonists line and the "Colony lost" label (see 08).
- `Assets/_Project/Scripts/Game/GameBootstrap.cs`: creates the population system and pauses the game when the colony is lost.
- `Assets/_Project/Data/PopulationSettings.asset`: the population settings, assigned to `Game Bootstrap` in `Main.unity`.
- `Assets/_Project/Tests/EditMode/Population/PopulationSystemTests.cs`, `Assets/_Project/Tests/EditMode/Data/PopulationSettingsTests.cs`, `Assets/_Project/Tests/EditMode/UI/HudTextTests.cs`, `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: tests.

## How we know it works

Edit Mode tests (**Window > General > Test Runner > EditMode**), 54 for this document (1005 in the whole project). The population tests move time with `Simulation.Step` with a 1 s day, which is 10 ticks, so the first upkeep is on tick 10.

- `PopulationSystemTests` (34): a new colony has the starting number and is not lost; storage without water at creation throws; nothing is taken on day 0; with enough stock everyone eats, the stock drops by 10 and only `DailyUpkeepDone` is sent, with no change of number; over three days upkeep runs three times; stock for exactly everyone is enough and ends at 0; food for 6 means 6 alive and 4 dead, and only the living drink; less water than food sets the budget by water; with a share of 2 a leftover of 1 food feeds nobody; a death sends the new number; a share of 0 with empty storage kills nobody; empty storage kills everyone and sends one `ColonyLost`; stock for 5 days loses the colony on day 6 (in code); after the loss nothing happens, even with new food; dropping to the lost-at number loses the colony, and staying above it does not; the save state holds the number and the loss; loading puts the state back and sends the number; a loaded loss stops upkeep; a negative number is rejected and changes nothing; a missing state throws; settings without a food resource, a number below its minimum (no starting colonists, a negative share, a negative lost-at number) and a missing calendar, storage, settings or event bus are errors at creation.
- `PopulationSettingsTests` (15): valid settings and shares of 0 give no problems; a missing resource list throws; missing food or water; food outside the database; water as food and food as water; a starting number of 0; a negative lost-at number; a lost-at number equal to the starting number is a problem, and one less is not; a negative food or water share; several errors at once give four problems.
- `HudTextTests` (4 for this document): "Colonists 10", "Colonists 1", "Colonists 0"; a negative number throws.
- `ProjectSetupTests.PopulationSettingsAsset_ProjectData_IsValidForTheGameDatabase`: the real `PopulationSettings.asset` file exists and fits the game database.

Checking by hand:

1. Open `Main.unity` and press Play. The Console is empty. Below the energy line in the HUD is a "Colonists 10" line, and there is no "Colony lost" label.
2. Leave Play. Select `Assets/_Project/Data/SimulationSettings.asset` and for a moment set Day Length Seconds to 10 (a day then lasts 10 seconds).
3. Press Play. Every 10 seconds, when the HUD shows a new day, food and water drop by 10: "Food 40 / 200", "Water 40 / 200" and so on. The number of colonists stays 10.
4. After about a minute, at the start of day 7, the stock is empty: the line changes to "Colonists 0", a red "Colony lost" label appears, and the clock in the HUD stops.
5. Leave Play and set Day Length Seconds back to 2880.
6. Select `Assets/_Project/Data/PopulationSettings.asset` and set Lost At Colonist Count to 10. Press Play: the Console shows the error "would be lost from the start", and the game does not start. Set it back to 0.
7. Read the test `Step_WithFoodForSix_SixLiveAndFourStarve` in `PopulationSystemTests.cs`: it shows the food budget with the numbers from step 3 of "How it works".

## Likely questions

**What is the food budget?** The number of colonists that what lies in storage at the start of the day can feed and serve water to. It is worked out separately for food and for water, and the smaller number is taken, because a colonist needs both.

**Why do all colonists outside the budget die at once, and not one by one?** That is what the GDD says (sections 6 and 15). The team considered gentler versions (table above) and on 4 December 2026 chose the literal reading of the GDD. The rule lives in one method, so it is easy to change if the designers decide otherwise.

**Why don't colonists eat on the first day?** The calendar only announces days that start during the game; day 0 is already running when the game starts. The colonists arrive fed and first eat at the start of the second day.

**Did the ones who died also eat their share?** No. Only the colonists in the budget eat. So nothing is wasted, and with water, of which there is more than food, a stock is left for the next day.

**What happens after the loss?** A `ColonyLost` message is sent. The HUD shows "Colony lost", and `GameBootstrap` stops the simulation clock. Upkeep no longer runs, even if food appeared in storage.

**Why isn't the population system added to the simulation like the energy balance?** Because it has nothing to do every tick. The project rules say daily rules listen to `OnDayStarted` (see 03), and the calendar raises that event exactly on the tick when the day starts.

**Where are residential buildings and summoning?** Those are separate tasks. For now the number of colonists can only go down. Residential building capacity, summoning from the mothership for a fee and assigning to buildings (crew, see 06) come later.

**What happens to colonists after loading a game?** The number of colonists and the loss come back with `Restore`, and food and water with storage (see 07). Upkeep for days that already passed is not counted a second time. If the loaded colony is lost, time stays stopped and the HUD shows "Colony lost"; if it is alive, time runs (see 12).

**Where does a designer change the share or the starting number?** In `Assets/_Project/Data/PopulationSettings.asset`, in the Inspector. The change needs no programmer.
