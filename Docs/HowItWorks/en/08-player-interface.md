# 08 · Player interface

**In one sentence:** everything the player sees on the screen apart from the game world itself (the bar of building buttons at the bottom of the screen, the HUD with the day, the hour, pause and game speed buttons, the resources, energy, colonists and short messages in the top left corner, and the factory panel on the right) is built with UI Toolkit, where a UXML file describes the layout of the elements and a USS file describes their look.

**Status:** prototype. There are three elements: the building picker bar, the HUD and the factory panel. The HUD shows the game state and has pause and game speed buttons (task T10b).

## Why we need it

Keys 1, 2 and 3 alone are not enough for the player: they cannot see which key is which building, what a building costs, or which one is chosen now. The bar at the bottom of the screen shows all of this at once and lets the player choose a building with the mouse.

The player also has to see how many resources they have and how much more storage can take before placing a building, and which day and hour it is, because daily rules (upkeep, grass growth) and nights without solar power depend on time. The HUD shows this: a fixed panel with the most important information, lying over the game picture.

The interface will grow (HUD, building windows, menus, tutorial), so from the first element we need one consistent way to build it: shared scaling to the screen size, a shared look, and a clear border between the interface and the game rules.

## How it works

1. **Layout and look in separate files.** UI Toolkit works much like a web page. The UXML file (`BuildingPicker.uxml`) says *what* is on the screen and what sits inside what: a `screen` element that fills the whole screen, and inside it an empty `building-picker` bar. The USS file (`BuildingPicker.uss`) says *how* it looks: the bar has a dark, slightly see-through background and sits at the bottom centre, the buttons have a fixed width, and the button of the chosen building has a green border. The look is attached through classes, which are names given to elements, e.g. `building-button` and `building-button--selected`.
2. **Scaling to the screen.** The file `ColonyPanelSettings.asset` (Panel Settings) sets how the interface fits the screen. We chose **Scale With Screen Size** with a reference size of 1920 × 1080: the interface is designed for a Full HD screen and grows or shrinks with the game window, so it takes the same part of the picture on every screen. The same file points to the theme `ColonyRuntimeTheme.tss`, which brings in Unity's default look for controls (fonts, buttons); our USS files only add to it.
3. **Showing it in the scene.** The `Game UI` object has a `UIDocument` component, which is given the Panel Settings and the UXML file. When the object is enabled, `UIDocument` builds a tree of elements from the UXML file and draws it over the camera picture.
4. **Buttons from data.** The UXML file does not change when a building is added. `GameBootstrap` hands the bar the list of buildings from the game database (see 06), and `BuildingPickerView` creates one button per building, in the same order in which keys 1, 2, 3, 4 choose buildings. The text on a button is put together by `BuildingPickerText`: the key number, the name and the cost, e.g. "1. Silo" and below it "10 Iron". Several resources in a cost are separated by a dot ("20 Iron · 5 Steel"), and a building without a cost says "free".
5. **When the buttons are made.** `UIDocument` builds its tree of elements only when it is enabled, and Unity does not promise whether that happens before or after `GameBootstrap` starts. So `Initialize` only remembers the list of buildings, and the buttons are made in `Start`, which Unity calls only once every object in the scene is enabled.
6. **A click.** A click on a button raises the `OnBuildingPicked` event with the chosen building. The bar does not remember the choice: `BuildingPlacementController` listens for it (see 05), remembers the building and tells the bar "show this one as chosen" (`ShowSelected`). Keys 1–4 go through the same controller method, so the key and the button always show the same building. The choice is in one place, and the bar only shows it.
7. **A click on the bar does not reach the world.** Every frame the controller first asks the bar: "is the pointer over you?" (`IsPointerOverBar`). If so, it hides the preview and neither places nor removes a building that frame. To answer, the bar converts the pointer position: the Input System counts pixels from the bottom of the screen and UI Toolkit from the top, so the height is flipped. Then the position is converted into panel units (taking the scaling from step 2 into account) and compared with the bar's rectangle. The question is asked every frame, so answering it creates no new objects in memory.
8. **The rest of the screen lets clicks through.** The `screen` element fills the whole screen but has `picking-mode="Ignore"`, which means it does not catch clicks. Only the bar itself blocks clicks.
9. **When something is missing.** If the `Game UI` object has no document assigned, or the UXML has no `building-picker` element, the console shows an error with an explanation, and the game keeps running without the bar: buildings can still be chosen with the keys.

Steps 10–16 describe the HUD.

10. **A separate document, the same settings.** The HUD is a separate scene object `HUD` with its own `UIDocument`, layout file `Hud.uxml` and look `Hud.uss`, but with the same `ColonyPanelSettings` as the bar. So both scale with the screen in the same way, and each can be changed without touching the other. The panel has the same colours as the bar: a dark, slightly see-through background and light text.
11. **What it shows.** At the top of the panel are the day and the hour, e.g. "Day 3" and "14:30". Below them is one row per resource in the game database, in the same order: the name on the left, and on the right how much there is and how much fits, e.g. "Iron 100 / 500". The rows are made from data like the bar's buttons, so a new resource gets a row without changing the UXML. When the game starts, the panel shows the starting stock. As with the bar's buttons, the rows are made in `Start`, and `Initialize` only remembers what to show (see step 5).
12. **Resources change only after a message.** The HUD does not check storage every frame. It listens for the `StoredAmountChanged` message on the event bus (see 03 and 07). When, for example, placing a silo takes 10 Iron, storage sends the message "Iron, now 90", and the HUD changes the text in the Iron row only. The HUD reads the capacity from storage on every such change. It also listens for the `StorageCapacityChanged` message: when placing or removing a silo changes the capacity of items, the HUD rewrites the Iron and Steel rows with the new capacity at once (see 07). When the object is destroyed, the HUD unsubscribes from the bus, so the bus does not call a method of an object that no longer exists.
13. **Day and hour: read every frame, new text only on a change.** The calendar (see 03) does not send a message every game minute, so every frame the HUD reads the day number (`DayIndex`) and the day progress (`DayProgress`, from 0 to just below 1) from it. That is only reading two numbers. New text is made only when the day or the whole game minute changes. Making text takes memory, so we do it rarely: with a 2880-second day, one game minute lasts 2 seconds of real time.
14. **A 24-hour clock.** The day progress is multiplied by 24 hours of 60 minutes and rounded down to a whole minute: 0 is "00:00", half the day is "12:00", the last moment of the day is "23:59". The code counts days from 0 and the player from 1, so the HUD adds one: the first day is "Day 1". These calculations are in a separate class, `HudText`, which needs no scene, so Edit Mode tests check them.
15. **A click on the HUD does not reach the world.** The HUD panel catches the pointer, because the pause and speed buttons are on it (steps 21–25). The building placement controller asks the HUD about the pointer the same way it asks the bar (step 7): `IsPointerOverPanel`, with the same flip of the height. While the pointer is over the panel, no building is placed or removed in that frame. The labels in the panel still ignore the pointer; what counts is the rectangle of the whole panel. Until task T10b it was different: the panel let clicks through and a building was placed under it.
16. **Energy and colonists.** Below the resources is the energy balance line (see 09), e.g. "Power +1.5/s · use 1/s": how much energy all buildings produce per second (with one decimal, because wind gives fractions) and how much they use. Production changes at sunrise and sunset, and there is no message for that, so the HUD reads both numbers every frame and makes new text only when one of them changes, as with the hour (step 13). Below this line is a red "No power" line, visible only while the colony has no power. The HUD switches it on and off on the `PowerStateChanged` message. At the very bottom is a "Colonists 10" line (see 11), updated on the `ColonistCountChanged` message, and a hidden red "Colony lost" label that appears on the `ColonyLost` message. On the `ColonistCountChanged` message the HUD also checks whether the colony is lost and hides or shows this label, because loading a game sends only the new number of colonists, not `ColonyLost` (see 12). Below it is a hidden message line: after a quick save (F5) or load (F9), `GameBootstrap` calls `ShowMessage`, and the HUD shows "Game saved", "Game loaded" or the reason for an error for 4 seconds. A long message wraps onto the next line instead of widening the panel. The time is measured with Unity's unscaled clock, so the message also disappears while the game is paused.

Steps 17–20 describe the factory panel. What the panel shows and how the queue itself works is described in document 10.

17. **A third document.** The panel is a separate scene object, `Factory Panel`, with its own `UIDocument`, layout `FactoryPanel.uxml` and look `FactoryPanel.uss`, on the same `ColonyPanelSettings` as the bar and the HUD. Its drawing order (Sort Order) is 1, so it lies above the other documents. When the game starts it is hidden (`display: none`).
18. **Opening and closing.** On a left click on a factory, the placement controller (see 05) calls `Open` with that factory, and the panel shows. The "×" button, or removing that factory (the `OnBuildingRemoved` message from the building registry), closes it. The recipe buttons are made from the game database in `Start`, like the bar's buttons (step 5).
19. **Read every frame, new text only on a change.** The queue sends no messages, so the open panel reads every production slot's state, the percentage and the list of orders every frame. It remembers what it showed last and changes a text only when something has changed, and it rebuilds the order rows only when the list or an item count has changed. The texts are made by a separate class, `FactoryPanelText`, which needs no scene, so it has Edit Mode tests (like `HudText`).
20. **A click on the panel does not reach the world.** The panel answers the same question as the bar (step 7): `IsPointerOverPanel`, with the same flip of the height. A hidden panel always answers "no".

Steps 21–25 describe pause and game speed.

21. **The row of buttons.** Below the day and hour there is a row of four buttons: "Pause", "1×", "2×" and "3×". It lies in the same document as the HUD (the empty element `time-controls` in `Hud.uxml`), but the buttons are made by a separate component, `TimeControlsView`, on the `HUD` object. The speed buttons are made from the list of speeds in the data (`SimulationSettings`, see 04), the same way the bar's buttons are made from the list of buildings: adding 5 to the list gives a "5×" button without a code change. Like the bar's buttons, they are made in `Start` (see step 5).
22. **What they do.** "Pause" stops time, and a second click starts it again. Space does the same as this button. A speed button sets the speed of the simulation clock (see 03) and starts time if it was stopped. At "2×" twice as many ticks run in one real second, so the hour on the HUD rises twice as fast. Pausing does not change the chosen speed: when time starts again, it runs as fast as before the pause. The camera, picking a building and placing buildings also work during the pause, because they do not depend on ticks.
23. **The rules in a separate class.** What the buttons and Space do is in the `GameSpeedControl` class. It needs no scene, so Edit Mode tests check it (like `HudText`). `TimeControlsView` only passes the clicks to it and shows the result. `GameBootstrap` creates the one `GameSpeedControl` and hands it to the view; when Space is pressed it calls `TogglePause` on that same object, so the key and the button follow the same rules.
24. **What they show.** The chosen speed has a green border, like the chosen building on the bar. The border stays during the pause too, so the player sees which speed time will return to. While time is stopped, the "Pause" button has an amber border. Time can also stop or start without a button: after the colony is lost and after a quick load (see 12). So the view reads the pause and the speed from the clock every frame, but changes the button styles only when something has changed. The reading creates no new objects in memory.
25. **After a loss the buttons are disabled.** When the colony is lost (see 11), the whole row turns grey and does not react to clicks, and Space does nothing. Time stays stopped over the "Colony lost" label. `GameSpeedControl` asks the population system every time whether the colony is lost, because loading a game can bring back a colony that is alive; then the buttons work again. The buttons do not take the keyboard focus. If they did, Space would also click the last clicked button and one press would act twice.

### Key classes and files

| Class or file | Job |
| --- | --- |
| `BuildingPickerView` (in `Colony.UI`) | Makes buttons from the list of buildings, reports clicks (`OnBuildingPicked`), highlights the chosen building (`ShowSelected`), answers whether the pointer is over the bar (`IsPointerOverBar`). |
| `BuildingPickerText` (in `Colony.UI`) | Turns a building into the text of its button: key number, name and cost. It needs no scene, so it has Edit Mode tests. |
| `PanelPointer` (in `Colony.UI`) | Answers whether the pointer is over a UI element, with the flip of the height from step 7. The bar, the HUD and the factory panel all ask it, so the conversion is written once. |
| `BuildingPicker.uxml` | Layout: an element covering the screen, with an empty bar for the buttons inside it. |
| `BuildingPicker.uss` | The look of the bar, the buttons, the button under the pointer and the chosen button. |
| `ColonyPanelSettings.asset` | Scaling of the interface to the screen (reference 1920 × 1080) and the theme. |
| `ColonyRuntimeTheme.tss` | The theme: brings in Unity's default look for controls. |
| `UIDocument` (Unity component) | On the `Game UI` object: builds the tree of elements from the UXML and draws it on the screen. |
| `BuildingPlacementController` (in `Colony.Game`) | Remembers the chosen building; listens to the bar and tells it what to highlight (see 05). |
| `HudView` (in `Colony.UI`) | The HUD: makes the resource rows, listens for `StoredAmountChanged`, `StorageCapacityChanged` and `PowerStateChanged`, reads the calendar and the energy balance every frame and changes the text only on a change; `ShowMessage` shows a message for 4 seconds; `IsPointerOverPanel` answers whether the pointer is over the panel. |
| `HudText` (in `Colony.UI`) | Turns numbers into HUD text: the day counted from 1, the hour from the day progress, "amount / capacity", energy production and use, the number of colonists, the save and load messages, the speed text ("2×"). It needs no scene, so it has Edit Mode tests. |
| `FactoryPanelView` (in `Colony.UI`) | The factory panel: makes the recipe buttons, opens for one factory (`Open`), closes (`Close`), adds and cancels orders through the queue's public methods, reads the queue every frame and changes texts only on a change, answers whether the pointer is over the panel (`IsPointerOverPanel`). |
| `FactoryPanelText` (in `Colony.UI`) | Turns the queue's state into the panel's texts: the title with the level, a recipe ("2 Iron → 1 Steel · 10 s"), a production slot, an order, the warning. Has Edit Mode tests. |
| `FactoryPanel.uxml`, `FactoryPanel.uss` | Layout and look of the factory panel on the right of the screen. |
| `TimeControlsView` (in `Colony.UI`) | Makes the pause button and the speed buttons from the data, passes clicks to `GameSpeedControl`, reads the clock state every frame and changes the button styles only on a change, disables the row after a loss. |
| `GameSpeedControl` (in `Colony.UI`) | The pause and speed rules: `TogglePause`, `ChooseSpeed`, which speed is chosen (`ChosenSpeedIndex`, empty when the clock runs at a speed that is not on the list), the lock after a loss (`IsLocked`). It needs no scene, so it has Edit Mode tests. |
| `Hud.uxml`, `Hud.uss` | Layout and look of the HUD: a panel in the top left corner, with the day and hour in it, an empty row for the pause and speed buttons below them (with the look of a chosen, paused and disabled button), an empty list for the resource rows below it, below them the energy line and a hidden "No power" line, below them the colonists line and a hidden "Colony lost" label, and at the bottom a hidden message line. |

The `Colony.UI` assembly can see the game data and rules (e.g. `BuildingDefinition`, `GlobalStorage`), but not `Colony.Game`. It is `Colony.Game` that knows the bar, the HUD and the factory panel and connects them to the rest, not the other way round. The bar can only report what the player clicked. The HUD is handed storage and the calendar, but only reads from them. The pause and speed buttons change the simulation clock, but only through its public methods (`Pause`, `Resume`, `SetSpeed`); time still moves only through `Simulation`. The factory panel changes the queue, but only through its public methods, which enforce the rules themselves.

## Why this approach

| Option | Why not (or why) |
| --- | --- |
| uGUI (the Canvas component, Unity's older interface system) | Every element is a separate object in the scene with its own look settings, so a shared style has to be kept by hand, and scene changes are harder to review in git. The team chose UI Toolkit for the whole interface at the start of the project. |
| IMGUI (`OnGUI`) | Meant for Editor tools and quick debugging: the interface is redrawn by code every frame and has no styles. |
| Keys only, no bar | The player does not know which key is which building, what it costs and what is chosen. |
| Buttons written into the UXML by hand | Every new building would need a change in two places (data and UXML), and the order could drift apart from the keys. Buttons made from the game database always match the data. |
| The bar remembers the chosen building | The choice would be in two places (bar and controller) and could drift apart, e.g. after a key press. |
| **UI Toolkit: layout in UXML, look in USS, buttons from data, choice in the controller (chosen)** | Layout and look can change without code, the interface scales with the screen, a new building gets a button by itself, and the choice is in one place. |

For the HUD:

| Option | Why not (or why) |
| --- | --- |
| The HUD checks storage every frame | It would work, but every frame would make new text for every resource, although almost always nothing changes. The message arrives only on a change. |
| The calendar sends a message every game minute | The simulation core would have to know about minutes and a clock, which are only a way of displaying time. Reading two numbers every frame costs almost nothing. |
| New day and hour text every frame | It would make new text in memory about 60 times a second; the project rule forbids that in code run every frame. |
| The hour as a percentage of the day or a progress bar | Players think of time in hours, and a percentage is harder to read. We chose a 24-hour clock. |
| The HUD in the same UXML file as the bar | One file and one script would grow with every interface element. Separate documents on shared settings can change independently. |
| **A separate document, resources after a message, time read every frame, new text only on a change, text in a separate class with tests (chosen)** | Little work every frame, no needless objects in memory, and the way things are displayed is checked by tests. |

For pause and game speed:

| Option | Why not (or why yes) |
| --- | --- |
| Speed through Unity's `Time.timeScale` | The simulation gets unscaled time (see 04), so changing `Time.timeScale` would do nothing to it. If it got scaled time, the camera and the HUD messages would slow down with the game. Pause and speed belong to the simulation clock. |
| Speeds written into the code | Project rule: balance numbers live in data. The list in `SimulationSettings` lets the speeds change without a programmer. |
| Keys 1–3 for the speeds | Keys 1–9 already pick buildings. Space for pause is a common choice in strategy games (Tymoteusz's decision). |
| Buttons still work after a loss | The player could start time over a lost colony where nothing happens any more. Disabled buttons show clearly that the game is over, and F9 still loads a save. |
| The rules inside the view | Without a scene they could not be checked by tests. In a separate class they have Edit Mode tests. |
| **A row in the HUD, speeds from data, Space to pause, rules in `GameSpeedControl`, lock after a loss (chosen)** | One place with the rules for the buttons and the key, speeds changeable in data, all checked by tests. |

## Where it lives

- `Assets/_Project/Scripts/UI/BuildingPickerView.cs`: the building picker bar.
- `Assets/_Project/UI/BuildingPicker.uxml`, `BuildingPicker.uss`: layout and look of the bar.
- `Assets/_Project/UI/ColonyPanelSettings.asset`, `ColonyRuntimeTheme.tss`: scaling and theme of the whole interface.
- `Assets/_Project/Scripts/Game/BuildingPlacementController.cs`, `GameBootstrap.cs`: who connects the bar and who listens to it.
- `Assets/_Project/Scripts/UI/HudView.cs`, `HudText.cs`: the HUD and turning numbers into its text.
- `Assets/_Project/UI/Hud.uxml`, `Hud.uss`: layout and look of the HUD.
- `Assets/_Project/Tests/EditMode/UI/HudTextTests.cs`: tests of the HUD text.
- `Assets/_Project/Scripts/UI/TimeControlsView.cs`, `GameSpeedControl.cs`: the pause and speed buttons and their rules.
- `Assets/_Project/Tests/EditMode/UI/GameSpeedControlTests.cs`: tests of the pause and speed rules.
- `Assets/_Project/Scripts/UI/BuildingPickerText.cs`, `PanelPointer.cs`: the text of the bar's buttons, and the shared answer to "is the pointer over this element".
- `Assets/_Project/Tests/EditMode/UI/BuildingPickerTextTests.cs`: tests of the button text.
- `Assets/_Project/Scripts/UI/FactoryPanelView.cs`, `FactoryPanelText.cs`: the factory panel and its text.
- `Assets/_Project/UI/FactoryPanel.uxml`, `FactoryPanel.uss`: layout and look of the factory panel.
- `Assets/_Project/Tests/EditMode/UI/FactoryPanelTextTests.cs`: tests of the factory panel text.
- `Assets/_Project/Scenes/Main.unity`: the objects `Game UI` (`UIDocument` and `BuildingPickerView` components), `HUD` (`UIDocument`, `HudView` and `TimeControlsView` components) and `Factory Panel` (`UIDocument` and `FactoryPanelView` components).

## How we know it works

The bar, `HudView` and `TimeControlsView` are presentation, so they are checked by hand. The HUD text (`HudText`) has 40 Edit Mode tests in `HudTextTests`: the first day is "Day 1", midnight, noon and the last minute of the day, rounding down, leading zeros ("06:05"), an amount above capacity after loading a game, the energy line with whole and fractional production and with zeros, the colonists line (10, 1 and 0), the messages "Could not save: …" and "Could not load: …", the speed text ("1×", "3×", "1.5×"), and invalid values (negative day, progress outside the day, minute outside the day, negative or not-a-number production, negative use, negative number of colonists, no reason for an error, a speed that is zero, negative, infinite or not a number). The pause and speed rules (`GameSpeedControl`) have 16 tests in `GameSpeedControlTests`: a new game runs at 1×; pausing stops the ticks and a second toggle resumes them; at 2× a frame gives twice as many ticks; choosing a speed during the pause resumes time; pausing keeps the chosen speed; a speed outside the list is refused; after a loss, toggling the pause and choosing a speed do nothing; loading a living colony lifts the lock. The factory panel text (`FactoryPanelText`) has 22 tests in `FactoryPanelTextTests`: the title with the level, a recipe with one and with several inputs, a duration with a fraction of a second, a missing recipe, every production slot state, the percentage rounded down (also with 0 ticks needed), an order, and the warning, in which no power comes before missing materials. All 729 tests of the project pass. The picker button text (`BuildingPickerText`) has 6 tests in `BuildingPickerTextTests`: no cost is "free", one resource, two resources separated by a dot, the key and name above the cost, and a missing list or name is an error.

The bar:

1. Open `Assets/_Project/Scenes/Main.unity` and press Play. At the bottom of the screen is a bar with six buttons: "1. Silo / 10 Iron", "2. Residential Building / 20 Iron · 5 Steel", "3. Factory / 30 Iron · 10 Steel", "4. Mining Drill / 15 Iron", "5. Solar Panel / 10 Iron", "6. Wind Turbine / 15 Iron · 5 Steel". The first has a green border.
2. Click "2. Residential Building": the border moves to that button, and the preview on the ground is 2 × 2 cells. Nothing is placed behind the bar.
3. Press 3: the border moves to "3. Factory".
4. Move the pointer over the bar: the preview disappears. Left and right click over the bar: nothing is placed and nothing disappears.
5. Hover over a button: its background gets lighter.
6. Change the size of the Game window (e.g. pick another resolution in its menu): the bar changes size with the window and stays at the bottom centre.
7. The console shows no errors or warnings.

The HUD:

8. After pressing Play, a panel is in the top left corner: "Day 1" and an hour that starts at "00:00" and goes up by a minute about every 2 seconds. Below: "Iron 100 / 500", "Steel 20 / 400", "Food 50 / 200", "Water 50 / 200", "Energy 0 / 1000", below them "Power +0.0/s · use 0/s", and at the bottom "Colonists 10".
9. Place a silo: the Iron row changes to "90 / 700" and the Steel row to "20 / 600" (the silo took 10 Iron and added 200 room for every item). The Food, Water and Energy rows do not change.
10. Place a residential building: Iron drops by 20, Steel by 5. Remove it with the right button: the numbers do not change (the cost is not refunded, see 05).
11. Change the size of the Game window: the panel changes size with the window and stays in the top left corner.
12. Left-click and right-click over the HUD panel: nothing is placed and nothing disappears (see step 15 in "How it works").
13. Place a residential building, then a wind turbine: the energy line changes to "use 1/s", after about a second "No power" appears, and after the turbine is placed the line shows "+1.5/s" and the warning disappears (details in 09).

14. Press F5: "Game saved" appears below the colonists and disappears after 4 seconds. The full steps for checking saving and loading are in 12.

Factory panel:

15. Place a factory (key 3) and left click its base: the "Factory · level 1" panel opens on the right. A click on the panel does not place a building behind it. The "×" button closes the panel. The full steps for checking the queue are in 10.

Pause and game speed:

16. After pressing Play there are the buttons "Pause", "1×", "2×", "3×" below the day and hour; "1×" has a green border.
17. Click "Pause": the button gets an amber border and the hour stops rising. Click it again: the hour rises again. Do the same with Space.
18. Click "3×": the border moves to "3×" and the hour rises three times as fast (a game minute about every 0.7 seconds). Press Space: time stops and "3×" keeps its green border. Click "2×": time starts at 2×.
19. During the pause, move and turn the camera and place a building: everything works and the hour stands still.
20. Let the colony be lost (steps in 11): after "Colony lost" the row of buttons is grey, and clicks and Space do nothing.
21. Then press F9 to load a save of a living colony: time starts at the speed from before the load, and the buttons work again.

## Likely questions

**What is the difference between UXML and USS?** UXML describes which elements are on the screen and what sits inside what. USS describes how they look: colours, sizes, spacing. It is the same split as HTML and CSS on web pages.

**How does the bar know which buildings to show?** It gets the list from the game database through `GameBootstrap`. A new building in the data gets a button without any change to the code or the UXML.

**Who remembers which building is chosen?** The building placement controller. The bar only reports clicks and highlights what the controller tells it. Because of this, a key and a button cannot point to different buildings.

**Why are the buttons made in `Start` and not straight away in `Initialize`?** Because when `GameBootstrap` calls `Initialize`, the UI document may not have built its tree of elements yet. `Start` is called once every object in the scene is ready.

**Why do you flip the height when checking the pointer?** The Input System counts pixels from the bottom edge of the screen, UI Toolkit from the top edge. Without the flip, a bar at the bottom of the screen would "catch" clicks at the top.

**How does the interface look on a different screen?** Panel Settings scales it against a 1920 × 1080 screen, so it takes the same part of the picture on every screen.

**Can the interface change the game state?** The factory panel can, but only as the player could: it adds and cancels orders through the queue's public methods, which check the rules themselves. The bar cannot: it is never handed the building registry or storage, it only reports a click, and the controller in `Colony.Game` decides. The HUD is handed storage, but only reads from it (`GetAmount`, `GetCapacity`). The compiler would not stop it, because storage also has methods that change its state; code review guards this. If that ever becomes a problem, the HUD can be handed a narrower read-only interface.

**How does the HUD know that a resource amount changed?** From the `StoredAmountChanged` message on the event bus. Storage does not know the HUD exists; the HUD listens to it.

**Where does the hour come from, if the simulation counts ticks?** The calendar knows the day progress from 0 to just below 1. The HUD multiplies it by 24 · 60 minutes and rounds down. The hour exists only on the screen; the game rules do not use it.

**Why does the HUD read the calendar every frame, when it gets resources by message?** Because resources change rarely, while time passes all the time. Reading two numbers costs almost nothing; only making text costs, and that happens once per game minute.

**What happens when storage capacity changes, e.g. after a silo is placed?** Storage sends a `StorageCapacityChanged` message for every item, and the HUD rewrites those rows with the new capacity at once. It does not have to wait for an amount to change.

**Does the pause stop the whole game?** It stops the simulation, that is the ticks: the day, production, energy and colonists. The camera, picking a building and placing buildings keep working, because they do not depend on ticks. HUD messages also go away during the pause, because they count unscaled time.

**Does the game calculate anything differently at 3×?** No. Every tick covers the same game time and does the same thing. At 3× simply three times as many ticks run in one second (see 03).

**Where are the available speeds changed?** In `SimulationSettings.asset`, in the Game Speeds field. Every speed gets a button. The list must contain 1, and the speeds must be positive and rising; otherwise, after pressing Play, the Console says what is wrong and the game does not start.

**Are pause and speed saved?** No (decided in T00b, see 12). After a load, time runs at the speed that was chosen before the load.

**Why does Space not click the last clicked button?** Because the buttons do not take the keyboard focus (step 25). Otherwise one press of Space would toggle the pause and click the button once more.
