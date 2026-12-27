#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '6.3.0' }

BeforeAll {
    . (Join-Path $PSScriptRoot '../TestHelpers.ps1')
    Import-ScriptModule 'ProjectText'

    # Invented and put together from pieces, so that this file holds no user folder itself
    $script:Folder = '/home/' + 'anna'
}

Describe 'Invoke-ProjectTextCheck' {
    It 'reads tracked and untracked files of every type, and no ignored one' {
        $repository = New-Repository 'files' @{ 'a.cs' = "// $script:Folder"; '.gitignore' = 'ignored.txt' }
        Set-RepositoryFile $repository 'new.json' "`"$script:Folder`""
        Set-RepositoryFile $repository 'ignored.txt' $script:Folder
        $result = Invoke-ProjectTextCheck -Path $repository
        @($result.Findings.Path | Sort-Object) | Should-BeCollection @('a.cs', 'new.json')
    }

    It 'leaves out binary files and the vendored skill' {
        $repository = New-Repository 'skipped' @{
            'a.png' = $script:Folder
            '.claude/skills/tf3-modding/a.md' = $script:Folder
        }
        $result = Invoke-ProjectTextCheck -Path $repository
        @($result.Findings).Count | Should-Be 0
        $result.FileCount | Should-Be 1
    }

    It 'runs the checks of documents on a Markdown file' {
        $page = @('---', 'title: A', 'type: guide', '---', '# A', '# B', 'It is planned.')
        $repository = New-Repository 'page' @{ 'docs/100-a/005-a.md' = $page }
        $result = Invoke-ProjectTextCheck -Path $repository
        @($result.Findings | ForEach-Object { "$($_.Line) $($_.Rule)" } | Sort-Object) |
            Should-BeCollection @('6 heading', '7 plan-word')
    }
}
