# gui.menu.mod_selector_page

Definition file: `base/tealdef/gui/menu/mod_selector_page.d.tl` (in the game folder).

## ModSelectorPage (record)

```teal
global record ModSelectorPage
```

- `ModSelectorPage : RecipeWithApi<IMenuPageParam, ModSelectorPageApi>`
- `ModPresetWindow : Recipe<ModPresetWindowParams>`

### ModSelectorPage.ModSelectorPageApi (record)

```teal
record ModSelectorPageApi
```

- `resetFilters : function()`
- `setFilterMissing : function(showOnlyMissing : boolean)`

### ModSelectorPage.ModSelectorParam (record)

```teal
record ModSelectorParam
```

- `activeModsState : ReactStateT<{string}>`
- `savegameMods : {string}`
- `savegameModDescs : {Mod.GameModDesc}`
- `activeModsParamsState : ReactStateT<{string : {string : integer}}>`
- `configDictState : ReactStateT<{{string, string}}>`
- `savegameNameState : ReactStateT<SavegameReactUtil.SelectedSavegame>`
- `back : function(mods : {string}, modParamsBack : {string : {string : integer}}, initialConfigDict : {{string, string}})`
- `makeModIdList : function(selectedMods : {string}) : {Mod.ModId}`
- `inPauseMenu : boolean`

### ModSelectorPage.ModPresetWindowContext (record)

```teal
record ModPresetWindowContext
```

- `wc : ReactRefWrapApiT<Builtin.WindowContainerDelegateParam, Builtin.WindowAPI>`
- `modSelectorParam : ModSelectorParam`

### ModSelectorPage.ModPresetWindowParams (record)

```teal
record ModPresetWindowParams
```

- `context : ModPresetWindowContext`
- `title : string`
- `isSave : boolean`
- `onClose : function()`
