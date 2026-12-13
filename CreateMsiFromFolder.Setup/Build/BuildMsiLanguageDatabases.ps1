<#
.SYNOPSIS
Builds small WiX databases for computing localized MSI transforms.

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
Builds one working MSI per culture group, including an English reference database.
Every build uses Product.wxs and the regular localization resources. WiX resolves the
application file paths to small placeholders with matching names and contents across cultures.
This keeps the authored MSI structure available for comparison without recompressing the
application files for each language.

EmbedTransforms.ps1 compares the working databases, validates the resulting transforms on
the full English MSI, and embeds them in that package. Only the full package is published.

.PARAMETER strOutputDirectory
Root of the intermediate output. Relative paths are resolved against the build's current
directory. Each primary culture gets its own subdirectory beside PlaceholderPayload.

.PARAMETER strWix
Path to wix.exe, which builds the databases and optionally runs ICE validation.

.PARAMETER strUiExtension
Path to the WiX UI extension that resolves the installer dialogs.

.PARAMETER strCultureGroups
Semicolon-separated groups of cultures. The first culture in each group names the output
directory. Additional comma-separated cultures are passed to WiX in fallback order.
For example, 'en-US;de-DE;eo,en-US' produces three databases. Esperanto can use English
strings where its own translations are missing.

.PARAMETER strSuppressValidation
The SuppressValidation value from MSBuild. The string 'false' enables Windows Installer
Internal Consistency Evaluator (ICE) checks for each working database.

.PARAMETER strProductFile
Name of the WiX source file in the setup project.

.PARAMETER strPayloadProjectName
Startup project name used in WiX's TargetDir preprocessor variable.

.PARAMETER strPackageName
MSI filename used for each working database.

.PARAMETER strApplicationDirectory
Additional bind path for resources such as license RTF files, relative to the setup project.

.NOTES
An unsupported File source or a nonzero WiX exit code stops the script. The build target
can mark the working set complete only after the script returns successfully.
#>
param(
    [Parameter(Mandatory)][string]$strOutputDirectory,
    [Parameter(Mandatory)][string]$strWix,
    [Parameter(Mandatory)][string]$strUiExtension,
    [Parameter(Mandatory)][string]$strCultureGroups,
    [Parameter(Mandatory)][string]$strSuppressValidation,
    [string]$strProductFile = 'Product.wxs',
    [string]$strPayloadProjectName = 'CreateMsiFromFolder',
    [string]$strPackageName = 'CreateMsiFromFolder.Setup.msi',
    [string]$strApplicationDirectory = '..\CreateMsiFromFolder'
)

$ErrorActionPreference = 'Stop'

# Give WiX absolute paths so its binder can resolve inputs independently of its working directory.
$strOutputDirectory = [IO.Path]::GetFullPath($strOutputDirectory)
[string]$strSetupDirectory = Split-Path -Parent $PSScriptRoot
[string]$strAppDirectory = Join-Path $strSetupDirectory $strApplicationDirectory
[string]$strProductSource = Join-Path $strSetupDirectory $strProductFile
[string]$strPlaceholderPath = Join-Path $strOutputDirectory 'PlaceholderPayload'
[void][IO.Directory]::CreateDirectory($strPlaceholderPath)

# Keep the File rows and identifiers from Product.wxs. Reject any File source that
# would bypass the placeholder payload directory and package a real application file.
[xml]$oProductSource = [IO.File]::ReadAllText($strProductSource)

# Match File elements regardless of the namespace prefix used in the WiX XML.
[Xml.XmlNodeList]$oFiles = $oProductSource.SelectNodes('//*[local-name()="File"]')
[string]$strSourcePrefix = '$(var.{0}.TargetDir)' -f $strPayloadProjectName
[Xml.XmlElement]$oFile = $null
foreach ($oFile in $oFiles)
{
    [string]$strSource = $oFile.GetAttribute('Source')

    # Keep the relative path used by WiX, including subdirectories. Reject paths that
    # could escape the placeholder directory or resolve to a drive or alternate stream.
    [bool]$bUsesTargetDir = $strSource.StartsWith($strSourcePrefix, [StringComparison]::Ordinal)
    [string]$strRelativePath = if ($bUsesTargetDir) { $strSource.Substring($strSourcePrefix.Length) } else { '' }
    [string[]]$astrSegments = $strRelativePath -split '[\\/]'
    [bool]$bInvalidSegment = ($astrSegments -cmatch '(^$|[ .]$|[<>:"|?*\x00-\x1F])').Count -gt 0
    if (!$bUsesTargetDir -or $bInvalidSegment)
    {
        [string]$strError = "Unsupported application payload path in Product.wxs: $strSource"
        throw $strError
    }
    # Preserve the authored path and use identical placeholder content for all cultures.
    [string]$strPlaceholder = Join-Path $strPlaceholderPath $strRelativePath
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($strPlaceholder))
    [IO.File]::WriteAllText($strPlaceholder, 'Placeholder for generating an MSI language transform.')
}

[string]$strLocalization = Join-Path $strSetupDirectory 'Localization'

# Product.wxs appends filenames directly to TargetDir, so the definition needs a trailing separator.
[string]$strPayloadDefinition = '{0}.TargetDir={1}/' -f $strPayloadProjectName, $strPlaceholderPath.TrimEnd('\', '/')
[string]$strGroup = ''
foreach ($strGroup in ($strCultureGroups -split ';'))
{
    # The primary culture determines the output path used by EmbedTransforms.ps1.
    [string[]]$astrCultures = $strGroup -split ','
    [string]$strPrimary = $astrCultures[0]
    [string]$strCulturePath = Join-Path $strOutputDirectory $strPrimary
    [void][IO.Directory]::CreateDirectory($strCulturePath)
    [string]$strMsi = Join-Path $strCulturePath $strPackageName

    # Keep the production UI extension and bind paths so localized resources such as
    # license RTFs resolve the same way as they do in the full MSI build.
    [System.Collections.Generic.List[string]]$oArguments = [System.Collections.Generic.List[string]]::new()
    # Match the setup project's suppression of the standard-directory warning.
    $oArguments.AddRange([string[]]@('build', '-nologo', '-sw5437', '-arch', 'x86', '-ext', $strUiExtension, '-d', $strPayloadDefinition,
        '-bindpath', $strSetupDirectory, '-bindpath', $strAppDirectory, '-o', $strMsi))
    [string]$strCulture = ''

    foreach ($strCulture in $astrCultures)
    {
        # Always pass the culture to WiX. Some fallback cultures are supplied by the UI
        # extension and have no corresponding project WXL file.
        $oArguments.AddRange([string[]]@('-culture', $strCulture))
        [string]$strWxlName = 'Product.{0}.wxl' -f $strCulture.ToLowerInvariant()
        [string]$strWxl = Join-Path $strLocalization $strWxlName
        [bool]$bHasWxl = Test-Path -LiteralPath $strWxl -PathType Leaf

        if ($bHasWxl)
        {
            $oArguments.AddRange([string[]]@('-loc', $strWxl))
        }
    }
    
    $oArguments.Add($strProductSource)

    # Splat separate arguments so paths containing spaces stay intact.
    [string[]]$astrArguments = $oArguments.ToArray()
    [string]$strProgress = "Building language MSI ($strPrimary): $strPackageName"
    Write-Output $strProgress
    & $strWix @astrArguments

    if ($LASTEXITCODE -cne 0)
    {
        [string]$strBuildError = "WiX could not build the working package for $strPrimary."
        throw $strBuildError
    }

    # ICE checks the working database. EmbedTransforms.ps1 separately tests each
    # generated MST on the full MSI, regardless of this setting.
    if ($strSuppressValidation -ieq 'false')
    {
        # The WiX symbol file lets the validator associate diagnostics with source locations.
        [string]$strPdb = [IO.Path]::ChangeExtension($strMsi, '.wixpdb')
        & $strWix msi validate $strMsi -pdb $strPdb -intermediatefolder $strCulturePath -nologo

        if ($LASTEXITCODE -cne 0)
        {
            [string]$strValidationError = "ICE validation failed for $strPrimary."
            throw $strValidationError
        }
    }
}
