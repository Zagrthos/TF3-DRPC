#Requires -Version 7.6

<#
.SYNOPSIS
Builds the release zip of the companion app for the platform it runs on.

.DESCRIPTION
Runs the tests, publishes the app with Native AOT and zips the result into artifacts/
(ignored by git), named after the version in Directory.Build.props:

- on Windows TF3-DRPC-<version>-windows-x64.zip, a TF3-DRPC folder with TF3-DRPC.exe and its files
- on macOS TF3-DRPC-<version>-macos-arm64.zip with TF3-DRPC.app, copied and zipped with ditto so the
  bundle's links and signature survive. The copy is signed ad hoc and the signature is verified.

Both zips also hold LICENSE.txt (the repository's LICENSE) and THIRD-PARTY-NOTICES.txt, which
scripts/New-ThirdPartyNotice.ps1 generates from the restore output of the publish, next to the exe
or the .app.

The platform's bin, obj and publish folders are deleted first, so no file from an earlier build ships.
Each platform builds only its own zip, so a release needs one run on Windows and one on a Mac.
Neither zip is signed with a certificate (see docs/400-reference/companion/025-platform.md#release-zip).
The script prints each zip's size and SHA-256 for the release notes.

.PARAMETER SkipTests
Publishes without running the tests first, for example right after a full test run.

.EXAMPLE
pwsh tools/build-release.ps1 -SkipTests
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [switch]$SkipTests
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
# A failed dotnet or ditto ends the script
$PSNativeCommandUseErrorActionPreference = $true

$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$project = Join-Path $root 'companion/Tf3Drpc.App/Tf3Drpc.App.csproj'
$outFolder = Join-Path $root 'artifacts'

$props = [xml](Get-Content -LiteralPath (Join-Path $root 'Directory.Build.props') -Raw)
# XPath, because strict mode refuses the property access over several PropertyGroup elements
$versionNode = $props.SelectSingleNode('/Project/PropertyGroup/VersionPrefix')
if (-not $versionNode -or -not $versionNode.InnerText)
{
    throw 'No VersionPrefix in Directory.Build.props'
}
$version = $versionNode.InnerText

if ($IsWindows)
{
    $rid = 'win-x64'
    $zipName = "TF3-DRPC-$version-windows-x64.zip"
}
elseif ($IsMacOS)
{
    $rid = 'maccatalyst-arm64'
    $zipName = "TF3-DRPC-$version-macos-arm64.zip"
}
else
{
    throw 'Release builds run on Windows or macOS only.'
}

Push-Location -LiteralPath $root
try
{
    if (-not $SkipTests)
    {
        dotnet test TF3-DRPC.slnx
    }

    # dotnet publish leaves files it no longer produces, and they would end up in the zip. The incremental
    # build can also skip a step whose inputs it doesn't track, such as actool after an Info.plist change.
    foreach ($kind in 'bin', 'obj', 'publish')
    {
        $output = Join-Path $outFolder "$kind/Tf3Drpc.App/release_$rid"
        if (Test-Path -LiteralPath $output)
        {
            Remove-Item -LiteralPath $output -Recurse -Force
        }
    }

    dotnet publish $project -c Release -r $rid
}
finally
{
    Pop-Location
}

$null = New-Item -ItemType Directory -Force -Path $outFolder
$zip = Join-Path $outFolder $zipName
if (Test-Path -LiteralPath $zip)
{
    Remove-Item -LiteralPath $zip
}

# What scripts/New-ThirdPartyNotice.ps1 takes besides the output. The workload packs of the Mac are not in the restore output
$notice = @{
    Project = $project
    Runtime = $rid
    Product = 'TF3-DRPC'
    ProductLicence = 'TF3-DRPC itself is under the MIT Licence (see LICENSE.txt).'
    OptionalPack = @(if ($IsMacOS) { 'Microsoft.MacCatalyst.*' })
}
$noticeScript = Join-Path $root 'scripts/New-ThirdPartyNotice.ps1'

$staging = Join-Path $outFolder 'staging'
if (Test-Path -LiteralPath $staging)
{
    Remove-Item -LiteralPath $staging -Recurse -Force
}

if ($IsWindows)
{
    $published = Join-Path $outFolder "publish/Tf3Drpc.App/release_$rid"
    # Zip a clean copy in a TF3-DRPC folder. A DATA folder from a test start must not ship.
    $appFolder = Join-Path $staging 'TF3-DRPC'
    $null = New-Item -ItemType Directory -Force -Path $appFolder
    Get-ChildItem -LiteralPath $published -Force | Where-Object Name -NE 'DATA' |
        Copy-Item -Destination $appFolder -Recurse
    Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination (Join-Path $appFolder 'LICENSE.txt')
    & $noticeScript @notice -Output (Join-Path $appFolder 'THIRD-PARTY-NOTICES.txt')
    if ($LASTEXITCODE)
    {
        throw "The third-party notices failed ($LASTEXITCODE)"
    }
    Compress-Archive -LiteralPath $appFolder -DestinationPath $zip
}
else
{
    $bin = Join-Path $outFolder "bin/Tf3Drpc.App/release_$rid"
    $app = Get-ChildItem -LiteralPath $bin -Directory -Recurse -Filter '*.app' | Select-Object -First 1
    if (-not $app)
    {
        throw "No .app below $bin"
    }
    # The licence files go next to the .app at the top level of the zip, so nothing changes the bundle after it is signed.
    $null = New-Item -ItemType Directory -Force -Path $staging
    $staged = Join-Path $staging $app.Name
    ditto $app.FullName $staged
    # An Apple processor starts no unsigned program, and a file that changed after the signature of the SDK breaks it.
    # The new ad hoc signature keeps what the SDK put into its own. The bundle holds no other code, so it needs no --deep.
    codesign --force --sign - '--preserve-metadata=identifier,entitlements,flags,runtime' $staged
    codesign --verify --strict $staged
    Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination (Join-Path $staging 'LICENSE.txt')
    & $noticeScript @notice -Output (Join-Path $staging 'THIRD-PARTY-NOTICES.txt')
    if ($LASTEXITCODE)
    {
        throw "The third-party notices failed ($LASTEXITCODE)"
    }
    ditto -c -k $staging $zip
}
Remove-Item -LiteralPath $staging -Recurse -Force

$item = Get-Item -LiteralPath $zip
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
'{0}  {1:N1} MB  SHA-256 {2}' -f $item.Name, ($item.Length / 1MB), $hash
