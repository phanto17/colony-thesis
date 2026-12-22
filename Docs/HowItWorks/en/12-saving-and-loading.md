# 12 · Saving and loading

**In one sentence:** the F5 key saves the whole colony (time, storage, buildings with their production queues, power and colonists) to one JSON text file, and F9 loads it back; a load either succeeds completely or changes nothing.

**Status:** prototype. There is one save file and two keys: quick save (F5) and quick load (F9). There is no autosave yet, no menu listing saves and no choice of several save slots; those are later tasks (decided on 5 December 2026). Pause and game speed are not saved.

## Why we need it

The GDD (section 16) says the game state can be saved and loaded. An economic game lasts hours, so the player must be able to stop and come back. Saving also helps the team: an interesting situation (for example a colony just before starvation) can be saved and returned to while testing.

Since task T03 every system can copy its state and put it back (state for a saved game, see 05, 07, 09, 10, 11). What was missing was a part that:

- collects the states of all systems into one whole;
- turns them into text that can be written to disk and read after the game is closed;
- checks on loading that the file fits our game, and never leaves a colony "half loaded";
- does not damage the old save when the game stops in the middle of saving.

## How it works

1. **Colony snapshot.** `ColonySaver.Capture()` asks every system for its state for a saved game and puts them together into one colony snapshot (`ColonySnapshot`): the number of ticks since the game started (the day and hour follow from it, see 03), the contents of storage, the list of buildings with their levels, production queues and extraction cycles, the power state, and the number of colonists and whether the colony is lost. The snapshot holds game objects, e.g. a building's data file, not text.
2. **Ids instead of references.** In the game, a building points to its data file (a Unity asset). Such a pointer cannot be written into a plain text file outside Unity. So `SaveFileConverter` turns every resource, building and recipe into its id (see 06), e.g. `silo` or `steel`. On loading it does the reverse: it looks the id up in the game database. An unknown id, e.g. a building removed from the game after saving, is an error with the exact place, e.g. "Saved building 3: unknown building 'x'".
3. **JSON text.** The converted snapshot (`SaveFile`) is written as text in the JSON format by `JsonUtility`, a tool built into Unity. Turning data into text and back is serialization. The text is indented, so anyone on the team can open the file and read what was saved. A fragment with one silo:

   ```json
   "_buildingArray": [
       {
           "_buildingId": "silo",
           "_column": 9,
           "_row": 2,
           "_level": 1,
           "_hasProduction": false,
           "_production": {
               "_orderArray": [],
               "_slotArray": []
           },
           "_hasMining": false,
           "_mining": {
               "_ticksDone": 0,
               "_ticksNeeded": 0
           }
       }
   ],
   ```

4. **Format version.** At the start of the file is the format version number (`_formatVersion`, now 3). The game reads only files of this version. A file that is empty, is not JSON or has another number is rejected with an explanation, e.g. "The save file has format version 2; this game reads version 3". We raise the number whenever old files would be read wrong. That happens when the layout of the file changes, and also when the same numbers start to mean something else. Version 2 came on 2026-12-07 with the grid fitted to the map (see 05): a cell number from the old 100 × 100 grid points at a different place on the 48 × 48 grid, or at no place at all. Version 3 came on 2026-12-22 with mining (see 15): a drill now has its extraction cycle in the file, and older files do not have it.
5. **Limits of `JsonUtility`.** This tool cannot write "no object" or "no text". So a building without a production queue has the flag `_hasProduction: false` in the file, a building without an extraction cycle the flag `_hasMining: false`, and an idle production slot has an empty recipe id. The file classes turn this back into "no queue" and "idle slot" themselves, so the rest of the code never sees it.
6. **Writing to disk without risk.** `SaveFileStore` first writes the new text to a temporary file next to it (`colony-save.json.tmp`), and only then replaces the old file with it in one step. If the game stopped while writing, the old save stays whole. The file lives in the game's data folder (`Application.persistentDataPath`); on Windows that is `%USERPROFILE%\AppData\LocalLow\DefaultCompany\colony-thesis\colony-save.json`.
7. **Loading: the file is checked first.** If no game has been saved yet, the HUD says "No saved game yet" and nothing else happens: pressing F9 before the first F5 is an ordinary thing to do, so it is an answer (`TryRead` returns false) and not an error. Otherwise F9 reads the text from disk, checks the version, checks that all parts are there (time, storage, buildings, power, colonists), and turns the ids back into game objects. Any error at this stage ends the load before anything in the game changes.
8. **Loading: the order of systems.** `ColonySaver.Apply(snapshot)` restores the systems in a fixed order: first the time (`Simulation.Restore`, without raising day events, see 03), then buildings, then storage, power and colonists. Buildings come before storage and power because replacing them changes storage capacity (silos, see 07) and the totals of energy production and use (see 09). The saved amounts and power state are put on top of the colony that the loaded buildings already make.
9. **All or nothing.** Each system checks its own part (e.g. that buildings do not overlap, see 05, or that the number of colonists is not negative, see 11). If one refuses its part when earlier systems have already been replaced, `ColonySaver` puts back the snapshot taken just before the load. This is the load rollback: the player keeps playing the same colony as before pressing F9, and the HUD shows the reason.
10. **After loading.** Pause and speed are not in the file. If the loaded colony is lost, time stays stopped and "Colony lost" is shown. Otherwise time runs, even if the game had stopped after a loss or the player had paused it before the load (decided on 5 December 2026). The chosen speed stays as it was before the load. The HUD refreshes its numbers by itself, because every system sends its messages after restoring (e.g. `StoredAmountChanged`, `ColonistCountChanged`), and the buildings view receives events for the removed and placed buildings.
11. **What the player sees.** Below the colonists in the HUD a short message appears for 4 seconds: "Game saved", "Game loaded", "Could not save: …" or "Could not load: …" with the reason. The same reason goes to the Unity console as a warning.

### What is in the file and what is not

| In the file | Outside the file, and why |
| --- | --- |
| The number of ticks since the game started | The day and hour, because they follow from the number of ticks. |
| The contents of storage (resource id and amount) | Storage capacity and silo bonuses, because they follow from the data and the placed buildings. |
| Buildings: id, corner cell, level, production queue (orders, and slots with progress in ticks), a drill's extraction cycle (ticks done and ticks needed) | The occupied cells, because they follow from the building's footprint. Obstacles and deposits, because they come from the map layout in the data (see 05). |
| Power: whether the colony has it, and the remaining energy pieces | The totals of energy production and use, because they come back with the buildings. |
| Colonists: the number and whether the colony is lost | Population settings (portions, starting number), because they are in the data. |
| The format version number | Pause and game speed (decision from T00b). The camera position. |

### Key classes

All are in `Colony.Persistence` unless stated otherwise.

| Class | Job |
| --- | --- |
| `ColonySnapshot` | The colony snapshot: the number of ticks and the states for a saved game of all systems. It knows nothing about files. |
| `ColonySaver` | `Capture()` takes a snapshot of the whole colony, `Apply(snapshot)` restores it in a fixed order and rolls the load back on an error. |
| `SaveFileConverter` | Turns a snapshot into JSON text and back (`ToJson`, `FromJson`); turns game objects into ids and looks them up in the game database. |
| `SaveFile` and the `Saved…` classes (`SavedBuilding`, `SavedProductionQueue`, `SavedProductionOrder`, `SavedProductionSlot`, `SavedResourceAmount`, `SavedPower`, `SavedPopulation`) | The shape of the save file. The names of their fields are the keys in the JSON file. Visible only inside `Colony.Persistence`. |
| `SaveFileJson` | Writes a `SaveFile` as JSON and reads it back, checking the format version. |
| `SaveFileStore` | One save file on disk: writing through a temporary file, reading (`TryRead`), which answers "no" when there is no file yet and reports a clear error when the file is there but cannot be read. |
| `SaveFileException` | One kind of error, "this save cannot be used", with a readable reason. The game catches exactly this error and shows the reason in the HUD. |
| `PrototypeControls` (in `Colony.Game`) | The F5 and F9 keys. |
| `GameBootstrap` (in `Colony.Game`) | Creates `ColonySaver`, `SaveFileConverter` and `SaveFileStore`, handles F5 and F9, and switches the pause on or off after a load. |
| `HudView`, `HudText` (in `Colony.UI`) | The save or load message, and refreshing "Colony lost" after a load (see 08). |

## Why this approach

| Option | Why not (or why yes) |
| --- | --- |
| Autosave every day, or autosave only | The team chose a single manual save to start with (5 December 2026). Autosave is easy to add later: it will call the same `ColonySaver` and `SaveFileStore` with another file. |
| The Newtonsoft Json.NET library | It can do more (dictionaries, "no object", inheritance), but it is in the project only as a dependency of another package, so it would have to be added to `Packages/manifest.json` and recorded as third-party material. Our data is simple, and the built-in `JsonUtility` is enough (decided on 5 December 2026). |
| A binary format | A smaller file, but unreadable for a person and harder to check when something goes wrong. Our file is a few kilobytes, so size does not matter. |
| Saving Unity references (file GUIDs) instead of ids | They work only inside the Editor and are unreadable (see 06). An id is short and does not change when a file is renamed. |
| One class that writes each system's state straight to JSON | It would mix game rules with the file format. A separate snapshot (game objects) and a separate `SaveFile` (ids and text) let us test restoring without files, and change the file format without touching the systems. |
| Each system writes its own file | Several files could drift apart (e.g. buildings from a different save than storage). One file is one moment of the game. |
| Loading without rollback (each system in turn, stopping at an error) | An error half way would leave a colony made of two games, e.g. new buildings with old storage. Rollback guarantees "all or nothing". |
| One class that checks the whole file before loading | It would have to repeat every system's rules (overlapping buildings, valid queues), and repeated rules drift apart. Each system checks its own part, and rollback handles the rest. |
| Writing straight to the target file | A break while writing (a crash, a power cut) would leave a damaged file, and the player would lose the old save too. A temporary file and a replace protect the old save. |
| **Colony snapshot, ids, JSON with a version number, writing through a temporary file, loading with rollback (chosen)** | Simple, readable and covered by tests. Each step can be explained on its own and changed on its own. |

## Where it lives

- `Assets/_Project/Scripts/Persistence/`: `ColonySnapshot`, `ColonySaver`, `SaveFileConverter`, `SaveFile`, the `Saved…` classes, `SaveFileJson`, `SaveFileStore`, `SaveFileException`.
- `Assets/_Project/Scripts/Game/GameBootstrap.cs`, `PrototypeControls.cs`: the F5 and F9 keys and the link to the rest of the game.
- `Assets/_Project/Scripts/UI/HudView.cs`, `HudText.cs`, `Assets/_Project/UI/Hud.uxml`, `Hud.uss`: the save and load message (see 08).
- `Assets/_Project/Tests/EditMode/Persistence/`: the tests and their helper classes (`SaveTestDefinitions`, `SaveTestColony`, `SaveTestSnapshots`).
- The save file (outside the repository): `%USERPROFILE%\AppData\LocalLow\DefaultCompany\colony-thesis\colony-save.json`.

## How we know it works

Edit Mode tests (**Window > General > Test Runner > EditMode**), 88 for this document (1005 in the whole project). The tests build a colony from small test data: five resources, a Steel recipe, a 2 × 2 factory, a silo, a house, and an iron deposit with a 2 × 2 mining drill.

- `SaveFileConverterTests` (30): a snapshot turned into a file and back keeps the number of ticks, the stored amounts, the buildings with their cells and levels, the orders, a busy and an idle production slot, power and colonists; a building without a queue still has none; a drill's extraction cycle progress comes back, and a building on no deposit still has no cycle; an unknown resource, building, recipe in an order and recipe in a slot are rejected with the name and place of the error; a negative number of ticks, no buildings, no colonists and an empty building entry are rejected; a game database with a repeated id, no database and no snapshot give an error; every missing part and every empty entry (stored amounts, buildings, power, colonists, an order, a production slot, a queue without orders or without slots) is refused with a message that names it.
- `SaveFileJsonTests` (17): time, power, colonists, storage, buildings, the queue and the extraction cycle pass through JSON text; a building without a queue, a building without an extraction cycle and an idle production slot survive, although `JsonUtility` cannot write "nothing"; no text (three cases), text that is not JSON, the empty object `{}` and another format version are rejected, and the message names both versions; files of version 1, from before the grid was fitted to the map, and of version 2, from before mining, are rejected as well; a save text cut down to its version and time is refused.
- `ColonySaverTests` (21): a snapshot of a running colony (a factory with an order of 10 Steel, a silo and a house, one day and 30 ticks) loaded into another colony restores the tick count and day, storage, the buildings in place of the old ones, the silo bonus, the factory queue, power and colonists; a drill placed before saving comes back with the same cycle progress, and afterwards both colonies extract the same amount; after another day both colonies hold the same amounts; the whole way through JSON text gives the same colony; a lost colony stays lost; overlapping buildings and a negative number of colonists are rejected, and the colony returns to its state before the load (time, buildings, storage, capacity, colonists); no snapshot and no simulation give an error; a tick count past the last day the calendar can count is refused and the colony stays as it was; a saver cannot be created with a part missing.
- `SaveFileStoreTests` (11): written text comes back when read; a new save replaces the old one; a missing folder is created; after two saves only the save file is in the folder, with no temporary file; a missing file gives the answer "no", without an error; a file held by another program and a folder path that is a file give an error with the path; no text and no path (three cases) give an error.
- `ColonySnapshotTests` (5): a snapshot cannot be made with a negative tick count or with a part missing.
- `HudTextTests` (4 for this document): "Could not save: …" and "Could not load: …" with the reason; no reason gives an error.

Manual check:

1. Open `Main.unity` and press Play. Place two buildings and note the amounts in the HUD.
2. Press F5. "Game saved" appears below the colonists and disappears after 4 seconds.
3. Remove one building with the right mouse button and place another somewhere else. The amounts in the HUD change.
4. Press F9. "Game loaded" appears, the buildings and amounts are as in step 2, and the day and hour go back to the moment of saving.
5. Open the file `%USERPROFILE%\AppData\LocalLow\DefaultCompany\colony-thesis\colony-save.json` in Notepad. It contains the ids of the placed buildings and their cells.
6. Exit Play. In the file, change `"_formatVersion": 3` to `2` and save. Press Play and F9: the HUD shows "Could not load: The save file has format version 2; this game reads version 3.", and the game goes on. Change it back to `3`.
7. Change the id of one building in the file to `xyz`. In Play, press F9: the HUD shows "unknown building 'xyz'", and the colony does not change. Delete the file to start from a clean game.
8. Read the test `Apply_NegativeColonistCount_ThrowsSaveFileExceptionAndPutsBackEarlierParts` in `ColonySaverTests.cs`: it shows the load rollback when the error comes only at the last system.
9. Delete the save file and press F9 in Play: the HUD shows "No saved game yet" and the game goes on.

## Likely questions

**Why does the file hold ids and not Unity assets?** A save file is plain text outside Unity. A Unity asset can only be pointed to inside the Editor or the game. An id (e.g. `silo`) is short, readable and fixed (see 06).

**What happens if a new version of the game removes a building that is in someone's save?** Loading reports "unknown building" with the building's number in the file and changes nothing. The game does not guess what to do with an unknown building.

**Why a format version number?** So the game recognises a file written in a different layout and rejects it with a clear message instead of reading it wrong. Renaming a field in the file classes requires raising this number. So does a change in what the stored numbers mean: when the grid was fitted to the map, the number went from 1 to 2, because the cells in old files pointed at other places. It went from 2 to 3 with mining, because drills in old files have no extraction cycle.

**What happens to saves made before the grid was fitted to the map?** The game rejects them with the version message and goes on. We do not convert them, because buildings from the old grid could land under the mountains or outside the new grid (decided 2026-12-07).

**What does it mean that loading is "all or nothing"?** If any system refuses its part of the save, the game puts back the colony from before F9 was pressed. A colony made of parts of two games never appears.

**Why are the days not counted again when loading?** The number of ticks is set without announcing days (see 03). Upkeep for those days was already counted before saving; counting it again would take food twice.

**Are building costs taken again after loading?** No. The player paid them before saving, and storage comes back with the saved amounts (see 05 and 07).

**What if the game freezes while saving?** The new text goes to a temporary file first. The old file is replaced only once the new one is complete, so at worst the old save remains.

**Why is the pause not saved?** The team decided so in T00b: pause and speed are the player's settings during play, not the state of the colony. After loading, time runs unless the colony is lost.

**Why only one save?** The team decided so for the first version (5 December 2026). Several save slots, a save menu and autosave are separate tasks; they will use the same classes.
