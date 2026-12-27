# What the local check runs for this repository besides the general parts and steps: the build and the tests of the companion app, and the checks of the project texts.
# docs/500-operations/030-local-check.md#the-project-module describes the keys.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Import-Module (Join-Path $PSScriptRoot 'LocalCheckCommon.psm1')
Import-Module (Join-Path $PSScriptRoot 'LocalCheckDotnet.psm1')

# What every .NET step takes. The solution and global.json, which names the SDK and the test runner, stand at the root
$script:Build = @{ Project = 'TF3-DRPC.slnx' }

function Get-LocalCheckProject
{
    <#
    .SYNOPSIS
    The parts, path rules, steps and workflow triggers of this repository.
    .DESCRIPTION
    The app builds on Windows and macOS only, so on Linux there is no part build, and the workflow ci.yml builds and tests it.
    #>
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSReviewUnusedParameter', 'Context', Justification = 'Every action takes the context of the run, though some do not need it (2026-12-27).')]
    [OutputType([hashtable])]
    [CmdletBinding()]
    param()

    $isBuildHost = $IsWindows -or $IsMacOS
    $buildPart = @(if ($isBuildHost) { 'build' })
    $buildStep = @(
        if ($isBuildHost)
        {
            @{
                Name = 'Restore'
                Part = 'build'
                Action = { param($Context, $Log) Invoke-DotnetRestoreStep $Context $Log @script:Build }
            }
            @{
                Name = 'Build Debug'
                Part = 'build'
                Action = {
                    param($Context, $Log)
                    Invoke-DotnetBuildStep $Context $Log @script:Build -Configuration Debug
                }
            }
            @{
                Name = 'Build Release'
                Part = 'build'
                Action = {
                    param($Context, $Log)
                    Invoke-DotnetBuildStep $Context $Log @script:Build -Configuration Release
                }
            }
            @{
                Name = 'Test'
                Part = 'build'
                # The call of ci.yml. The test project has no package for a dump, which Invoke-DotnetTestStep asks for
                Action = {
                    param($Context, $Log)
                    $arguments = @(
                        'test', '--solution', 'TF3-DRPC.slnx', '-c', 'Debug', '--no-build', '--timeout', '5m',
                        '--maximum-failed-tests', '20')
                    Invoke-DotnetStep $Context $Log @script:Build -Arguments $arguments
                }
            }
        })

    return @{
        Name = 'TF3-DRPC'

        Part = @(if ($isBuildHost) { @{ Name = 'build' } })

        Path = @(
            # The settings of the tools and of a build can change the result of any step
            @{
                Pattern = '*.editorconfig', 'BannedSymbols*.txt', 'Shared.*.props', 'Shared.*.targets', 'Directory.*.props',
                'Directory.*.targets', 'Analyzers.globalconfig', 'NuGet.config', 'global.json', 'TF3-DRPC.slnx'
                Part = 'all'
            }
            # The app, its tests, the lines of the game log that the tests read and the picture that the app holds
            @{
                Pattern = 'companion/*', 'tests/Tf3Drpc.Core.Tests/*', 'docs/400-reference/log-samples/*', 'assets/*'
                Part = $buildPart
            }
            # No project loads the analysers of src/ yet, so no step builds or tests them
            @{ Pattern = 'src/*', 'tests/CodeRules.Analyzers.Tests/*' }
            # The mod, the scripts beside scripts/ and files that no step reads. The general rules add the check of a PowerShell script
            @{ Pattern = 'mod/*', 'tools/*', 'reviews/*', '.luarc.json', 'LICENSE' }
            # The tests of the release text read the script and the section of a released version
            @{ Pattern = 'tools/New-ReleaseText.ps1', 'CHANGELOG.md'; Test = 'tests/scripts/New-ReleaseText' }
        )

        Step = @(
            @{
                Name = 'Project texts'
                Action = {
                    param($Context, $Log)
                    Invoke-CommandStep $Log pwsh @('-NoProfile', '-NonInteractive', '-File', 'scripts/Test-ProjectText.ps1')
                }
            }
        ) + $buildStep

        # The events on which each workflow may start on its own
        Trigger = @{
            'ci.yml' = 'pull_request', 'push'
            'codeql-actions.yml' = 'pull_request', 'push', 'schedule'
            'codeql-csharp.yml' = 'pull_request', 'push', 'schedule'
            'codeql-swift.yml' = 'pull_request', 'push', 'schedule'
            'docs.yml' = 'pull_request', 'push'
            'links.yml' = 'schedule'
            'pull-request.yml' = 'pull_request'
            'pull-request-text.yml' = 'pull_request'
            'release.yml' = 'push'
        }

        Publish = @('release.yml')
    }
}

Export-ModuleMember -Function Get-LocalCheckProject
