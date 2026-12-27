# The words that announce a plan, which a document that states what holds today has none of.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Import-Module (Join-Path $PSScriptRoot 'DocsCheckFinding.psm1')
Import-Module (Join-Path $PSScriptRoot 'DocsCheckFrontMatterParser.psm1')
Import-Module (Join-Path $PSScriptRoot 'MarkdownProse.psm1')

$script:Types = @('reference', 'rules', 'guide', 'architecture', 'runbook', 'knowledge')
# Plans and records speak of what is to come or what was.
# A general page, whose number ends in 0, has plans as a subject, such as the close reason of an issue "not planned".
$script:ExemptPath = [regex]::new('^docs/(?:800-plans|700-records)/|(?:^|/)\d\d0-[^/]*\z', 'CultureInvariant')
$script:PlanWord = [regex]::new('(?i)\b(?:planned|not\s+yet|TODO|will\s+be|for\s+now)\b', 'CultureInvariant')
# The documentation rules ask for both lines: the opening of a section that is not true yet, and a dated gap of a test
$script:NotInForce = [regex]::new('^(?:\s*(?:>|[-*+]|\d+[.)]|#{1,6}))*\s*[*_]*Not in force yet\b', 'CultureInvariant')
$script:NotTried = [regex]::new('(?i)\bnot\s+tried\s+yet\b', 'CultureInvariant')
$script:Date = [regex]::new('\b\d{4}-\d{2}-\d{2}\b', 'CultureInvariant')

function Get-ProjectTextPlanWordFinding
{
    <#
    .SYNOPSIS
    The plan words of a document of docs/ whose type states what holds today.
    .DESCRIPTION
    Code, comments and front matter are left out.
    .OUTPUTS
    System.Management.Automation.PSCustomObject with Path, Line, Rule and Message, one for each line.
    #>
    [OutputType([pscustomobject])]
    [CmdletBinding()]
    param(
        # What ConvertTo-DocsCheckDocument returned
        [Parameter(Mandatory)]
        [pscustomobject]$Document
    )

    if ($Document.Path -cnotmatch '^docs/' -or $script:ExemptPath.IsMatch($Document.Path))
    {
        return
    }
    $frontMatter = Get-DocsCheckFrontMatter -Document $Document
    if ($null -eq $frontMatter -or -not $frontMatter.Entries.Contains('type') -or
        $frontMatter.Entries['type'].Value -cnotin $script:Types)
    {
        return
    }

    foreach ($line in Get-MarkdownProseLine -Text ($Document.Lines -join "`n") -CutComment)
    {
        if ($Document.Kind[$line.Number - 1] -cne 'text')
        {
            continue
        }
        $text = Hide-MarkdownCode -Line $line.Text
        if ($script:NotInForce.IsMatch($text) -or
            ($script:NotTried.IsMatch($text) -and $script:Date.IsMatch($text)))
        {
            continue
        }
        $word = $script:PlanWord.Match($text)
        if ($word.Success)
        {
            New-DocsCheckFinding -Path $Document.Path -LineNumber $line.Number -Rule 'plan-word' -Message (
                "`"$($word.Value)`" announces a plan. State what holds today, and put plans into docs/800-plans/")
        }
    }
}

Export-ModuleMember -Function Get-ProjectTextPlanWordFinding
