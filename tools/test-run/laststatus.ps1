#Requires -Version 7.6

<#
.SYNOPSIS
Prints the last [drpc-status] line of the game log: its time and the values the presets use.

.DESCRIPTION
Reads the log only.

.PARAMETER UserDataFolder
<Steam>\userdata\<your Steam id>\3493540\local. Without it the folder is found like the app does
(see common.ps1).

.EXAMPLE
./tools/test-run/laststatus.ps1
#>
[CmdletBinding(PositionalBinding = $false)]
param([Parameter(Position = 0)][string]$UserDataFolder)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')

$last = Get-LastStatus (Get-GameLogPath $UserDataFolder)
if (-not $last) { 'no status line'; return }
$status = $last.Status
# The mod leaves out what it can't read, and strict mode would refuse to read a property that isn't there.
Add-OptionalMember -InputObject $status -Names @(
    'rank', 'year', 'month', 'speedup', 'company_numberOfLines', 'company_totalStations', 'company_railVehicles',
    'company_roadVehicles', 'company_trams', 'company_aircrafts', 'company_ships', 'passengersTransported',
    'cargoTransported', 'balance', 'company_totalAssets', 'company_debt', 'saveName', 'climate')
$vehicles = $status.company_roadVehicles + $status.company_railVehicles + $status.company_trams +
$status.company_aircrafts + $status.company_ships
[pscustomobject]@{
    time         = $last.Time.ToString('yyyy-MM-dd HH:mm:ss\Z')
    rank         = $status.rank
    year         = $status.year
    month        = $status.month
    speedup      = $status.speedup
    lines        = $status.company_numberOfLines
    stations     = $status.company_totalStations
    trains       = $status.company_railVehicles
    vehicles     = $vehicles
    passengers   = $status.passengersTransported
    cargo        = $status.cargoTransported
    balance      = $status.balance
    companyValue = $status.company_totalAssets + $status.balance - $status.company_debt
    saveName     = $status.saveName
    climate      = $status.climate
} | Format-List
