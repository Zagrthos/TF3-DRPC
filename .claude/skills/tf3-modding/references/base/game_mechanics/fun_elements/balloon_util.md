# game_mechanics.fun_elements.balloon_util

Definition file: `base/tealdef/game_mechanics/fun_elements/balloon_util.d.tl` (in the game folder).

## BalloonUtil (record)

```teal
global record BalloonUtil
```
Load: `local balloon_util = ug_require "::/game_mechanics/fun_elements/balloon_util.tl" as BalloonUtil`

- `updateBalloonSpawn : function(balloonGuiState : BalloonGuiState, condition : function() : boolean, spawnDelayOffset01 : number, eventId : string, eventName : string) : BalloonGuiState`  (call as `balloon_util.updateBalloonSpawn(…)`)
    - used 2x in the base game, e.g. `base/content/game_mechanics/game_mechanics/fun_elements/holiday_balloon/holiday_balloon.script.tl:28`: `balloonGuiState = balloon_util.updateBalloonSpawn(`
- `updateBalloons : function(balloonState : BalloonState, dt : number, notificationType : string)`  (call as `balloon_util.updateBalloons(…)`)
    - used 2x in the base game, e.g. `base/content/game_mechanics/game_mechanics/fun_elements/holiday_balloon/holiday_balloon.script.tl:58`: `balloon_util.updateBalloons(balloonState, dt, holidayBalloonNotificationType)`
- `spawnBalloon : function(balloonState : BalloonState, balloonSpawnParams : BalloonSpawnParams) : BalloonState`  (call as `balloon_util.spawnBalloon(…)`)
    - used 2x in the base game, e.g. `base/content/game_mechanics/game_mechanics/fun_elements/holiday_balloon/holiday_balloon.script.tl:78`: `balloonState = balloon_util.spawnBalloon(balloonState, balloonSpawnParams)`

### BalloonUtil.Balloon (record)

```teal
record Balloon
```

- `entity : Engine.Entity`
- `position : Vec3f`
- `velocity : Vec3f`
- `sighted : boolean`

### BalloonUtil.BalloonSpawnParams (record)

```teal
record BalloonSpawnParams
```

- `modelPath : string`
- `position : Vec3f`
- `boxScaleFactor01 : number`: amount by which to scale the bounding box of the terrain when finding a spawnpoint

### BalloonUtil.BalloonGuiState (record)

```teal
record BalloonGuiState
```

- `nextSpawnTime : integer`

### BalloonUtil.BalloonState (record)

```teal
record BalloonState
```

- `balloons : {BalloonUtil.Balloon}`
