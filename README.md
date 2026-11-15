# Outliner

Author: **PtrkPtrk**

A Steam Workshop-compatible mod for **Probably Stolen** that finds inventory items by name or tag and draws a configurable solid outline around every match, every container that holds a match, and the storage tab containing it. It also flags machines with insufficient energy, exposed stolen or contraband items and their containers, items with zero durability, and empty small item packages.

The mod uses the game's built-in mod loader and UI. It does not need BepInEx, MelonLoader, or any injected DLL.

## Features

- **Word-prefix, case-insensitive search** over the visible item name and the type tags shown under it. Typing `bott` already finds **Bottle**.
- **Tag search** using the same tags shown under the item name, for example `household`, `substance`, `alcohol`, `contraband`, `machine`, or `weapon`.
- **Recursive container highlighting**: if a matching item is inside a bag, box, or other container, every enclosing container is outlined too.
- **Storage-tab highlighting**: in multi-tab storage (for example an extended storage bay), the tab containing a match gets a simple four-edge border; the currently open tab keeps its normal styling.
- **Solid sprite outline**: generated from the item sprite's alpha, with a small transparent gap, so it follows the actual art instead of the rectangular inventory slot. Outlines stay above the items in their own window, below other overlapping windows, and move with the window.
- **Draggable native search box** anchored to the main inventory grid. Grab its background and drag it anywhere, including outside the grid; the position is saved.
- **Input-safe overlay**: while the pointer is over the search box, item dragging, selection, and item tooltips beneath it are suppressed.
- **Live filtering** while typing. `Escape` closes the search; `Enter` is the default toggle.
- **Actionable warning badges and outlines**, always active while the store inventory is open:
  - **No energy** (amber empty-battery badge): a powered-on machine whose local cell or share of the power pool cannot cover its next work cycle. The warning also appears on every enclosing container.
  - **Stolen** (rose masked-thief badge): a stolen item with heat that security can currently find. The item and every enclosing container are outlined.
  - **Contraband** (red police-badge badge): contraband that security can currently find, again including every enclosing container.
  - **Broken / empty** (coral cracked-gear icon): an item whose real durability has reached zero, or a small item package such as a tablet bottle, seed packet, test-strip vial or beer case that has no contents left.
- **Search has visual priority**: search rings sit closest to the item art, warning rings nest outside them, and search rings are explicitly kept above warning rings. Warning icons stay in the item's top-right corner, inset from the outline.
- **Per-warning appearance controls**: each warning has its own colour, whole-number width, outline toggle, and icon toggle in the Mods settings.
- **Hidden items stay safe**: items inside secret stashes, inside the closed wallpaper hole, or behind a lock are not treated as exposed. The wallpaper-hole contents start warning only while the poster is pulled open, matching the game's security-search reachability.
- **Interactive color swatches plus custom hex**: 16 actual presets. The hovered swatch grows most, nearby swatches grow less, and the selected swatch gets a contrasting outline; the custom hex field mirrors the chosen color.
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

Warning icons and outlines are independent of the search box and remain visible during normal play. If an item is both a search match and a warning target, the search ring stays closest to the art and above the warning rings; the warning badge row stays in the top-right corner.

The search box is attached to the main inventory grid and defaults to the bottom-left of the grid. Click and drag its dark background to move it anywhere on the inventory. Its position is saved automatically in the mod config.

## Settings

Open **Mods -> Outliner -> gear button**. Settings are saved to:

```text
%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen\ModConfigs\outliner.json
```

| Setting | Default | Notes |
| --- | --- | --- |
| Search box position | Bottom left | Drag the search box background or magnifier to move it. The position is saved automatically. |
| Search box width | 320 | Slider range; a game-styled preview appears below at 1.5x scale and updates while dragging. |
| Color | White | Click an actual color swatch. The hovered swatch grows most, nearby swatches grow progressively less, and the selected swatch is outlined. |
| Custom hex color | `#FFFFFF` | Selecting a swatch writes its hex here; typing a valid hex updates the field preview. |
| Outline width | 1 px | Whole-number width from 1 to 6. The value beside the slider shows the current width; the item preview below it updates with it. |
| Warning outline | On | Per warning: enable or disable its outline ring. |
| Warning width | 1 px | Per warning: whole-number outline width from 1 to 6. |
| Warning color | Category colour | Per warning: hex colour used for both the outline and the icon. |
| Warning icon | On | Per warning: enable or disable its top-right badge. |
| Toggle search | Enter | Click the key button, then press the key you want. The current mapping is shown on the button. |

The color row is a row of actual square color swatches. Pointer proximity is sampled continuously across the row, so moving between two colours does not flicker: the nearest swatch grows most, neighbours grow by decreasing amounts, and the row has a fixed height. Swatches stay bottom-aligned, expand only upward/sideways, keep a 1:1 ratio, and the selected colour has a contrasting outline. Clicking it writes the hex value into the custom field immediately; the field text and border use that color live. Below the outline-width slider there is an item preview based on the actual in-game item rectangle, enlarged 1.5x and rotated clockwise when it is taller than wide, with the generated outline composited in. The preview reserves the maximum outline space, so changing outline width does not move the controls below, and it draws from a wider pool of small items. Each individual setting has its own square cycling-arrow reset button.

### Warning meanings

| Badge | Meaning | What is marked |
| --- | --- | --- |
| Amber empty battery | Machine cannot cover its next work cycle | The machine and all enclosing containers |
| Rose masked thief | Stolen item with heat, currently exposed | The item and all enclosing containers |
| Red police badge | Contraband, currently exposed | The item and all enclosing containers |
| Coral cracked gear | Real durability is zero, or a small item package is empty | The item itself |

An item can carry more than one icon. Up to two icons share a top-right row; three or four use a compact two-by-two cluster. Each icon uses only its warning colour; negative details are transparent cut-outs, so there is no white or black in the icon itself. Icons are inset from the outline and drawn on top, so they stay recognizable even when the two are close. Search rings are always placed inside the warning rings and brought to the top. Switching storage tabs refreshes all rings and icons immediately, so nothing remains on the previous tab. The four warning styles can be changed independently in **Mods -> Outliner**: colour, whole-number width, outline on/off, and icon on/off. Width sliders snap to steps and show the current value as `1 px`, `2 px`, and so on. Outlines default to `1 px`.

"Exposed" follows the game's security search rules. Items are not flagged while they are hidden (`ITEM_HIDDEN_TAG`), inside a smuggler bay / secret stash, behind a lock, in a locked container, or in the wallpaper hole while the poster is closed. Pulling the poster open makes the hole contents searchable, so their warnings appear.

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
  HighlightController.cs outline lifecycle
  SpriteOutline.cs       solid sprite-silhouette outline and nested warning rings
  WarningController.cs   power, stolen, contraband, and durability detection
  WarningOverlay.cs      per-item warning rings and top-right badges
  WarningStyle.cs        warning colours and generated pixel icons
  TabHighlighter.cs      multi-tab storage tab highlighting
  ColorPickerUI.cs       color swatches and custom hex field
  ColorRowProximity.cs   continuous pointer-to-swatch proximity
  SmoothSwatchSize.cs    smooth swatch resize animation
  SettingsUI.cs          custom settings rows with per-setting reset buttons
  PreviewUI.cs           1.5x game-sized outline preview
  KeyCaptureBehaviour.cs key rebinding capture
  ResetIcon.cs           generated square reset icon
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

  Look for `Outliner.dll`, `Harmony: 12 method(s) patched`, and `Outliner enabled`.

### The mod is listed but disabled or refuses to load

- Local mods must be trusted in the Mods screen.
- If you rebuild the DLL, the file hash changes. Approve it again, or use the per-mod **Developer mode** while developing.
- A blocked trust-list entry is out of the mod's control.

### The search box is missing

- The box only exists while the main inventory is visible and the mod is enabled.
- It uses the game's `CustomUIManager` input prefab. If the game scene has no CustomUI manager, the mod logs a warning and cannot create the box.
- Press the configured hotkey once the emporium/inventory screen is active.

### The search box is off-screen

- Drag it by its background or magnifier icon. It is clamped to the inventory grid while dragging.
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
- Item outlines are generated from the sprite alpha at runtime, with a GPU readback fallback for non-readable textures. An earlier contour-based implementation was inspired by the workshop mod **CustomerHighlight**.

## Credits

- Game: **Probably Stolen** by Questing Goose Studio.
- Contour/highlight reference: **CustomerHighlight** workshop mod.
- Built for the game's native mod loader and UI.
