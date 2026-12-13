<#
.SYNOPSIS
Starts Windows Installer in the best available language for the current Windows UI culture.

Skript for starting localized MSI in best matching language
Copyright(c) 2026 NataljaNeumann@gmx.de

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files(the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and /or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions :

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.

.DESCRIPTION
Reads the embedded transforms from the selected MSI. At each level of the Windows locale
hierarchy, it checks for an exact match, an explicit alternative, and a sole regional variant.
English uses the base MSI without a transform.

.PARAMETER strPath
Optional MSI path, also accepted as -Path or as the first positional argument. A versioned
launcher looks for the MSI of the same version beside itself. The unversioned launcher
looks for the standard MSI or a single versioned MSI, then checks the local Release build.

.EXAMPLE
.\InstallMsiLocalized.ps1

.EXAMPLE
.\InstallMsiLocalized.ps1 -Path "C:\Setup files\CreateMsiFromFolder.Setup.msi"
#>
param(
    [Parameter(Position = 0)]
    [Alias('Path')]
    [string]$strPath
)

$ErrorActionPreference = 'Stop'

function Get-MsiLanguageSelector {
    <#
    .SYNOPSIS
    Reads the available MSI transforms and selects the best match for a Windows UI culture.

    .PARAMETER strMsiPath
    Absolute filesystem path of the MSI to open in read-only mode.

    .PARAMETER oUiCulture
    Windows UI culture to match, including its regional and script variants.

    .OUTPUTS
    System.String. The embedded transform name without .mst, or 1033 for the base package.
    #>
    param(
        [Parameter(Mandatory)]
        [string]$strMsiPath,

        [Parameter(Mandatory)]
        [Globalization.CultureInfo]$oUiCulture
    )

    # Windows locale names are case-insensitive. Store every selector as a string.
    [System.Collections.Generic.Dictionary[string, string]]$oAvailable =
        [System.Collections.Generic.Dictionary[string, string]]::new([StringComparer]::OrdinalIgnoreCase)
    $oAvailable.Add('en-US', '1033')

    [object]$oInstaller = New-Object -ComObject WindowsInstaller.Installer
    try {
        # The mode argument 0 opens the database read-only. This query requires no write transaction.
        [object]$oDatabase = $oInstaller.GetType().InvokeMember(
            'OpenDatabase',
            'InvokeMethod',
            $null,
            $oInstaller,
            @($strMsiPath, 0)
        )

        try 
        {
            [string]$strSql = 'SELECT `Name` FROM `_Storages`'
            [object]$oView = $oDatabase.GetType().InvokeMember(
                'OpenView',
                'InvokeMethod',
                $null,
                $oDatabase,
                @($strSql)
            )

            try 
            {
                [void]$oView.Execute()
                
                while ($true) {

                    [object]$oRecord = $oView.Fetch()

                    if ($null -ceq $oRecord) 
                    {
                        break
                    }

                    try {
                        [string]$strStorageName = $oRecord.GetType().InvokeMember(
                            'StringData',
                            'GetProperty',
                            $null,
                            $oRecord,
                            @(1)
                        )

                        # Accept only numeric LANGIDs or culture tags such as eo and ln-CD.
                        [bool]$bIsTransform = $strStorageName -cmatch '^([0-9]+|[A-Za-z]{2,3}(?:-[A-Za-z]{2,8})*)\.mst$'
                        if (!$bIsTransform) {
                            continue
                        }

                        [string]$strSelector = $Matches[1]
                        [bool]$bNumericSelector = $strSelector -cmatch '^[0-9]+$'
                        [Globalization.CultureInfo]$oCulture = if ($bNumericSelector) {
                            [Globalization.CultureInfo]::GetCultureInfo([int]$strSelector)
                        } else {
                            [Globalization.CultureInfo]::GetCultureInfo($strSelector)
                        }
                        $oAvailable[$oCulture.Name] = $strSelector
                    } finally {
                        [void][Runtime.InteropServices.Marshal]::ReleaseComObject($oRecord)
                    }
                }
            } finally {
                # Always release the view, even if closing it fails.
                try {
                    [void]$oView.Close()
                } finally {
                    [void][Runtime.InteropServices.Marshal]::ReleaseComObject($oView)
                }
            }
        } finally {
            [void][Runtime.InteropServices.Marshal]::ReleaseComObject($oDatabase)
        }
    } finally {
        [void][Runtime.InteropServices.Marshal]::ReleaseComObject($oInstaller)
    }

    # Aliases handle legacy tags and choose between scripts or regional defaults.
    # PowerShell hashtables compare string keys case-insensitively by default.
    [hashtable]$oAliases = @{
        'no' = 'nb-NO'
        'fa' = 'fa-IR'
        'pt' = 'pt-PT'
        'pt-Latn-BR' = 'pt-BR'
        'pa' = 'pa-IN'
        'pa-Guru' = 'pa-IN'
        'pa-Arab' = 'pa-Arab-PK'
        'pa-PK' = 'pa-Arab-PK'
        'zh' = 'zh-CN'
        'zh-Hans' = 'zh-CN'
        'zh-Hant' = 'zh-TW'
        'zh-HK' = 'zh-TW'
        'zh-MO' = 'zh-TW'
    }

    # Broaden the search through Windows parent cultures until reaching the invariant culture.
    [Globalization.CultureInfo]$oRequestedCulture = $oUiCulture
    while ($oRequestedCulture.Name) {
        [string]$strCultureName = $oRequestedCulture.Name
        [bool]$bExactMatch = $oAvailable.ContainsKey($strCultureName)
        if ($bExactMatch) {
            return $oAvailable[$strCultureName]
        }

        [string]$strAlias = $oAliases[$strCultureName]
        [bool]$bAliasAvailable = $oAvailable.ContainsKey($strAlias)
        if ($bAliasAvailable) {
            return $oAvailable[$strAlias]
        }

        [string]$strCulturePrefix = "${strCultureName}-"
        [string]$strCandidate = ''
        [string[]]$astrVariants = @(
            foreach ($strCandidate in $oAvailable.Keys) {
                [bool]$bSameLanguage = $strCandidate.StartsWith($strCulturePrefix, [StringComparison]::OrdinalIgnoreCase)
                if ($bSameLanguage) {
                    $strCandidate
                }
            }
        )
        if ($astrVariants.Count -ceq 1) {
            return $oAvailable[$astrVariants[0]]
        }

        $oRequestedCulture = $oRequestedCulture.Parent
    }

    return '1033'
}

try 
{
    [string]$strVersionedMsiPattern = 'CreateMsiFromFolder_v*.msi'
    [string]$strLauncherName = [IO.Path]::GetFileNameWithoutExtension($PSCommandPath)

    # A release launcher selects its matching MSI even when other versions share the directory.
    if (!$strPath -and $strLauncherName -cmatch '^InstallMsiLocalized_v([0-9A-Za-z.+-]+)$')
    {
        [string]$strVersionedMsiName = $strVersionedMsiPattern.Replace('*', $Matches[1])
        $strPath = Join-Path $PSScriptRoot $strVersionedMsiName
    }

    if (!$strPath) 
    {
        # Prefer the standard filename over any versioned packages in the same directory.
        [string]$strBesideLauncher = Join-Path $PSScriptRoot 'CreateMsiFromFolder.Setup.msi'
        [bool]$bStandardMsiExists = Test-Path -LiteralPath $strBesideLauncher -PathType Leaf

        if ($bStandardMsiExists) 
        {
            $strPath = $strBesideLauncher
        } else 
        {
            [System.IO.FileInfo[]]$aoVersionedMsi = @(
                Get-ChildItem `
                    -LiteralPath $PSScriptRoot `
                    -Filter $strVersionedMsiPattern `
                    -File
            )

            if ($aoVersionedMsi.Count -gt 1) 
            {
                [Console]::Error.WriteLine('More than one installer was found. Pass the intended MSI path as the first argument.')
                exit 2
            }

            $strPath = if ($aoVersionedMsi.Count -ceq 1) 
            {
                $aoVersionedMsi[0].FullName
            } else {
                Join-Path $PSScriptRoot 'bin\x86\Release\CreateMsiFromFolder.Setup.msi'
            }
        }
    }

    [bool]$bMsiExists = Test-Path -LiteralPath $strPath -PathType Leaf
    if (!$bMsiExists) 
    {
        throw 'Setup MSI not found. Keep this script beside the MSI or pass its path as the first argument.'
    }

    [string]$strMsiPath = (Resolve-Path -LiteralPath $strPath).ProviderPath
    [string]$strLanguageError = 'Windows Installer languages could not be read from "{0}".' -f $strMsiPath
    try 
    {
        [Globalization.CultureInfo]$oUiCulture = Get-UICulture

        if (!$strMsiPath -or $null -ceq $oUiCulture) {
            throw 'The MSI path and Windows UI culture are required.'
        }

        [string]$strSelector = Get-MsiLanguageSelector -strMsiPath $strMsiPath -oUiCulture $oUiCulture
    } catch 
    {
        throw [InvalidOperationException]::new($strLanguageError, $_.Exception)
    }
    if (!$strSelector) 
    {
        throw $strLanguageError
    }

    # Quote the MSI path and use a colon to address the transform embedded in the MSI.
    [string]$strArguments = '/i "{0}"' -f $strMsiPath
    if ($strSelector -cne '1033') 
    {
        $strArguments += ' TRANSFORMS=:{0}.mst' -f $strSelector
    }

    # Wait for Windows Installer to finish and release the process handle after reading its exit code.
    [string]$strMsiExec = Join-Path $env:SystemRoot 'System32\msiexec.exe'
    [System.Diagnostics.Process]$oProcess = Start-Process `
        -FilePath $strMsiExec `
        -ArgumentList $strArguments `
        -Wait `
        -PassThru

    try 
    {
        [int]$nExitCode = $oProcess.ExitCode
    } finally 
    {
        $oProcess.Dispose()
    }

    exit $nExitCode

} catch 
{
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
}
