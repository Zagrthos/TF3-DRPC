-- A stand-in for the parts of Transport Fever 3 that the mod calls, for the tests beside this file.
-- Its values are those of the first status line in docs/400-reference/log-samples/session.log.

local SCRIPT_FOLDER = "mod/zagrthos_drpc/content/drpc/"
local WORLD = 1
local PLAYER = 2
local GROWTH_CONFIG = 3

local function newValues()
    return {
        now = 1791926125,
        saveName = "Archipelago2",
        isMapEditor = false,
        balance = 14422756,
        roles = { [2] = "Mechaniker", [3] = "Ingenieur" },
        baseConfig = { sandboxMode = false },
        growthConfig = {},
        gameTime = { gameTime = 1, timeOfDaySec = 18620 },
        gameSpeed = { speedup = 4 },
        world = { cloudCoverage = 0.522476 },
        account = { loan = 0 },
        date = { year = 1905, month = 9, day = 30 },
        company = { level = 2, potentialLevel = 2, experience = 2673 },
        transported = { passengersTransported = 3466, cargoTransported = 9424 },
        companyValue = {
            totalScore = 16, totalAssets = 55956242, debt = 0,
            railVehicles = 0, trams = 54, roadVehicles = 20, aircrafts = 0, ships = 44,
            numberOfLines = 44, totalStations = 74, railStations = 0, tramStations = 68, roadStations = 68,
            aircraftStations = 0, shipStations = 6,
            trackTotalLength = 669, trackElectricLength = 0, roadTotalLength = 7352, bridgeTotalLength = 419,
            tunnelTotalLength = 0,
            suppliedTowns = 9, connectedIndustries = 14,
            topSpeed = 8.3333, topLength = 0,
        },
        configDict = {
            { "climate", "::/climates/tropical/tropical.clima" },
            { "economy", "::/economy/tropic.eco" },
        },
    }
end

-- The game hands its state to the script, which must neither read nor change it.
local untouchable = setmetatable({}, {
    __index = function() error("the script read the state") end,
    __newindex = function() error("the script changed the state") end,
})

-- Starts a game with the mod. A test changes `values`, and a name in `faults` makes that call or field raise an error.
-- `calls` counts the calls by the same names.
local function start()
    local game = { values = newValues(), faults = {}, calls = {}, messages = {}, warnings = {} }
    local values = game.values

    local function called(name)
        game.calls[name] = (game.calls[name] or 0) + 1
        if game.faults[name] then
            error("fault of the test: " .. name)
        end
    end

    -- The records of the game are native, so each field can fail by itself.
    local function record(name)
        called(name)
        if values[name] == nil then
            return nil
        end
        return setmetatable({}, {
            __index = function(_, key)
                called(name .. "." .. key)
                return values[name][key]
            end,
            __newindex = function() error("the script changed " .. name) end,
        })
    end

    local function value(name)
        return function()
            called(name)
            return values[name]
        end
    end

    local components = {
        GAME_TIME = { entity = WORLD, name = "gameTime" },
        GAME_SPEED = { entity = WORLD, name = "gameSpeed" },
        WORLD = { entity = WORLD, name = "world" },
        ACCOUNT = { entity = PLAYER, name = "account" },
    }
    local modules = {
        ["::/game_mechanics/company/company_progression_util.tl"] = {
            name = "progressionUtil",
            content = {
                getCompanyProgressionState = function(player)
                    assert(player == PLAYER, "not the player")
                    return record("company")
                end,
            },
        },
        ["::/game_mechanics/company/company_static_util.tl"] = {
            name = "staticUtil",
            content = {
                getRole = function(rank)
                    called("getRole")
                    return values.roles[rank]
                end,
            },
        },
    }

    local api = {
        util = { getLocalTime = value("now") },
        gui = { game = { getDefaultSavegameId = value("saveName"), isMapEditor = value("isMapEditor") } },
        res = {
            getBaseConfig = function() return record("baseConfig") end,
            genericRep = {
                find = function(name)
                    assert(name == "::/game_mechanics/company/company_growth_config.res", "another resource")
                    return GROWTH_CONFIG
                end,
                get = function(id)
                    assert(id == GROWTH_CONFIG, "another resource")
                    return { data = record("growthConfig") }
                end,
            },
        },
        type = {
            ComponentType = { GAME_TIME = "GAME_TIME", GAME_SPEED = "GAME_SPEED", WORLD = "WORLD", ACCOUNT = "ACCOUNT" },
        },
        engine = {
            getComponent = function(entity, kind)
                local component = components[kind]
                assert(entity == component.entity, "another entity")
                return record(component.name)
            end,
            config = { getConfigDict = value("configDict") },
            util = {
                getWorld = function()
                    called("getWorld")
                    return WORLD
                end,
                getPlayer = function()
                    called("getPlayer")
                    return PLAYER
                end,
                getCalendarDate = function(time)
                    assert(time == values.gameTime.gameTime, "another time")
                    return record("date")
                end,
                finance = {
                    getPlayersBalance = function(player)
                        assert(player == PLAYER, "not the player")
                        called("balance")
                        return values.balance
                    end,
                },
                headquarters = {
                    getTransportedData = function() return record("transported") end,
                    getCompaniesValue = function() return record("companyValue") end,
                },
            },
        },
    }

    -- Each game has globals of its own, so a test sees the ones that the script adds.
    game.globals = {
        api = api,
        log = {
            message = function(text)
                called("log.message")
                game.messages[#game.messages + 1] = text
            end,
            warning = function(text) game.warnings[#game.warnings + 1] = text end,
        },
        ug_require = function(path)
            local module = assert(modules[path], "another module")
            called(module.name)
            return module.content
        end,
    }
    setmetatable(game.globals, { __index = _G })

    function game.load(fileName)
        assert(loadfile(SCRIPT_FOLDER .. fileName, "t", game.globals))()
        return game.globals.data()
    end

    local guiUpdate = game.load("drpc.script.lua").guiUpdate

    -- Draws one frame, at the same time as the one before or `seconds` later.
    function game.frame(seconds)
        if seconds then
            values.now = values.now + seconds
        end
        guiUpdate(untouchable, untouchable, untouchable)
    end

    return game
end

return { start = start }
