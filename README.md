# Inventory Item Search

A Steam Workshop-compatible mod for **Probably Stolen** that finds inventory items by name or tag and draws a configurable glow outline around every match and every container that holds a match.

The mod uses the game's built-in mod loader and UI. It does not need BepInEx, MelonLoader, or any injected DLL.

## Features

- **Whole-word, case-insensitive search** over the visible item name and the type tags shown under it.
- **Tag search** using the same tags shown under the item name, for example `household`, `substance`, `alcohol`, `contraband`, `machine`, or `weapon`.
- **Recursive container highlighting**: if a matching item is inside a bag, box, or other container, every enclosing container is outlined too.
- **Storage-tab highlighting**: in multi-tab storage (for example an extended storage bay), the tab containing a match is tinted and outlined.
- **Glow outline**, not a flat border. Three contour layers fade outward from the configured color.
- **Native search box** anchored to the main inventory grid. The default is the bottom-left corner; the corner, offsets, and width are configurable.
- **Live filtering** while typing. `Escape` closes the search; `Enter` is the default toggle.
- **Color palette plus custom hex**: choose a ready-made color from the settings dropdown, or enter a custom `#RRGGBB` / `#RRGGBBAA` value.
- **Configurable hotkey** with a safe default. `Enter` is not a native gameplay binding, and the mod ignores it while a menu button or text field has focus.

## Search rules

Search is **whole-word and case-insensitive**. It deliberately does not match the middle of a word.

| Query | Item | Result |
| --- | --- | --- |
| `bottle` | Bottle | Match |
| `ttle` | Bottle | No match |
| `water pitcher` | Water Pitcher | Match (both words must be present) |
| `household` | Item with `HOUSEHOLD_GOOD` | Match |
| `substance` | Item with `SUBSTANCE` | Match |
| `filter` | Item with the `FILTER` type tag | Match |

Multiple words use **AND** semantics: every word must appear somewhere in the item's searchable name/tag data. The words do not need to be adjacent, so `pitcher water` matches **Water Pitcher**.

Search sources include:

- Visible item name, including a player-assigned custom name, such as `Water Pitcher`.
- **Only the type tags the game prints under the item name** in its tooltip. `CommonTooltipHelper.CreateItemTypeTooltip` iterates `GameItem.itemTypes`, so these are the same `[Machine] [Contraband]`-style tags shown in the item tooltip.
- Raw tag names (`HOUSEHOLD_GOOD`, `SUBSTANCE`, `MACHINE`, `CONTRABAND`, ...) and their localized display names.

State/tag fields that are not shown under the item name are intentionally **not** searched. The same applies to item features such as `Pinned`, descriptions, flavor text, prices, and numeric bookkeeping values.

## Installation

### Steam Workshop

1. Subscribe to the Workshop item.
2. Start the game and open the **Mods** screen.
3. Enable **Inventory Item Search**.
4. Restart the game if the loader asks for it.

The Workshop copy is loaded from the game's Workshop content folder automatically.

### Manual / local install

1. Download or build `ItemSearch-1.0.1.zip`.
2. Extract the `ItemSearch` folder into:

   ```text
   <Probably Stolen install>\Mods\ItemSearch
   ```

   The folder must contain `manifest.xml` and `ItemSearch.dll` directly:

   ```text
   Mods\
     ItemSearch\
       manifest.xml
       ItemSearch.dll
       preview.png
       README.md
   ```

3. Start the game, open **Mods**, enable **Inventory Item Search**, and restart if requested.
4. Approve/trust the local mod if the loader asks. Local mods are intentionally not auto-trusted.

Do not place the ZIP itself inside `Mods`; extract it first.

## Usage

1. Open the store/emporium and make sure the main inventory is visible.
2. Press **Enter** (default) to open the search box.
3. Type a whole word or several words, for example:

   ```text
   water
   household
   alcohol bottle
   machine contraband
   ```

4. Matches and their enclosing containers are outlined immediately.
5. Press **Enter** again or `Escape` to close the search. The query is cleared on close.
6. Clicking elsewhere does not close the box, so you can inspect or open a highlighted container while the search remains active.

The search box is attached to the main inventory grid and follows its position when the inventory is resized. It defaults to the bottom-left of the grid. If it covers items you want to click, move it with the settings.

## Settings

Open **Mods -> Inventory Item Search -> gear button**. Settings are saved to:

```text
%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen\ModConfigs\item_search.json
```

| Setting | Default | Notes |
| --- | --- | --- |
| Search box corner | Bottom left | Bottom left/right or top left/right of the main inventory grid. |
| Horizontal offset | 12 | UI pixels from the chosen corner. Negative values move outward. |
| Vertical offset | 12 | UI pixels from the chosen corner. Negative values move outward. |
| Search box width | 320 | 200-700 UI pixels. |
| Color palette | Custom (hex) | Ready-made glow colors shown in color in the dropdown. |
| Custom hex color | `#FFD24A` | Used when the palette is set to **Custom (hex)**. |
| Outline width | 2.0 | The three-layer glow scales with this value and the game's grid size. |
| Toggle search | Enter | Enter, F1-F12, Numpad Enter, Tab, Backquote, Insert, Home, End, Page Up/Down, Pause, Scroll Lock, or keypad arithmetic keys. |

The color palette is the visual way to choose a border color. The palette entries and the settings label show the actual color, and the search box outline previews it immediately after applying. Keeping the custom hex field means exact colors can still be shared or copied.

### Hotkey notes

- `Enter` is the default because it is not a native gameplay binding. The mod ignores it while a game text field is focused or a menu button is selected, which avoids accidentally opening search while submitting a menu.
- `Escape` always closes the search if it is open.
- Some other mods or the game's developer console use F-keys. If `Enter` conflicts with your setup, pick another key in the settings.
- The game's built-in developer console is **F8** when enabled; this mod does not use F8 by default.

## Developer mode

There are two unrelated things called "developer mode" in the modding UI:

1. **Per-mod Developer mode** in the Mods screen: this tells the game's mod loader to trust changes to that specific local mod folder. It is useful while rebuilding the DLL repeatedly, because you do not have to approve every new file hash. It does not enable cheats or the game console.
2. **The game's built-in developer tools** (`dev.txt` next to the executable, or `1dev.txt` for full tools): this enables the F8 console and F9 debug panel. The mod does not require this.

For normal play, leave both off. For active development, per-mod **Developer mode** can stay on for `ItemSearch`; it only affects trust for that folder.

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
dist\ItemSearch\ItemSearch.dll
dist\ItemSearch\manifest.xml
dist\ItemSearch\preview.png
dist\ItemSearch\README.md
dist\ItemSearch-1.0.1.zip
```

### Build and install locally

```powershell
.\build.ps1 -GameDir "E:\SteamLibrary\steamapps\common\Probably Stolen" -Install
```

This copies the package to:

```text
<game>\Mods\ItemSearch
```

Restart the game after replacing the DLL.

### Project layout

```text
src\ItemSearch\
  ItemSearch.csproj      netstandard2.1, references game assemblies
  ModEntry.cs            IMod entry point
  ModSettings.cs         ModConfig settings, palette, hotkey
  SearchController.cs    lifecycle, hotkey, refresh throttling
  SearchPanel.cs         native search field attached to inventory grid
  ItemSearchMatcher.cs   whole-word matcher and visible-tag extraction
  HighlightController.cs frame lifecycle
  TabHighlighter.cs      multi-tab storage tab highlighting
  BorderFrame.cs         three-layer glow contour
  OutlineGeometry.cs     footprint contour extraction
  OutlineSegment.cs      contour segment data
  Patches.cs             Harmony patches for EmporiumEntry / GameItemElement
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
- The packaged folder `dist\ItemSearch` and `dist\ItemSearch\preview.png`.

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

- Confirm the folder is `Probably Stolen\Mods\ItemSearch\manifest.xml` and `ItemSearch.dll`, not `Mods\ItemSearch\ItemSearch\...`.
- Confirm the manifest `ID` is `item_search`.
- Check `Player.log`:

  ```text
  %USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen\Player.log
  ```

  Look for `ItemSearch.dll`, `Harmony: 5 method(s) patched`, and `Item Search enabled`.

### The mod is listed but disabled or refuses to load

- Local mods must be trusted in the Mods screen.
- If you rebuild the DLL, the file hash changes. Approve it again, or use the per-mod **Developer mode** while developing.
- A blocked trust-list entry is out of the mod's control.

### The search box is missing

- The box only exists while the main inventory is visible and the mod is enabled.
- It uses the game's `CustomUIManager` input prefab. If the game scene has no CustomUI manager, the mod logs a warning and cannot create the box.
- Press the configured hotkey once the emporium/inventory screen is active.

### The search box is off-screen

- Set the corner and offsets in the mod settings. Negative offsets move the box outward; positive offsets move it inward.
- The search box is attached to the main inventory grid and follows resizing.

### Typing `ttle` does not find Bottle

That is intentional. Search matches whole words only. Use `bottle` or `bottle water`. Partial-word matching was removed by request.

### The hotkey opens another menu

Another mod or the game console may use the same key. Choose a different key in **Toggle search**. F8 is the game's developer console when developer tools are enabled.

### `Enter` does something else

The mod intentionally ignores the toggle while a menu button or text field has focus. If you want search to open from anywhere, choose an F-key or Insert instead.

## Compatibility and safety

- Uses the game's supported `IMod` / `manifest.xml` loader.
- Uses the game's existing Harmony installation; no extra Harmony DLL is shipped.
- References game assemblies at build time only. No game assemblies are redistributed.
- Does not modify save data.
- Settings are stored as ordinary mod config JSON.
- The outline contour approach is inspired by the workshop mod **CustomerHighlight**.

## Credits

- Game: **Probably Stolen** by Questing Goose Studio.
- Contour/highlight reference: **CustomerHighlight** workshop mod.
- Built for the game's native mod loader and UI.
