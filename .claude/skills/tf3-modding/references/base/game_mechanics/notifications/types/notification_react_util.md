# game_mechanics.notifications.types.notification_react_util

Definition file: `base/tealdef/game_mechanics/notifications/types/notification_react_util.d.tl` (in the game folder).

GUI recipes for notification icons, HUD icons and progress bars.

## NotificationReactUtil (record)

```teal
global record NotificationReactUtil
```
Load: `local notification_react_util = ug_require "::/game_mechanics/notifications/types/notification_react_util.tl" as NotificationReactUtil`

GUI recipes for notification icons and progress bars, used by pop-ups, the log, entity windows, the HUD and the line and vehicle manager.

- `getStyleFromGuiType : function(type : NotificationGuiData.Type) : string`  (call as `notification_react_util.getStyleFromGuiType(…)`)
    - used 2x in the base game, e.g. `base/content/game_mechanics/game_mechanics/notifications/gui/notification_log.tl:59`: `.. notification_react_util.getStyleFromGuiType(guiType) .. ","`
- `getEOWStyleFromGuiType : function(type : NotificationGuiData.Type) : string`  (call as `notification_react_util.getEOWStyleFromGuiType(…)`)
    - used 2x in the base game, e.g. `base/content/gui/gui/entity_window/entity_window_util.tl:2047`: `react.setStyleClasses(notification_react_util.getEOWStyleFromGuiType(guiType))`
- `getStyleFromGuiStatus : function(status : NotificationGuiData.Status) : string`  (call as `notification_react_util.getStyleFromGuiStatus(…)`)
    - used 1x in the base game, e.g. `base/content/game_mechanics/game_mechanics/notifications/gui/notification_log.tl:60`: `.. notification_react_util.getStyleFromGuiStatus(dataState.status),`
- `NotificationHudIcons : Recipe<HudIconsParam>`: Row of icons above an entity in the world, one per persistent notification whose GUI data has a `hudIcon`.
    - used 22x in the base game, e.g. `base/content/gui/gui/construction/constructionHudIconMaster.tl:177`: `table.insert(hudIcons, 1, notification_react_util.NotificationHudIcons({`
- `hasAnyHudIcons : function(accessNotificationCacheFn : function(Engine.Entity) : {Notification}, entity : Engine.Entity) : boolean`  (call as `notification_react_util.hasAnyHudIcons(…)`)
    - used 1x in the base game, e.g. `base/content/gui/gui/main/hud_icon_toolbox.tl:283`: `and notification_react_util.hasAnyHudIcons(userParam.accessNotificationCacheFn, params.entity),`
- `NotificationSimpleIcon : Recipe<NotificationSimpleIconParam>`: Notification icon styled by category and status.
    - used 5x in the base game, e.g. `base/content/game_mechanics/game_mechanics/notifications/gui/notification_log.tl:42`: `} or notification_react_util.NotificationSimpleIcon{`
- `NotificationProgressIcon : Recipe<NotificationProgressIconParam>`: Notification icon with a circular progress indicator.
    - used 2x in the base game, e.g. `base/content/game_mechanics/game_mechanics/notifications/gui/notification_log.tl:37`: `(dataState.progress ~= nil or (dataState.progresses ~= nil and #dataState.progresses > 0)) and notification_react_util.NotificationProgressIcon{`
- `NotificationProgressContent : Recipe<NotificationProgressData>`: Notification body with icon, description and progress bars, as used in pop-ups.
  In game: "{remainingTime} left" (German: „{remainingTime} verbleibend“)
    - used 2x in the base game, e.g. `base/content/game_mechanics/game_mechanics/notifications/gui/notification_popups.tl:27`: `notification_react_util.NotificationProgressContent{`

### NotificationReactUtil.HudIconsParam (record)

```teal
record HudIconsParam
```

Params of `NotificationHudIcons`.

- `accessNotificationCacheFn : function(Engine.Entity) : {Notification}`: Pass `gameCtx.notificationCache.accessNotificationCacheFn` to look up persistent notifications by entity.
- `entity : Engine.Entity`: Entity whose notification icons are shown.

### NotificationReactUtil.NotificationSimpleIconParam (record)

```teal
record NotificationSimpleIconParam
```

Params of `NotificationSimpleIcon`.

- `icon : string`: Path of the icon image.
- `status : NotificationGuiData.Status`: optional
- `type : NotificationGuiData.Type`: GUI category; sets the style class and with it the color.

### NotificationReactUtil.NotificationProgressIconParam (record)

```teal
record NotificationProgressIconParam
```

Params of `NotificationProgressIcon`.

- `icon : string`: Path of the icon image.
- `status : NotificationGuiData.Status`: optional
- `type : NotificationGuiData.Type`: GUI category; sets the style class and with it the color.
- `percentage : number`: Progress from 0 to 1, drawn as a circle around the icon.

### NotificationReactUtil.NotificationProgressData (record)

```teal
record NotificationProgressData
```

Params of `NotificationProgressContent`.

- `description : string`: Text shown above the progress bars.
- `icon : string`: Path of the icon image; no icon if `nil`.
- `status : NotificationGuiData.Status`: optional
- `type : NotificationGuiData.Type`: GUI category; sets the style of the icon and the bars.
- `progress : NotificationGuiData.Progress`: optional
- `progresses : {NotificationGuiData.Progress}`: Progress bars to show. A set `progress` takes precedence.
