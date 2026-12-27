#Requires -Version 7.6

<#
.SYNOPSIS
Helpers shared by the scripts of tools/test-run. Dot-source it: . "$PSScriptRoot\common.ps1"

.DESCRIPTION
Finds the Transport Fever 3 user data folder the way the companion app does, reads the game
log and resolves output paths. Defines functions, the names of the game and the app, and the
table of the languages. It switches strict mode and stopping at the first error on for the script
that loads it.
#>

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$Tf3AppId = '3493540'
# A scope in front, because only the scripts that load this file read it
$script:Tf3ProcessName = 'TransportFever3'
$AppProcessName = 'TF3-DRPC'
# tf3ctl.ps1 -Platform sets it, to read a picture of the other platform
$script:CalibrationPlatform = ''
$script:CalibrationTable = $null

# Where screenshots, results and the settings.lua backup go by default. Git ignores it (artifacts/).
function Get-DefaultOutFolder
{
    [CmdletBinding()]
    [OutputType([string])]
    param()

    Join-Path $PSScriptRoot 'artifacts'
}

# The Steam folder: on Windows from the registry, with the default install folder as a fallback for a
# machine without that value. On macOS always ~/Library/Application Support/Steam. If Steam lives
# elsewhere, pass -UserDataFolder to the script instead.
function Get-SteamFolder
{
    [CmdletBinding()]
    [OutputType([string])]
    param()

    $steam = $null
    if ($IsMacOS)
    {
        $steam = Join-Path -Path $HOME -ChildPath 'Library' -AdditionalChildPath 'Application Support', 'Steam'
    }
    else
    {
        try
        {
            $steam = (Get-ItemProperty -Path 'HKCU:\Software\Valve\Steam' -Name SteamPath -ErrorAction Stop).SteamPath
        }
        catch
        {
            # Whatever keeps the value from being read, the default install folder below is tried
            $steam = $null
        }
        if ([string]::IsNullOrWhiteSpace($steam)) { $steam = 'C:\Program Files (x86)\Steam' }
    }
    if (-not (Test-Path -LiteralPath $steam -PathType Container))
    {
        throw "Steam folder '$steam' not found. Pass -UserDataFolder <Steam>\userdata\<your Steam id>\$Tf3AppId\local instead."
    }
    [IO.Path]::GetFullPath($steam)
}

# <Steam>/userdata/<id>/3493540/local of the account whose crash_dump/stdout.txt was written last
# (the app's rule). -Override (the script's -UserDataFolder) is used as it is.
function Get-UserDataFolder
{
    [CmdletBinding()]
    [OutputType([string])]
    param([string]$Override)

    if ($Override)
    {
        if (-not (Test-Path -LiteralPath $Override -PathType Container)) { throw "-UserDataFolder '$Override' doesn't exist." }
        return (Resolve-Path -LiteralPath $Override).ProviderPath
    }
    $root = Join-Path (Get-SteamFolder) 'userdata'
    if (-not (Test-Path -LiteralPath $root -PathType Container)) { throw "No userdata folder at '$root'. Pass -UserDataFolder." }
    $best = $null
    $bestWritten = [datetime]::MinValue
    foreach ($account in Get-ChildItem -LiteralPath $root -Directory)
    {
        $local = Join-Path -Path $account.FullName -ChildPath $Tf3AppId -AdditionalChildPath 'local'
        if (-not (Test-Path -LiteralPath $local -PathType Container)) { continue }
        $log = Join-Path -Path $local -ChildPath 'crash_dump' -AdditionalChildPath 'stdout.txt'
        $written = [datetime]::MinValue
        if (Test-Path -LiteralPath $log -PathType Leaf) { $written = (Get-Item -LiteralPath $log).LastWriteTimeUtc }
        if (($null -eq $best) -or ($written -gt $bestWritten)) { $best = $local; $bestWritten = $written }
    }
    if (-not $best)
    {
        throw "No Steam account with Transport Fever 3 user data under '$root'. Start the game once, or pass -UserDataFolder."
    }
    $best
}

function Get-GameLogPath
{
    [CmdletBinding()]
    [OutputType([string])]
    param([string]$UserDataFolder)

    $local = Get-UserDataFolder $UserDataFolder
    Join-Path -Path $local -ChildPath 'crash_dump' -AdditionalChildPath 'stdout.txt'
}

# The UTC time at the start of a game log line ("[2026-10-13 21:15:24Z - MESSAGE ..."), or $null.
function ConvertTo-LogTime
{
    [CmdletBinding()]
    [OutputType([datetime])]
    param([string]$Line)

    if ($Line -notmatch '^\[(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d)Z') { return $null }
    [datetime]::ParseExact($Matches[1], 'yyyy-MM-dd HH:mm:ss', [Globalization.CultureInfo]::InvariantCulture,
        [Globalization.DateTimeStyles]::AssumeUniversal -bor [Globalization.DateTimeStyles]::AdjustToUniversal)
}

# The last log line matching the regex whose time is at or after -Since (UTC), or $null if none, also without a log.
function Find-LogLine
{
    [CmdletBinding()]
    [OutputType([pscustomobject])]
    param([string]$LogPath, [string]$LinePattern, [datetime]$Since = [datetime]::MinValue)

    if (-not (Test-Path -LiteralPath $LogPath -PathType Leaf)) { return $null }
    $found = $null
    foreach ($match in Select-String -LiteralPath $LogPath -Pattern $LinePattern -Encoding utf8)
    {
        $time = ConvertTo-LogTime $match.Line
        if ($null -eq $time)
        {
            if ($Since -gt [datetime]::MinValue) { continue }
        }
        elseif ($time -lt $Since)
        {
            continue
        }
        $found = [pscustomobject]@{ Time = $time; Line = $match.Line }
    }
    $found
}

# Windows: throws when the game presents straight to the display. Its window then keeps an old picture, and a screenshot
# would show that one. The game logs the mode each time it creates its swapchain. Without such a line nothing is checked.
function Assert-LivePicture
{
    [CmdletBinding()]
    param([string]$UserDataFolder)

    $swapchain = Find-LogLine -LogPath (Get-GameLogPath $UserDataFolder) -LinePattern 'Swapchain recreated: .*presentMode = '
    if ($swapchain -and $swapchain.Line -match 'presentMode = Immediate')
    {
        throw ('The game runs without vsync (presentMode = Immediate), so a screenshot would show an old picture. ' +
            'Close the game and run run-game.ps1 prepare, or turn VSync on in its settings.')
    }
}

# The last [drpc-status] line: its time and the parsed JSON, or $null without one.
function Get-LastStatus
{
    [CmdletBinding()]
    [OutputType([pscustomobject])]
    param([string]$LogPath)

    $hit = Find-LogLine -LogPath $LogPath -LinePattern '\[drpc-status\] '
    if (-not $hit) { return $null }
    $json = $hit.Line.Substring($hit.Line.IndexOf('[drpc-status] ') + 14)
    [pscustomobject]@{ Time = $hit.Time; Status = ($json | ConvertFrom-Json) }
}

# A full path for a file to write (relative paths count from the current PowerShell location). Creates its folder.
function Resolve-OutputPath
{
    [CmdletBinding()]
    [OutputType([string])]
    param([string]$Path)

    $full = [IO.Path]::GetFullPath($Path, (Get-Location).ProviderPath)
    $null = New-Item -ItemType Directory -Force -Path ([IO.Path]::GetDirectoryName($full))
    $full
}

# The native helper for macOS (tf3mac.swift), compiled into artifacts/bin on first use and after a change.
function Get-MacHelper
{
    [CmdletBinding()]
    [OutputType([string])]
    param()

    $PSNativeCommandUseErrorActionPreference = $false
    $source = Join-Path $PSScriptRoot 'tf3mac.swift'
    $binary = Join-Path -Path (Get-DefaultOutFolder) -ChildPath 'bin' -AdditionalChildPath 'tf3mac'
    if (-not (Test-Path -LiteralPath $binary) -or
        (Get-Item -LiteralPath $source).LastWriteTimeUtc -gt (Get-Item -LiteralPath $binary).LastWriteTimeUtc)
    {
        if (-not (Get-Command swiftc -ErrorAction SilentlyContinue))
        {
            throw 'swiftc is missing. Install the Xcode command line tools.'
        }
        $null = New-Item -ItemType Directory -Force -Path (Split-Path -Parent $binary)
        & swiftc -O -o $binary $source
        if ($LASTEXITCODE -ne 0) { throw 'Compiling tf3mac.swift failed.' }
    }
    $binary
}

function Assert-WinApp
{
    if (-not (Get-Command winapp -ErrorAction SilentlyContinue))
    {
        throw 'winapp (WinApp CLI 0.7) is not on the PATH. It is needed to drive the settings window.'
    }
}

# winapp with its arguments and its output. Some calls end with a code other than 0 where they find nothing, so
# no code stops the script here, and the callers say in their own words what is missing.
function Invoke-WinApp
{
    [CmdletBinding()]
    [OutputType([string])]
    param([Parameter(Mandatory)][string[]]$ArgumentList)

    $PSNativeCommandUseErrorActionPreference = $false
    & winapp @ArgumentList
}

# A property of an object read from JSON, or $null where the object has none, which strict mode would refuse to read.
function Get-OptionalMember
{
    [CmdletBinding()]
    [OutputType([object])]
    param([object]$InputObject, [Parameter(Mandatory)][string]$Name)

    if ($null -ne $InputObject -and $InputObject.PSObject.Properties[$Name])
    {
        return $InputObject.$Name
    }
    return $null
}

# Adds each of the properties that an object read from JSON lacks, as $null, so that it can be read in strict mode.
function Add-OptionalMember
{
    [CmdletBinding()]
    param([object]$InputObject, [Parameter(Mandatory)][string[]]$Names)

    if ($null -eq $InputObject) { return }
    foreach ($member in $Names)
    {
        if (-not $InputObject.PSObject.Properties[$member])
        {
            Add-Member -InputObject $InputObject -NotePropertyName $member -NotePropertyValue $null
        }
    }
}

# The elements of a UI tree and of their children, in tree order.
function Get-UiElement
{
    [CmdletBinding()]
    [OutputType([object])]
    param([object[]]$UiNode)

    foreach ($element in $UiNode)
    {
        if ($null -eq $element) { continue }
        Add-OptionalMember -InputObject $element -Names 'type', 'name', 'selector', 'expandState', 'y', 'children'
        $element
        Get-UiElement -UiNode $element.children
    }
}

# Every element of the tree that winapp ui inspect --json printed.
function Get-UiTreeElement
{
    [CmdletBinding()]
    [OutputType([object])]
    param([object]$UiTree)

    $top = @(foreach ($window in Get-OptionalMember -InputObject $UiTree -Name 'windows')
        {
            Get-OptionalMember -InputObject $window -Name 'elements'
        })
    Get-UiElement -UiNode $top
}

# The handle of the settings window in the windows that winapp ui list-windows --json printed, as winapp takes it
# with -w, or an empty text.
function Get-SettingsWindowHandle
{
    [CmdletBinding()]
    [OutputType([string])]
    param([object[]]$Window)

    $found = $Window | Where-Object { (Get-OptionalMember -InputObject $_ -Name 'title') -eq 'TF3-DRPC' } |
        Select-Object -First 1
    return [string](Get-OptionalMember -InputObject $found -Name 'hwnd')
}

# The current time, for deadlines and elapsed times.
function Get-UtcNow
{
    [CmdletBinding()]
    [OutputType([datetime])]
    param()

    return [System.TimeProvider]::System.GetUtcNow().UtcDateTime
}

# The running TF3-DRPC process. The app must run from a published copy (docs/500-operations/065-scripted-runs.md).
function Get-AppProcess
{
    [CmdletBinding()]
    [OutputType([System.Diagnostics.Process])]
    param()

    $app = Get-Process -Name $AppProcessName -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $app) { throw "$AppProcessName is not running. Start the published app first." }
    $app
}

# ---- Languages -----------------------------------------------------------------------------------------------
# The game and the app both come in 13 languages. The test scripts never hold a UI name or a pattern in one
# language: they ask for the app's own texts by key (Get-AppText) and build the patterns of the status line from
# the structure (Get-PresencePatterns).

# Code is the game's language code (<userdata>/profile.lua), Resx the culture of the app's texts file (Texts.<Resx>.resx,
# '' is Texts.resx, English) and Culture the one the app formats numbers and dates with. It is the table of
# companion/Tf3Drpc.Core/Languages/LanguageCatalog.cs.
$Tf3Languages = @(
    [pscustomobject]@{ Code = 'de'; Resx = 'de'; Culture = 'de-DE' }
    [pscustomobject]@{ Code = 'en'; Resx = ''; Culture = 'en-US' }
    [pscustomobject]@{ Code = 'es'; Resx = 'es'; Culture = 'es-ES' }
    [pscustomobject]@{ Code = 'fr'; Resx = 'fr'; Culture = 'fr-FR' }
    [pscustomobject]@{ Code = 'it'; Resx = 'it'; Culture = 'it-IT' }
    [pscustomobject]@{ Code = 'ja'; Resx = 'ja'; Culture = 'ja-JP' }
    [pscustomobject]@{ Code = 'ko'; Resx = 'ko'; Culture = 'ko-KR' }
    [pscustomobject]@{ Code = 'nl'; Resx = 'nl'; Culture = 'nl-NL' }
    [pscustomobject]@{ Code = 'pl'; Resx = 'pl'; Culture = 'pl-PL' }
    [pscustomobject]@{ Code = 'pt_BR'; Resx = 'pt-BR'; Culture = 'pt-BR' }
    [pscustomobject]@{ Code = 'ru'; Resx = 'ru'; Culture = 'ru-RU' }
    [pscustomobject]@{ Code = 'zh_CN'; Resx = 'zh-CN'; Culture = 'zh-CN' }
    [pscustomobject]@{ Code = 'zh_TW'; Resx = 'zh-TW'; Culture = 'zh-TW' }
)
$Tf3ResourceFolder = Join-Path -Path $PSScriptRoot -ChildPath '..' -AdditionalChildPath '..', 'companion',
'Tf3Drpc.Core', 'Resources'
# The same pattern as RegexUtils.LanguageCode of the app.
$Tf3LanguageCodePattern = '\blanguage\s*=\s*\{(?:[^{}]|\{[^{}]*\})*?\bcode\s*=\s*"(?<code>[A-Za-z_]+)"'
$script:ResxCache = @{}
$script:TestLanguage = $null

# The entry of $Tf3Languages for a game language code (case-sensitive like the app). Throws for another code.
function Get-LanguageInfo
{
    [CmdletBinding()]
    [OutputType([pscustomobject])]
    param([Parameter(Mandatory)][string]$Code)

    foreach ($language in $Tf3Languages) { if ($language.Code -ceq $Code) { return $language } }
    throw "Unknown language code '$Code'. The game's codes are $($Tf3Languages.Code -join ', ')."
}

# language.code of <userdata>/profile.lua, found like the app does (LanguageCatalog.TryReadLanguageCode), or $null without
# the file or the entry. The game keeps its language only there, not in settings.lua.
function Get-GameLanguageCode
{
    [CmdletBinding()]
    [OutputType([string])]
    param([string]$UserDataFolder)

    try
    {
        $path = Join-Path (Get-UserDataFolder $UserDataFolder) 'profile.lua'
    }
    catch
    {
        # Without a user data folder there is no language of the game, and the caller takes English
        return $null
    }
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { return $null }
    $match = [regex]::Match([IO.File]::ReadAllText($path, [Text.Encoding]::Latin1), $Tf3LanguageCodePattern)
    if ($match.Success) { $match.Groups['code'].Value } else { $null }
}

# The folder of the running TF3-DRPC (its DATA\settings.json is the app's settings), or $null if the app doesn't run.
function Get-RunningAppFolder
{
    [CmdletBinding()]
    [OutputType([string])]
    param()

    $app = Get-Process -Name $AppProcessName -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($app -and $app.Path) { Split-Path -Parent $app.Path }
}

# The language the app and the game are tested in. In this order: -Language (a game code), then the language setting in
# <AppFolder>\DATA\settings.json (a code, or "game": the language of profile.lua). No settings file: the app's default,
# which is "game". -AppFolder defaults to the folder of the running app. Without a profile.lua entry: English, as the
# app does. Returns the language entry plus Source, a text that says where it came from.
function Resolve-TestLanguage
{
    [CmdletBinding()]
    [OutputType([pscustomobject])]
    param([string]$Language, [string]$AppFolder, [string]$UserDataFolder)

    if ($Language) { return (Get-LanguageInfo $Language | Select-Object *, @{ n = 'Source'; e = { '-Language' } }) }
    if (-not $AppFolder) { $AppFolder = Get-RunningAppFolder }
    $setting = 'game'
    $source = 'the app default'
    if ($AppFolder)
    {
        $file = Join-Path -Path $AppFolder -ChildPath 'DATA' -AdditionalChildPath 'settings.json'
        if (Test-Path -LiteralPath $file -PathType Leaf)
        {
            $settings = Get-Content -LiteralPath $file -Raw | ConvertFrom-Json
            $value = Get-OptionalMember -InputObject $settings -Name 'language'
            if ($value) { $setting = [string]$value; $source = $file }
        }
    }
    $code = $setting
    if ($setting -ceq 'game')
    {
        $code = Get-GameLanguageCode $UserDataFolder
        $source = "$source, follows the game (profile.lua)"
        if (-not $code) { $code = 'en'; $source = "$source, no entry found: English" }
    }
    $info = $Tf3Languages | Where-Object { $_.Code -ceq $code } | Select-Object -First 1
    if (-not $info)
    {
        $info = $Tf3Languages | Where-Object { $_.Code -eq 'en' }
        $source = "$source, unknown code '$code': English"
    }
    $info | Select-Object *, @{ n = 'Source'; e = { $source } }
}

# Resolves the language (see Resolve-TestLanguage) and keeps it for Get-AppText and Get-PresencePatterns.
function Set-TestLanguage
{
    [CmdletBinding()]
    param([string]$Language, [string]$AppFolder, [string]$UserDataFolder)

    $source = @{ Language = $Language; AppFolder = $AppFolder; UserDataFolder = $UserDataFolder }
    $script:TestLanguage = Resolve-TestLanguage @source
    Write-Host "Language under test: $($script:TestLanguage.Code) ($($script:TestLanguage.Source))"
}

function Read-ResxTexts
{
    [CmdletBinding()]
    [OutputType([hashtable])]
    param([string]$Resx)

    if ($script:ResxCache.ContainsKey($Resx)) { return $script:ResxCache[$Resx] }
    $name = if ($Resx) { "Texts.$Resx.resx" } else { 'Texts.resx' }
    $path = Join-Path $Tf3ResourceFolder $name
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "No texts file '$path'." }
    $texts = @{}
    $document = [xml](Get-Content -LiteralPath $path -Raw -Encoding utf8)
    foreach ($entry in $document.root.data) { $texts[[string]$entry.name] = [string]$entry.value }
    $script:ResxCache[$Resx] = $texts
    $texts
}

# The app's own text for a key of Texts.resx (StatusAppearance, PresetCareer, InGame, ...) in the language under test,
# or in -Code (a game code) for a check of all languages. A key missing from a translation falls back to English like the app.
function Get-AppText
{
    [CmdletBinding()]
    [OutputType([string])]
    param([Parameter(Mandatory, Position = 0)][string]$Key, [string]$Code)

    $language = if ($Code) { Get-LanguageInfo $Code } else { $script:TestLanguage }
    if (-not $language) { throw 'No language under test. Call Set-TestLanguage first.' }
    $texts = Read-ResxTexts $language.Resx
    if ($texts.ContainsKey($Key) -and $texts[$Key]) { return $texts[$Key] }
    $english = Read-ResxTexts ''
    if ($english.ContainsKey($Key) -and $english[$Key]) { return $english[$Key] }
    throw "No app text '$Key'."
}

$Tf3PresetKeys = [ordered]@{
    career = 'PresetCareer'; network = 'PresetNetwork'; era = 'PresetEra'
    alternating = 'PresetAlternating'; minimal = 'PresetMinimal'; custom = 'PresetCustom'
}

# The picker entry for a preset key (career, network, era, alternating, minimal, custom) in the language under test.
# Any other text is returned as it is.
function Get-PresetText
{
    [CmdletBinding()]
    [OutputType([string])]
    param([Parameter(Mandatory, Position = 0)][string]$KeyOrText, [string]$Code)

    if ($Tf3PresetKeys.Contains($KeyOrText)) { return (Get-AppText $Tf3PresetKeys[$KeyOrText] -Code $Code) }
    $KeyOrText
}

# The month and year of the game date the way the app writes them: the culture's year-and-month pattern
# (PresenceValueUtils.FormatDate), for example "September 1905" or "septiembre de 1905". Japanese and Chinese write the number of the month and a month character after the year.
function Format-AppDate
{
    [CmdletBinding()]
    [OutputType([string])]
    param([int]$Year, [int]$Month, [string]$Code)

    $language = if ($Code) { Get-LanguageInfo $Code } else { $script:TestLanguage }
    $culture = [cultureinfo]::GetCultureInfo($language.Culture)
    [datetime]::new($Year, $Month, 1).ToString($culture.DateTimeFormat.YearMonthPattern, $culture)
}

# ---- Patterns of the status line -----------------------------------------------------------------------------
# The tokens, in regex form. The app owns InGame, the game owns every other word, so a word is a label:
#   Label   one or more words without digits, separators (middle dot, bar) or line breaks: a label of the game
#           (Lines, Year, Paused), a rank, a mode, a climate. It may not start or end with a space.
#   Count   a number the app formats with the thousands separator of the culture (comma, dot, no-break space,
#           narrow no-break space), no sign.
#   Money   a compact amount: the dollar sign, a number, optionally K, M, B or T ($456, $17.3M).
#   Year    four digits, the game year without formatting.
#   Date    the month and year in the culture's year-and-month pattern (see ConvertTo-DateRegex).
$Tf3LabelRegex = '[^\d\u00B7|\s](?:[^\d\u00B7|]*[^\d\u00B7|\s])?'
$Tf3CountRegex = '\d[\d.,\u00A0\u202F]*'
$Tf3MoneyRegex = '[-\u2212]?\$\d[\d.,\u00A0\u202F]*[KMBT]?'

# A .NET year-and-month pattern as a regex: yyyy is four digits, M and MM one or two, MMM and MMMM a month name (any
# characters but spaces and separators: Korean writes the month as a number with a month character), quoted text and other characters are literal, a
# space is any space (ICU uses a no-break space in some cultures).
function ConvertTo-DateRegex
{
    [CmdletBinding()]
    [OutputType([string])]
    param([Parameter(Mandatory)][string]$DateFormat)

    $regex = [Text.StringBuilder]::new()
    $i = 0
    while ($i -lt $DateFormat.Length)
    {
        $c = $DateFormat[$i]
        if ($c -eq "'" -or $c -eq '"')
        {
            $end = $DateFormat.IndexOf($c, $i + 1)
            if ($end -lt 0) { $end = $DateFormat.Length }
            $null = $regex.Append([regex]::Escape($DateFormat.Substring($i + 1, $end - $i - 1)))
            $i = $end + 1
        }
        elseif ($c -eq 'y' -or $c -eq 'M')
        {
            $run = 1
            while (($i + $run) -lt $DateFormat.Length -and $DateFormat[$i + $run] -eq $c) { $run++ }
            if ($c -eq 'y') { $null = $regex.Append($(if ($run -ge 3) { '\d{4}' } else { '\d{2,4}' })) }
            elseif ($run -ge 3) { $null = $regex.Append('[^\s\u00B7|]+') }
            else { $null = $regex.Append('\d{1,2}') }
            $i += $run
        }
        elseif ([char]::IsWhiteSpace($c))
        {
            $null = $regex.Append('\s')
            $i++
        }
        else
        {
            $null = $regex.Append([regex]::Escape([string]$c))
            $i++
        }
    }
    $regex.ToString()
}

# The patterns of the status line of the language under test, the way PresenceBuilder composes it: details, then
# the middle dot with spaces and the state. Preview is what the settings window shows (the lines side by side with " | ", the label of the
# store button taken out), Sent the one line the app sends to Discord. Custom is for the three templates of the custom
# phase of game-tests.ps1 (rank and balance, company value and save name, climate and passengers, each pair joined by the middle dot).
# Checked in every language: the app's own word (InGame) exactly, the number and order of the parts and their
# separators, digits where a count or the year stands, the date in the culture's format, and every game word as a label,
# that is words without digits. Not checked: the game's own words themselves (labels, ranks, modes, climates), which
# the app takes from the game's text files.
function Get-PresencePatterns
{
    [CmdletBinding()]
    [OutputType([pscustomobject])]
    param([string]$SaveName)

    $label = $Tf3LabelRegex; $count = $Tf3CountRegex; $money = $Tf3MoneyRegex
    $sep = ' \u00B7 '
    $culture = [cultureinfo]::GetCultureInfo($script:TestLanguage.Culture)
    $date = ConvertTo-DateRegex $culture.DateTimeFormat.YearMonthPattern
    $inGame = [regex]::Escape((Get-AppText InGame))
    $save = if ($SaveName) { [regex]::Escape($SaveName) } else { '.+?' }
    [pscustomobject]@{
        Label = $label; Count = $count; Money = $money; Date = $date
        Minimal = [pscustomobject]@{
            Preview = "^$inGame$sep\d{4} \| Transport Fever 3"
            Sent = "^$inGame$sep\d{4}$"
        }
        Network = [pscustomobject]@{
            Preview = "^$label\s$count$sep$label\s$count \| $label\s$count$sep\d{4} \| Transport Fever 3"
            Sent = "^$label\s$count$sep$label\s$count$sep$label\s$count$sep\d{4}$"
        }
        Era = [pscustomobject]@{
            Preview = "^$label\s\d{4}$sep$label \| $label \| Transport Fever 3"
            Sent = "^$label\s\d{4}$sep$label$sep$label$"
        }
        # Rank, the mode when there is one (not in the normal game), the date.
        Career = [pscustomobject]@{ Sent = "^$label(?:$sep$label)?$sep$date$" }
        Custom = [pscustomobject]@{
            Preview = "^$label$sep$money \| $money$sep$save \| $label$sep$count"
            Sent = "^$label$sep$money$sep$money$sep$save$"
            Paused = "$sep$save$sep$label$"
            Running = "$sep$save$"
        }
    }
}

# The click points and screen check boxes (calibration.psd1), a hashtable keyed '<platform>-<height>'.
function Get-CalibrationTable
{
    [CmdletBinding()]
    [OutputType([hashtable])]
    param()

    if (-not $script:CalibrationTable)
    {
        $script:CalibrationTable = Import-PowerShellDataFile -LiteralPath (Join-Path $PSScriptRoot 'calibration.psd1')
    }
    $script:CalibrationTable
}

# The set for this platform and a screenshot height in pixels (the 1280 px wide picture: 720 is 16:9, 804 a macOS game window).
# A gap of up to two pixels from rounding is accepted. Its Key entry names the set.
function Get-Calibration
{
    [CmdletBinding()]
    [OutputType([hashtable])]
    param([Parameter(Mandatory)][int]$Height)

    # $script:CalibrationPlatform (set by tf3ctl.ps1 -Platform) reads a picture of the other platform, e.g. a Windows
    # screenshot on a Mac.
    $platform = if ($script:CalibrationPlatform) { $script:CalibrationPlatform }
    elseif ($IsMacOS) { 'macos' }
    elseif ($IsWindows) { 'windows' }
    else { throw 'The test-run scripts run on Windows and macOS only.' }
    $table = Get-CalibrationTable
    $best = $null
    $bestGap = 3
    foreach ($key in $table.Keys)
    {
        if ($key -cnotmatch "^$([regex]::Escape($platform))-") { continue }
        $gap = [Math]::Abs([int]$key.Substring($platform.Length + 1) - $Height)
        if ($gap -lt $bestGap) { $best = $key; $bestGap = $gap }
    }
    if (-not $best)
    {
        throw ("No calibration for $platform at a screenshot height of $Height px (1280x$Height). " +
            "calibration.psd1 has: $(($table.Keys | Sort-Object) -join ', '). " +
            'Another aspect ratio or UI scale needs a set of its own. See docs/500-operations/055-calibration.md.')
    }
    $set = $table[$best]
    $set.Key = $best
    $set
}

# A value of a set by its dotted name ('Points.Quit', 'Screen.MainMenu'). Not calibrated ($null or missing) is an error
# naming the value, or $null with -Optional.
function Get-CalibrationValue
{
    [CmdletBinding()]
    [OutputType([object], [hashtable])]
    param([Parameter(Mandatory)][hashtable]$Set, [Parameter(Mandatory)][string]$Name, [switch]$Optional)

    $value = $Set
    foreach ($part in $Name.Split('.'))
    {
        $value = if ($value -is [hashtable] -and $value.ContainsKey($part)) { $value[$part] } else { $null }
        if ($null -eq $value) { break }
    }
    if (($null -eq $value) -and -not $Optional)
    {
        throw ("'$Name' is not calibrated for the set '$($Set.Key)' (tools/test-run/calibration.psd1). " +
            'Measure it on a screenshot and enter it there: see docs/500-operations/055-calibration.md.')
    }
    return $value
}

# The names (dotted, as above) of the given values that a set doesn't have.
function Get-MissingCalibration
{
    [CmdletBinding()]
    [OutputType([string[]])]
    param([Parameter(Mandatory)][hashtable]$Set, [Parameter(Mandatory)][string[]]$Names)

    $missing = [Collections.Generic.List[string]]::new()
    foreach ($item in $Names)
    {
        if ($null -eq (Get-CalibrationValue $Set $item -Optional)) { $missing.Add($item) }
    }
    return $missing.ToArray()
}
