#Requires -Version 7.6

<#
.SYNOPSIS
Links the mod from this repository into the TF3 staging area ("My Mods").

.DESCRIPTION
Creates a link <Steam>/userdata/<steamid>/3493540/local/staging_area/zagrthos_drpc that points to
mod/zagrthos_drpc in this repository, so edits in the repository are live in the game: a directory
junction on Windows, a symbolic link on macOS. Neither needs admin rights. Run it once per Steam
account. -Remove deletes the link again (the repository files stay untouched).

.PARAMETER SteamId
Steam account folder under <Steam>\userdata. Defaults to every account that has TF3 user data.

.PARAMETER Remove
Removes the junction instead of creating it.

.EXAMPLE
./tools/install-mod.ps1

.EXAMPLE
./tools/install-mod.ps1 -Remove

.EXAMPLE
./tools/install-mod.ps1 -WhatIf
#>
[CmdletBinding(PositionalBinding = $false, SupportsShouldProcess)]
param(
    [Parameter(Position = 0)][string]$SteamId,
    [switch]$Remove
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$modId = 'zagrthos_drpc'
$tf3AppId = '3493540'
$source = Join-Path $PSScriptRoot (Join-Path '..' (Join-Path 'mod' $modId)) | Resolve-Path
$linkType = if ($IsMacOS) { 'SymbolicLink' } else { 'Junction' }

$steamPath = if ($IsMacOS)
{
    Join-Path -Path $HOME -ChildPath 'Library' -AdditionalChildPath 'Application Support', 'Steam'
}
else
{
    (Get-ItemProperty -Path 'HKCU:\Software\Valve\Steam' -Name SteamPath).SteamPath
}
$userdata = Join-Path $steamPath 'userdata'

# The outer @() keeps a list also for one account or none, which strict mode needs for .Count.
$accounts = @(if ($SteamId)
    {
        Get-Item -LiteralPath (Join-Path $userdata $SteamId)
    }
    else
    {
        Get-ChildItem -LiteralPath $userdata -Directory |
            Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName (Join-Path $tf3AppId 'local')) }
    })
if ($accounts.Count -eq 0)
{
    throw "No Steam account with Transport Fever 3 user data found in $userdata. Start the game once first."
}

foreach ($account in $accounts)
{
    $stagingArea = Join-Path $account.FullName (Join-Path $tf3AppId (Join-Path 'local' 'staging_area'))
    $target = Join-Path $stagingArea $modId

    if ($Remove)
    {
        if ((Test-Path -LiteralPath $target) -and $PSCmdlet.ShouldProcess($target, 'Remove the link'))
        {
            # Deleting a junction or symbolic link removes only the link, not the files it points to.
            (Get-Item -LiteralPath $target).Delete()
            Write-Host "Removed $target"
        }
        continue
    }

    if (Test-Path -LiteralPath $target)
    {
        $item = Get-Item -LiteralPath $target
        if ($item.LinkType -eq $linkType -and $item.Target -contains $source.Path)
        {
            Write-Host "Already linked: $target"
            continue
        }
        throw "$target already exists and is not a link to $source. Remove it first."
    }

    if ($PSCmdlet.ShouldProcess($target, "Link to $source"))
    {
        $null = New-Item -ItemType Directory -Force -Path $stagingArea
        $null = New-Item -ItemType $linkType -Path $target -Target $source.Path
        Write-Host "Linked $target -> $source"
    }
}
