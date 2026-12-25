# RepairMe

Plugin for XivLauncher/Dalamud that helps you notice when your gear needs to be repaired. It shows the condition of your most-damaged piece of gear and alerts when it's getting low.

## Commands

- `/repairme` - opens the config window
- `/repairme condition [bar|percent|alert [low|critical|repairable]]` - toggles condition elements (no argument toggles all of them)
- `/repairme spiritbond [bar|percent|alert]` - toggles spiritbond elements (no argument toggles all of them)
- `/repairme missing [alert]` - toggles the missing-gear alert

## Features

- Display a bar that shows the condition of your most broken item, and near it a number showing the exact condition percentage
    - Can display only the bar, only the percentage, or none (to only show alerts)
    - Bar size & orientation are configurable
    - Percentages are rounded down, so anything under 100% never reads as 100%
- Display alerts (text) when the condition is low or critical (condition low and critical thresholds are configurable), or optionally whenever any equipment is below 100% ("repairable")
    - Alerts can be positioned independently of the condition bar, or even hidden completely
    - Alert and label text can be scaled, and each alert can play a configurable sound effect
- Display an alert when a slot your job expects to be filled is empty (off-hand is only expected for jobs that use one)
    - The alert waits about 2 seconds, so swapping gear on a job change doesn't trigger it
- Spiritbond display can be limited to items above a minimum item level
- Optional server info bar (DTR) entries show the lowest condition and highest spiritbond, with the affected slot in the tooltip.
  Both are off by default. Enable either entry in RepairMe or Dalamud's server info bar settings.
- Characters can be given alternative condition thresholds (Shift+Click the X in the list to remove one)
- Bar and alerts are clickthrough, but can be moved by unlocking them in the config. When unlocked they will have a red background showing the draggable area (lock them to hide the red background)
- With the config open, testing mode simulates different gear condition percentages to allow adjusting the colors without the need to equip gear with lower condition
- Almost all text and background colors can be configured
- Settings are organized in tabs, and a debug window shows the scanned equipment data

## Development

Run `make help` to list the targets. The common ones:

- `make build` - build the plugin
- `make build-plain` - build the plugin without the constants analyzer, as the plugin repository does
- `make test` - run the unit tests
- `make lint` - check code style and fail on compiler warnings
- `make validate-workflows` - lint the GitHub Actions workflows with actionlint (uses a local `actionlint`, or podman/docker)
- `make ci` - everything CI runs

Building and testing need a Dalamud install. Set `DALAMUD_HOME` to its dev folder, or run `make fetch-dalamud DALAMUD_HOME=/some/folder` to download one. If `dotnet` is not on your `PATH`, pass `DOTNET=/path/to/dotnet`.

## Changelog
* v2.1.1
  * condition and spiritbond DTR entries start hidden on install or upgrade. Visibility stays in sync between RepairMe and Dalamud
  * DTR label settings appear only when the corresponding entry is enabled. Saved label preferences are preserved
* v2.1.0
  * overlays hide during the idle camera (hide when occupied)
  * bars draw to their own window instead of the background draw list, so other plugins can layer around them
  * settings text boxes and the window size follow Dalamud's font size
  * alert sounds no longer leak a window per sound
  * settings are saved once an edit finishes instead of on every frame or keystroke
  * position copy and undo behave correctly
  * job abbreviations, off-hand rules and equipment slot indices come from the game data
  * the equipped container is read as 14 slots, leaving the soul crystal out of condition and spiritbond figures
  * crafters and gatherers expect their off-hand tool only from the level it can be equipped
  * off-hand detection follows the game data, so jobs added later, such as the Beastmaster, work without code changes
  * the debug window shows the game UI state, active condition flags and equipped container size
  * every constant lives in one file, enforced by a build analyzer
* v2.0.1
  * bar overlays no longer draw when their window is not visible
  * overlay windows, tabs, tables, tooltips and icon buttons are always ended and their styles restored, even if drawing throws
  * the alternative threshold character list is drawn through the window items instead of calling ImGui directly
* v2.0.0
  * add alert for repairable equipment (below 100%)
  * add alert for empty equipment slots, based on the current job (delayed about 2 seconds so job changes don't trigger it)
  * add server info bar (DTR) entries for condition and spiritbond
  * add alert and label scaling, optional overlay labels and per-alert sound effects
  * add minimum item level filter for spiritbond
  * add `/repairme` subcommands to toggle elements from chat
  * add a tabbed settings window and an expanded debug window
  * alerts can always be positioned while "Move UI" is on, even when not triggered
  * configurations are migrated: the low and critical alert positions are now a single position (the old low alert position is kept)
  * equipment scanning no longer uses a background thread or cached game pointers
  * percentages are rounded down instead of to the nearest value
  * add unit tests for the alert, equipment and configuration logic
  * add a Makefile and a CI workflow that builds, tests and lints
* v1.0.1.22
  * settings window render optimization
* v1.0.1.21
  * update for dalamud 15.0.0
* v1.0.1.18
  * update for patch 7.2
* v1.0.1.17
  * update for api11 and patch 7.1
* v1.0.1.16
  * update for .net8, api 10 and Dawntrail
* v1.0.1.15
  * update for api 9
* v1.0.1.14
  * update to .net7 and api 8
* v1.0.1.13
  * remove dependency on XIVCommons
* v1.0.1.12
  * update to .net6 and api 7
* v1.0.1.11
  * add an alternative alert config that can be linked to specific characters
* v1.0.1.10
  * fix startup problem
* v1.0.1.9
  * disable in PvP zones
  * hide during mid-fight cutscenes
  * fix position settings in some situations (thanks dlt111 for the help debugging this!)
* v1.0.1.8
  * fix a wrong spiritbond marker at 0% that was showing for equipment slots that have no item 
* v1.0.1.7
  * fix "clicking condition/spiritbond alerts" for non-english clients
* v1.0.1.6
  * new option: bar border (size and color)
  * fix "display spiritbond of all items" for right-to-left and bottom-to-top orientations  
  * new debug window
* v1.0.1.5
  * new option: clicking condition/spiritbond alerts opens repair/extract materia UI
  * new option: plugin UI is now hidden when player is occupied
* v1.0.1.4
  * bugfix: checkboxes to hide decimal and percentage are working correctly now
* v1.0.1.3
  * new option: display spiritbond of all items in the bar (color can be changed)
  * new option: hide % sign in percentage labels
  * new option: hide decimal digits in percentage labels
  * new option: show both least and most spiritbonded items in the percentage label
  * new option: adjust bar corner roundness
* v1.0.1.2
  * If coming from v1.0.0.5 or below, your position settings will not be reset (apologies and thanks to the beta testers)
  * Drag&drop is now supported again
  * The condition alerts (low/critical) can again be positioned separately
  * Attempt to force alerts/bars/percentages to display inside the game window
  * Improved readability of config window
* v1.0.1.1
  * attempt to make it clear how to move things around
* v1.0.1.0
  * WARNING: all bar/alert/percentages positions will be reset
  * replaced drag&drop positioning with X/Y precise sliders
  * widget position is now bound to resolution
    * the plugin will remember where you positioned the widgets across different resolutions 
    * if you change the window size/resolution you'll need to re-position everything
      * there's also an option (bottom of config window) to copy position settings from another resolution
* v1.0.0.5
  * set api6 (no code changes)
* v1.0.0.4
  * set api5 (no code changes)
* v1.0.0.3
  * Now supports more than 100% condition
* v1.0.0.2
  * Fix `System.AccessViolationException` in `GetConditionInfo()`
    * shouldn't crash on logout/disconnect anymore
* v1.0.0.1
  * No longer version zero!
  * New config: bar orientation
    * Left to right by default (as it was in previous versions)
    * Mirror effect can be obtained by selecting "Right to left"
  * Disabled docking for bars, percentages and alerts
    * This fixes a bug that happened when resizing one of those components while docked without "Move UI" turned on. These minimalistic widgets arent meant to be docked anyway, so no more of this dirty docking business.
* v0.2.0.4
  * Disable inputs for colors only on the config window (was disabling globally)
  * Config window can now be collapsed without errors
* v0.2.0.2
  * Try to have images shown in Dalamud
* v0.2.0.1
  * Fix loading configuration
* v0.2.0.0
  * Upgrade to Dalamud API4