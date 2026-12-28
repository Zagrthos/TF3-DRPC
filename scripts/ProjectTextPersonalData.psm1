# The personal data that no text file of the repository may hold: a user folder, an e-mail address and a Steam account number.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Import-Module (Join-Path $PSScriptRoot 'DocsCheckFinding.psm1')
Import-Module (Join-Path $PSScriptRoot 'PathGlob.psm1')

# An address is allowed when it belongs to nobody: noreply, the hidden address of GitHub and the domains for examples
$script:Email = '(?i)(?<![\w.%+-])(?!noreply@)[a-z0-9._%+-]+@' +
'(?!(?:users\.noreply\.github\.com|example\.(?:com|org))\b)[a-z0-9-]+(?:\.[a-z0-9-]+)*\.[a-z]{2,}'

# The backslash of a Windows path is doubled where code or JSON escapes it
$script:Kinds = @(
    @{
        Kind = 'user-folder'
        Regex = [regex]::new('(?i)\b[a-z]:\\{1,2}Users\\{1,2}(?!\\|<|Public\\)', 'CultureInvariant')
        Message = 'Windows user folder. Use a placeholder such as <userdata> or <repo>'
    }
    @{
        Kind = 'user-folder'
        Regex = [regex]::new('/Users/(?!<|Shared/)\w', 'CultureInvariant')
        Message = 'macOS user folder. Use a placeholder such as <repo>'
    }
    @{
        Kind = 'user-folder'
        Regex = [regex]::new('/home/(?!<)\w', 'CultureInvariant')
        Message = 'Linux home folder. Use a placeholder such as <repo>'
    }
    @{ Kind = 'email'; Regex = [regex]::new($script:Email, 'CultureInvariant'); Message = 'e-mail address' }
    @{
        Kind = 'steam-id'
        Regex = [regex]::new('\b7656119\d{10}\b', 'CultureInvariant')
        Message = 'Steam account ID (SteamID64)'
    }
)

# Each exemption names the kinds that a path may hold, and the reason
$script:Exemptions = @(
    @{
        # Their tests make commits with invented addresses and read those that AI tools sign with
        Glob = @('tests/scripts/**', 'tests/githooks/test.sh')
        Kind = @('email')
    }
    @{
        # It names the SSH form of the address of a remote, whose user is git
        Glob = @('scripts/GitOrigin.psm1')
        Kind = @('email')
    }
    @{
        # A licence text names its authors, and the code of conduct where to report
        Glob = @('scripts/licences/**', 'CODE_OF_CONDUCT.md')
        Kind = @('email')
    }
    @{
        # The tests of the app read and shorten paths of invented users
        Glob = @(
            'tests/Tf3Drpc.Core.Tests/Utilities/Game/KeyValuesUtilsTests.cs',
            'tests/Tf3Drpc.Core.Tests/Utilities/General/PathUtilsTests.cs')
        Kind = @('user-folder')
    }
)

foreach ($exemption in $script:Exemptions)
{
    $exemption.Matcher = New-PathGlobMatcher -Globs $exemption.Glob -DotSegment
}

function Get-ProjectTextPersonalDataFinding
{
    <#
    .SYNOPSIS
    The personal data in the lines of one file, without the kinds that its path is exempt from.
    .OUTPUTS
    System.Management.Automation.PSCustomObject with Path, Line, Rule and Message, one for each kind of a line.
    #>
    [OutputType([pscustomobject])]
    [CmdletBinding()]
    param(
        # The path of the file inside the repository, with /
        [Parameter(Mandatory)]
        [string]$RelativePath,

        [Parameter(Mandatory)]
        [AllowEmptyCollection()]
        [AllowEmptyString()]
        [string[]]$Lines
    )

    $exempt = @(foreach ($exemption in $script:Exemptions)
        {
            if (Test-PathGlob -Matcher $exemption.Matcher -Path $RelativePath)
            {
                $exemption.Kind
            }
        })
    # Most files hold nothing, which one search of the whole text tells far sooner than one of every line
    $text = $Lines -join "`n"
    $applying = @($script:Kinds | Where-Object { $_.Kind -notin $exempt -and $_.Regex.IsMatch($text) })
    if ($applying.Count -eq 0)
    {
        return
    }

    for ($i = 0; $i -lt $Lines.Count; $i++)
    {
        foreach ($kind in $applying)
        {
            if ($kind.Regex.IsMatch($Lines[$i]))
            {
                $finding = @{ Path = $RelativePath; LineNumber = $i + 1; Rule = 'personal-data'; Message = $kind.Message }
                New-DocsCheckFinding @finding
            }
        }
    }
}

Export-ModuleMember -Function Get-ProjectTextPersonalDataFinding
