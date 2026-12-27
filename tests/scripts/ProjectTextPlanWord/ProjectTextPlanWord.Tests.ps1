#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '6.3.0' }

BeforeAll {
    . (Join-Path $PSScriptRoot '../TestHelpers.ps1')
    Import-ScriptModule 'DocsCheckMarkdown', 'ProjectTextPlanWord'

    function Get-Finding
    {
        [CmdletBinding()]
        [OutputType([object[]])]
        param([string[]]$Body, [string]$Type = 'reference', [string]$Path = 'docs/400-reference/005-a.md')

        $text = (@('---', 'title: A', "type: $Type", '---', '# A') + $Body) -join "`n"
        $document = ConvertTo-DocsCheckDocument -Path $Path -Text $text
        return @(Get-ProjectTextPlanWordFinding -Document $document)
    }
}

Describe 'Get-ProjectTextPlanWordFinding' {
    It 'reports the plan words in <Line>' -ForEach @(
        @{ Line = 'The overlay is planned.' }
        @{ Line = 'It does not  yet run.' }
        @{ Line = '- TODO: measure it.' }
        @{ Line = 'The app will be faster.' }
        @{ Line = 'For now the list is empty.' }
    ) {
        $findings = @(Get-Finding $Line)
        $findings.Count | Should-Be 1
        $findings[0].Line | Should-Be 6
        $findings[0].Rule | Should-Be 'plan-word'
    }

    It 'reports a plan word of a document of the type <Type>' -ForEach @(
        @{ Type = 'reference' }, @{ Type = 'rules' }, @{ Type = 'guide' }, @{ Type = 'architecture' }
        @{ Type = 'runbook' }, @{ Type = 'knowledge' }
    ) {
        @(Get-Finding 'It is planned.' -Type $Type).Count | Should-Be 1
    }

    It 'accepts <Name>' -ForEach @(
        @{ Name = 'a sentence about today'; Body = 'The overlay runs.' }
        @{ Name = 'a word that only holds a plan word'; Body = 'The planner and the todos.' }
        @{ Name = 'a plan word in inline code'; Body = 'Set `TODO` here.' }
        @{ Name = 'a plan word in fenced code'; Body = '```text', 'TODO', '```' }
        @{ Name = 'a plan word in a comment'; Body = '<!-- TODO', 'planned -->' }
        @{ Name = 'the opening of a section that is not true yet'; Body = 'Not in force yet (the app will be signed).' }
        @{ Name = 'that opening in a bold list item'; Body = '- **Not in force yet (planned)**' }
        @{ Name = 'a dated gap of a test'; Body = 'The overlay is not tried yet, planned for Linux (2026-01-05).' }
    ) {
        @(Get-Finding $Body).Count | Should-Be 0
    }

    It 'reports a gap of a test that has no date' {
        @(Get-Finding 'The overlay is not tried yet, but planned.').Count | Should-Be 1
    }

    It 'leaves out <Path>' -ForEach @(
        @{ Path = 'docs/800-plans/005-a.md' }
        @{ Path = 'docs/700-records/005-a.md' }
        @{ Path = 'docs/000-handbook/030-a.md' }
        @{ Path = 'README.md' }
    ) {
        @(Get-Finding 'It is planned.' -Path $Path).Count | Should-Be 0
    }

    It 'leaves out a document of the type <Type>' -ForEach @(
        @{ Type = 'history' }, @{ Type = 'index' }
    ) {
        @(Get-Finding 'It is planned.' -Type $Type).Count | Should-Be 0
    }
}
