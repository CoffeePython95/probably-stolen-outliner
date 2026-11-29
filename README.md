# Outliner

Author: **PtrkPtrk**

A Steam Workshop-compatible mod for **Probably Stolen** that finds inventory items by name or tag and draws one configurable priority outline around every match, every container that holds a match, and a simple border on the storage tab containing it. It also marks items the current customer wants to buy and the storage tabs that hold them, flags machines with insufficient energy or missing overnight inputs, stolen or contraband items and their security-searchable containers, items with zero durability, and empty small item packages.

The mod uses the game's built-in mod loader and UI. It does not need BepInEx, MelonLoader, or any injected DLL.

For starting another mod, see [`MODDING.md`](MODDING.md): it maps the game paths,
loader contract, data/API locations, build/debug loop, and reusable Outliner
code. A minimal starter project is in [`templates/BasicMod`](templates/BasicMod).

## Features

- **Word-prefix, case-insensitive search** over the visible item name and the type tags shown under it. Typing `bott` already finds **Bottle**. Tools equipped inside a toolbox are treated as equipped and are excluded. Tools that are switched on or powered/charging do not get a search outline because their sprite already shows the active state.
- **Tag search** using the same tags shown under the item name, for example `household`, `substance`, `alcohol`, `contraband`, `machine`, or `weapon`.
- **Recursive container highlighting**: if a matching item is inside a bag, box, or other container, every enclosing container is outlined too.
- **Storage-tab highlighting**: in multi-tab storage (for example an extended storage bay), every tab containing a search match, a warning-flagged item, or a customer-wanted item gets a simple four-edge border, even while its page is closed; the currently open tab keeps its normal styling.
- **Single outline with two styles**: an item never gets more than one outline. Choose **Grid-based outlines** near the top of settings for a feathered edge-band mesh that follows the item's current merged grid cells, including L-shaped modules, irregular weapons and cells added by attached gun mods, or turn it off for the older sprite-alpha contour. **Corner rounding** controls the convex corner radius from square to soft; concave corners are filled by the mesh. The outline stays inside the item's window, above item art, below overlapping windows, and moves with the window.
- **Draggable native search box** anchored to the main inventory grid. Grab its background and drag it anywhere, including outside the grid; the position is saved.
- **Input-safe overlay**: while the pointer is over the search box, item dragging, selection, and item tooltips beneath it are suppressed.
- **Live filtering** while typing. `Escape` closes the search; `Enter` is the default toggle.
- **Actionable warnings and one priority outline**, always active while the store inventory is open:
  - **No energy**: a powered-on machine whose local cell or share of the power pool cannot cover its next work cycle. By default it is shown only on the machine; an option can extend it to enclosing containers.
  - **Stolen**: a stolen item with heat. The item is always outlined; enclosing containers are outlined only when security can search them.
  - **Contraband**: contraband is always outlined on the item itself; enclosing containers are outlined only when security can search them.
  - **Broken / empty**: an item whose real durability has reached zero, or a small item package such as a tablet bottle, seed packet, test-strip vial or beer case that has no contents left. It also covers farm risks: aquaculture with fish that will die from low water, toxic waste or unpowered damage; hydroponics with a growing plant that has no usable water/power or has already lost all health; and animal containers that are overcrowded or do not store enough food to keep their rats above the hunger level needed for normal growth. It also marks an active overnight machine that cannot start its next cycle because a required input panel is empty: seed, disk, chip, liquid container, water tank, core, recipe ingredient, sale stock, ageing wine or rechargeable batteries. Passive overnight machines such as the meat culture lab and recharger are included. The DNA manipulator uses the game's operation plan, so missing seeds, missing or incompatible disks and blocked trait combinations are included; the evaporator checks for evaporable liquid and, when quality modules can recover distillate, a collection bottle in the distillate slot; the vending fountain needs its core and at least one usable water source. Installed power cells are covered by No energy; the recharger's battery grid is treated as an input. Optional module, filter and feed-host slots are ignored. These use the Broken / empty outline category. By default it is shown only on the item; an option can extend it to containers.
  - **Output ready**: a machine whose output, eject, distillate or wine panel contains a finished item ready to collect. Hoppers used to route output are ignored, so a hopper alone does not make the output count as non-empty; an empty collection bottle in the evaporator's distillate slot also does not count as output. Input, module, battery, feed, butcher-host and processing panels are ignored. The DNA manipulator's blank/target disk slot is treated as an input; only its eject grid counts as finished output. A water purifier is ready when an empty bottle is loaded or its water has reached the machine's maximum purity cap.
- **Customer wants**: a green outline on items the current customer is willing to buy, including the item or tag conditions required by barter customers (for example, narcotics). General merchants who buy everything (`ALL_TYPE` or `ALL_TYPE_EXCEPT_CONTRABAND`) do not create customer outlines, since that would mark the entire store. It has its own color, width and outline toggle, and always looks through containers. It occupies the second entry in the single outline-priority list. Only the wanted item and its nearest visible container get the outline: a wanted item in a crate is marked together with that crate, not with the outer storage bay that contains the crate. If that immediate container is itself hidden inside a closed stash or storage tab, the nearest visible outer container is marked instead. A machine whose output or result slot holds a wanted item is marked itself; the container holding the machine is not. If a container holds both legal and stolen/contraband wanted items, the container stays green because it also contains legal demanded goods; the illegal items keep their own stolen/contraband colours. Wanted items use one outline only: stolen or contraband variants have their own colours, while no-energy/broken warnings do not add a second outline over the wanted outline. Machine internals are excluded unless the item is in a finished-output slot (output, eject, distillate, wine or a water purifier/moisture-farm result container), or in the water slot of a hydroponic system, aquaculture system or water fountain. Batteries, installed modules, input materials, feed-dispenser storage, feed/butcher host slots and processing slots are not marked. Tabbed storage furniture uses a machine-style window internally but is treated as storage, not as a machine. Inside machines, only liquid containers that contain water are highlighted; empty bottles are ignored. Tools inside a toolbox are treated as equipped and are not highlighted. Tools that are switched on or powered/charging are also skipped, so the outline does not cover the gene scanner's active screen, the current converter's on-state sprite or a turbo booster's charging/ready sprite. Pinned items are not highlighted for customer wants when they are the wanted item itself; a pinned container that holds a wanted item can still receive the container outline. Search and warning outlines still apply to pinned items. For customers who require variety, once copies of the same item identifier are on the negotiation counter, only one counter copy keeps the customer outline; every other copy, including additional copies on the counter and copies in storage, loses it until that representative copy is removed. Contents hidden inside a locked supply chest do not contribute to search, customer highlighting, or warning container outlines, since the player cannot see what is inside; the chest itself can still be outlined when it is the direct target.
- **Available phone calls**: the wall phone gets a contour outline while an enabled caller is ready to take a call. Each known caller has a **Notify ON/OFF** toggle next to their name when the phone book is open, and the same settings are available in the **Phone calls** Mods section: Red Imp Rep, Dale, Caulson, Ashish, Odin Haraldsson, and Joe Wild's assistant. These toggles only control the phone outline; they do not restrict calling. Joe Wild's assistant is disabled by default; the five suppliers are enabled. Cooldown contacts and contacts currently visiting the store are still ignored. The phone always uses the sprite-contour style, even when grid-based outlines are enabled, and has its own **Show outline** master toggle. Its colour and width come from the Output ready warning settings. The outline sits one extra pixel away from the phone so the game's native hover outline remains visible.
- **Purifier state indicator**: a water purifier shows its empty sprite while a loaded water bottle contains no liquid, instead of the filled-purifier sprite. While the bottle is in the purifier, its name is updated with the current water quality, such as `Jug of Water (Pure Water)`.
- **Serving focus**: by default, while the store is open and a customer is present, warning outlines and storage-tab borders without customer-wanted items are hidden. Customer/search outlines and customer-wanted tab borders remain visible. Hidden outlines return between customers, before opening the store and after closing it. This can be disabled in the Customer wants section.
- **One outline per item**: the outline-priority list contains Search, Customer want, and the four warning categories. The highest-priority applicable state wins, so search/customer/warning outlines never stack. Each priority-list row uses its configured outline colour. Overlapping or touching outlines keep a stable draw order instead of flickering between refreshes.
- **Per-warning appearance controls**: each warning has its own colour, whole-number width, outline toggle, and container visibility in the Mods settings.
- **Warning containers follow security reachability**: stolen and contraband **items** stay marked even when concealed, but containers inside secret stashes, behind locks, or in the closed wallpaper hole are not outlined. Customer-wanted detection ignores those container boundaries and always looks through them; the wanted item and its nearest visible container are outlined, with a visible outer container used when the immediate container is hidden.
- **Compact color fields**: each color setting is one dark-tinted button with its hex text and two nested borders in the chosen color. Hovering brightens only the text and borders, matching the Reset-button hover language; preset swatches gain a brighter border on hover. Clicking opens a styled preset palette with a selected-color border and hex input; choosing a preset or committing a valid hex closes the picker and saves the color.
- **Configurable hotkey** with a safe default. Click the key button and press the key you want. The current search key is also shown in the game's load-time Keyboard Shortcuts overlay.

## Search rules

Search is **word-prefix and case-insensitive**. Each query word is matched against the beginning of a word, so partial typing works, but the middle of a word does not.

| Query | Item | Result |
| --- | --- | --- |
| `bott` | Bottle | Match |
| `bottle` | Bottle | Match |
| `ttle` | Bottle | No match |
| `water pit` | Water Pitcher | Match (both prefixes must be present) |
| `household` | Item with `HOUSEHOLD_GOOD` | Match |
| `substance` | Item with `SUBSTANCE` | Match |
| `filter` | Item with the `FILTER` type tag | Match |

Multiple words use **AND** semantics: every prefix must match the beginning of a word somewhere in the item's searchable name/tag data. The words do not need to be adjacent, so `pitcher water` matches **Water Pitcher**.

Search sources include:

- Visible item name, including a player-assigned custom name, such as `Water Pitcher`.
- **Only the type tags the game prints under the item name** in its tooltip. `CommonTooltipHelper.CreateItemTypeTooltip` iterates `GameItem.itemTypes`, so these are the same `[Machine] [Contraband]`-style tags shown in the item tooltip.
- Raw tag names (`HOUSEHOLD_GOOD`, `SUBSTANCE`, `MACHINE`, `CONTRABAND`, ...) and their localized display names.

State/tag fields that are not shown under the item name are intentionally **not** searched. The same applies to item features such as `Pinned`, descriptions, flavor text, prices, and numeric bookkeeping values.

## Installation

### Steam Workshop

1. Subscribe to the Workshop item.
2. Start the game and open the **Mods** screen.
3. Enable **Outliner**.
4. Restart the game if the loader asks for it.

The Workshop copy is loaded from the game's Workshop content folder automatically.

### Manual / local install

1. Download or build `Outliner-2.3.0.zip`.
2. Extract the `Outliner` folder into:

   ```text
   <Probably Stolen install>\Mods\Outliner
   ```

   The folder must contain `manifest.xml` and `Outliner.dll` directly:

   ```text
   Mods\
     Outliner\
       manifest.xml
       Outliner.dll
       preview.png
       README.md
   ```

3. Start the game, open **Mods**, enable **Outliner**, and restart if requested.
4. Approve/trust the local mod if the loader asks. Local mods are intentionally not auto-trusted.

Do not place the ZIP itself inside `Mods`; extract it first.

## Usage

1. Open the store/emporium and make sure the main inventory is visible.
2. Press **Enter** (default) to open the search box.
3. Start typing the beginning of a word, or several words, for example:

   ```text
   water
   household
   alcohol bottle
   machine contraband
   ```

4. Matches and their enclosing containers are outlined immediately.
5. Press **Enter** again or `Escape` to close the search. The query is cleared on close.
6. Clicking elsewhere does not close the box, so you can inspect or open a highlighted container while the search remains active.

Warning outlines are independent of the search box and remain visible during normal play. If an item is both a search match and a warning target, the priority list decides which single outline is shown; by default the search highlight wins.

The search box is attached to the main inventory grid and defaults to the bottom-left of the grid. Click and drag its dark background to move it anywhere on the inventory. Its position is saved automatically in the mod config.

## Settings

Open **Mods -> Outliner -> gear button**. Settings are saved to:

```text
%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen\ModConfigs\outliner.json
```

| Setting | Default | Notes |
| --- | --- | --- |
| Search box position | Bottom left | Drag the search box background to move it. The position is saved automatically. |
| Search box width | 320 | Slider range; a game-styled preview appears below at 1.5x scale and updates while dragging. |
| Grid-based outlines | On | On: feathered edge-band outline follows the current merged grid cells, including L-shaped modules and attached gun mods. Off: contour follows the item sprite alpha. |
| Corner rounding | 2 px | Radius from 0 to 6 for grid-based outlines. Disabled and grayed out when contour outlines are selected. |
| Outline priority | Search, Customer want, contraband, stolen, no-power, broken, output-ready | One outline per item; drag the rows to change which state wins. |
| Color | White | One compact dark-tinted button uses the chosen color for its hex text and two nested borders. Click it to open the styled preset palette and hex input. |
| Hex color | `#FFFFFF` | Enter a valid hex in the opened picker; the picker closes and applies the color. |
| Outline width | 1 px | Whole-number width from 1 to 3. The value beside the slider shows the current width; the item preview below it updates with it. |
| Warning outline | On | Per warning: enable or disable its outline entry; dependent width/color rows gray out when off. |
| Warning width | 1 px | Per warning: whole-number outline width from 1 to 3. |
| Warning color | Category colour | Per warning: swatch/hex colour used for the outline; stolen defaults to `#D6B83F`, contraband to `#C94C4C`. |
| Customer outline | On | Enables the customer-want entry in the single outline-priority list. |
| Hide other outlines while serving | On | While the store is open and a customer is present, hide warning outlines and storage-tab borders without customer-wanted items. Customer/search outlines and customer-wanted tab borders stay visible. |
| Customer color | `#55A65A` | Colour of the customer-want outline. |
| Wanted + stolen color | `#D6B83F` | Colour when the wanted item is also stolen; defaults to the stolen warning colour. |
| Wanted + contraband color | `#C94C4C` | Colour when the wanted item is also contraband; defaults to the contraband warning colour. |
| Customer width | 1 px | Width from 1 to 3 px; also used by the stolen/contraband variants. |
| Toggle search | Enter | Click the key button, then press the key you want. The current mapping is shown on the button. |

Each color setting is a single compact dark-tinted button whose hex text and two nested borders use the chosen color. Clicking it opens a styled palette menu with the 16 presets and a hex input. The popup, swatches and input use the same selected-color border language as the compact field. Clicking a preset or committing a valid hex closes the menu and applies the choice, so the color sections stay short. The **Search highlight** and all warning/customer color rows use this same control. The **Search highlight** preview sits to the right of its heading at the same 1.5x item scale as the warning previews; large items stay large and small items stay small. It follows the current outline style and a random 2x2 item. There is no separate Preview block below the width slider. Each section ends with one rectangular **Reset** button at the bottom-right; individual rows no longer have their own reset buttons. The **Search highlight** and warning section headers show a live preview at the right side of the heading. Previews use random 2x2 items, chosen without repeating within one settings window. Each warning preview shows that warning's current outline; the **Search highlight** preview shows the current outline style. The outline-priority list has no drag handle; drag rows by their background. It contains Search, Customer want, and the four warnings, and pulls the single outline winner live. Dependent warning rows are indented and gray out when their parent toggle is off.

### Warning meanings

| Warning | What is marked |
| --- | --- |
| No energy | The machine (and containers if enabled) |
| Stolen | The item always; enclosing containers only if security can search them |
| Contraband | The item always; enclosing containers only if security can search them |
| Broken / empty | The item itself; also active overnight machines missing required inputs |
| Output ready | The machine itself; containers only if enabled; hoppers alone do not count as output |

Tools equipped inside a toolbox are treated as equipped and are skipped by search and customer highlighting. Tools that are switched on or powered/charging are also skipped by search and customer highlighting, but stolen/contraband/broken warnings still apply. An item can carry more than one warning category; the outline-priority list decides which single outline colour is shown.

Each item gets exactly **one outline**. The unified priority list defaults to **Search, Customer want, contraband, stolen, no-power, broken, output-ready**; drag the rows to change the winner. Search and Customer want are the first two defaults, followed by the warning categories in their previous order. Switching storage tabs refreshes all outlines immediately, so nothing remains on the previous tab. The outline style is selected near the top of settings: grid-based follows occupied cells, while contour-based follows sprite alpha. The five warning styles can still be changed independently in **Mods -> Outliner**: colour, whole-number width, outline on/off, and container visibility. Outline-width sliders snap to 1-3 px and show the current value as `1 px`, `2 px`, or `3 px`. New outline defaults are contraband `#C94C4C`, stolen `#D6B83F`, broken `#D98236`, no-energy `#5289C7`, output-ready `#FFD24A`, wanted `#55A65A`, wanted+stolen `#D6B83F`, and wanted+contraband `#C94C4C`. Outlines default to `1 px`.

Stolen and contraband **items** stay marked even when concealed. Their **containers** follow the game's security-search reachability: a container that is hidden, locked, a smuggler bay / secret stash, or still inside the closed wallpaper hole is not outlined. Pulling the poster open makes that container searchable again.

### Hotkey notes

- `Enter` is the default because it is not a native gameplay binding. The mod ignores it while a game text field is focused or a menu button is selected, which avoids accidentally opening search while submitting a menu.
- `Escape` always closes the search if it is open.
- Some other mods or the game's developer console use F-keys. If `Enter` conflicts with your setup, pick another key in the settings.
- The game's built-in developer console is **F8** when enabled; this mod does not use F8 by default.

## Developer mode

There are two unrelated things called "developer mode" in the modding UI:

1. **Per-mod Developer mode** in the Mods screen: this tells the game's mod loader to trust changes to that specific local mod folder. It is useful while rebuilding the DLL repeatedly, because you do not have to approve every new file hash. It does not enable cheats or the game console.
2. **The game's built-in developer tools** (`dev.txt` next to the executable, or `1dev.txt` for full tools): this enables the F8 console and F9 debug panel. The mod does not require this.

For normal play, leave both off. For active development, per-mod **Developer mode** can stay on for `Outliner`; it only affects trust for that folder.

## Building from source

### Requirements

- **Probably Stolen** (tested with game version `0.46D`, Unity `2021.3.45f2`).
- **.NET 8 SDK**.
- The game's managed assemblies, which are referenced directly from the install. No game DLLs are committed to this repository.

### Build

From the repository root:

```powershell
.\build.ps1 -GameDir "E:\SteamLibrary\steamapps\common\Probably Stolen"
```

The script tries to locate the game automatically, and tries the common .NET SDK locations if `dotnet` is not on `PATH`. You can also pass `-Dotnet "C:\path\to\dotnet.exe"`.

Output:

```text
dist\Outliner\Outliner.dll
dist\Outliner\manifest.xml
dist\Outliner\preview.png
dist\Outliner\README.md
dist\Outliner-2.3.0.zip
```

### Build and install locally

```powershell
.\build.ps1 -GameDir "E:\SteamLibrary\steamapps\common\Probably Stolen" -Install
```

This copies the package to:

```text
<game>\Mods\Outliner
```

Restart the game after replacing the DLL.

### Project layout

```text
src\Outliner\
  Outliner.csproj      netstandard2.1, references game assemblies
  ModEntry.cs            IMod entry point
  ModSettings.cs         ModConfig settings, palette, hotkey
  SearchController.cs    lifecycle, hotkey, refresh throttling
  SearchPanel.cs         draggable native search field on the inventory grid
  SearchDragHandle.cs    search box dragging
  SearchMatcher.cs       word-prefix matcher and visible-tag extraction
  HighlightController.cs search match state
  OutlineController.cs   single outline selection and lifecycle
  GridOutline.cs         grid-shape outline lifecycle and placement
  GridFrameGeometry.cs   feathered edge-band mesh and rounded/concave corners
  MachineOutputRules.cs  machine result/output panel rules
  EquippedTools.cs       ignores tools stored inside a toolbox
  PurifierSpriteController.cs empty-versus-filled purifier sprite state
  OutlineKinds.cs        unified outline priority and style helpers
  ItemOutline.cs         one item's contour/grid renderer
  OutlineOrder.cs        stable draw order for touching/crossing outlines
  SpriteOutline.cs       sprite-alpha contour outline
  WarningController.cs   power, stolen, contraband, durability, and empty-package detection
  FarmRiskRules.cs      farm/animal overnight risk detection
  MachineReadinessRules.cs machine overnight input readiness
  WarningStyle.cs        warning colours, labels, and flags
  WarningPreviewUI.cs    live warning/highlight/customer previews
  CustomerOutlineController.cs customer-want state and colour
  ServingVisibility.cs   hides non-customer outlines while serving a customer
  TabHighlighter.cs      multi-tab storage tab highlighting
  ColorPickerUI.cs       compact color field and popup picker
  ColorRowProximity.cs   continuous pointer-to-swatch proximity
  SmoothSwatchSize.cs    smooth swatch resize animation
  SettingsUI.cs          custom settings rows with one reset button per section
  PreviewUI.cs           1.5x random item preview
  PriorityListUI.cs      draggable single-outline priority list
  KeyCaptureBehaviour.cs key rebinding capture
  ShortcutHintUI.cs      search key in the shortcut overlay
  TabBorderBehaviour.cs  simple four-edge storage-tab border
package\
  manifest.xml
  preview.png
workshop\
  workshop_build.vdf.example
  publish.ps1
```

## Steam Workshop publishing

The game does not include an in-game Workshop publisher. Use **SteamCMD** with `workshop_build_item`.

You need:

- SteamCMD installed.
- A Steam account that owns Probably Stolen.
- The app ID: `4348910`.
- The packaged folder `dist\Outliner` and `dist\Outliner\preview.png`.

A VDF template is included at `workshop\workshop_build.vdf.example`. Edit the absolute Windows paths, then run a command like:

```powershell
steamcmd.exe +login YOUR_ACCOUNT +workshop_build_item "C:\path\to\workshop_build.vdf" +quit
```

SteamCMD prompts for the password and Steam Guard code in its console. The first upload uses:

```text
"publishedfileid" "0"
```

After the upload, SteamCMD prints the new published file ID. Put that number into the VDF and use it for every future update. The `workshop\publish.ps1` helper can build the package and generate the VDF:

```powershell
.\workshop\publish.ps1 `
  -SteamCmd "C:\steamcmd\steamcmd.exe" `
  -Username "YOUR_ACCOUNT" `
  -PublishedFileId "0" `
  -GameDir "E:\SteamLibrary\steamapps\common\Probably Stolen"
```

It creates `dist\workshop_build.vdf`, runs the upload, and leaves the VDF in place for inspection. Do not put your password in the script.

The Workshop preview should be 512x512 or larger and use the same PNG referenced by the VDF.

## Troubleshooting

### The mod does not appear in the Mods list

- Confirm the folder is `Probably Stolen\Mods\Outliner\manifest.xml` and `Outliner.dll`, not `Mods\Outliner\Outliner\...`.
- Confirm the manifest `ID` is `outliner`.
- Check `Player.log`:

  ```text
  %USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen\Player.log
  ```

  Look for `Outliner.dll`, `Harmony: ... method(s) patched`, and `Outliner enabled`.

### The mod is listed but disabled or refuses to load

- Local mods must be trusted in the Mods screen.
- If you rebuild the DLL, the file hash changes. Approve it again, or use the per-mod **Developer mode** while developing.
- A blocked trust-list entry is out of the mod's control.

### The search box is missing

- The box only exists while the main inventory is visible and the mod is enabled.
- It uses the game's `CustomUIManager` input prefab. If the game scene has no CustomUI manager, the mod logs a warning and cannot create the box.
- Press the configured hotkey once the emporium/inventory screen is active.

### The search box is off-screen

- Drag it by its background. It is clamped to the inventory grid while dragging.
- The position is saved automatically; drag it back if you move it off-screen.

### Typing `ttle` does not find Bottle

That is intentional. Search matches word prefixes only. Use `bott` or `bottle`. Typing the middle of a word such as `ttle` is intentionally not a match.

### The hotkey opens another menu

Another mod or the game console may use the same key. Choose a different key in **Toggle search**. F8 is the game's developer console when developer tools are enabled.

### `Enter` does something else

The mod intentionally ignores the toggle while a menu button or text field has focus. If you want search to open from anywhere, choose an F-key or Insert instead.

## Language support

Search matching works with localized item names and localized type-tag labels. Words are lowercased with the invariant culture and tokenized as Unicode letters/digits, so non-English item names can be searched. The English type tags under the item name still work too.

The mod's own settings labels are currently English-only; there is no separate mod localization file yet.

## Compatibility and safety

- Uses the game's supported `IMod` / `manifest.xml` loader.
- Uses the game's existing Harmony installation; no extra Harmony DLL is shipped.
- References game assemblies at build time only. No game assemblies are redistributed.
- Does not modify save data.
- Settings are stored as ordinary mod config JSON.
- Grid outlines are feathered UI meshes generated from the occupied cells of the item's current merged grid shape, so they follow L-shaped modules, irregular weapons and attached gun mods rather than their bounding rectangle. Contour outlines are generated from sprite alpha at runtime, with a GPU readback fallback for non-readable textures. The earlier contour implementation was inspired by **CustomerHighlight**; the live grid border uses the edge-band construction from **Client Demand Highlight**.

## Performance

- Mod initialization only loads settings and applies Harmony patches; it does not scan the store, load item sprites, or create item outlines.
- Warning and customer-wanted scans run only while the main inventory is visible, share one store-item snapshot, and are throttled. Disabled warning categories skip their detectors.
- Search rescans only while the search box is open with a non-empty query. Parsed search terms, color values, outline-priority ordering and the hotkey are cached.
- Grid-outline meshes are rebuilt only when the item shape, rect, thickness or rounding changes; color changes reuse the existing mesh. Contour silhouettes are cached by sprite and style.

## Credits

- Game: **Probably Stolen** by Questing Goose Studio.
- Contour/highlight reference: **CustomerHighlight** workshop mod.
- Grid-frame edge-band reference: **Client Demand Highlight** workshop mod.
- Built for the game's native mod loader and UI.
