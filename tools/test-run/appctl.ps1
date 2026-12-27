#Requires -Version 7.6

<#
.SYNOPSIS
Drives the main window of another process (the TF3-DRPC settings window, say) by its process name.

.DESCRIPTION
  appctl.ps1 <process> shot <png>        screenshot of the window, scaled to 700 px wide
  appctl.ps1 <process> click <x> <y>     left click at coordinates of the scaled screenshot
  appctl.ps1 <process> rclick <x> <y>    right click
  appctl.ps1 <process> wheel <x> <y>     scroll up by 5 notches at the point, with no focus change, so a popup stays open
  appctl.ps1 <process> wheeldown <x> <y> scroll down by 3 notches, the same way
  appctl.ps1 <process> key <VK> [count]  press a virtual key (e.g. ESCAPE, RETURN, TAB)
  appctl.ps1 <process> type <text>       type text (Unicode)
shot, click, rclick, key and type first bring the window to the front and refuse to act if another
window is in front. Do not use it on the Discord window: it shows content unrelated to the test.

.PARAMETER ProcName
The process name, such as TF3-DRPC.

.PARAMETER Cmd
shot, click, rclick, wheel, wheeldown, key or type.

.PARAMETER A1
The first value of the command: the PNG file, x, the key name or the text.

.PARAMETER A2
The second value of the command: y, the count of key presses, or gdi for shot (copy the screen instead of PrintWindow).

.EXAMPLE
./tools/test-run/appctl.ps1 -ProcName TF3-DRPC -Cmd shot -A1 settings.png
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [Parameter(Position = 0)][string]$ProcName,
    [Parameter(Position = 1)][string]$Cmd,
    [Parameter(Position = 2)][string]$A1,
    [Parameter(Position = 3)][string]$A2
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing, System.Windows.Forms
if (-not ('AppInput' -as [type]))
{
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class AppInput {
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint code, uint type);
    [DllImport("user32.dll", SetLastError = true)] public static extern uint SendInput(uint n, INPUT[] inputs, int size);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public int dx, dy; public uint data, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Explicit)] public struct UNION { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint type; public UNION u; }
    public static void Mouse(uint flags) {
        var i = new INPUT[1]; i[0].type = 0; i[0].u.mi.flags = flags;
        SendInput(1, i, Marshal.SizeOf(typeof(INPUT)));
    }
    public static void Wheel(int delta) {
        var i = new INPUT[1]; i[0].type = 0; i[0].u.mi.flags = 0x0800; i[0].u.mi.data = (uint)delta;
        SendInput(1, i, Marshal.SizeOf(typeof(INPUT)));
    }
    public static void Key(ushort vk, bool up) {
        var i = new INPUT[1]; i[0].type = 1;
        i[0].u.ki.scan = (ushort)MapVirtualKey(vk, 0);
        i[0].u.ki.flags = 0x0008 | (up ? 0x0002u : 0u); // SCANCODE (+ KEYUP)
        SendInput(1, i, Marshal.SizeOf(typeof(INPUT)));
    }
    public static void Char(char c, bool up) {
        var i = new INPUT[1]; i[0].type = 1;
        i[0].u.ki.scan = c; i[0].u.ki.flags = 0x0004 | (up ? 0x0002u : 0u); // UNICODE (+ KEYUP)
        SendInput(1, i, Marshal.SizeOf(typeof(INPUT)));
    }
}
'@
}
$null = [AppInput]::SetProcessDPIAware()

$proc = Get-Process $ProcName -ErrorAction SilentlyContinue |
    Where-Object { $_.MainWindowHandle -ne 0 } |
    Select-Object -First 1
if (-not $proc) { throw "$ProcName window not found" }
$hwnd = $proc.MainWindowHandle

function Get-ClientArea
{
    [CmdletBinding()]
    [OutputType([pscustomobject])]
    param()

    $r = New-Object AppInput+RECT
    $null = [AppInput]::GetClientRect($hwnd, [ref]$r)
    $p = New-Object AppInput+POINT
    $null = [AppInput]::ClientToScreen($hwnd, [ref]$p)
    [pscustomobject]@{ X = $p.X; Y = $p.Y; W = $r.R - $r.L; H = $r.B - $r.T }
}

function Set-Foreground
{
    [CmdletBinding()]
    param()

    if ([AppInput]::GetForegroundWindow() -ne $hwnd)
    {
        $null = [AppInput]::ShowWindow($hwnd, 9)
        $null = [AppInput]::SetForegroundWindow($hwnd)
        Start-Sleep -Milliseconds 400
    }
    if ([AppInput]::GetForegroundWindow() -ne $hwnd) { throw "$ProcName is not the foreground window. Input refused." }
}

$scaleWidth = 700
$area = Get-ClientArea
$scale = $area.W / $scaleWidth

switch ($Cmd)
{
    'shot'
    {
        Set-Foreground
        $bmp = New-Object System.Drawing.Bitmap $area.W, $area.H
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        if ($A2 -eq 'gdi')
        {
            $g.CopyFromScreen($area.X, $area.Y, 0, 0, $bmp.Size)
        }
        else
        {
            # PW_CLIENTONLY | PW_RENDERFULLCONTENT: asks DWM for the window's current content.
            $hdc = $g.GetHdc()
            $null = [AppInput]::PrintWindow($hwnd, $hdc, 3)
            $g.ReleaseHdc($hdc)
        }
        $h = [int]($area.H / $scale)
        $small = New-Object System.Drawing.Bitmap $bmp, $scaleWidth, $h
        $path = [IO.Path]::GetFullPath($A1, (Get-Location).ProviderPath)
        $null = New-Item -ItemType Directory -Force -Path ([IO.Path]::GetDirectoryName($path))
        $small.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
        $client = "$($area.W)x$($area.H) at $($area.X),$($area.Y)"
        "saved $path (client $client, image ${scaleWidth}x$h)"
    }
    { $_ -in 'click', 'rclick' }
    {
        Set-Foreground
        $x = $area.X + [int]([double]$A1 * $scale); $y = $area.Y + [int]([double]$A2 * $scale)
        $null = [AppInput]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 120
        $down, $up = if ($Cmd -eq 'click') { 0x0002, 0x0004 } else { 0x0008, 0x0010 }
        [AppInput]::Mouse($down); Start-Sleep -Milliseconds 60; [AppInput]::Mouse($up)
        "$Cmd at screen $x,$y"
    }
    'wheel'
    {
        # no Set-Foreground: an open popup must stay open
        $x = $area.X + [int]([double]$A1 * $scale); $y = $area.Y + [int]([double]$A2 * $scale)
        $null = [AppInput]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 120
        for ($i = 0; $i -lt 5; $i++) { [AppInput]::Wheel(120); Start-Sleep -Milliseconds 80 }
        "wheel up at screen $x,$y"
    }
    'wheeldown'
    {
        $x = $area.X + [int]([double]$A1 * $scale); $y = $area.Y + [int]([double]$A2 * $scale)
        $null = [AppInput]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 120
        for ($i = 0; $i -lt 3; $i++) { [AppInput]::Wheel(-120); Start-Sleep -Milliseconds 150 }
        "wheel down at screen $x,$y"
    }
    'key'
    {
        Set-Foreground
        $vk = [uint16][System.Windows.Forms.Keys]::$A1
        $count = if ($A2) { [int]$A2 } else { 1 }
        for ($i = 0; $i -lt $count; $i++)
        {
            [AppInput]::Key($vk, $false); Start-Sleep -Milliseconds 60
            [AppInput]::Key($vk, $true); Start-Sleep -Milliseconds 120
        }
        "key $A1 x$count"
    }
    'type'
    {
        Set-Foreground
        foreach ($c in $A1.ToCharArray())
        {
            [AppInput]::Char($c, $false); [AppInput]::Char($c, $true); Start-Sleep -Milliseconds 40
        }
        "typed $A1"
    }
    default { throw "unknown command $Cmd" }
}
