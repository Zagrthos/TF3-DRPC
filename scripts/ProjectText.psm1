# The run of the checks that this project has on its texts beside the general ones: which files are read, and by which check.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Import-Module (Join-Path $PSScriptRoot 'ConventionRepository.psm1')
Import-Module (Join-Path $PSScriptRoot 'DocsCheckMarkdown.psm1')
Import-Module (Join-Path $PSScriptRoot 'ProjectTextPersonalData.psm1')
Import-Module (Join-Path $PSScriptRoot 'ProjectTextPlanWord.psm1')
Import-Module (Join-Path $PSScriptRoot 'ProjectTextHeading.psm1')

# The vendored reference of the modding API of the game, which is not written by the rules of this repository
$script:Vendored = '.claude/skills/tf3-modding/'

function Invoke-ProjectTextCheck
{
    <#
    .SYNOPSIS
    Checks every tracked and untracked, not ignored text file of a checkout.
    .OUTPUTS
    System.Management.Automation.PSCustomObject with Findings, each with Path, Line, Rule and Message, and FileCount, the number of files read.
    #>
    [OutputType([pscustomobject])]
    [CmdletBinding()]
    param(
        # The root of a checkout
        [Parameter(Mandatory)]
        [string]$Path
    )

    $root = (Resolve-Path -LiteralPath $Path).ProviderPath
    $findings = [System.Collections.Generic.List[object]]::new()
    $count = 0
    foreach ($file in Get-ConventionFile -Root $root)
    {
        if ($file -cmatch "^$([regex]::Escape($script:Vendored))")
        {
            continue
        }
        $content = Read-ConventionLine -Root $root -RelativePath $file
        if ($null -eq $content)
        {
            continue
        }
        $count++

        $found = @(
            Get-ProjectTextPersonalDataFinding -RelativePath $file -Lines $content.Line
            if ($file -match '\.md\z')
            {
                $document = ConvertTo-DocsCheckDocument -Path $file -Text ($content.Line -join "`n")
                Get-ProjectTextPlanWordFinding -Document $document
                Get-ProjectTextHeadingFinding -Document $document
            }
        )
        foreach ($finding in $found)
        {
            $findings.Add($finding)
        }
    }

    return [pscustomobject]@{ Findings = $findings.ToArray(); FileCount = $count }
}

Export-ModuleMember -Function Invoke-ProjectTextCheck
