---
title: Settings file
type: reference
summary: The keys of settings.json, their values and their defaults.
audience: [agent, human]
covers: [companion/Tf3Drpc.Core/*/Settings/**, companion/Tf3Drpc.Core/Serialization/General/**, companion/Tf3Drpc.App/Services/Settings/SettingsService.cs]
last_reviewed: 2026-12-27
status: current
---

# Settings file

`settings.json` in the [data folder](045-portable-operation.md#where-the-data-folder-is) is read and written with a source-generated `System.Text.Json` context.

It stores:

- The language (`"language"`: `"game"` or a language code).
- The [theme](065-settings-window.md#theme) of the settings window (`"theme"`: `"system"`, `"light"` or `"dark"`, case-sensitive, `"system"` by default).
- The [preset](../presence/005-presets-and-templates.md#presets) (`"preset"`: `"career"`, `"network"`, `"era"`, `"alternating"`, `"minimal"` or `"custom"`).
- The [custom templates](../presence/005-presets-and-templates.md#custom-templates-and-preview) (`"templates"` with `"details"`, `"state"` and `"hover"`).
- Whether the presence carries the [store button](../presence/005-presets-and-templates.md#store-button) (`"storeButton"`, a boolean, `false` by default).

An invalid value falls back to its default without resetting the others, whatever its JSON type (a `language`, `theme` or `preset` that isn't a string, a `storeButton` that isn't `true` or `false`, `templates` that isn't an object); a template over 512 characters is cut.
A missing or broken file means defaults; the app writes to a temporary file and renames it, so a crash can't leave a half-written file.
The rename is tried again for under a second while another program, such as a virus scanner, holds the file.
A save that was killed can leave `settings.json.<id>.tmp` beside the file, which nothing reads.
