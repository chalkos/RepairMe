# RepairMe

## Verification

- `make build` builds the plugin; `make test` runs the unit tests; `make lint` checks style and fails on warnings.
- The plugin references `RepairMe.Analyzers` only when `EnforceConstants=true`, which the `make` targets pass. The
  plugin repository builds `RepairMe.csproj` alone and cannot restore the analyzer's packages, so `make build-plain`
  builds without the analyzer to confirm the plugin still builds that way.
- `make ci` runs everything CI runs.
- Game data tests skip unless `REPAIRME_GAME_PATH` points at the game's `sqpack` folder.

## UI pipelines

The UI pipelines (`RepairMe/UI/Pipelines/`) are a layer over Dalamud's windowing, not a replacement. Settings and
debug windows are `DeclarativeWindow`s and overlays are `OverlayItem`s; both are Dalamud `Window`s registered through
`WindowRegistry` in the plugin's `WindowSystem`. Callers describe windows and overlays declaratively without
referencing ImGui or Dalamud UI types, so when the UI API changes only the pipeline internals change.

The internals use ImRaii wherever it provides a scope (tab bars, tab items, collapsing headers, tables, combos, item
width, tooltips, child regions, style and colour pushes), Dalamud font handles for scaled text, and Dalamud's
ImGuiComponents for icon buttons and toggle switches. Everything else is a thin wrapper over a plain ImGui call:
sliders, drags, text input, the colour editor, buttons, selectables, text, spacing and table rows. Dalamud has no
equivalent for these.

Rules for callers (`RepairMe/UI/PluginUi*.cs`):

- Build window content with `UiItem`; add a pipeline item or option rather than calling ImGui directly.
- ImGui `##id` label suffixes are the one ImGui convention callers use. IDs, table keys and grid keys are kebab-case
  and prefixed by their tab or window: `cond-`, `sb-`, `missing-`, `other-`, `header-`, `debug-`.
- Value items and buttons persist by default: the window commits edits once no item is active. Pass
  `persist: false` for session-only state.
- Read per-frame UI state through `UiFrame`. Game calls (sounds, general actions) go through `GameActions`.
- Window- and setting-specific presets (`PositionRow`, `ScaleDrag`, ...) stay private to the partial that uses them;
  `UiItem` stays free of RepairMe settings.

## Constants

- Every constant lives in `RepairMe/RepairMeConstants.cs`, grouped by domain. Add one only when the value cannot be
  computed; write derived values as expressions of the constants they come from.
- Both projects import the class with a global `using static`, so code writes `Group.Name` (`Equipment.FullPercent`,
  `Layout.DragChars`). Never alias or qualify `RepairMeConstants`. A group name must not clash with a type the code
  imports (hence `Layout`, not `Window`).
- `RepairMe.Analyzers` enforces this in the `make` builds, and `make lint` fails on its warnings:
  - RM0001: a `const` outside the constants class.
  - RM0002: a numeric literal outside it, except 0, 1, 2, 0.5 (and -1), enum values, attribute arguments, and
    field or property defaults on `[Serializable]` types, which are the saved settings' defaults.
  - RM0003: a `static readonly` field initialised from literals outside it.
  - RM0004: an alias or qualified reference to `RepairMeConstants`.

## Layout and conventions

- Folders are domains: `Equipment/` (gear data and metrics), `Alerts/` (what counts as a problem), `Configuration/`
  (saved settings and position profiles), `UI/` (the `PluginUi` partials only) and `UI/Pipelines/` (the generic
  layer). The root holds the entry point, constants and `GameActions`. Tests mirror this tree.
- Every type is in the single `RepairMe` namespace whatever its folder; do not add folder namespaces.
- `PluginUi` partials: `PluginUi.cs` (lifecycle and the frame loop), `.Settings`, `.Debug`, `.Overlays`, `.Alerts`,
  `.Dtr`, `.Commands`. A field used by one partial is declared in that partial; shared state lives in `PluginUi.cs`.
  A type used by one partial is nested in it.
- Files group a feature, not one type each; name the file after the feature.
- Types are internal unless Dalamud needs them public (the plugin entry point and the saved configuration types).
- Private fields are `_camelCase`; the configuration is `_config` everywhere.
- Log messages are sentence case without a `[RepairMe]` prefix; Dalamud's logger already tags the plugin.
- Every alert goes through `AlertEvaluator`, which reports activation changes as `AlertState`; sounds play on
  activation.
