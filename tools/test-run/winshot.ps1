#Requires -Version 7.6

<#
.SYNOPSIS
Screenshot of another app's main window without focusing it or sending input.

.DESCRIPTION
It asks the window for its content (PrintWindow), so a window behind others still comes out right.
On Windows it refuses the game's window while the game runs without vsync, because the picture would be an old one.
Do not use it on the Discord window: it shows content unrelated to the test.

.PARAMETER Name
The process name, such as TF3-DRPC.

.PARAMETER Out
The PNG file to write.

.PARAMETER Width
The width of the picture in pixels (default 1280).

.EXAMPLE
./tools/test-run/winshot.ps1 -Name TF3-DRPC -Out settings.png
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [Parameter(Position = 0)][string]$Name,
    [Parameter(Position = 1)][string]$Out,
    [Parameter(Position = 2)][int]$Width = 1280
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

if ($IsMacOS)
{
    # screencapture -l asks the window server for that window's picture, also when it is covered.
    . "$PSScriptRoot/common.ps1"
    # The helper and screencapture are checked by their exit codes below, each with a message of its own.
    $PSNativeCommandUseErrorActionPreference = $false
    $proc = Get-Process -Name $Name -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $proc) { throw "$Name window not found" }
    $id, $null, $null, $w, $h = (& (Get-MacHelper) window $proc.Id) -split ' '
    if ($LASTEXITCODE -ne 0) { throw "$Name window not found" }
    $path = Resolve-OutputPath $Out
    & screencapture -x -o -l $id $path
    # macOS doesn't draw a window on another Space, such as the borderless game behind another app,
    # so use tf3ctl.ps1 shot for the game.
    if ($LASTEXITCODE -ne 0) { throw 'screencapture failed: is Screen Recording allowed for this terminal, and is the window on the current Space?' }
    $null = & sips --resampleWidth $Width $path
    "saved $path (window ${w}x$h points)"
    return
}
Add-Type -AssemblyName System.Drawing
if (-not ('WinShot' -as [type]))
{
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class WinShot {
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
}
'@
}
$null = [WinShot]::SetProcessDPIAware()
$proc = Get-Process $Name | Where-Object { $_.MainWindowHandle -ne 0 } | Select-Object -First 1
if (-not $proc) { throw "$Name window not found" }
if ($proc.Name -eq 'TransportFever3')
{
    . "$PSScriptRoot/common.ps1"
    Assert-LivePicture
}
$r = New-Object WinShot+RECT; $null = [WinShot]::GetClientRect($proc.MainWindowHandle, [ref]$r)
$w = $r.R - $r.L; $h = $r.B - $r.T
$bmp = New-Object System.Drawing.Bitmap $w, $h
$g = [System.Drawing.Graphics]::FromImage($bmp)
$hdc = $g.GetHdc()
$null = [WinShot]::PrintWindow($proc.MainWindowHandle, $hdc, 3)
$g.ReleaseHdc($hdc)
$small = New-Object System.Drawing.Bitmap $bmp, $Width, ([int]($h * $Width / $w))
$path = [IO.Path]::GetFullPath($Out, (Get-Location).ProviderPath)
$null = New-Item -ItemType Directory -Force -Path ([IO.Path]::GetDirectoryName($path))
$small.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
"saved $path (client ${w}x$h)"
