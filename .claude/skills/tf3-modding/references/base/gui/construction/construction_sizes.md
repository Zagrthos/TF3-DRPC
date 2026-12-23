# gui.construction.construction_sizes

Definition file: `base/tealdef/gui/construction/construction_sizes.d.tl` (in the game folder).

## ConstructionSizes (record)

```teal
global record ConstructionSizes
```
Load: `local construction_sizes = require "::/gui/construction/construction_sizes.lua" as ConstructionSizes`

Shared widths for construction panels and windows.

- `InfoPanelCalloutWidth : number`: Width of the callout on the construction information panel.
    - used 2x in the base game, e.g. `base/content/gui/gui/construction/construction.css.lua:16`: `local calloutBaseWidth = construction_sizes.InfoPanelCalloutWidth`
- `ParamsWindowWidth : number`: Width of the construction parameter window.
    - used 3x in the base game, e.g. `base/content/gui/gui/construction/construction.css.lua:658`: `minSize = { construction_sizes.ParamsWindowWidth, -1 },`
