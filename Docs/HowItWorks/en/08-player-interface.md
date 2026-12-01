# 08 · Player interface

**In one sentence:** everything the player sees on the screen apart from the game world itself (for now, the bar of building buttons at the bottom of the screen) is built with UI Toolkit, where a UXML file describes the layout of the elements and a USS file describes their look.

**Status:** prototype. There is one element: the building picker bar. The bar with resources, day and hour (HUD) comes in task T10, built the same way.

## Why we need it

Keys 1, 2 and 3 alone are not enough for the player: they cannot see which key is which building, what a building costs, or which one is chosen now. The bar at the bottom of the screen shows all of this at once and lets the player choose a building with the mouse.

The interface will grow (HUD, building windows, menus, tutorial), so from the first element we need one consistent way to build it: shared scaling to the screen size, a shared look, and a clear border between the interface and the game rules.

## How it works

1. **Layout and look in separate files.** UI Toolkit works much like a web page. The UXML file (`BuildingPicker.uxml`) says *what* is on the screen and what sits inside what: a `screen` element that fills the whole screen, and inside it an empty `building-picker` bar. The USS file (`BuildingPicker.uss`) says *how* it looks: the bar has a dark, slightly see-through background and sits at the bottom centre, the buttons have a fixed width, and the button of the chosen building has a green border. The look is attached through classes, which are names given to elements, e.g. `building-button` and `building-button--selected`.
2. **Scaling to the screen.** The file `ColonyPanelSettings.asset` (Panel Settings) sets how the interface fits the screen. We chose **Scale With Screen Size** with a reference size of 1920 × 1080: the interface is designed for a Full HD screen and grows or shrinks with the game window, so it takes the same part of the picture on every screen. The same file points to the theme `ColonyRuntimeTheme.tss`, which brings in Unity's default look for controls (fonts, buttons); our USS files only add to it.
3. **Showing it in the scene.** The `Game UI` object has a `UIDocument` component, which is given the Panel Settings and the UXML file. When the object is enabled, `UIDocument` builds a tree of elements from the UXML file and draws it over the camera picture.
4. **Buttons from data.** The UXML file does not change when a building is added. `GameBootstrap` hands the bar the list of buildings from the game database (see 06), and `BuildingPickerView` creates one button per building, in the same order in which keys 1, 2, 3 choose buildings. The text on a button is the key number, the name and the cost, e.g. "1. Silo" and below it "10 Iron". Several resources in a cost are separated by a dot ("20 Iron · 5 Steel"), and a building without a cost says "free".
5. **When the buttons are made.** `UIDocument` builds its tree of elements only when it is enabled, and Unity does not promise whether that happens before or after `GameBootstrap` starts. So `Initialize` only remembers the list of buildings, and the buttons are made in `Start`, which Unity calls only once every object in the scene is enabled.
6. **A click.** A click on a button raises the `OnBuildingPicked` event with the chosen building. The bar does not remember the choice: `BuildingPlacementController` listens for it (see 05), remembers the building and tells the bar "show this one as chosen" (`ShowSelected`). Keys 1–3 go through the same controller method, so the key and the button always show the same building. The choice is in one place, and the bar only shows it.
7. **A click on the bar does not reach the world.** Every frame the controller first asks the bar: "is the pointer over you?" (`IsPointerOverBar`). If so, it hides the preview and neither places nor removes a building that frame. To answer, the bar converts the pointer position: the Input System counts pixels from the bottom of the screen and UI Toolkit from the top, so the height is flipped. Then the position is converted into panel units (taking the scaling from step 2 into account) and compared with the bar's rectangle. The question is asked every frame, so answering it creates no new objects in memory.
8. **The rest of the screen lets clicks through.** The `screen` element fills the whole screen but has `picking-mode="Ignore"`, which means it does not catch clicks. Only the bar itself blocks clicks.
9. **When something is missing.** If the `Game UI` object has no document assigned, or the UXML has no `building-picker` element, the console shows an error with an explanation, and the game keeps running without the bar: buildings can still be chosen with the keys.

### Key classes and files

| Class or file | Job |
| --- | --- |
| `BuildingPickerView` (in `Colony.UI`) | Makes buttons from the list of buildings, reports clicks (`OnBuildingPicked`), highlights the chosen building (`ShowSelected`), answers whether the pointer is over the bar (`IsPointerOverBar`). |
| `BuildingPicker.uxml` | Layout: an element covering the screen, with an empty bar for the buttons inside it. |
| `BuildingPicker.uss` | The look of the bar, the buttons, the button under the pointer and the chosen button. |
| `ColonyPanelSettings.asset` | Scaling of the interface to the screen (reference 1920 × 1080) and the theme. |
| `ColonyRuntimeTheme.tss` | The theme: brings in Unity's default look for controls. |
| `UIDocument` (Unity component) | On the `Game UI` object: builds the tree of elements from the UXML and draws it on the screen. |
| `BuildingPlacementController` (in `Colony.Game`) | Remembers the chosen building; listens to the bar and tells it what to highlight (see 05). |

The `Colony.UI` assembly can see the game data and rules (e.g. `BuildingDefinition`), but not `Colony.Game`. It is `Colony.Game` that knows the bar and connects it to the rest, not the other way round. Because of this, the interface cannot change the game state by itself: it can only report what the player clicked.

## Why this approach

| Option | Why not (or why) |
| --- | --- |
| uGUI (the Canvas component, Unity's older interface system) | Every element is a separate object in the scene with its own look settings, so a shared style has to be kept by hand, and scene changes are harder to review in git. The team chose UI Toolkit for the whole interface at the start of the project. |
| IMGUI (`OnGUI`) | Meant for Editor tools and quick debugging: the interface is redrawn by code every frame and has no styles. |
| Keys only, no bar | The player does not know which key is which building, what it costs and what is chosen. |
| Buttons written into the UXML by hand | Every new building would need a change in two places (data and UXML), and the order could drift apart from the keys. Buttons made from the game database always match the data. |
| The bar remembers the chosen building | The choice would be in two places (bar and controller) and could drift apart, e.g. after a key press. |
| **UI Toolkit: layout in UXML, look in USS, buttons from data, choice in the controller (chosen)** | Layout and look can change without code, the interface scales with the screen, a new building gets a button by itself, and the choice is in one place. |

## Where it lives

- `Assets/_Project/Scripts/UI/BuildingPickerView.cs`: the building picker bar.
- `Assets/_Project/UI/BuildingPicker.uxml`, `BuildingPicker.uss`: layout and look of the bar.
- `Assets/_Project/UI/ColonyPanelSettings.asset`, `ColonyRuntimeTheme.tss`: scaling and theme of the whole interface.
- `Assets/_Project/Scripts/Game/BuildingPlacementController.cs`, `GameBootstrap.cs`: who connects the bar and who listens to it.
- `Assets/_Project/Scenes/Main.unity`: the `Game UI` object (`UIDocument` and `BuildingPickerView` components).

## How we know it works

The bar is presentation, so it has no Edit Mode tests; all 263 tests of the project still pass. It is checked by hand:

1. Open `Assets/_Project/Scenes/Main.unity` and press Play. At the bottom of the screen is a bar with three buttons: "1. Silo / 10 Iron", "2. Residential Building / 20 Iron · 5 Steel", "3. Factory / 30 Iron · 10 Steel". The first has a green border.
2. Click "2. Residential Building": the border moves to that button, and the preview on the ground is 2 × 2 cells. Nothing is placed behind the bar.
3. Press 3: the border moves to "3. Factory".
4. Move the pointer over the bar: the preview disappears. Left and right click over the bar: nothing is placed and nothing disappears.
5. Hover over a button: its background gets lighter.
6. Change the size of the Game window (e.g. pick another resolution in its menu): the bar changes size with the window and stays at the bottom centre.
7. The console shows no errors or warnings.

## Likely questions

**What is the difference between UXML and USS?** UXML describes which elements are on the screen and what sits inside what. USS describes how they look: colours, sizes, spacing. It is the same split as HTML and CSS on web pages.

**How does the bar know which buildings to show?** It gets the list from the game database through `GameBootstrap`. A new building in the data gets a button without any change to the code or the UXML.

**Who remembers which building is chosen?** The building placement controller. The bar only reports clicks and highlights what the controller tells it. Because of this, a key and a button cannot point to different buildings.

**Why are the buttons made in `Start` and not straight away in `Initialize`?** Because when `GameBootstrap` calls `Initialize`, the UI document may not have built its tree of elements yet. `Start` is called once every object in the scene is ready.

**Why do you flip the height when checking the pointer?** The Input System counts pixels from the bottom edge of the screen, UI Toolkit from the top edge. Without the flip, a bar at the bottom of the screen would "catch" clicks at the top.

**How does the interface look on a different screen?** Panel Settings scales it against a 1920 × 1080 screen, so it takes the same part of the picture on every screen.

**Can the interface change the game state?** Not directly. `Colony.UI` cannot see `Colony.Game`, and the bar is never handed the building registry or storage. It only reports a click, and the controller in `Colony.Game` decides.
