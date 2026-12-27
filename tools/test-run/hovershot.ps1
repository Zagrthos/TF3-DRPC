#Requires -Version 7.6

<#
.SYNOPSIS
Opens the preset picker of the running TF3-DRPC window, hovers one entry and captures the screen around the
window while the tooltip is open.

.DESCRIPTION
The picture is a copy of the screen region (window plus 400 px to the right), so keep other windows,
Discord above all, away from it. Needs the settings window open and WinApp CLI 0.7.
The language is -Language, else the app's settings.json (-AppFolder, default the folder of the running app),
else the game's profile.lua. See ui-tests.ps1.

.PARAMETER Entry
A preset key (career, network, era, alternating, minimal, custom) or the literal text of a picker entry.
A key is turned into the entry's text in the app's language (common.ps1: Get-AppText), as is the picker's name.

.PARAMETER Out
The PNG file to write.

.PARAMETER Language
The language the app shows, as a game code.

.PARAMETER AppFolder
The folder of the published app.

.EXAMPLE
./tools/test-run/hovershot.ps1 -Entry network -Out network.png
#>
[Diagnostics.CodeAnalysis.SuppressMessageAttribute('UseOneParameterType', 'Entry', Justification = 'The name is what callers of this script type (2026-12-27).')]
[CmdletBinding(PositionalBinding = $false)]
param(
    [Parameter(Mandatory, Position = 0)][string]$Entry,
    [Parameter(Mandatory, Position = 1)][string]$Out,
    [string]$Language,
    [string]$AppFolder
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
. (Join-Path $PSScriptRoot 'common.ps1')
. (Join-Path $PSScriptRoot 'appwindow.ps1')
Assert-WinApp
Set-TestLanguage -Language $Language -AppFolder $AppFolder
$Entry = Get-PresetText $Entry
$pickerName = Get-AppText StatusAppearance
Add-Type -AssemblyName System.Drawing
if (-not ('HoverShot' -as [type]))
{
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class HoverShot {
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
}
'@
}
$null = [HoverShot]::SetProcessDPIAware()
$app = Get-AppProcess
$windows = @(Invoke-WinApp @('ui', 'list-windows', '-a', "$($app.Id)", '--json') 2>$null | ConvertFrom-Json)
$h = Get-SettingsWindowHandle -Window $windows
if (-not $h) { throw 'settings window not visible. Start the app a second time to show it' }
$inspect = @('ui', 'inspect', '-w', $h, '--interactive')
$open = @(Invoke-WinApp $inspect 2>$null | Select-String 'ListItem').Count -gt 0
if (-not $open)
{
    $combo = @(Invoke-WinApp $inspect 2>$null | Select-String -SimpleMatch ('ComboBox "' + $pickerName + '"'))[0]
    $preset = $combo.ToString().Trim().Split(' ')[0]
    $null = Invoke-WinApp @('ui', 'invoke', $preset, '--action', 'expand', '-w', $h)
    Start-Sleep -Milliseconds 800
}
$found = Invoke-WinApp @('ui', 'search', $Entry, '--json', '-w', $h) 2>$null
$search = $found -join "`n" | ConvertFrom-Json
$item = Get-OptionalMember -InputObject $search -Name 'matches' |
    Where-Object { (Get-OptionalMember -InputObject $_ -Name 'type') -eq 'ListItem' } |
    Select-Object -First 1
if (-not $item) { throw "No list item '$Entry'" }
$selector = $item.selector
$job = Start-Job -ScriptBlock { winapp ui hover $using:selector --dwell-time 4000 -w $using:h 2>&1 }
Start-Sleep -Seconds 3
$r = [HoverShot+RECT]::new()
$null = [HoverShot]::GetWindowRect([IntPtr][long]$h, [ref]$r)
$b = [System.Drawing.Bitmap]::new($r.R - $r.L + 400, $r.B - $r.T)
$g = [System.Drawing.Graphics]::FromImage($b)
$g.CopyFromScreen($r.L, $r.T, 0, 0, $b.Size)
$path = [IO.Path]::GetFullPath($Out, (Get-Location).ProviderPath)
$null = New-Item -ItemType Directory -Force -Path ([IO.Path]::GetDirectoryName($path))
$b.Save($path)
$null = Wait-Job $job
Remove-Job $job
"saved $path"
