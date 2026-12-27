#Requires -Version 7.6

<#
.SYNOPSIS
Screenshot of the TF3-DRPC window by its DWM bounds (the visible frame), optionally resized first.

.DESCRIPTION
It brings the window to the front and copies that screen region, so anything above it, such as a
tooltip popup or another window, is part of the picture. Do not let the Discord window be in front.

.PARAMETER Out
The PNG file to write.

.PARAMETER Width
With Height, the window is moved to 100,100 and resized (physical pixels). Without them it stays as it is.

.PARAMETER Height
The height that goes with Width.

.EXAMPLE
./tools/test-run/shot.ps1 -Out settings.png -Width 400 -Height 500
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [Parameter(Mandatory, Position = 0)][string]$Out,
    [Parameter(Position = 1)][int]$Width = 0,
    [Parameter(Position = 2)][int]$Height = 0
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
if (-not ('ShotNative' -as [type]))
{
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class ShotNative {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int cx, int cy, uint f);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int s);
}
'@
}
$null = [ShotNative]::SetProcessDPIAware()
$proc = Get-Process -Name 'TF3-DRPC' -ErrorAction SilentlyContinue |
    Where-Object { $_.MainWindowHandle -ne 0 } |
    Select-Object -First 1
if (-not $proc) { throw 'TF3-DRPC window not found. Start the app a second time to show it' }
$hwnd = $proc.MainWindowHandle
# SWP_NOZORDER | SWP_SHOWWINDOW, at 100,100
if ($Width -gt 0)
{
    $null = [ShotNative]::SetWindowPos($hwnd, [IntPtr]::Zero, 100, 100, $Width, $Height, 0x0044)
    Start-Sleep -Milliseconds 800
}
$null = [ShotNative]::SetForegroundWindow($hwnd)
Start-Sleep -Milliseconds 800
$rect = New-Object ShotNative+RECT
# 9 = DWMWA_EXTENDED_FRAME_BOUNDS
$null = [ShotNative]::DwmGetWindowAttribute($hwnd, 9, [ref]$rect, 16)
$w = $rect.R - $rect.L; $h = $rect.B - $rect.T
$bmp = New-Object System.Drawing.Bitmap $w, $h
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen($rect.L, $rect.T, 0, 0, $bmp.Size)
$path = [IO.Path]::GetFullPath($Out, (Get-Location).ProviderPath)
$null = New-Item -ItemType Directory -Force -Path ([IO.Path]::GetDirectoryName($path))
$bmp.Save($path)
"saved $path (size ${w}x${h})"
