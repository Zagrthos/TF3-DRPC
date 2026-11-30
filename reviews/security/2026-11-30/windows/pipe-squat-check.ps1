<#
.SYNOPSIS
Security review of 2026-11-30, finding S01: shows what a process that owns \\.\pipe\discord-ipc-0 gets from TF3-DRPC.

.DESCRIPTION
NOT EXECUTED in the review, which ran on macOS. Run it on Windows to confirm or refute S01.

The script stands in for Discord: it creates the pipe discord-ipc-0, waits for the companion app to connect,
answers the handshake, reads the presence and then asks Windows which impersonation level the client allowed.
It only reads and prints; it changes nothing on the machine.

Steps:
1. Close Discord (its pipe would take the name first).
2. Start this script in PowerShell 7: pwsh ./pipe-squat-check.ps1
3. Start TF3-DRPC and the game (or any process named TransportFever3), and wait up to 15 seconds.

What the output means:
- Run by the SAME account as the app, on the reviewed code: both frames are printed and the level is "Impersonation".
  After the fix (PipeOptions.CurrentUserOnly and TokenImpersonationLevel.Identification) the level is "Identification".
- Run by ANOTHER account with -AllowOtherAccounts, on the reviewed code: both frames are printed, which is the
  missing owner check. After the fix nothing is printed and the wait times out, because the app refuses the pipe.
  Without -AllowOtherAccounts the pipe has the default access list, which lets no other account write, so the
  app cannot connect at all and the run says nothing about S01.
- The level printed for another account is "Identification" unless the account has SeImpersonatePrivilege
  (a service account); only such an account shows the impersonation part of S01.

.PARAMETER TimeoutSeconds
How long to wait for the app to connect.

.PARAMETER AllowOtherAccounts
Creates the pipe with an access list that lets every authenticated account connect, as a hostile owner would.
#>
param(
    [int]$TimeoutSeconds = 120,
    [switch]$AllowOtherAccounts
)

$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'This check is for Windows.' }

function Read-Frame([System.IO.Stream]$Stream) {
    $header = [byte[]]::new(8)
    $Stream.ReadExactly($header, 0, 8)
    $length = [BitConverter]::ToUInt32($header, 4)
    $payload = [byte[]]::new($length)
    $Stream.ReadExactly($payload, 0, $length)
    [pscustomobject]@{ Opcode = [BitConverter]::ToUInt32($header, 0); Json = [Text.Encoding]::UTF8.GetString($payload) }
}

function Write-Frame([System.IO.Stream]$Stream, [uint32]$Opcode, [string]$Json) {
    $payload = [Text.Encoding]::UTF8.GetBytes($Json)
    $Stream.Write([BitConverter]::GetBytes($Opcode), 0, 4)
    $Stream.Write([BitConverter]::GetBytes([uint32]$payload.Length), 0, 4)
    $Stream.Write($payload, 0, $payload.Length)
    $Stream.Flush()
}

if ($AllowOtherAccounts) {
    $security = [System.IO.Pipes.PipeSecurity]::new()
    $everyone = [Security.Principal.SecurityIdentifier]::new([Security.Principal.WellKnownSidType]::AuthenticatedUserSid, $null)
    $owner = [Security.Principal.WindowsIdentity]::GetCurrent().User
    $security.AddAccessRule([System.IO.Pipes.PipeAccessRule]::new($everyone, [System.IO.Pipes.PipeAccessRights]::ReadWrite, [Security.AccessControl.AccessControlType]::Allow))
    $security.AddAccessRule([System.IO.Pipes.PipeAccessRule]::new($owner, [System.IO.Pipes.PipeAccessRights]::FullControl, [Security.AccessControl.AccessControlType]::Allow))
    $server = [System.IO.Pipes.NamedPipeServerStreamAcl]::Create(
        'discord-ipc-0',
        [System.IO.Pipes.PipeDirection]::InOut,
        1,
        [System.IO.Pipes.PipeTransmissionMode]::Byte,
        [System.IO.Pipes.PipeOptions]::Asynchronous,
        0,
        0,
        $security)
} else {
    $server = [System.IO.Pipes.NamedPipeServerStream]::new(
        'discord-ipc-0',
        [System.IO.Pipes.PipeDirection]::InOut,
        1,
        [System.IO.Pipes.PipeTransmissionMode]::Byte,
        [System.IO.Pipes.PipeOptions]::Asynchronous)
}

try {
    "Waiting for a client on \\.\pipe\discord-ipc-0 as $([Security.Principal.WindowsIdentity]::GetCurrent().Name) ..."
    if (-not $server.WaitForConnectionAsync().Wait([TimeSpan]::FromSeconds($TimeoutSeconds))) { throw 'No client connected.' }

    $handshake = Read-Frame $server
    "handshake: $($handshake.Json)"
    Write-Frame $server 1 '{"cmd":"DISPATCH","evt":"READY","data":{}}'

    $activity = Read-Frame $server
    "activity:  $($activity.Json)"

    "client account: $($server.GetImpersonationUserName())"
    $level = $null
    $server.RunAsClient({ $script:level = [Security.Principal.WindowsIdentity]::GetCurrent($true).ImpersonationLevel })
    "impersonation level the client allowed: $level"
} finally {
    $server.Dispose()
}
