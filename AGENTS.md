# RepairMe

## Verification

- `make build` builds the plugin; `make test` runs the unit tests; `make lint` checks style and fails on warnings.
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
- ImGui `##id` label suffixes are the one ImGui convention callers use; IDs follow `##<tab>-<name>`.
- Value items and buttons persist by default: the window commits edits once no item is active. Pass
  `persist: false` for session-only state.
- Read per-frame UI state through `UiFrame`; play sounds through `AlertSound`.
