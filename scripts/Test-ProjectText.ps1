#!/usr/bin/env pwsh
#Requires -Version 7.6

<#
.SYNOPSIS
Checks the texts of the repository for personal data, plan words and the order of headings.

.DESCRIPTION
Reports, one line per finding as path:line: [rule] message:
a user folder, an e-mail address or a Steam account number in any tracked or untracked, not ignored text file (personal-data),
a word that announces a plan in a document of docs/ whose type states what holds today (plan-word),
and a Markdown file with front matter that has no or a second # heading, or a heading level that is skipped (heading).
It reads every file as it stands in the working tree.
The vendored .claude/skills/tf3-modding/ is left out, and the modules ProjectText*.psm1 name the other exemptions with their reasons.
Exit code 0 for no findings, 1 for findings, 2 when the check could not run.

.PARAMETER Path
The root of a checkout. The current directory when omitted.

.EXAMPLE
pwsh scripts/Test-ProjectText.ps1
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$Path = (Get-Location).Path
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

try
{
    Import-Module (Join-Path $PSScriptRoot 'ProjectText.psm1') -Force
    $result = Invoke-ProjectTextCheck -Path $Path
}
catch
{
    # Whatever failed, the check could not run, which has an exit code of its own
    [Console]::Error.WriteLine("Project text check failed: $($_.Exception.Message)")
    exit 2
}

foreach ($finding in $result.Findings)
{
    Write-Output "$($finding.Path):$($finding.Line): [$($finding.Rule)] $($finding.Message)"
}

$count = @($result.Findings).Count
if ($count -eq 0)
{
    Write-Output "Project text check passed: no findings in $($result.FileCount) files."
    exit 0
}

Write-Output "Project text check: $count finding(s) in $($result.FileCount) files."
exit 1
