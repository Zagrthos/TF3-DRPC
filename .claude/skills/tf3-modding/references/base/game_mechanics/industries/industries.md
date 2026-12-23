# game_mechanics.industries.industries

Definition file: `base/tealdef/game_mechanics/industries/industries.d.tl` (in the game folder).

State and config of the industries game script (expansion and closure of industries).

## IndustriesState (record)

```teal
global record IndustriesState
```

State of the industries game script.

- `toSpawn : integer`
- `industryFailedExtensions : {Engine.Entity : FailedExpansion}`: Industry -> last failed expansion.
- `pauseIndustryClosure : boolean`: While `true`, industries without depots do not start their closure countdown, and running countdowns of unowned industries are reset. The tutorial turns it on through the `setPauseIndustryClosure` event of the `Industries` script and turns it off when it ends.
- `pendingSpawns : {SpawnRequest}`: industries to spawn, one per update
- `townCargoNeeds : {string : {CargoTypeId}}`: cargo needs of each town (entity:revision keys) at the last check
- `landmarkRequiredCargos : {CargoTypeId}`: cargos required by player-owned landmarks at the last check
- `numPendingCargoDemandSpawns : integer`: number of industries still to spawn because of changed cargo demand, one per check
- `forbiddenTags : {ForbiddenTag}`: placement tags not to spawn before untilTick (after an industry closed), sorted by untilTick ascending
- `version : integer`: Version of the saved state (1 at present). `handleLegacy` upgrades older saves; a save without a version counts as 0 and pauses the industry closure if the tutorial is active.

### IndustriesState.FailedExpansion (record)

```teal
record FailedExpansion
```

A failed expansion of an industry.

- `triangles : {{Vec2f, Vec2f, Vec2f}}`: Triangles of the area that blocked the expansion.
- `tick : integer`: Update count at which the expansion failed.

### IndustriesState.SpawnRequest (record)

```teal
record SpawnRequest
```

- `onlyMissingTags : boolean`
- `useLandmarkCargos : boolean`

### IndustriesState.ForbiddenTag (record)

```teal
record ForbiddenTag
```

- `tag : string`
- `untilTick : integer`

## IndustrySpawnUtil (record)

```teal
global record IndustrySpawnUtil
```
Load: `local industry_spawn_util = ug_require "::/game_mechanics/industries/industry_spawn_util.tl" as IndustrySpawnUtil`

- `canCloseIndustry : function(industry : Engine.Component.Industry, construction : Engine.Component.Construction, industriesConfig : IndustriesConfig, gameTimeMs : integer) : boolean`  (call as `industry_spawn_util.canCloseIndustry(…)`): whether the industry may close: it was built more than unusedTimeSpanYears ago and has not consumed or shipped cargo within unusedTimeSpanYears
    - used 1x in the base game, e.g. `base/content/game_mechanics/game_mechanics/industries/industries.script.tl:263`: `local isClosureCandidate = industry_spawn_util.canCloseIndustry(industry, construction, industriesConfig, gameTimeMs)`
- `getStockListSizeFactor : function(stockList : Engine.Component.StockList) : number`  (call as `industry_spawn_util.getStockListSizeFactor(…)`): average consumption factor of the non-booster rules (1 if there are none)
    - used 1x in the base game, e.g. `base/content/game_mechanics/game_mechanics/emission/emissions.script.tl:213`: `emissionWeight = industry_spawn_util.getStockListSizeFactor(stockList) / defaultIndustryProductivity`
- `getIndustryCounts : function(industriesConfig : IndustriesConfig) : {string : IndustryCount}`  (call as `industry_spawn_util.getIndustryCounts(…)`): size sums of the industries on the map, per placement tag
- `forbidTagAfterClosure : function(forbiddenTags : {IndustriesState.ForbiddenTag}, tag : string, currentTick : integer, dt : number)`  (call as `industry_spawn_util.forbidTagAfterClosure(…)`): forbid spawning the placement tag for a random timeout after an industry with it closed
    - used 1x in the base game, e.g. `base/content/game_mechanics/game_mechanics/industries/industries.script.tl:302`: `industry_spawn_util.forbidTagAfterClosure(industriesState.forbiddenTags, industryTag, gameTime.updateCount, dt)`
- `getForbiddenTags : function(forbiddenTags : {IndustriesState.ForbiddenTag}, currentTick : integer) : {string}`  (call as `industry_spawn_util.getForbiddenTags(…)`): placement tags still forbidden at currentTick
    - used 1x in the base game, e.g. `base/content/game_mechanics/game_mechanics/industries/industries.script.tl:122`: `industry_spawn_util.getForbiddenTags(industriesState.forbiddenTags, updateCount), request.onlyMissingTags)`
- `debugIndustryCounts : function() : {DebugIndustryCount}`  (call as `industry_spawn_util.debugIndustryCounts(…)`): industry counts per placement tag, sorted by tag; the targets include player-owned landmarks.
Logs a warning for each tag whose existing size sum differs from api.engine.util.industry.getIndustryTagsAndSizes
- `getTownCargoNeeds : function(town : Engine.Component.Town) : {CargoTypeId}`  (call as `industry_spawn_util.getTownCargoNeeds(…)`): cargo types needed by any land use of the town, sorted
    - used 1x in the base game, e.g. `base/content/game_mechanics/game_mechanics/industries/industries.script.tl:165`: `local needs = industry_spawn_util.getTownCargoNeeds(town)`
- `getSpawnCandidates : function(industriesConfig : IndustriesConfig, landmarkRequiredCargos : {CargoTypeId}, forbidTags : {string}, onlyMissingTags : boolean) : {string}`  (call as `industry_spawn_util.getSpawnCandidates(…)`): placement tags of the industries worth spawning next, best first
    - used 1x in the base game, e.g. `base/content/game_mechanics/game_mechanics/industries/industries.script.tl:121`: `local candidateTags = industry_spawn_util.getSpawnCandidates(industriesConfig, landmarkRequiredCargos,`

### IndustrySpawnUtil.IndustryCount (record)

```teal
record IndustryCount
```

- `num : integer`: number of industries
- `total : number`: sum of industry sizes (as in api.engine.util.industry.getIndustryTagsAndSizes)
- `used : number`: sum of sizes of the industries that consumed or shipped cargo within IndustriesConfig.unusedTimeSpanYears

### IndustrySpawnUtil.DebugIndustryCount (record)

```teal
record DebugIndustryCount
```

- `tag : string`
- `numExisting : integer`: number of industries on the map
- `existing : number`: sum of industry sizes on the map
- `used : number`: sum of sizes of the industries that consumed or shipped cargo within IndustriesConfig.unusedTimeSpanYears
- `target : number`: api.engine.util.industry.getTargetIndustryCounts
- `relaxedTarget : number`: target moved towards used, see IndustriesConfig.targetIndustryCountWeight

## IndustriesConfig (record)

```teal
global record IndustriesConfig
```

Config of the industries game script (`game_script_config` resource `industries_config.res`).

- `extendTimeSpanYears : number`: Game years between expansion attempts (0.5).
- `unusedTimeSpanYears : number`: Game years without consumed or shipped goods after which an industry may close (5).
- `closureCountdownTimeSpanYears : number`: Game years from the closure notice until the industry despawns (2); the closure is cancelled if the industry is used again.
- `periodicSpawnIntervalYears : number`: an industry spawns this often, if any is missing
- `newDemandSpawnIntervalDays : number`: towns' and landmarks' cargo demand is checked this often, and at most one industry spawns per check for it
- `targetIndustryCountWeight : number`: weight of the towns' and landmarks' target industry count against the used industry count, per placement tag:
relaxed target = lerp(used, target, weight); 1 spawns up to the full target, 0 not more than are used
