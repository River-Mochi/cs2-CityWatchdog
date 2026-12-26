# City Watchdog — declutter & stay informed

City Watchdog helps you **hide visual noise, watch active city problems, and jump to trouble spots fast**.

It can hide/show vanilla alert icons, road names, City and Park District names and markers, one-way road arrows, cursor and tool tooltips, and more. It also adds a small Mini HUD with live alert counts so you can keep building without keeping the full panel open.

## Key things it does

| In-city feature | What it helps with |
|-----------------|-------------------|
| **Main alert panel** | Show/hide alert icons by category, by row, or all at once |
| **Toggle All** | 1-click or hotkey to hide/show normal notification icons |
| **Panel sorting** | Click the panel title or sort icon to cycle through A–Z, Z–A, and Active Alerts |
| **Compact panel** | Scroll through long lists with the toolbar kept accessible; drag the title or bottom grip to move the panel |
| **Blue star favorites** | Mark alert rows with a blue star so they can appear in the Mini HUD |
| **Mini HUD** | A small draggable alert counter bar using Top Active or Favorites mode |
| **Jump to problem** | Click active counts or Mini HUD icons to jump to matching buildings/problems |
| **District controls** | Independently hide/show City and Park District names and markers globally |
| **Road controls** | Hide/show road names and one-way road arrows while building |
| **Tooltip control** | Use the [i] button to hide/show cursor and tool tooltips, including placement warnings; menu hover tooltips remain visible |
| **Bigger Game UI** | Quickly toggle the game's Interface Scaling option when you want bigger panels and text |
| **Bottom-bar info** | Extra money and population details on hover, without opening Info Views |

## District visibility

- Use the separate district name and marker buttons to hide both City and Park District labels or markers globally.
- Blue means both district types are hidden; click to show both.
- The buttons sync with vanilla and Mochi's Hover Colors. A yellow ring and bottom bar mean mixed visibility; click to show both.
- Vanilla has no both-hidden mode. CWD hides the remaining markers when both controls are off.
- Visibility preferences are remembered between game sessions and cities, independently of alert presets and Show All / Hide All.

## Mini HUD Quick Start

The Mini HUD can show either:

- **Top Active** alerts: highest current alert counts.
- **Favorites**: alert rows you marked with the **blue star** in the main panel.

The Quick Start button sets the Mini HUD to:
- Curated blue-star rows pre-selected.
- Favorites mode, 5 icons, horizontal layout, draggable placement, 100% size, dark panel
- zero-count icons hidden

## Good to know

- Open the main panel using the top-left Paw icon.
- Active Alerts lists alerts that had a nonzero count when entering the view; counts continue to update.
- Presets 1 and 2 save alert checkboxes and Blue Star favorites. Click to load; hold 1 second to save. Re-save older presets to include favorites.
- Current Blue Stars are automatically saved, even without using a preset.
- City Watchdog hides or shows icons. It does **not** fix the underlying city problem.
- Safe to remove; no Harmony patches.
- The optional **Leveling Building** row is a positive status icon, not a normal problem alert.
- Toggle All skips optional rows like Leveling Building, so they stay manual.
- Mini HUD and active counts are for finding problems faster, not changing city simulation.

## Hotkeys

Default hotkeys:

- **Shift + N** — open/close the main panel
- **N** — toggle normal alert icons on/off
- **\\** — hide/show road names

- **Unassigned by default** — hide/show cursor and tool tooltips (also available via the [i] button)

Any Hotkey can be changed in the game Options menu.

## Future plans

- Optional Day/Night title-bar integration with the separate **Day-Night No Flash** mod (planned; not part of this release).

## Map Editor helpers

The full notification panel stays city-only. In Editor mode, your same **Open/Close panel** hotkey opens a compact **Editor Quick Controls** instead, with:

- **Bigger Game UI** — turn Interface Scaling on or off
- **Road Names** — hide/show map road labels
- **1-way Arrows** — show/hide directions without opening a road tool
- **Tool Tooltips** — hide/show cursor and tool tooltips

## Supported Languages
English, French, Spanish, German, Italian, Japanese, Korean, Polish, Portuguese (Brazil), Portuguese (Portugal), Simplified Chinese, Traditional Chinese, Thai, Vietnamese, Turkish.

## License and credits

City Watchdog's original source code is licensed under **GPL-3.0-or-later with the Cities: Skylines II Linking Exception**. See [LICENSE](LICENSE) and [LICENSE-EXCEPTION](LICENSE-EXCEPTION).

Shared utilities and reusable scripts retain their MIT license; see [LICENSE-MIT](LICENSE-MIT). Third-party materials, game/toolchain declarations and artwork retain their applicable terms. Previously released MIT versions remain under their original license.

Notices inspired by the original City Controller by Mbyron26. See the [Paradox Mods page](https://mods.paradoxplaza.com/mods/144908/Windows) for full credits.
