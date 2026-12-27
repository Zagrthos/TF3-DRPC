#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '6.3.0' }

# The examples are invented and put together from pieces, so that this file holds no personal data itself
BeforeAll {
    . (Join-Path $PSScriptRoot '../TestHelpers.ps1')
    Import-ScriptModule 'ProjectTextPersonalData'
}

Describe 'Get-ProjectTextPersonalDataFinding' {
    It 'reports <Name>' -ForEach @(
        @{ Name = 'a Windows user folder'; Text = 'see C:' + '\Users\anna\mods'; Message = 'Windows user folder' }
        @{ Name = 'an escaped Windows path'; Text = '"D:' + '\\Users\\anna"'; Message = 'Windows user folder' }
        @{ Name = 'a macOS user folder'; Text = 'see /Users/' + 'anna/mods'; Message = 'macOS user folder' }
        @{ Name = 'a Linux home folder'; Text = 'see /home/' + 'anna/mods'; Message = 'Linux home folder' }
        @{ Name = 'an e-mail address'; Text = 'write to anna' + '@' + 'mailbox.invalid today'; Message = 'e-mail' }
        @{ Name = 'a Steam account number'; Text = 'id 7656119' + '8000000000'; Message = 'SteamID64' }
    ) {
        $findings = @(Get-ProjectTextPersonalDataFinding -RelativePath 'src/a.txt' -Lines 'first', $Text)
        $findings.Count | Should-Be 1
        $findings[0].Line | Should-Be 2
        $findings[0].Rule | Should-Be 'personal-data'
        $findings[0].Message | Should-MatchString $Message
    }

    It 'accepts <Name>' -ForEach @(
        @{ Name = 'a placeholder in a Windows path'; Text = 'C:' + '\Users\<name>\mods' }
        @{ Name = 'a placeholder in an escaped path'; Text = 'C:' + '\\Users\\<name>' }
        @{ Name = 'the public folder of Windows'; Text = 'C:' + '\Users\Public\mods' }
        @{ Name = 'a placeholder of macOS'; Text = '/Users/' + '<name>/mods' }
        @{ Name = 'the shared folder of macOS'; Text = '/Users/' + 'Shared/mods' }
        @{ Name = 'a placeholder of Linux'; Text = '/home/' + '<name>' }
        @{ Name = 'the noreply address'; Text = 'noreply' + '@' + 'mailbox.invalid' }
        @{ Name = 'the hidden address of GitHub'; Text = '1234+anna' + '@' + 'users.noreply.github.com' }
        @{ Name = 'an address of the domain for examples'; Text = 'anna' + '@' + 'example.org' }
        @{ Name = 'a number that is too short'; Text = 'id 7656119' + '800000000' }
    ) {
        @(Get-ProjectTextPersonalDataFinding -RelativePath 'src/a.txt' -Lines $Text).Count | Should-Be 0
    }

    It 'reports each kind of a line once' {
        $line = '/home/' + 'anna /home/' + 'berta anna' + '@' + 'mailbox.invalid'
        $findings = @(Get-ProjectTextPersonalDataFinding -RelativePath 'a.md' -Lines $line)
        $findings.Count | Should-Be 2
    }

    It 'leaves out only the exempt kinds of <Path>' -ForEach @(
        @{ Path = 'tests/scripts/GitOrigin/GitOrigin.Tests.ps1'; Count = 1 }
        # test-graph: allow-data - The path is an argument, and the test does not read the file.
        @{ Path = 'scripts/GitOrigin.psm1'; Count = 1 }
        @{ Path = 'scripts/licences/spdx/MIT.txt'; Count = 1 }
        @{ Path = 'CODE_OF_CONDUCT.md'; Count = 1 }
        @{ Path = 'tests/Tf3Drpc.Core.Tests/Utilities/General/PathUtilsTests.cs'; Count = 1 }
        @{ Path = 'scripts/Other.psm1'; Count = 2 }
    ) {
        $lines = ('anna' + '@' + 'mailbox.invalid'), ('/home/' + 'anna')
        @(Get-ProjectTextPersonalDataFinding -RelativePath $Path -Lines $lines).Count | Should-Be $Count
    }

    It 'accepts a file without lines' {
        @(Get-ProjectTextPersonalDataFinding -RelativePath 'a.md' -Lines @()).Count | Should-Be 0
    }
}
