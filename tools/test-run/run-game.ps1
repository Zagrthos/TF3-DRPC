#Requires -Version 7.6

<#
.SYNOPSIS
Starts, drives and stops Transport Fever 3 for a scripted test run, in any of the game's 13 languages.

.DESCRIPTION
The commands:
  prepare    back up <userdata>/settings.lua and switch screenMode to BORDERLESS and,
             on Windows, vsync to true (screenshots freeze without it). With -Language also back up
             profile.lua and set the game language (game closed only)
  start      start the game through Steam, wait for the process and for "Main menu is ready", then until
             the Mod Hub downloads on the main menu are finished (the bar under the account box is gone)
  load       Load Game tile. With a name type it into the filter, then the first card's
             Load Game button, and wait for the savegame to load, clicking "Start Game" if needed
  quit       find out whether the game menu is open (open it if not), Quit, Return to Desktop (no save),
             from the main menu the exit icon, and wait for the process to end
  restore    copy the backups of settings.lua and profile.lua back (game closed only)
  continue   old name of load: the build 40423 main menu has no "Continue" tile any more

The click points and the boxes of the screen checks are in the 1280 px wide screenshot of tf3ctl.ps1 and come from
calibration.psd1, the set for the platform and the height of the screenshot (tf3ctl.ps1 size): Windows 16:9 (720),
macOS (804). They are the same in every language: the layout doesn't depend on the language, only the texts do.
A point that is not calibrated there ($null) stops the command before the first click with a message naming it. Pass
-LoadGameTilePoint, -FilterPoint, -SaveCardPoint, -StartGamePoint, -MenuButtonPoint, -QuitPoint, -ToDesktopPoint or
-ExitPoint (x,y) to override or fill in a point, or calibrate (docs/500-operations/055-calibration.md). While the
screen checks of a set are not calibrated, start doesn't wait for the downloads, load doesn't check the main menu
and quit presses Escape and clicks blind, each with a warning.

.PARAMETER Command
prepare, start, load, quit, restore or continue. Without one the script prints the usage.

.PARAMETER OutFolder
Where the backups (settings.lua.orig, profile.lua.orig) live (default: artifacts next to the scripts, ignored by git).

.PARAMETER UserDataFolder
<Steam>\userdata\<your Steam id>\3493540\local. Without it the folder of the account whose game log was written
last is used (see common.ps1).

.PARAMETER Language
A game language code: de, en, es, fr, it, ja, ko, nl, pl, pt_BR, ru, zh_CN or zh_TW. The game keeps its language in
<userdata>/profile.lua (language = { code = "de", ... }), not in settings.lua. It is locked in a running game, so it is
set here while the game is closed. The game rewrites the file when it quits, so restore only afterwards.

.PARAMETER SaveName
The savegame to load, typed into the filter box of the Load Game screen. Without it the first card is loaded: the save
written last (the grid is sorted by date). The line "Loading game from file" that load prints shows which file it was.

.PARAMETER StartTimeoutSeconds
How long start waits for the main menu.

.PARAMETER LoadTimeoutSeconds
How long load waits for the savegame.

.PARAMETER DownloadTimeoutSeconds
How long start waits for the Mod Hub downloads (a load while they run must be avoided).

.PARAMETER NoMenuCheck
quit: don't look at the screen, press Escape once and click the points (the old behaviour), for a menu that isn't
calibrated or shows dialogues (a campaign mission).

.PARAMETER Editor
quit in the map editor: its menu has one more entry, so Quit and Return to Desktop are lower (EditorQuit and
EditorToDesktop in calibration.psd1). Implies -NoMenuCheck.

.PARAMETER LoadGameTilePoint
The point x,y of the Load Game tile instead of the one of calibration.psd1.

.PARAMETER FilterPoint
The point x,y of the filter box of the Load Game screen.

.PARAMETER SaveCardPoint
The point x,y of the first card's Load Game button.

.PARAMETER StartGamePoint
The point x,y of "Start Game" on the loading screen.

.PARAMETER MenuButtonPoint
The point x,y of the game menu button.

.PARAMETER QuitPoint
The point x,y of "Quit" in the game menu.

.PARAMETER ToDesktopPoint
The point x,y of "Return to Desktop" in the flyout of "Quit".

.PARAMETER ExitPoint
The point x,y of the exit icon of the main menu.

.EXAMPLE
./tools/test-run/run-game.ps1 -Command prepare -Language de

.EXAMPLE
./tools/test-run/run-game.ps1 -Command prepare -Language de -WhatIf

.EXAMPLE
./tools/test-run/run-game.ps1 -Command start

.EXAMPLE
./tools/test-run/run-game.ps1 -Command quit

.EXAMPLE
./tools/test-run/run-game.ps1 -Command restore

.EXAMPLE
./tools/test-run/run-game.ps1 -Command load -SaveName Archipelago -LoadTimeoutSeconds 400
#>
[CmdletBinding(PositionalBinding = $false, SupportsShouldProcess)]
[Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSReviewUnusedParameter', 'OutFolder', Justification = 'The functions below read it, which the rule does not follow (2026-12-27).')]
[Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSReviewUnusedParameter', 'DownloadTimeoutSeconds', Justification = 'The functions below read it, which the rule does not follow (2026-12-27).')]
[Diagnostics.CodeAnalysis.SuppressMessageAttribute('UseOneParameterType', 'Command', Justification = 'The name is what callers of this script type (2026-12-27).')]
param(
    [Parameter(Position = 0)][string]$Command,
    [string]$OutFolder = (Join-Path $PSScriptRoot 'artifacts'),
    [string]$UserDataFolder,
    [string]$Language,
    [string]$SaveName,
    [int]$StartTimeoutSeconds = 240,
    [int]$LoadTimeoutSeconds = 300,
    [int]$DownloadTimeoutSeconds = 900,
    [switch]$NoMenuCheck,
    [switch]$Editor,
    # Coordinates of the 1280 px wide screenshot. Without them the points of calibration.psd1 are used.
    [int[]]$LoadGameTilePoint = @(),
    [int[]]$FilterPoint = @(),
    [int[]]$SaveCardPoint = @(),
    [int[]]$StartGamePoint = @(),
    [int[]]$MenuButtonPoint = @(),
    [int[]]$QuitPoint = @(),
    [int[]]$ToDesktopPoint = @(),
    [int[]]$ExitPoint = @()
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
. (Join-Path $PSScriptRoot 'common.ps1')
. (Join-Path $PSScriptRoot 'screen.ps1')

$script:RunCalibration = $null
$script:shotProblem = ''

$commands = @('prepare', 'start', 'load', 'continue', 'quit', 'restore')
$usage = @'
Usage: run-game.ps1 <command> [options]
Commands:
  prepare    back up settings.lua, set screenMode to BORDERLESS and, on Windows, vsync to true; with
             -Language <code> also set the game language in profile.lua (game must be closed)
  start      start the game through Steam, wait for the main menu and for the Mod Hub downloads
  load       load a savegame from the Load Game screen (-SaveName <name>, else the newest) and wait until it is ready
  quit       leave the game through its menu and wait for the process to end
  restore    put the backed-up settings.lua and profile.lua back (game must be closed)
  continue   old name of load
Options: -OutFolder, -UserDataFolder, -Language, -SaveName, -StartTimeoutSeconds, -LoadTimeoutSeconds,
         -DownloadTimeoutSeconds, -NoMenuCheck, -Editor, -LoadGameTilePoint, -FilterPoint, -SaveCardPoint, -StartGamePoint,
         -MenuButtonPoint, -QuitPoint, -ToDesktopPoint, -ExitPoint
See the header of this script and docs/500-operations/065-scripted-runs.md.
'@

if (-not $Command) { $usage; return }
if ($Command -notin $commands) { throw "Unknown command '$Command'.`n$usage" }
foreach ($point in $LoadGameTilePoint, $FilterPoint, $SaveCardPoint, $StartGamePoint, $MenuButtonPoint, $QuitPoint,
    $ToDesktopPoint, $ExitPoint)
{
    if ($point.Count -notin 0, 2) { throw 'Every -...Point takes two numbers: x,y' }
}
if ($Command -eq 'continue')
{
    'The main menu of build 40423 has no "Continue" tile any more: continue runs load now ' +
    '(the newest savegame, or -SaveName).'
    $Command = 'load'
}

# These three drive the game, which has no dry run, so -WhatIf stops here. prepare and restore ask before each file.
if ($Command -in 'start', 'load', 'quit' -and -not $PSCmdlet.ShouldProcess('Transport Fever 3', $Command)) { return }

$ctl = Join-Path $PSScriptRoot 'tf3ctl.ps1'

function Get-GameProcess
{
    [CmdletBinding()]
    [OutputType([System.Diagnostics.Process])]
    param()

    Get-Process -Name $Tf3ProcessName -ErrorAction SilentlyContinue | Select-Object -First 1
}

function Assert-GameClosed
{
    if (Get-GameProcess)
    {
        throw 'Transport Fever 3 is running. Close it first (settings.lua and profile.lua are rewritten when it quits).'
    }
}

function Get-SettingsLuaPath
{
    [CmdletBinding()]
    [OutputType([string])]
    param()

    $path = Join-Path (Get-UserDataFolder $UserDataFolder) 'settings.lua'
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "No settings.lua at '$path'. Start the game once first." }
    $path
}

function Get-ProfileLuaPath
{
    [CmdletBinding()]
    [OutputType([string])]
    param()

    $path = Join-Path (Get-UserDataFolder $UserDataFolder) 'profile.lua'
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "No profile.lua at '$path'. Start the game once first." }
    $path
}

# The value of a top-level key in the text of settings.lua, without quotes, or "(not found)" without the key.
function Get-LuaValue
{
    [CmdletBinding()]
    [OutputType([string])]
    param([string]$Text, [string]$Key)

    $found = [regex]::Match($Text, "(?m)^\s*$Key\s*=\s*""?(\w+)")
    if ($found.Success) { $found.Groups[1].Value } else { '(not found)' }
}

function Get-BackupFolder
{
    [CmdletBinding()]
    [OutputType([string])]
    param()

    [IO.Path]::GetFullPath($OutFolder, (Get-Location).ProviderPath)
}

function Get-BackupPath
{
    [CmdletBinding()]
    [OutputType([string])]
    param()

    Join-Path (Get-BackupFolder) 'settings.lua.orig'
}

function Get-ProfileBackupPath
{
    [CmdletBinding()]
    [OutputType([string])]
    param()

    Join-Path (Get-BackupFolder) 'profile.lua.orig'
}

function Get-NowUtc
{
    [CmdletBinding()]
    [OutputType([datetime])]
    param()

    # The game log has whole-second stamps, so look two seconds back.
    (Get-UtcNow).AddSeconds(-2)
}

# Waits for the first log line matching the pattern at or after -Since, or returns $null at the timeout.
function Wait-LogLine
{
    [CmdletBinding()]
    [OutputType([pscustomobject])]
    param([string]$LinePattern, [datetime]$Since, [int]$Seconds)

    $log = Get-GameLogPath $UserDataFolder
    $deadline = (Get-UtcNow).AddSeconds($Seconds)
    do
    {
        $hit = Find-LogLine -LogPath $log -LinePattern $LinePattern -Since $Since
        if ($hit) { return $hit }
        Start-Sleep -Seconds 2
    } while ((Get-UtcNow) -lt $deadline)
    $null
}

# The calibration set (calibration.psd1) for the game window now: the platform and the height of tf3ctl.ps1's screenshot.
function Get-RunCalibration
{
    [CmdletBinding()]
    [OutputType([hashtable])]
    param()

    if (-not $script:RunCalibration)
    {
        $size = & $ctl size
        if ("$size" -notmatch '^(\d+)x(\d+)$') { throw "tf3ctl.ps1 size answered '$size', not <width>x<height>." }
        $script:RunCalibration = Get-Calibration ([int]$Matches[2])
    }
    $script:RunCalibration
}

# A click point: the one given on the command line, else Points.<Name> of the calibration set. Stops with a message
# naming it when it isn't calibrated. -Name is the point's name without "Point", as in the parameter -<Name>Point.
function Get-Point
{
    [CmdletBinding()]
    [OutputType([int[]])]
    param([Parameter(Mandatory)][string]$Name, [int[]]$Given)

    if ($Given.Count -eq 2) { return $Given }
    try
    {
        $value = Get-CalibrationValue (Get-RunCalibration) "Points.$Name"
    }
    catch
    {
        throw "$($_.Exception.Message) Or pass the point as -${Name}Point x,y."
    }
    $value
}

# True if the calibration set has all of the dotted names ('Screen.MainMenu', 'Points.Exit').
function Test-RunCalibrated
{
    [CmdletBinding()]
    [OutputType([bool])]
    param([string[]]$Names)

    @(Get-MissingCalibration (Get-RunCalibration) $Names).Count -eq 0
}

# What Get-ScreenState needs, and what the download wait needs.
$stateValues = 'Screen.DarkPanel', 'Screen.GameMenu', 'Screen.QuitFlyout', 'Screen.MainMenu', 'Points.Quit'
$downloadValues = 'Screen.MainMenu', 'Screen.DownloadBar'

function Invoke-Click
{
    [CmdletBinding()]
    param([int[]]$Point)

    $null = & $ctl click $Point[0] $Point[1]
}

# A screenshot of the game window as pixels (see screen.ps1).
function Get-GameShot
{
    [CmdletBinding()]
    [OutputType([pscustomobject])]
    param()

    $temp = Join-Path ([IO.Path]::GetTempPath()) "tf3-shot-$([guid]::NewGuid().ToString('N')).png"
    try
    {
        $null = & $ctl shot $temp
        Read-Screenshot $temp
    }
    finally
    {
        Remove-Item -LiteralPath $temp -ErrorAction SilentlyContinue
    }
}

# The screen state (screen.ps1) now, or $null when no screenshot was possible (the game not in front yet, or its picture
# frozen). $script:shotProblem then says why.
function Get-GameScreenState
{
    [CmdletBinding()]
    [OutputType([string])]
    param()

    $script:shotProblem = ''
    try
    {
        $row = @{}
        if ($QuitPoint.Count -eq 2) { $row.QuitY = $QuitPoint[1] }
        Get-ScreenState (Get-GameShot) @row
    }
    catch
    {
        # Whatever kept the screenshot from being taken, the caller says it in its own message
        $script:shotProblem = " No screenshot: $($_.Exception.Message)"
        $null
    }
}

# Waits until the main menu shows no download bar. While Mod Hub downloads run the menu shows a progress bar under the
# account box, and loading a game then must be avoided. The game log has no line for the end of the downloads, so the
# bar on the screen is the only sign. Needs two checks without the bar in a row, in case it blinks between two mods.
function Wait-DownloadsFinished
{
    [CmdletBinding()]
    [OutputType([string])]
    param()

    try
    {
        $calibrated = Test-RunCalibrated $downloadValues
    }
    catch
    {
        # Whatever kept the set from being read, the run goes on without the wait and says so
        Write-Warning "$($_.Exception.Message) Not waiting for the Mod Hub downloads. Wait for them by hand."
        return
    }
    if (-not $calibrated)
    {
        Write-Warning ('The download bar check is not calibrated for ' +
            "'$((Get-RunCalibration).Key)' (calibration.psd1), " +
            'so this does not wait for the Mod Hub downloads. Wait for them by hand.')
        return
    }
    Start-Sleep -Seconds 5 # the bar needs a moment to appear after the log line
    $started = Get-UtcNow
    $deadline = $started.AddSeconds($DownloadTimeoutSeconds)
    $announced = $false
    $clear = 0
    while ($true)
    {
        $shot = $null
        $problem = ''
        try
        {
            $shot = Get-GameShot
        }
        catch
        {
            # Whatever kept the screenshot from being taken, the loop waits and tries again
            $problem = $_.Exception.Message
        }
        if ($null -eq $shot)
        {
            $clear = 0
            $detail = "no screenshot yet: $problem"
        }
        elseif (-not (Test-MainMenu $shot))
        {
            $clear = 0
            $detail = 'the main menu is not on the screen'
        }
        elseif (Test-DownloadBar $shot)
        {
            $clear = 0
            $detail = 'Mod Hub downloads running'
        }
        else
        {
            $clear++
            if ($clear -ge 2)
            {
                if ($announced)
                {
                    "Mod Hub downloads finished after $([int]((Get-UtcNow) - $started).TotalSeconds) s."
                }
                else { 'No Mod Hub downloads running.' }
                return
            }
            Start-Sleep -Seconds 3
            continue
        }
        $waited = [int]((Get-UtcNow) - $started).TotalSeconds
        if ((Get-UtcNow) -ge $deadline)
        {
            throw "Still not clear after $DownloadTimeoutSeconds s ($detail). Check the main menu with tf3ctl.ps1 shot x.png."
        }
        "Waiting for the main menu to be clear of downloads, $waited s ($detail)."
        $announced = $true
        Start-Sleep -Seconds 10
    }
}

# Gets from any screen of a running game to Return to Desktop, or from the main menu to the exit icon. The game menu has
# state: Escape opens and closes it (and first closes an open window), so the screen is looked at before every step.
# Escape and the menu button alternate, because the game sometimes ignored Escape right after another window was in front.
function Invoke-QuitSteps
{
    [CmdletBinding()]
    [OutputType([string])]
    param()

    $escapes = 0
    $quitClicks = 0
    for ($step = 1; $step -le 8; $step++)
    {
        $state = Get-GameScreenState
        switch ($state)
        {
            'quit-flyout' { Invoke-Click $ToDesktopPoint; return 'Return to Desktop' }
            'main-menu' { Invoke-Click $ExitPoint; return 'the exit icon of the main menu' }
            'game-menu'
            {
                if ($quitClicks -ge 3)
                {
                    throw ("The Quit flyout didn't open after $quitClicks clicks at $($QuitPoint -join ','). " +
                        'Check the point with tf3ctl.ps1 shot x.png.')
                }
                Invoke-Click $QuitPoint
                $quitClicks++
            }
            default
            {
                # Closed menu, an open window, a loading screen, or no screenshot ($null).
                if (($escapes % 2) -eq 0) { $null = & $ctl key ESCAPE } else { Invoke-Click $MenuButtonPoint }
                $escapes++
            }
        }
        Start-Sleep -Milliseconds 1500
    }
    throw ("No way to the game's quit entry found: the last screen was '$state'.$shotProblem " +
        'Look at it with tf3ctl.ps1 shot x.png and open the menu by hand, or use -NoMenuCheck.')
}

switch ($Command)
{
    'prepare'
    {
        Assert-GameClosed
        $settings = Get-SettingsLuaPath
        $backup = Get-BackupPath
        # Latin-1 maps every byte to one character, so the file comes back byte for byte except for the edit.
        $text = [IO.File]::ReadAllText($settings, [Text.Encoding]::Latin1)
        # Case-sensitive and at the line start: "oldScreenMode" and "oldVsync" are other keys.
        $edited = [regex]::Replace($text, '(?m)^(\s*screenMode\s*=\s*)"FULLSCREEN"', '$1"BORDERLESS"')
        # Without vsync the game presents straight to the display on Windows, and every screenshot shows an old picture.
        if (-not $IsMacOS) { $edited = [regex]::Replace($edited, '(?m)^(\s*vsync\s*=\s*)false\b', '$1true') }
        $changeSettings = $edited -cne $text
        $current = "screenMode $(Get-LuaValue $edited 'screenMode'), vsync $(Get-LuaValue $edited 'vsync')"
        $messages = [Collections.Generic.List[string]]::new()
        if (-not $changeSettings) { $messages.Add("settings.lua has $current. Nothing changed, no backup made.") }
        $profilePath = $null
        $profileText = $null
        $codeGroup = $null
        $changeLanguage = $false
        if ($Language)
        {
            $wanted = Get-LanguageInfo $Language
            $profilePath = Get-ProfileLuaPath
            $profileText = [IO.File]::ReadAllText($profilePath, [Text.Encoding]::Latin1)
            $found = [regex]::Match($profileText, $Tf3LanguageCodePattern)
            if (-not $found.Success)
            {
                throw "No language.code entry in '$profilePath'. Start the game once and set a language in its settings."
            }
            $codeGroup = $found.Groups['code']
            $changeLanguage = $codeGroup.Value -cne $wanted.Code
            if (-not $changeLanguage)
            {
                $messages.Add("profile.lua has the language $($wanted.Code) already. Nothing changed, no backup made.")
            }
        }
        # Check everything before the first write, so that a refusal leaves both files alone.
        if ($changeSettings -and (Test-Path -LiteralPath $backup))
        {
            throw "A backup exists already: '$backup'. Run 'restore' first, or delete it if it is outdated."
        }
        if ($changeLanguage -and (Test-Path -LiteralPath (Get-ProfileBackupPath)))
        {
            throw "A backup exists already: '$(Get-ProfileBackupPath)'. Run 'restore' first, or delete it if it is outdated."
        }
        if ($changeSettings -and $PSCmdlet.ShouldProcess($settings, "Back up and set $current"))
        {
            $null = New-Item -ItemType Directory -Force -Path (Split-Path -Parent $backup)
            Copy-Item -LiteralPath $settings -Destination $backup
            [IO.File]::WriteAllText($settings, $edited, [Text.Encoding]::Latin1)
            $messages.Add("settings.lua has $current now. Backup: $backup")
        }
        if ($changeLanguage -and $PSCmdlet.ShouldProcess($profilePath, "Back up and set the language $($wanted.Code)"))
        {
            $profileBackup = Get-ProfileBackupPath
            $null = New-Item -ItemType Directory -Force -Path (Split-Path -Parent $profileBackup)
            Copy-Item -LiteralPath $profilePath -Destination $profileBackup
            $after = $profileText.Substring($codeGroup.Index + $codeGroup.Length)
            $editedProfile = $profileText.Substring(0, $codeGroup.Index) + $wanted.Code + $after
            [IO.File]::WriteAllText($profilePath, $editedProfile, [Text.Encoding]::Latin1)
            $messages.Add("The game language is $($wanted.Code) now (was $($codeGroup.Value)). Backup: $profileBackup")
        }
        if (-not $WhatIfPreference -and ($changeSettings -or $changeLanguage)) { $messages.Add('After the run: run-game.ps1 restore') }
        $messages
    }
    'restore'
    {
        Assert-GameClosed
        $backup = Get-BackupPath
        $profileBackup = Get-ProfileBackupPath
        $restored = [Collections.Generic.List[string]]::new()
        $hasSettings = Test-Path -LiteralPath $backup -PathType Leaf
        $hasProfile = Test-Path -LiteralPath $profileBackup -PathType Leaf
        if (-not $hasSettings -and -not $hasProfile) { throw "No backup at '$backup' or '$profileBackup'. Nothing to restore." }
        if ($hasSettings -and $PSCmdlet.ShouldProcess((Get-SettingsLuaPath), "Restore from $backup and delete the backup"))
        {
            Copy-Item -LiteralPath $backup -Destination (Get-SettingsLuaPath) -Force
            Remove-Item -LiteralPath $backup
            $restored.Add("settings.lua restored from $backup (backup deleted).")
        }
        if ($hasProfile -and $PSCmdlet.ShouldProcess((Get-ProfileLuaPath), "Restore from $profileBackup and delete the backup"))
        {
            Copy-Item -LiteralPath $profileBackup -Destination (Get-ProfileLuaPath) -Force
            Remove-Item -LiteralPath $profileBackup
            $restored.Add("profile.lua restored from $profileBackup (backup deleted).")
        }
        $restored
    }
    'start'
    {
        if (Get-GameProcess) { throw 'Transport Fever 3 is running already.' }
        if ($IsMacOS) { & open "steam://rungameid/$Tf3AppId" } else { Start-Process "steam://rungameid/$Tf3AppId" }
        $deadline = (Get-UtcNow).AddSeconds($StartTimeoutSeconds)
        $game = $null
        while (-not $game -and (Get-UtcNow) -lt $deadline)
        {
            Start-Sleep -Seconds 2
            $game = Get-GameProcess
        }
        if (-not $game) { throw "The game process didn't appear within $StartTimeoutSeconds s. Is Steam logged in?" }
        $startedUtc = $game.StartTime.ToUniversalTime()
        "Game process started at $($startedUtc.ToString('HH:mm:ss'))Z."
        # The log still holds the previous session until the game truncates it, so only a line written after the process start counts.
        $remaining = [int]($deadline - (Get-UtcNow)).TotalSeconds
        $menu = Wait-LogLine -LinePattern 'Main menu is ready' -Since $startedUtc -Seconds ([Math]::Max($remaining, 30))
        if (-not $menu) { throw 'No "Main menu is ready" in the game log in time.' }
        "Main menu is ready ($($menu.Time.ToString('HH:mm:ss'))Z)."
        Wait-DownloadsFinished
    }
    'load'
    {
        if (-not (Get-GameProcess)) { throw 'Transport Fever 3 is not running. Run start first.' }
        # Every point first, so that a missing one stops the command before the first click.
        $LoadGameTilePoint = Get-Point 'LoadGameTile' $LoadGameTilePoint
        $SaveCardPoint = Get-Point 'SaveCard' $SaveCardPoint
        $StartGamePoint = Get-Point 'StartGame' $StartGamePoint
        if ($SaveName) { $FilterPoint = Get-Point 'Filter' $FilterPoint }
        if (Test-RunCalibrated $stateValues)
        {
            # Not blind: the points are those of the main menu, and a download must not run while a game loads.
            $state = Get-GameScreenState
            if ($state -ne 'main-menu')
            {
                throw ("The main menu is not on the screen (it shows '$state'), and load starts there.$shotProblem " +
                    'Check with tf3ctl.ps1 shot x.png.')
            }
            Wait-DownloadsFinished
        }
        else
        {
            Write-Warning ('The screen checks are not calibrated for ' +
                "'$((Get-RunCalibration).Key)' (calibration.psd1), " +
                'so this checks neither the main menu nor the downloads. Make sure the main menu shows and no download runs.')
        }
        $since = Get-NowUtc
        Invoke-Click $LoadGameTilePoint
        Start-Sleep -Seconds 3
        if ($SaveName)
        {
            Invoke-Click $FilterPoint
            Start-Sleep -Milliseconds 500
            $null = & $ctl type $SaveName
            Start-Sleep -Seconds 2
        }
        Invoke-Click $SaveCardPoint
        $loading = Wait-LogLine -LinePattern 'Loading game from file' -Since $since -Seconds 60
        if (-not $loading) { throw 'No "Loading game from file" after the click. Check the points with tf3ctl.ps1 shot x.png.' }
        "Loading: $($loading.Line.Trim())"
        if ($SaveName -and ($loading.Line.IndexOf($SaveName, [StringComparison]::OrdinalIgnoreCase) -lt 0))
        {
            Write-Warning ("The line doesn't mention '$SaveName'. The file name can differ from the name shown, " +
                'but check that the right save loads.')
        }
        $deadline = (Get-UtcNow).AddSeconds($LoadTimeoutSeconds)
        $nextClick = (Get-UtcNow).AddSeconds(15)
        while ((Get-UtcNow) -lt $deadline)
        {
            $ready = Find-LogLine -LogPath (Get-GameLogPath $UserDataFolder) -LinePattern 'Game is ready' -Since $since
            if ($ready) { return "Game is ready ($($ready.Time.ToString('HH:mm:ss'))Z)." }
            # The loading screen can wait for a click on "Start Game". Clicking while it loads does no harm.
            if ((Get-UtcNow) -ge $nextClick)
            {
                Invoke-Click $StartGamePoint
                $nextClick = (Get-UtcNow).AddSeconds(20)
            }
            Start-Sleep -Seconds 2
        }
        throw "No 'Game is ready' within $LoadTimeoutSeconds s."
    }
    'quit'
    {
        $game = Get-GameProcess
        if (-not $game) { throw 'Transport Fever 3 is not running.' }
        $since = Get-NowUtc
        $blind = $NoMenuCheck -or $Editor
        $prefix = if ($Editor) { 'Editor' } else { '' }
        $QuitPoint = Get-Point "${prefix}Quit" $QuitPoint
        $ToDesktopPoint = Get-Point "${prefix}ToDesktop" $ToDesktopPoint
        if (-not $blind)
        {
            $quitValues = $stateValues + @('Points.MenuButton', 'Points.Exit')
            if (Test-RunCalibrated $quitValues)
            {
                $MenuButtonPoint = Get-Point 'MenuButton' $MenuButtonPoint
                $ExitPoint = Get-Point 'Exit' $ExitPoint
            }
            else
            {
                Write-Warning ('The screen checks are not calibrated for ' +
                    "'$((Get-RunCalibration).Key)' (calibration.psd1), " +
                    'so this leaves blind: Escape, then the Quit and Return to Desktop points. ' +
                    'Make sure the game menu was closed and the game is not in the main menu.')
                $blind = $true
            }
        }
        if ($blind)
        {
            # Blind, as before: Escape toggles the menu, so start with it closed.
            $null = & $ctl key ESCAPE
            Start-Sleep -Seconds 2
            Invoke-Click $QuitPoint
            Start-Sleep -Seconds 2
            Invoke-Click $ToDesktopPoint
        }
        else
        {
            "Left through $(Invoke-QuitSteps)."
        }
        if (-not $game.WaitForExit(120000))
        {
            throw "The game didn't end within 120 s. Check the screen with tf3ctl.ps1 shot x.png."
        }
        $log = Get-GameLogPath $UserDataFolder
        $end = Find-LogLine -LogPath $log -LinePattern 'Normal shutdown|Ungraceful exit' -Since $since
        if ($end) { "Game ended: $($end.Line.Trim())" } else { 'Game ended; no shutdown line in the log.' }
    }
}
