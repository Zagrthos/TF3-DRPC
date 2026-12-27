#Requires -Version 7.6

<#
.SYNOPSIS
Prints the texts of the TF3-DRPC settings window in tree order, which follows the XAML.

.DESCRIPTION
The order is: game status, Discord connection, the preview heading, the preview lines, the language heading, ...
in the language the app shows (it needs no language setting of its own: it prints what the window has).
The tree order is used, not the screen position: after the settings scrolled, positions misread.
Needs the app running with its settings window open (start the exe a second time) and WinApp CLI 0.7.

.PARAMETER Limit
Prints the first Limit texts (default 12).

.EXAMPLE
./tools/test-run/apptext.ps1 -Limit 20
#>
[CmdletBinding(PositionalBinding = $false)]
param([Parameter(Position = 0)][int]$Limit = 12)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
. (Join-Path $PSScriptRoot 'common.ps1')
. (Join-Path $PSScriptRoot 'appwindow.ps1')

Assert-WinApp
$app = Get-AppProcess
$windows = @(Invoke-WinApp @('ui', 'list-windows', '-a', "$($app.Id)", '--json') 2>$null | ConvertFrom-Json)
$hwnd = Get-SettingsWindowHandle -Window $windows
if (-not $hwnd) { throw 'settings window not visible. Start the app a second time to show it' }
$inspected = Invoke-WinApp @('ui', 'inspect', '-w', $hwnd, '--json', '--depth', '14') 2>$null
$json = $inspected -join "`n" | ConvertFrom-Json
$texts = @(Get-UiTreeElement -UiTree $json | Where-Object { $_.type -eq 'Text' -and $_.name } |
        Select-Object -ExpandProperty name)
$texts | Select-Object -First $Limit
