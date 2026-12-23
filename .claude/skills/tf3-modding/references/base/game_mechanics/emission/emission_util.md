# game_mechanics.emission.emission_util

Definition file: `base/tealdef/game_mechanics/emission/emission_util.d.tl` (in the game folder).

## EmissionUtil (record)

```teal
global record EmissionUtil
```
Load: `local emission_util = ug_require "::/game_mechanics/emission/emission_util.tl" as EmissionUtil`

- `externalGetEmissionState : function() : EmissionSimState`  (call as `emission_util.externalGetEmissionState(…)`)
    - used 5x in the base game, e.g. `base/content/game_mechanics/game_mechanics/company/company.script.tl:486`: `local emissionState = emission_util.externalGetEmissionState()`
