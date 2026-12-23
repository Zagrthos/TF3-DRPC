# gui.layers.layer_react_util

Definition file: `base/tealdef/gui/layers/layer_react_util.d.tl` (in the game folder).

__DEPRECATED__ use makeGradientColors instead

Shared building blocks of the map layers: gradient legend colors, town rating and demand HUD icons, filtered entity tooltips, legend containers and fallback colors for a `LayerConfig`.

## LayerReactUtil (record)

```teal
global record LayerReactUtil
```
Load: `local layer_react_util = ug_require "::/gui/layers/layer_react_util.tl" as LayerReactUtil`

Shared helpers of the map layers.

if labels are set to nil they get iterative (numbered from 1 to #(colors * numberOflevels)), use {} to have no label
- `makeGradientColors : function(colors : {Vec4f}, numberOfLevels : integer) : {Vec4f}`  (call as `layer_react_util.makeGradientColors(…)`)
    - used 3x in the base game, e.g. `base/content/gui/gui/entity_window/town/town.tl:97`: `gradientColors = layer_react_util.makeGradientColors(passengerTransportColor, cargoColor.numBuildingLevels),`
- `buildMouseEmissionInfo : function(Engine.Component.EmissionGrid.Type) : TreeNodeId`  (call as `layer_react_util.buildMouseEmissionInfo(…)`): Builds a "Mouse Position Info" checkbox that, when ticked, shows the current and average emission at the mouse position, raw and in dB.
    - notes: Must be called inside a recipe function (uses React state and `onStep`).
- `TownRatingHudIcon : Recipe2<string, Engine.Entity>`: HUD icon recipe that shows a town's name and a rating bar for one rating; parameters are the rating key and the town entity.
    - notes: Rating keys used by the base game: `"traffic_congestion"`, `"people_happiness"`, `"cargo_delivery"`, `"noise"`, `"pollution"` (from `town_util.getAllRatings()`). Returns nothing for entities without a `TOWN` component.
- `TownDemandsHudIcon : Recipe<Engine.Entity>`: HUD icon recipe that shows a town's name and its residential, industrial and commercial cargo supply against demand.
- `makeFilteredSelectorTooltips : function(selectedEntityRef : ReactRefT<Engine.Entity>, preFilter : {Engine.ComponentType}, persistingEntity2NotificationRef? : ReactRefT<{Engine.Entity : {integer}}>) : TreeNodeId`  (call as `layer_react_util.makeFilteredSelectorTooltips(…)`): Creates an action tooltip with the default entity tooltip, limited to entities with one of the given component types.
    - param `selectedEntityRef`: Reference that holds the hovered or selected entity.
    - param `preFilter`: Component types to show tooltips for, usually the layer's `getHudIconPreFilter()`.
- `LayerLegendWrapper : Recipe<LayerLegendWrapperParam>`: Box layout around a layer's legend or window content; all layer recipes wrap their content with it.
- `LayerLegendFakeWindow : Recipe<LayerLegendFakeWindowParam>`: Shows a layer legend styled like a window (class `fake-builtin-window`) without being a window; the town window uses it for its layer views.
    - used 1x in the base game, e.g. `base/content/gui/gui/entity_window/town/town.tl:148`: `item = layer_react_util.LayerLegendFakeWindow(param),`
- `createDefaultFallbackColor : function(surface : GResColor, details : GResColor, overwriteMapSurface? : boolean, overwriteMapDetails? : boolean) : LayerConfig.ColorPassFn.FallbackColor`  (call as `layer_react_util.createDefaultFallbackColor(…)`): Creates the fallback color of a layer's color pass, used for everything that no specific painter colors.
    - param `surface`: Color for terrain, water and other surfaces.
    - param `details`: Color for edges, nodes and parallel strips.
    - param `overwriteMapSurface`: Passed to `BaseColor.fromColor` for the surface color.
    - param `overwriteMapDetails`: Passed to `BaseColor.fromColor` for the details color.
    - returns: A new `LayerConfig.ColorPassFn.FallbackColor`.

    ```lua
    colorPassFn.fallbackColor = layer_react_util.createDefaultFallbackColor(layerColors.Noise.Fallback.Surface, layerColors.Noise.Fallback.Details)
    ```

    - used 8x in the base game, e.g. `base/content/gui/gui/construction/construction_react_util.tl:612`: `colorPassFn.fallbackColor = layer_react_util.createDefaultFallbackColor(layerColors.Construction.Fallback.Surface, layerColors.Construction.Fallback.Details)`

### LayerReactUtil.LayerLegendWrapperParam (record)

```teal
record LayerLegendWrapperParam
```

Parameter of `LayerLegendWrapper`.

- `content : TreeNodeId`: Node to wrap.

### LayerReactUtil.LayerLegendFakeWindowParam (record)

```teal
record LayerLegendFakeWindowParam
```

Parameter of `LayerLegendFakeWindow`.

- `title : string`: Optional title shown above the legend.
- `legendRecipe : Recipe0`: Legend recipe to show, e.g. `LayerTraffic.Legend`.
