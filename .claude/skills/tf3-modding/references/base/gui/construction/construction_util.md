# gui.construction.construction_util

Definition file: `base/tealdef/gui/construction/construction_util.d.tl` (in the game folder).

engine calls! use only within appropriate react-sync points (like states etc)

## ConstructionUtil (record)

```teal
global record ConstructionUtil
```
Load: `local construction_util = ug_require "::/gui/construction/construction_util.tl" as ConstructionUtil`

- `isConstructionModifiable : function(entity : Engine.Entity) : boolean`  (call as `construction_util.isConstructionModifiable(…)`): Returns whether a construction can be modified after building.
    - param `entity`: Construction entity.
    - returns: True if the construction has module slots or one of its construction parameters is `postConstructionModifiable`.
    - notes: Returns false if the entity has no construction component.
    - used 6x in the base game, e.g. `base/content/gui/gui/entity_window/entity_window_util.tl:2594`: `return construction_util.isConstructionModifiable(entity)`
- `getConstructionEntitiesFromStationGroup : function(entity : Engine.Entity) : {Engine.Entity}`  (call as `construction_util.getConstructionEntitiesFromStationGroup(…)`)
    - used 2x in the base game, e.g. `base/content/game_mechanics/game_mechanics/notifications/types/notification_react_util.tl:172`: `local constructions = construction_util.getConstructionEntitiesFromStationGroup(entity)`
