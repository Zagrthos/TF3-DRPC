<#
.SYNOPSIS
Security review of 2026-11-30, finding S07: what pins the inputs of a release build.

.DESCRIPTION
Reads tracked files only and prints one line per check.
Run it from the repository root: pwsh reviews/security/2026-11-30/tooling/supply-chain-check.ps1
#>
$ErrorActionPreference = 'Stop'

function Get-Tracked([string[]]$Paths) { @(git ls-files -- @Paths) }
function Get-Matches([string]$Pattern, [string[]]$Paths) { @(git grep -n -I -E $Pattern -- @Paths) }

$workflows = '.github/workflows'
$uses = Get-Matches 'uses: ' $workflows
$pinned = Get-Matches 'uses: [^ ]+@[0-9a-f]{40}' $workflows

"NuGet lock files (packages.lock.json) tracked: $((Get-Tracked '*packages.lock.json').Count)"
"RestorePackagesWithLockFile or RestoreLockedMode in the build files: $((Get-Matches 'RestorePackagesWithLockFile|RestoreLockedMode' 'companion/*.props', 'companion/*.targets', 'companion/**/*.csproj').Count)"
"locked-mode restore in the workflows or the release script: $((Get-Matches 'locked-mode|RestoreLockedMode' $workflows, 'tools/build-release.ps1').Count)"
"Dependabot or Renovate configuration tracked: $((Get-Tracked '.github/dependabot.yml', '.github/dependabot.yaml', 'renovate.json', '.github/renovate.json', '.renovaterc', '.renovaterc.json').Count)"
"actions pinned to a commit: $($pinned.Count) of $($uses.Count) uses lines"
'CodeQL packs without a version:'
Get-Matches '^[[:space:]]+- githubsecuritylab/[a-z-]+[[:space:]]*$' '.github/codeql/codeql-config.yml' | ForEach-Object { "  $_" }
"build provenance attestation steps in the workflows: $((Get-Matches 'attest-build-provenance|actions/attest' $workflows).Count)"
"signing steps in the workflows or the release script: $((Get-Matches 'codesign|signtool|notarytool|AzureSignTool' $workflows, 'tools/build-release.ps1').Count)"
'NuGet sources:'
Get-Matches '<add key=|<clear' 'companion/nuget.config' | ForEach-Object { "  $_" }
