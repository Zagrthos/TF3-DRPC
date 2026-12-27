#!/usr/bin/env pwsh
#Requires -Version 7.6

<#
.SYNOPSIS
Prints the section of a version of the changelog as the text of a GitHub release and of the Mod Hub upload.

.DESCRIPTION
Both show every line break, while the changelog has one sentence on each line.
So the section is printed without its heading, with each paragraph and list item joined to one line.
Blank lines, headings, lines that are all bold, tables, quotes and fenced code stay as they are.
The script stops with a message when the section is missing, empty or without a date, and when it holds a relative link, which neither page can resolve.

.PARAMETER Version
The version whose section is printed, as <major>.<minor>.<patch>.
Its heading is "## [<version>] - YYYY-MM-DD".

.PARAMETER Unreleased
Prints the section "## [Unreleased]" instead, to see the text before the release.

.PARAMETER Path
The changelog. CHANGELOG.md of this repository when omitted.

.PARAMETER OutFile
Writes the text to this file instead of printing it.

.EXAMPLE
pwsh tools/New-ReleaseText.ps1 -Version 0.1.1

.EXAMPLE
pwsh tools/New-ReleaseText.ps1 -Unreleased -OutFile release-text.md
#>
[CmdletBinding(PositionalBinding = $false, DefaultParameterSetName = 'Version')]
[OutputType([string])]
param(
    [Parameter(Mandatory, ParameterSetName = 'Version')]
    [ValidatePattern('^[0-9]+\.[0-9]+\.[0-9]+\z')]
    [string]$Version,

    [Parameter(Mandatory, ParameterSetName = 'Unreleased')]
    [switch]$Unreleased,

    [string]$Path = (Join-Path -Path $PSScriptRoot -ChildPath '..' -AdditionalChildPath 'CHANGELOG.md'),

    [string]$OutFile
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Import-Module (Join-Path -Path $PSScriptRoot -ChildPath '..' -AdditionalChildPath 'scripts', 'MarkdownProse.psm1')

$name = if ($Unreleased) { 'Unreleased' } else { $Version }
$file = Split-Path -Leaf $Path
$lines = @(Get-Content -LiteralPath $Path -Encoding utf8)
$definition = '^ {0,3}\[[^\]]+\]:\s*'

# The link definitions at the end belong to the whole file and not to its last section
$end = $lines.Count
while ($end -gt 0 -and ($lines[$end - 1] -match $definition -or $lines[$end - 1].Trim() -eq ''))
{
    $end--
}

$heading = -1
$fence = New-MarkdownFence
$section = [System.Collections.Generic.List[string]]::new()
for ($i = 0; $i -lt $end; $i++)
{
    $code = Step-MarkdownFence -Fence $fence -Line $lines[$i]
    if (-not $code -and $lines[$i] -match '^## ')
    {
        if ($heading -ge 0)
        {
            break
        }
        if ($lines[$i] -match "^## \[$([regex]::Escape($name))\](?![^\s])")
        {
            $heading = $i
        }
    }
    elseif ($heading -ge 0)
    {
        $section.Add($lines[$i])
    }
}

if ($heading -lt 0)
{
    throw "$file has no section for $name. Its heading is '## [$name]', followed by ' - YYYY-MM-DD' for a version."
}
if (-not $Unreleased -and $lines[$heading] -notmatch '\] - \d{4}-\d{2}-\d{2}\s*$')
{
    throw "The heading '$($lines[$heading])' of $file doesn't end with the date of the release, as in '- YYYY-MM-DD'."
}
while ($section.Count -gt 0 -and $section[0].Trim() -eq '')
{
    $section.RemoveAt(0)
}
while ($section.Count -gt 0 -and $section[$section.Count - 1].Trim() -eq '')
{
    $section.RemoveAt($section.Count - 1)
}
if ($section.Count -eq 0)
{
    throw "The section for $name of $file is empty."
}

# A line that opens a block of its own, and one that no later line is joined to
$item = '^\s*(?:[-*+]|\d+[.)])\s'
$alone = "^\s*(?:#{1,6}\s|\||>|\*\*[^*]+\*\*:?\s*$)|$definition"
$relative = "\]\((?!https?://|#)|$definition(?!<?https?://|<?#)"

$text = [System.Collections.Generic.List[string]]::new()
$fence = New-MarkdownFence
$open = $false
foreach ($line in $section)
{
    if (Step-MarkdownFence -Fence $fence -Line $line)
    {
        $text.Add($line)
        $open = $false
        continue
    }
    if ((Hide-MarkdownCode -Line $line) -match $relative)
    {
        throw "The section for $name of $file has a relative link. Use an absolute URL: $($line.Trim())"
    }

    if ($line.Trim() -eq '' -or $line -match $alone)
    {
        $text.Add($line.TrimEnd())
        $open = $false
    }
    elseif ($open -and $line -notmatch $item)
    {
        $text[$text.Count - 1] += " $($line.Trim())"
    }
    else
    {
        $text.Add($line.TrimEnd())
        $open = $true
    }
}

if ($OutFile)
{
    Set-Content -LiteralPath $OutFile -Value $text -Encoding utf8NoBOM
}
else
{
    $text
}
