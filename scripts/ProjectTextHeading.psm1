# The order of the headings of a document: one # heading, and levels that go down one at a time.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Import-Module (Join-Path $PSScriptRoot 'DocsCheckFinding.psm1')

function Get-ProjectTextHeadingFinding
{
    <#
    .SYNOPSIS
    The headings of a document with front matter that break the order.
    .OUTPUTS
    System.Management.Automation.PSCustomObject with Path, Line, Rule and Message.
    #>
    [OutputType([pscustomobject])]
    [CmdletBinding()]
    param(
        # What ConvertTo-DocsCheckDocument returned
        [Parameter(Mandatory)]
        [pscustomobject]$Document
    )

    if ($Document.FrontMatterEnd -le 0)
    {
        return
    }

    $first = 0
    $previous = 0
    foreach ($heading in $Document.Headings)
    {
        if ($heading.Level -eq 1)
        {
            if ($first -gt 0)
            {
                New-DocsCheckFinding -Path $Document.Path -LineNumber $heading.Line -Rule 'heading' -Message (
                    "a second # heading beside the one of line $first. A document has exactly one")
            }
            else
            {
                $first = $heading.Line
            }
        }
        if ($heading.Level -gt $previous + 1)
        {
            New-DocsCheckFinding -Path $Document.Path -LineNumber $heading.Line -Rule 'heading' -Message (
                "the heading level jumps from $previous to $($heading.Level). Go down one level at a time")
        }
        $previous = $heading.Level
    }

    if ($first -eq 0)
    {
        New-DocsCheckFinding -Path $Document.Path -LineNumber 1 -Rule 'heading' -Message 'the document has no # heading'
    }
}

Export-ModuleMember -Function Get-ProjectTextHeadingFinding
