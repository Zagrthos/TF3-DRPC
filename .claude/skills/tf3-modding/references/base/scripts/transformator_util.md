# scripts.transformator_util

Definition file: `base/tealdef/scripts/transformator_util.d.tl` (in the game folder).

Types for transformator scripts, the per-frame scripts that animate vehicle and building models
(wheels, doors, lights, pantographs, emitted person models, particles). `TransformatorParams` is what
an update function receives; `TransformatorUtil` (`/scripts/transformator_util.tl`) holds the shared
animation helpers the base game's transformators call.

## Globals

- `UpdateFn : function(captureParams : any, transformatorParams : TransformatorParams, transfsOutput : Transformator.TransfOutput)`: transformator update function

Signature of a transformator update function: receives the capture parameters, the
`TransformatorParams` and the output object, on which it sets animation states and user transforms.
    - param `captureParams`: script params
    - param `transformatorParams`: main transformator params from engine
    - param `transfsOutput`: container object for transformation output
- `UpdateParticleSystemFn : function(captureParams : any, transformatorParams : TransformatorParams, particleSystem : Transformator.ParticleSystem)`: particle system update function

Signature of a transformator particle update function (see `TransformatorUtil.updateParticleSystemFn`).
    - param `captureParams`: script params
    - param `transformatorParams`: main transformator params from engine
    - param `particleSystem`: container object for particle system output
- `GetEmittableModelsFn : function(captureParams : any, transformatorParams : TransformatorParams) : {string}`: function to get emittable models

Signature of a function that lists the model files a transformator may emit.
    - param `captureParams`: script params
    - param `transformatorParams`: main transformator params from engine
    - returns: table of emittable models
- `ComputeEmittedModelsFn : function(captureParams : any, transformatorParams : TransformatorParams, modelEmitter : Transformator.ModelEmitter)`: function to compute emittable models

Signature of a function that emits models through the `ModelEmitter` in each update.
    - param `captureParams`: script params
    - param `transformatorParams`: main transformator params from engine
    - param `modelEmitter`: container object for emitting models

## TransformatorParams (record)

```teal
global record TransformatorParams
```

Everything a transformator update function receives about the model instance it animates: current and
previous dynamic info, static vehicle info, model metadata and the `params` table from the model's
`transformatorConfig`.

- `previousInfo : DynamicInfo`: dynamic information from the previous render step

Dynamic info of the previous update.
- `currentInfo : DynamicInfo`: dynamic information from the current render step

Dynamic info of the current update.
- `landVehicleApi : Transformator.LandVehicleScriptingApi`: Queries along the vehicle's path, e.g. `getAverageCatenaryHeight` and `getAverageCurvature`.
- `vehicleStaticInfo : Transformator.VehicleStaticScriptingInfo`: Static (non-changing) info of the vehicle.
- `aircraftStaticInfo : Transformator.AircraftStaticScriptingInfo`: Static info of the aircraft.
- `modelMetadataInfo : Transformator.ModelMetadataInfo`: Model metadata available to the transformator, e.g. `seats`.
- `entityId : Engine.Entity`: Entity id of the model instance.
- `instIndex : integer`: Index of the model instance within the entity; compared with `seat.instanceIndex`.
- `transformatorConfigParams : any`: The `transformatorConfig.params` table from the model's metadata (e.g. `ModelParamsTram`).

### TransformatorParams.TransformatorLanes (record)

```teal
record TransformatorLanes
```

Information about lanes of relevant entity from engine

`transformatorConfig.params` layout for town buildings that emit moving models along curves; read by
`TransformatorUtil.getEmittableModelsTownbuildingFn` and `computeEmittedModelsTownbuildingFn`.

- `lanes : {Curve}`: The lanes.

#### TransformatorParams.TransformatorLanes.Curve (record)

```teal
record Curve
```

One lane of emitted models.

- `curves : ConstructionUtilSerialized.GeneratedDataGroup.GeneratedCurve`: Curves (start point, tangents, end point) along which the models move.
- `speed : number`: Travel time per metre of curve; one pass along a curve takes `speed * length` game-time units.
- `density : number`: Number of emitted models per metre of curve.
- `model : string`: Model file to emit.
- `tags : string`: Optional industry-state filter: contains `idle`, `prod_low`, `prod_high` and/or `boost`; the lane is
shown only in the matching production state.

### TransformatorParams.ModelParamsHelicopter (record)

```teal
record ModelParamsHelicopter
```

parameters defined in a helicopter's model file

`transformatorConfig.params` of helicopters.

- `vtol : boolean`: True for aircraft that keep rotor pitch up at low horizontal speed (vertical take-off).

### TransformatorParams.ModelParamsTram (record)

```teal
record ModelParamsTram
```

parameters defined in a tram's model file

`transformatorConfig.params` of trams and other vehicles with a pantograph.

- `pantographMin : number`: Catenary height (metres) at which the pantograph animation is at its first frame.
- `pantographMax : number`: Catenary height (metres) at which the pantograph animation is at its last frame.
- `pantographOffsetFromCenter : number`: Distance of the pantograph from the vehicle centre in driving direction, in metres.

### TransformatorParams.ModelParamsZeppelin (record)

```teal
record ModelParamsZeppelin
```

parameters defined in a zeppelin's model file, zeppelins are used in marketing campaigns

`transformatorConfig.params` of zeppelins: models emitted on the crew and passenger seats.

- `crewPath : string`: Model file emitted on seats marked as crew.
- `passengerPathsA : {string}`: Passenger model files used in era A.
- `passengerPathsB : {string}`: Passenger model files used in era B.
- `passengerPathsC : {string}`: Passenger model files used in era C (and as fallback).

### TransformatorParams.DynamicInfo (record)

```teal
record DynamicInfo
```

Dynamic Info that will update every render step

- `world : Transformator.WorldScriptingInfo`: World info such as `gameTime`.
- `vehicle : Transformator.VehicleScriptingInfo`: Info of any vehicle (speed, velocity, doors, maintenance, ...); nil for non-vehicles.
- `roadVehicle : Transformator.RoadVehicleScriptingInfo`: Road vehicle info; nil for other models.
- `railVehicle : Transformator.RailVehicleScriptingInfo`: Rail vehicle info (weight, axles, brake deceleration, ...); nil for other models.
- `tram : Transformator.TramScriptingInfo`: Tram info; nil for other models.
- `landVehicle : Transformator.LandVehicleScriptingInfo`: Info shared by land vehicles (reversed, side, wheel animation, braking, turn signals).
- `aircraft : Transformator.AircraftScriptingInfo`: Aircraft info; nil for other models.
- `ship : Transformator.ShipScriptingInfo`: Ship info; nil for other models.
- `airWaterVehicle : Transformator.AirWaterVehicleScriptingInfo`: Info shared by aircraft and ships.
- `industry : Transformator.IndustryScriptingInfo`: Industry info (producing, boosting, workplaces) for industry buildings.
- `station : Transformator.StationScriptingInfo`: Station info for station models.
- `townBuilding : Transformator.TownBuildingScriptingInfo`: Town building info for town buildings.
- `personCapacity : Transformator.PersonCapacityInfo`: Persons currently in the model (`simPersons`), used to emit person models on seats.
- `modelPerson : any`
- `modelPersonIdle : any`
- `customState : any`: Script-defined custom state of the entity (the zeppelin transformator reads its era from it).

## TransformatorUtil (record)

```teal
global record TransformatorUtil
```
Load: `local transformator_util = ug_require "::/scripts/transformator_util.tl" as TransformatorUtil`

Shared transformator helpers returned by `ug_require "::/scripts/transformator_util.tl"`.

- `updateParticleSystemFn : UpdateParticleSystemFn`: generic multi-use function to update a particle system

Default particle update for vehicles: scales smoke size, life time and frequency with power output and
maintenance, tints particles by type (`steam_chimney`, `cylinder`, `diesel`) and stops emission in tunnels.
    - used 10x in the base game, e.g. `base/content/vehicle/shared/shared/transformator_air.script.tl:96`: `updateParticleSystemFn = transformator_util.updateParticleSystemFn`
- `getEmittableModelsTownbuildingFn : GetEmittableModelsFn`: function to get emittable models for town buildings

Returns the `model` of every lane in `TransformatorLanes`, so the engine can load them.
    - used 3x in the base game, e.g. `base/content/buildings/transformator_townbuilding.script.tl:25`: `getEmittableModelsFn = transformatorutil.getEmittableModelsTownbuildingFn,`
- `computeEmittedModelsTownbuildingFn : ComputeEmittedModelsFn`: function to compute emitted models for town buildings

Emits person models on the model's seats for the persons in `personCapacity`, and moving models along
the `TransformatorLanes` curves (filtered by industry state via `tags`).
    - used 3x in the base game, e.g. `base/content/buildings/transformator_townbuilding.script.tl:26`: `computeEmittedModelsFn = transformatorutil.computeEmittedModelsTownbuildingFn,`
- `getEntityTime : function(gameTime : number, entityId : Engine.Entity, instanceIndex? : integer) : number`  (call as `transformator_util.getEntityTime(…)`): offset the running game time with an offset unique for each entity to desync running time

Per-entity time offset: `gameTime + entityId`, so identical models do not animate in sync.
    - param `gameTime`: global game time
    - param `entityId`: id of relevant entity, used to offset game time
    - param `instanceIndex`: index of the model instance in the entity (optional)
    - returns: per entity unique game time
    - used 9x in the base game, e.g. `base/content/industries/shared/shared/transformator_industry.script.tl:15`: `local time = transformator_util.getEntityTime(transformatorParams.currentInfo.world.gameTime, transformatorParams.entityId, transformatorParams.instIndex)`
- `stableRandomColor : function(entityId : Engine.Entity) : Vec3f`  (call as `transformator_util.stableRandomColor(…)`): create a deterministic random rgb color based entirely on the input entity

Pseudo-random colour derived from the entity id; the same entity always gets the same colour.
    - param `entityId`: id of relevant entity
    - returns: deterministic random rgb color (0.0 - 0.8)
    - used 1x in the base game, e.g. `base/content/vehicle/zeppelin/shared/shared/transformator_zeppelin.script.tl:64`: `local color = transformator_util.stableRandomColor(blimpData.blimpEntity.entity)`
- `scaleUserTransfIndicesLoadConfig : function(indicesLoadConfig : {integer}, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.scaleUserTransfIndicesLoadConfig(…)`): set scale of specified load indices to 0

Hides the model parts with the given user-transform indices by scaling them to zero.
    - param `indicesLoadConfig`: array of load indices, usually retrieved from engine
Indices of the parts to hide (the vehicle's `indicesLoadConfig`); nil does nothing.
    - param `transfsOutput`: container object for transformation output
    - used 8x in the base game, e.g. `base/content/vehicle/shared/shared/transformator_air.script.tl:82`: `transformator_util.scaleUserTransfIndicesLoadConfig(`
- `setWheelUserTransf : function(modelInfo : Transformator.ModelInfo, wheelRotation : number, totalDist : number, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.setWheelUserTransf(…)`): set wheel transformation

Sets user transforms that rotate the wheels by the distance driven and steer them by `wheelRotation`.
    - param `modelInfo`: information about the model
Wheel, steering part and wheel sign info of the model.
    - param `wheelRotation`: amount by which wheel is rotated
Steering angle in radians.
    - param `totalDist`: total distance moved by vehicle
Total distance driven, in metres.
    - param `transfsOutput`: container object for transformation output
    - used 1x in the base game, e.g. `base/content/vehicle/shared/shared/transformator_road.script.tl:45`: `transformator_util.setWheelUserTransf(`
- `addDoorAnimationState : function(doorAnimationInfo : Transformator.DoorAnimationInfo, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addDoorAnimationState(…)`): add door animation state

Adds the door animation described by `doorAnimationInfo` (name, door time, duration); nil does nothing.
    - param `doorAnimationInfo`: information for door animation
    - param `transfsOutput`: container object for transformation output
    - used 8x in the base game, e.g. `base/content/vehicle/shared/shared/transformator_air.script.tl:39`: `transformator_util.addDoorAnimationState(`
- `addBrakeLightsAnimationState : function(brakingTimer : number, time : number, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addBrakeLightsAnimationState(…)`): add brake lights animation state

Plays `brake_lights_on` while `brakingTimer` is positive, otherwise `brake_lights_off`.
    - param `brakingTimer`: > 0 if vehicle is braking
    - param `time`: reference time
    - param `transfsOutput`: container object for transformation output
    - used 4x in the base game, e.g. `base/content/vehicle/shared/shared/transformator_road.script.tl:25`: `transformator_util.addBrakeLightsAnimationState(`
- `addAnimationStatesRailVehicles : function(side : {boolean}, reversed : boolean, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addAnimationStatesRailVehicles(…)`): add rail vehicle animation states

Sets the on/off animations that depend on the vehicle's position in the train and direction:
`front_/back_/inner_/single_` `forward_/backward_parts_on|off`, `forward_parts_*`, `backward_parts_*`,
`has_previous_*`, `has_no_previous_*`, `has_next_*` and `has_no_next_*`.
    - param `side`: pair of booleans, first is true if carriage is first in consist, second is true if carriage is last in consist
`{isFront, isBack}`: whether the vehicle is at the front and/or back end of the train.
    - param `reversed`: whether the vehicle is reversed
True if the vehicle is driving backwards.
    - param `transfsOutput`: container object for transformation output
    - used 3x in the base game, e.g. `base/content/vehicle/train/shared/shared/transformator_tiltingTrain.script.tl:14`: `transformator_util.addAnimationStatesRailVehicles(`
- `addDriveAnimationState : function(totalDist : number, reversed : boolean, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addDriveAnimationState(…)`): add drive animation state

Adds the looping `drive` animation driven by distance (1 metre = 1000 animation units).
    - param `totalDist`: total distance moved by vehicle
    - param `reversed`: whether the vehicle is reversed
    - param `transfsOutput`: container object for transformation output
    - used 6x in the base game, e.g. `base/content/vehicle/shared/shared/transformator_road.script.tl:14`: `transformator_util.addDriveAnimationState(`
- `addBlinkLightsAnimationState : function(turnLeft : boolean, turnRight : boolean, reversed : boolean, leftStationSince : number, time : number, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addBlinkLightsAnimationState(…)`): add blink lights animation state

Turn-signal animations `blink_lights_left_on/off` and `blink_lights_right_on/off` (swapped when
reversed); the left signal also blinks for 5 time units after leaving a station.
    - param `turnLeft`: whether vehicle is currently turning left
    - param `turnRight`: whether vehicle is currently turning right
    - param `reversed`: whether the vehicle is reversed
    - param `leftStationSince`: time since vehicle left station
    - param `time`: reference time
    - param `transfsOutput`: container object for transformation output
    - used 2x in the base game, e.g. `base/content/vehicle/shared/shared/transformator_road.script.tl:31`: `transformator_util.addBlinkLightsAnimationState(`
- `addPantographAnimationState : function(landVehicleApi : Transformator.LandVehicleScriptingApi, pantographMin : number, pantographMax : number, pantographOffsetFromCenter : number, reversed : boolean, distance : number, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addPantographAnimationState(…)`): add pantograph animation state

Sets the `pantograph` animation frame from the average catenary height around the pantograph position.
    - param `landVehicleApi`: mini api to request data related to land vehicles
Path query API of the vehicle.
    - param `pantographMin`: minimum height of pantograph for animations
Catenary height for the first frame.
    - param `pantographMax`: maximum height of pantograph for animations
Catenary height for the last frame.
    - param `pantographOffsetFromCenter`: offset of pantograph position from center along the direction of the vehicle
Pantograph position from the vehicle centre in driving direction, in metres.
    - param `reversed`: whether the vehicle is reversed
True if the vehicle is driving backwards.
    - param `distance`: sampling distance from center of vehicle used to determine interpolated pantograph height (both directions)
Half-length of the sampled stretch (applied in both directions), in metres; the tram transformator uses 15.
    - param `transfsOutput`: container object for transformation output
    - used 1x in the base game, e.g. `base/content/vehicle/tram/shared/shared/transformator_tram.script.tl:48`: `transformator_util.addPantographAnimationState(`
- `addDrivingWheelAnimationState : function(drivingWheelRadius : number, totalDist : number, wheelDuration : number, reversed : boolean, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addDrivingWheelAnimationState(…)`): add driving wheel animation

Adds the looping `wheels` animation for driving wheels (steam locomotives), synchronised to the distance driven.
    - param `drivingWheelRadius`: radius of driving wheel
Radius of the driving wheel in metres; nothing happens if 0 or less.
    - param `totalDist`: total distance moved by vehicle
Total distance driven in metres.
    - param `wheelDuration`: duration of wheels animation
Length of one wheel turn in the animation.
    - param `reversed`: whether the vehicle is reversed
    - param `transfsOutput`: container object for transformation output
    - used 2x in the base game, e.g. `base/content/vehicle/train/shared/shared/transformator_tiltingTrain.script.tl:26`: `transformator_util.addDrivingWheelAnimationState(`
- `addPaddleAnimationState : function(paddlePhase : number, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addPaddleAnimationState(…)`): add ship paddle animation

Adds the looping `paddles` animation of paddle steamers from the paddle phase (radians).
    - param `paddlePhase`: phase of ship paddle for determining animation state (0 to 2pi)
    - param `transfsOutput`: container object for transformation output
    - used 2x in the base game, e.g. `base/content/vehicle/ship/shared/shared/transformator_hovercraft.script.tl:22`: `transformator_util.addPaddleAnimationState(`
- `addRudderAnimationState : function(rudderAngleZ : number, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addRudderAnimationState(…)`): add ship rudder animation

Sets the `rudder` animation from the rudder angle (radians; 0 is the middle frame).
    - param `rudderAngleZ`: z angle of ship rudder (-pi to +pi)
    - param `transfsOutput`: container object for transformation output
    - used 2x in the base game, e.g. `base/content/vehicle/ship/shared/shared/transformator_hovercraft.script.tl:27`: `transformator_util.addRudderAnimationState(`
- `addHelicopterAnimationState : function(pitchDyn : number, velocityX : number, touchesGround : boolean, bodyAngle : number, vtol : boolean, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addHelicopterAnimationState(…)`): add helicopter animation state

Sets the rotor `pitch` animation and tilts the body (user transform 1) by `bodyAngle`.
    - param `pitchDyn`: current pitch of model
    - param `velocityX`: current velocity in x direction, low velocity will change pitch behavior
    - param `touchesGround`: whether helicopter is currently touching the ground
    - param `bodyAngle`: angle of helicopter body along y axis of model
    - param `vtol`: whether the helicopter has vertical take-off and landing
    - param `transfsOutput`: container object for transformation output
    - used 1x in the base game, e.g. `base/content/vehicle/shared/shared/transformator_air.script.tl:15`: `transformator_util.addHelicopterAnimationState(`
- `addPitchAnimationState : function(velocity : Vec2f, topSpeed : number, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addPitchAnimationState(…)`): add aircraft pitch animation

Sets the `pitch` animation from the current speed relative to 75 % of the top speed.
    - param `velocity`: xy velocity of aircraft, used to determine current speed
    - param `topSpeed`: top speed of vehicle
    - param `transfsOutput`: container object for transformation output
    - used 2x in the base game, e.g. `base/content/vehicle/shared/shared/transformator_air.script.tl:24`: `transformator_util.addPitchAnimationState(`
- `addFlapsAnimation : function(flapsDuration : number, flaps : number, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addFlapsAnimation(…)`): add aircraft flaps animation

Sets the `flaps` animation position from the flap setting.
    - param `flapsDuration`: duration of flaps animation
    - param `flaps`: current flaps animation position from simulation
    - param `transfsOutput`: container object for transformation output
    - used 2x in the base game, e.g. `base/content/vehicle/shared/shared/transformator_air.script.tl:32`: `transformator_util.addFlapsAnimation(`
- `addGearAnimation : function(gear : boolean, gearTime : number, gearDuration : number, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addGearAnimation(…)`): add aircraft gear animation

Plays `open_wheels` or `close_wheels` for the landing gear.
    - param `gear`: wheels currently opening or closing
    - param `gearTime`: < 0 plays gear animation, otherwise sets state of gear animation
    - param `gearDuration`: duration of gear animation
    - param `transfsOutput`: container object for transformation output
    - used 2x in the base game, e.g. `base/content/vehicle/shared/shared/transformator_air.script.tl:44`: `transformator_util.addGearAnimation(`
- `addAircraftControlSurfacesAnimation : function(aileronLeft : number, elevator : number, roll : number, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addAircraftControlSurfacesAnimation(…)`): add aircraft control surfaces animation

Sets the `aileron_left`, `aileron_right`, `elevator` and `rudder` animations from the control angles (radians).
    - param `aileronLeft`: state of ailerons to set animation
    - param `elevator`: state of elevator to set animation
    - param `roll`: aircraft roll to set rudder animation
    - param `transfsOutput`: container object for transformation output
    - used 3x in the base game, e.g. `base/content/vehicle/shared/shared/transformator_air.script.tl:51`: `transformator_util.addAircraftControlSurfacesAnimation(`
- `addAircraftLightsAnimation : function(gear : boolean, gearTime : number, gameTime : number, time : number, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addAircraftLightsAnimation(…)`): add aircraft lights animation

Plays `beacon_lights` and `strobe_lights` and switches `landing_light_on/off` with the gear.
    - param `gear`: if false, gearTime is considered to determine landing state, otherwise equal to landing state
    - param `gearTime`: time of gear from simulation
    - param `gameTime`: game reference time for landing state
    - param `time`: reference time for strobing animation
    - param `transfsOutput`: container object for transformation output
    - used 3x in the base game, e.g. `base/content/vehicle/shared/shared/transformator_air.script.tl:58`: `transformator_util.addAircraftLightsAnimation(`
- `addBlurredPropsAnimation : function(propPhase : number, hasPropsBlurred : boolean, thrust : number, maxThrust : number, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addBlurredPropsAnimation(…)`): add blurred propeller animation

Switches between `props_on` and `props_blurred_on` (and the matching `_off` states) depending on thrust;
blurred props are used above 5 % of maximum thrust if the model has them.
    - param `propPhase`: phase of propeller (0 to 2pi)
    - param `hasPropsBlurred`: aircraft has blurred propeller animation or not
    - param `thrust`: current thrust of vehicle, ratio of maxThrust determines whether to blur the propellers or not
    - param `maxThrust`: maximum thrust of vehicle
    - param `transfsOutput`: container object for transformation output
    - used 3x in the base game, e.g. `base/content/vehicle/shared/shared/transformator_air.script.tl:66`: `transformator_util.addBlurredPropsAnimation(`
- `addAircraftWheelTransformation : function(modelInfo : Transformator.ModelInfo, touchesGround : boolean, totalDist : number, wheelAngleZ : number, transfsOutput : Transformator.TransfOutput)`  (call as `transformator_util.addAircraftWheelTransformation(…)`): add aircraft wheel transformation

While on the ground, rotates axles and wheels by the distance driven and steers the steering parts.
    - param `modelInfo`: information about the model
    - param `touchesGround`: aircraft is currently touching the ground
    - param `totalDist`: total distance moved by vehicle
    - param `wheelAngleZ`: current z rotation of wheels
    - param `transfsOutput`: container object for transformation output
    - used 2x in the base game, e.g. `base/content/vehicle/shared/shared/transformator_air.script.tl:74`: `transformator_util.addAircraftWheelTransformation(`
- `calculateTilt : function(landVehicleApi : Transformator.LandVehicleScriptingApi, speed : number, distance : number, trainReversed : boolean) : number`  (call as `transformator_util.calculateTilt(…)`): calculate vehicle tilt from edge curvature

Tilt value for tilting trains, from speed and the average track curvature around the vehicle.
    - param `landVehicleApi`: mini api to request data related to land vehicles
Path query API of the vehicle.
    - param `speed`: current vehicle speed
Current speed.
    - param `distance`: sampling distance from center of vehicle used to determine interpolated vehicle tilt (both directions)
Half-length of the sampled stretch (applied in both directions), in metres.
    - param `trainReversed`: whether the vehicle is reversed
True if the train is driving backwards.
    - returns: vehicle tile
Value between 0 and 1; 0.5 means no tilt.
    - used 1x in the base game, e.g. `base/content/vehicle/train/shared/shared/transformator_tiltingTrain.script.tl:52`: `local tilt = transformator_util.calculateTilt(`
- `colorAttributePostition : integer`: Attribute position for color instance attribute
    - used 1x in the base game, e.g. `base/content/vehicle/zeppelin/shared/shared/transformator_zeppelin.script.tl:66`: `transfsOutput:setModelInstanceAttributeVec3f(transformator_util.colorAttributePostition, color)`
- `ageAttributePostition : integer`: Attribute position for age instance attribute
    - used 1x in the base game, e.g. `base/content/vehicle/zeppelin/shared/shared/transformator_zeppelin.script.tl:65`: `transfsOutput:setModelInstanceAttributeFloat(transformator_util.ageAttributePostition, 0)`
- `color0AttributePostition : integer`: Attribute position for the first color of cblend 4 instance attribute
- `color1AttributePostition : integer`: Attribute position for the second color of cblend 4 instance attribute
- `color2AttributePostition : integer`: Attribute position for the third color of cblend 4 instance attribute
- `color3AttributePostition : integer`: Attribute position for the fourth color of cblend 4 instance attribute
