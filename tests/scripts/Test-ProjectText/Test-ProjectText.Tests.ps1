#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '6.3.0' }

BeforeAll {
    . (Join-Path $PSScriptRoot '../TestHelpers.ps1')
    $script:ProjectText = Join-Path $script:Scripts 'Test-ProjectText.ps1'
}

Describe 'Test-ProjectText.ps1' {
    It 'exits with 0 and checks the current folder without parameters' {
        $repository = New-Repository 'clean'
        $run = Invoke-ChildScript $script:ProjectText -WorkingDirectory $repository
        $run.ExitCode | Should-Be 0
        $run.Line[0] | Should-Be 'Project text check passed: no findings in 1 files.'
    }

    It 'exits with 1 and prints path:line: [rule] message for a finding' {
        $repository = New-Repository 'finding' @{ 'a.txt' = ('one', ('/home/' + 'anna')) }
        $run = Invoke-ChildScript $script:ProjectText @('-Path', $repository)
        $run.ExitCode | Should-Be 1
        $run.Line[0] | Should-MatchString '^a\.txt:2: \[personal-data\] Linux home folder'
    }

    It 'exits with 2 for a folder that is no checkout' {
        $folder = Join-Path $TestDrive 'plain'
        $null = New-Item -ItemType Directory -Path $folder
        $run = Invoke-ChildScript $script:ProjectText @('-Path', $folder)
        $run.ExitCode | Should-Be 2
    }
}
