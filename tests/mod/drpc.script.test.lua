-- Tests of the game script with Lua 5.2, the version of the game. Run them from the root of the repository:
--
--   lua5.2 tests/mod/drpc.script.test.lua
--
-- docs/200-development/045-test-strategy.md describes what they cover.

local startGame = dofile("tests/mod/fake_game.lua").start

local PREFIX = "[drpc-status] "
local SAMPLE_LOG = "docs/400-reference/log-samples/session.log"

-- Helpers ------------------------------------------------------------------

local function sampleLine()
    for line in io.lines(SAMPLE_LOG) do
        local status = line:match("%[drpc%-status%] {.*}")
        if status then
            return status
        end
    end
    error("no status line in " .. SAMPLE_LOG)
end

local function assertEqual(actual, expected, what)
    if actual ~= expected then
        error(("%s: expected %s but got %s"):format(what, tostring(expected), tostring(actual)), 2)
    end
end

-- The keys of a status line with the text of their values. No text of the sample holds a comma.
local function keysOf(line)
    assertEqual(line:sub(1, #PREFIX), PREFIX, "start of the line")
    local keys = {}
    for key, text in line:sub(#PREFIX + 1):gmatch('"([%w_]+)":([^,}]+)') do
        keys[key] = text
    end
    return keys
end

-- The last line is the one of the sample, apart from `changes`: a new text for each key, or false for a missing one.
local function assertStatus(game, changes, what)
    local expected = keysOf(sampleLine())
    for key, text in pairs(changes) do
        expected[key] = text or nil
    end
    local actual = keysOf(game.messages[#game.messages])
    for key, text in pairs(expected) do
        assertEqual(actual[key], text, what .. ", " .. key)
    end
    for key in pairs(actual) do
        assert(expected[key], what .. ": unexpected key " .. key)
    end
end

local function missing(...)
    local changes = {}
    for _, key in ipairs({ ... }) do
        changes[key] = false
    end
    return changes
end

-- Tests --------------------------------------------------------------------

local tests = {}

local function test(name, run)
    tests[#tests + 1] = { name = name, run = run }
end

test("a normal game gives the line of the real log", function()
    local game = startGame()
    game.frame()
    assertEqual(game.messages[1], sampleLine(), "line")
    assertEqual(#game.warnings, 0, "warnings")
end)

test("the game script registers a function that exists", function()
    local game = startGame()
    local file, name = game.load("drpc.gs.lua").guiUpdateScript.fileName:match("^(.+)@(.+)$")
    assertEqual(type(game.load(file .. ".lua")[name]), "function", "registered function")
end)

test("data is the only new global", function()
    local known = { api = true, log = true, ug_require = true, data = true }
    local game = startGame()
    game.frame()
    for name in pairs(game.globals) do
        assert(known[name], "new global " .. name)
    end
end)

test("a source that several values share is read once", function()
    local game = startGame()
    game.frame()
    for name, count in pairs(game.calls) do
        -- The clock is read for the interval and for the timestamp.
        assertEqual(count, name == "now" and 2 or 1, "calls of " .. name)
    end
end)

test("a line is written every 10 seconds, also after the clock was set back", function()
    local game = startGame()
    local frames = {
        { seconds = 0, lines = 1 },
        { seconds = 9, lines = 1 },
        { seconds = 1, lines = 2 },
        { seconds = 0, lines = 2 },
        { seconds = -100, lines = 3 },
        { seconds = 9, lines = 3 },
        { seconds = 1, lines = 4 },
    }
    for index, frame in ipairs(frames) do
        game.frame(frame.seconds)
        assertEqual(#game.messages, frame.lines, "lines after frame " .. index)
    end
end)

test("a clock without a usable time writes nothing and stops no later line", function()
    for name, time in pairs({ nan = 0 / 0, infinity = math.huge, ["negative infinity"] = -math.huge, text = "now" }) do
        local game = startGame()
        local now = game.values.now
        game.values.now = time
        game.frame()
        assertEqual(#game.messages, 0, "lines with " .. name)
        game.values.now = now
        game.frame()
        assertEqual(#game.messages, 1, "lines after " .. name)
    end
end)

test("a text is escaped as JSON and keeps its UTF-8", function()
    local game = startGame()
    game.values.saveName = 'a"b\\c\n\r\t\0\31 東京 🛤️'
    game.frame()
    local expected = [["saveName":"a\"b\\c\n\r\t\u0000\u001f 東京 🛤️"]]
    assert(game.messages[1]:find(expected, 1, true), game.messages[1])
end)

test("a number keeps its value beyond 32 bits", function()
    local cases = {
        { value = 3000000000, text = "3000000000" },
        { value = -2 ^ 31 - 1, text = "-2147483649" },
        { value = 2 ^ 53 - 1, text = "9007199254740991" },
        { value = -2 ^ 53, text = "-9.0072e+15" },
        { value = -1.25, text = "-1.25" },
        { value = 1e-300, text = "1e-300" },
    }
    for _, case in ipairs(cases) do
        local game = startGame()
        game.values.balance = case.value
        game.frame()
        assertStatus(game, { balance = case.text }, case.text)
    end
end)

test("NaN and infinity cost only their own key", function()
    for name, number in pairs({ nan = 0 / 0, infinity = math.huge, ["negative infinity"] = -math.huge }) do
        local game = startGame()
        game.values.balance = number
        game.frame()
        assertStatus(game, missing("balance"), name)
    end
end)

test("the language of the system changes neither the numbers nor the texts", function()
    -- German writes a decimal comma, and Latin-1 counts bytes of these characters as control characters.
    local found = os.setlocale("de_DE.ISO-8859-1") or os.setlocale("de_DE.ISO8859-1") or os.setlocale("German_Germany.1252")
    assert(found, "the German locale is not installed")
    local game = startGame()
    game.values.saveName = "東京"
    local ok, err = pcall(game.frame)
    os.setlocale("C")
    assert(ok, err)
    assertStatus(game, { saveName = '"東京"' }, found)
end)

test("a value of an unexpected type costs only its own key and is reported once", function()
    local cases = {
        { record = "roles", field = 2, value = 3, key = "rankName" },
        { record = "companyValue", field = "roadVehicles", value = "20", key = "company_roadVehicles" },
        { record = "gameSpeed", field = "speedup", value = false, key = "speedup" },
        { record = "world", field = "cloudCoverage", value = {}, key = "cloudCoverage" },
    }
    for _, case in ipairs(cases) do
        local game = startGame()
        game.values[case.record][case.field] = case.value
        game.frame()
        assertStatus(game, missing(case.key), case.key)
        game.frame(10)
        assertEqual(#game.warnings, 1, "warnings about " .. case.key)
    end
end)

test("a malformed pair of the configuration costs no valid one", function()
    local game = startGame()
    for _, pair in ipairs({ { nil, "unused" }, { "unused", 1 }, true }) do
        table.insert(game.values.configDict, 1, pair)
    end
    game.frame()
    assertStatus(game, {}, "configuration")
    assertEqual(#game.warnings, 0, "warnings")
end)

test("the rank is the earned one, or the applied one without it", function()
    local game = startGame()
    game.values.company.potentialLevel = 3
    game.frame()
    assertStatus(game, { rank = "3", rankName = '"Ingenieur"' }, "earned rank")
    game.values.company.potentialLevel = nil
    game.frame(10)
    assertStatus(game, { timestamp = "1791926135" }, "applied rank")
end)

test("each mode of the game sets its own key", function()
    local cases = {
        { key = "isMapEditor", set = function(values) values.isMapEditor = true end },
        { key = "isSandbox", set = function(values) values.baseConfig.sandboxMode = true end },
        { key = "isTycoon", set = function(values) values.growthConfig.enforcedLevel = 15 end },
        {
            key = nil,
            set = function(values)
                values.growthConfig.enforcedLevel = 14
                values.baseConfig.sandboxMode = nil
            end,
        },
    }
    for _, case in ipairs(cases) do
        local game = startGame()
        case.set(game.values)
        game.frame()
        assertStatus(game, case.key and { [case.key] = "true" } or {}, case.key or "no mode")
    end
end)

test("what the game does not have yet is left out without a warning", function()
    local game = startGame()
    for _, name in ipairs({ "balance", "account", "company", "transported", "companyValue", "gameTime" }) do
        game.values[name] = nil
    end
    game.frame()
    local changes = missing(
        "balance", "loan", "rank", "rankName", "experience", "passengersTransported", "cargoTransported",
        "year", "month", "day", "timeOfDaySec")
    for key in pairs(keysOf(sampleLine())) do
        if key:find("^company_") then
            changes[key] = false
        end
    end
    changes.infiniteMoney = "true"
    assertStatus(game, changes, "new game")
    assertEqual(#game.warnings, 0, "warnings")
end)

test("a failing read costs only the values that need it, and they come back", function()
    local lost = {
        getWorld = { "year", "month", "day", "timeOfDaySec", "speedup", "cloudCoverage" },
        getPlayer = { "rank", "rankName", "experience", "balance", "infiniteMoney", "loan" },
        saveName = { "saveName" },
        isMapEditor = { "isMapEditor" },
        baseConfig = { "isSandbox" },
        growthConfig = { "isTycoon" },
        gameTime = { "year", "month", "day", "timeOfDaySec" },
        ["gameTime.timeOfDaySec"] = { "timeOfDaySec" },
        date = { "year", "month", "day" },
        ["date.year"] = { "year" },
        ["date.month"] = { "month" },
        ["date.day"] = { "day" },
        gameSpeed = { "speedup" },
        progressionUtil = { "rank", "rankName", "experience" },
        company = { "rank", "rankName", "experience" },
        ["company.potentialLevel"] = { "rank", "rankName" },
        ["company.experience"] = { "experience" },
        staticUtil = { "rankName" },
        getRole = { "rankName" },
        balance = { "balance", "infiniteMoney" },
        account = { "loan" },
        transported = { "passengersTransported", "cargoTransported" },
        ["transported.passengersTransported"] = { "passengersTransported" },
        ["transported.cargoTransported"] = { "cargoTransported" },
        companyValue = {},
        world = { "cloudCoverage" },
        configDict = { "climate", "economy" },
    }
    for key in pairs(keysOf(sampleLine())) do
        local field = key:match("^company_(.+)")
        if field then
            lost["companyValue." .. field] = { key }
            table.insert(lost.companyValue, key)
        end
    end

    for fault, keys in pairs(lost) do
        local game = startGame()
        game.faults[fault] = true
        game.frame()
        assertStatus(game, missing(table.unpack(keys)), fault)
        local warnings = #game.warnings
        assert(warnings > 0, "no warning about " .. fault)
        game.frame(10)
        assertEqual(#game.warnings, warnings, "warnings about " .. fault .. " after the second line")
        game.faults[fault] = nil
        game.frame(10)
        assertStatus(game, { timestamp = "1791926145" }, "after " .. fault)
    end
end)

test("a clock or a log that fails is reported once, and the writing goes on afterwards", function()
    for _, fault in ipairs({ "now", "log.message" }) do
        local game = startGame()
        game.faults[fault] = true
        game.frame()
        game.frame(10)
        assertEqual(#game.messages, 0, "lines during " .. fault)
        assertEqual(#game.warnings, 1, "warnings about " .. fault)
        game.faults[fault] = nil
        game.frame(10)
        assertEqual(#game.messages, 1, "lines after " .. fault)
    end
end)

-- Run ----------------------------------------------------------------------

local failed = 0
for _, case in ipairs(tests) do
    local ok, err = pcall(case.run)
    if ok then
        print("passed  " .. case.name)
    else
        failed = failed + 1
        print("FAILED  " .. case.name .. "\n        " .. tostring(err))
    end
end
print(("%s: %d tests, %d failed"):format(_VERSION, #tests, failed))
os.exit(failed == 0)
