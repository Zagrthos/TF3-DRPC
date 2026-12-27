#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '6.3.0' }

BeforeAll {
    . (Join-Path $PSScriptRoot '../TestHelpers.ps1')
    $script:ReleaseText = Join-Path $script:Root 'tools/New-ReleaseText.ps1'

    function Get-Text
    {
        [CmdletBinding()]
        [OutputType([object[]])]
        param([string[]]$Body, [string]$Heading = '## [1.0.0] - 2026-01-05')

        $path = Join-Path $TestDrive "$([guid]::NewGuid().ToString('N')).md"
        $lines = @('# Changelog', '', '## [Unreleased]', '', $Heading) + $Body +
        @('', '## [0.9.0] - 2025-01-05', '', 'Older.', '', '[1.0.0]: https://example.org/1.0.0')
        Set-Content -LiteralPath $path -Value $lines
        return @(& $script:ReleaseText -Version '1.0.0' -Path $path)
    }
}

Describe 'New-ReleaseText.ps1' {
    # A published entry stays as it was written, so the text of these two releases never changes
    It 'prints the section of <Version> of this repository as it was published' -ForEach @(
        @{ Version = '0.1.1' }
        @{ Version = '0.1.0' }
    ) {
        $expected = Get-Content -LiteralPath (Join-Path $PSScriptRoot "$Version.txt") -Encoding utf8
        @(& $script:ReleaseText -Version $Version) | Should-BeCollection @($expected)
    }

    It 'joins the sentences of a paragraph and keeps the blank lines' {
        $text = Get-Text '', 'One.', 'Two.', '', 'Three.', ''
        $text | Should-BeCollection @('One. Two.', '', 'Three.')
    }

    It 'joins the lines of each list item, also of a nested one' {
        $text = Get-Text '- One.', '  Two.', '  - Three.', '    Four.', '- Five.', '1. Six.', '   Seven.'
        $text | Should-BeCollection @('- One. Two.', '  - Three. Four.', '- Five.', '1. Six. Seven.')
    }

    It 'keeps a bold heading, a heading, a table and a quote on their own lines' {
        $body = '**Good to know**', 'One.', '### Added', '| A |', '| - |', '> Two.', '**The mod** works.', 'Three.'
        $text = Get-Text $body
        $text | Should-BeCollection @(
            '**Good to know**', 'One.', '### Added', '| A |', '| - |', '> Two.', '**The mod** works. Three.')
    }

    It 'leaves fenced code as it is' {
        $body = 'One.', '```text', 'a', 'b', '', '## no heading', '[c](d)', '```', 'Two.', 'Three.'
        $text = Get-Text $body
        $text | Should-BeCollection @(
            'One.', '```text', 'a', 'b', '', '## no heading', '[c](d)', '```', 'Two. Three.')
    }

    It 'accepts absolute links, anchors and a link in inline code' {
        $body = '[a](https://example.org) [b](#anchor) `[c](d)`'
        Get-Text $body | Should-BeCollection @($body)
    }

    It 'refuses a relative link in <Body>' -ForEach @(
        @{ Body = 'See [a](docs/a.md).' }
        @{ Body = '[a]: docs/a.md' }
        @{ Body = 'Write to [us](mailto:a).' }
    ) {
        { Get-Text $Body } | Should-Throw -ExceptionMessage '*has a relative link*'
    }

    It 'refuses a version that has no section' {
        { & $script:ReleaseText -Version '9.9.9' } | Should-Throw -ExceptionMessage '*has no section for 9.9.9*'
    }

    It 'refuses a heading with <Name>' -ForEach @(
        @{ Name = 'no date'; Heading = '## [1.0.0]' }
        @{ Name = 'a date in another form'; Heading = '## [1.0.0] - 5 January 2026' }
    ) {
        { Get-Text 'One.' -Heading $Heading } | Should-Throw -ExceptionMessage '*end with the date*'
    }

    It 'refuses an empty section' {
        { Get-Text '', '' } | Should-Throw -ExceptionMessage '*section for 1.0.0 of * is empty*'
    }

    It 'prints the unreleased section, which needs no date' {
        $path = Join-Path $TestDrive 'unreleased.md'
        Set-Content -LiteralPath $path -Value '## [Unreleased]', '', '- One.', '  Two.'
        & $script:ReleaseText -Unreleased -Path $path | Should-Be '- One. Two.'
    }

    It 'writes the text to the file of -OutFile and prints nothing' {
        $path = Join-Path $TestDrive 'out.txt'
        $printed = @(& $script:ReleaseText -Version '0.1.1' -OutFile $path)
        $printed.Count | Should-Be 0
        $expected = Get-Content -LiteralPath (Join-Path $PSScriptRoot '0.1.1.txt') -Encoding utf8
        Get-Content -LiteralPath $path -Encoding utf8 | Should-BeCollection @($expected)
    }
}
