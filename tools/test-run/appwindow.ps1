#Requires -Version 7.6

<#
.SYNOPSIS
Helpers that read the settings window through winapp. Dot-source it after common.ps1:
. (Join-Path $PSScriptRoot 'appwindow.ps1')

.DESCRIPTION
Runs the WinApp CLI, finds the settings window of the companion app and reads the elements of its UI tree.
Works only on Windows, because the WinApp CLI does.
It switches strict mode and stopping at the first error on for the script that loads it.
#>

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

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
