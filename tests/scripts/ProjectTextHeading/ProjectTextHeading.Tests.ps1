#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '6.3.0' }

BeforeAll {
    . (Join-Path $PSScriptRoot '../TestHelpers.ps1')
    Import-ScriptModule 'DocsCheckMarkdown', 'ProjectTextHeading'

    function Get-Finding
    {
        [CmdletBinding()]
        [OutputType([object[]])]
        param([string[]]$Body, [string]$Path = 'docs/400-reference/005-a.md', [switch]$NoFrontMatter)

        $head = if ($NoFrontMatter) { @() } else { @('---', 'title: A', '---') }
        $document = ConvertTo-DocsCheckDocument -Path $Path -Text ((@($head) + $Body) -join "`n")
        return @(Get-ProjectTextHeadingFinding -Document $document | ForEach-Object { "$($_.Line) $($_.Message)" })
    }
}

Describe 'Get-ProjectTextHeadingFinding' {
    It 'accepts <Name>' -ForEach @(
        @{ Name = 'one title and levels that go down one at a time'; Body = '# A', '## B', '### C', '## D' }
        @{ Name = 'a heading in fenced code'; Body = '# A', '```sh', '# comment', '#### deep', '```' }
    ) {
        @(Get-Finding $Body).Count | Should-Be 0
    }

    It 'reports a second title' {
        $findings = @(Get-Finding '# A', '# B')
        $findings.Count | Should-Be 1
        $findings[0] | Should-MatchString '^5 a second # heading beside the one of line 4'
    }

    It 'reports a document without a title' {
        $findings = @(Get-Finding 'Text.')
        $findings.Count | Should-Be 1
        $findings[0] | Should-MatchString '^1 the document has no # heading'
    }

    It 'reports a level that is skipped' {
        $findings = @(Get-Finding '# A', '### B')
        $findings.Count | Should-Be 1
        $findings[0] | Should-MatchString '^5 the heading level jumps from 1 to 3'
    }

    It 'reports a first heading below the title level' {
        $findings = @(Get-Finding '## A', '# B')
        $findings.Count | Should-Be 1
        $findings[0] | Should-MatchString '^4 the heading level jumps from 0 to 2'
    }

    It 'leaves out a file without front matter' {
        @(Get-Finding '# A', '# B' -NoFrontMatter).Count | Should-Be 0
    }

    It 'checks a general page of docs/ too' {
        @(Get-Finding '# A', '# B' -Path 'docs/000-handbook/030-a.md').Count | Should-Be 1
    }
}
