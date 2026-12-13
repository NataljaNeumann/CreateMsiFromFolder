<#
.SYNOPSIS
Builds and embeds validated language transforms in the release MSI.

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
MSBuild supplies one full English MSI and small working databases for the language variants.
WiX computes differences between working databases with matching placeholder payloads.
The script tests each transform against the full MSI before embedding and publishing it.

.PARAMETER strInputDirectory
Directory containing one CreateMsiFromFolder.Setup.msi per culture subdirectory.
The script creates or reuses a Transforms subdirectory for working files.

.PARAMETER strBaseMsi
Full English MSI containing the application files. If omitted, the English package in
strInputDirectory is used for both transform generation and publication.

.PARAMETER strOutputFile
Destination for the assembled MSI after validation and commit.

.PARAMETER strPackageName
Filename of the working MSI in each culture directory.

.PARAMETER strWix
Path to the WiX executable used to generate transforms.

.PARAMETER strCultureGroups
Semicolon-separated WiX culture groups. Only the first culture in each group identifies an
MSI to process. Additional cultures within a group are WiX localization fallbacks.

.EXAMPLE
.\EmbedTransforms.ps1 -InputDirectory .\Localized -OutputFile .\Release\CreateMsiFromFolder.Setup.msi -Wix 'C:\Tools\WiX\wix.exe' -CultureGroups 'en-US;de-DE,en-US;fr-FR,en-US'

.OUTPUTS
A completion message with the number of embedded transforms and the published MSI path.

.NOTES
Base.msi is the formatted English reference. Validate.msi is the reusable validation copy.
The culture-specific MSI copies and MST files in Transforms remain available for inspection.
The script stops on the first failure and reaches output publication only after all transforms pass.
#>
param(
    [Parameter(Mandatory)]
    [Alias('InputDirectory')]
    [string]$strInputDirectory,
    [Parameter(Mandatory)]
    [Alias('OutputFile')]
    [string]$strOutputFile,
    [Parameter(Mandatory)]
    [Alias('Wix')]
    [string]$strWix,
    [Parameter(Mandatory)]
    [Alias('CultureGroups')]
    [string]$strCultureGroups,
    [Alias('BaseMsi')]
    [string]$strBaseMsi,
    [string]$strPackageName = 'CreateMsiFromFolder.Setup.msi'
)

$ErrorActionPreference = 'Stop'

# Load the C# wrapper for the native Windows Installer database API.
Add-Type -Path (Join-Path $PSScriptRoot 'InstallerDatabase.cs')

# Import the font scaling rules shared with bundle generation.
. (Join-Path $PSScriptRoot 'InstallerTypography.ps1')

[string]$strWorkPath = Join-Path $strInputDirectory 'Transforms'

[IO.DirectoryInfo]$oWork = New-Item `
    -ItemType Directory `
    -Force `
    -Path $strWorkPath

[string]$strBaseFile = Join-Path $oWork.FullName 'Base.msi'
[string]$strBaseRelativePath = "en-US\$strPackageName"
[string]$strReferenceSource = Join-Path $strInputDirectory $strBaseRelativePath
[string]$strBaseSource = if ($strBaseMsi) { $strBaseMsi } else { $strReferenceSource }
[string]$strReferenceFile = $strBaseFile

Copy-Item `
    -LiteralPath $strBaseSource `
    -Destination $strBaseFile `
    -Force

# Format the English reference before copying it or asking WiX to compute any differences.
[InstallerDatabase]$oBaseDatabase = [InstallerDatabase]::new($strBaseFile, $true)
try
{
    [Globalization.CultureInfo]$oBaseCulture = [Globalization.CultureInfo]::GetCultureInfo('en-US')

    if ($null -ceq $oBaseCulture)
    {
        throw 'The base MSI culture could not be resolved.'
    }

    [double]$dblBaseScale = Get-InstallerFontScale -oCulture $oBaseCulture
    $oBaseDatabase.ScaleInterface($dblBaseScale, $false)
    $oBaseDatabase.Commit()

} finally
{
    $oBaseDatabase.Dispose()
}

# Fork the formatted reference into the package to publish and a separate test database.
[string]$strStaged = Join-Path $oWork.FullName $strPackageName

Copy-Item `
    -LiteralPath $strBaseFile `
    -Destination $strStaged `
    -Force

[string]$strValidationFile = Join-Path $oWork.FullName 'Validate.msi'

Copy-Item `
    -LiteralPath $strBaseFile `
    -Destination $strValidationFile `
    -Force

[string]$strProductCodeQuery = 'SELECT `Value` FROM `Property` WHERE `Property` = ''ProductCode'''
[string]$strLanguageQuery = 'SELECT `Value` FROM `Property` WHERE `Property` = ''ProductLanguage'''

[InstallerDatabase]$oDatabase = [InstallerDatabase]::new($strStaged, $true)
try {
    # Reuse the base ProductCode across languages. Reserve its selector in the duplicate check.
    [string]$strProductCode = $oDatabase.Query($strProductCodeQuery)
    [string]$strProductUpdate = 'UPDATE `Property` SET `Value` = ''{0}'' WHERE `Property` = ''ProductCode''' -f $strProductCode
    if ($strBaseMsi)
    {
        # Match the full package's identity and typography before diffing the small databases.
        $strReferenceFile = Join-Path $oWork.FullName 'Reference.msi'
        Copy-Item `
            -LiteralPath $strReferenceSource `
            -Destination $strReferenceFile `
            -Force

        [InstallerDatabase]$oReference = [InstallerDatabase]::new($strReferenceFile, $true)
        try
        {
            $oReference.Execute($strProductUpdate)
            $oReference.ScaleInterface($dblBaseScale, $false)
            $oReference.Commit()
        }
        finally
        {
            $oReference.Dispose()
        }
    }

    [System.Collections.Generic.List[string]]$oSelectors = [System.Collections.Generic.List[string]]::new()
    [string]$strBaseLanguage = $oDatabase.Query($strLanguageQuery)

    $oSelectors.Add($strBaseLanguage)

    [string]$strGroup = ''

    foreach ($strGroup in $strCultureGroups -split ';') 
    {
        [string]$strCulture = ($strGroup -split ',', 2)[0]
        if (!$strCulture) 
        {
            throw 'The culture list contains an empty culture group.'
        }
        if ($strCulture -ieq 'en-US') {
            continue
        }

        # Edit a working copy so WiX's per-culture build output remains available as generated.
        [string]$strLocalizedName = "${strCulture}.msi"
        [string]$strLocalizedFile = Join-Path $oWork.FullName $strLocalizedName
        [string]$strLocalizedRelativePath = "$strCulture\$strPackageName"
        [string]$strLocalizedSource = Join-Path $strInputDirectory $strLocalizedRelativePath

        Copy-Item `
            -LiteralPath $strLocalizedSource `
            -Destination $strLocalizedFile `
            -Force

        [InstallerDatabase]$oLocalized = [InstallerDatabase]::new($strLocalizedFile, $true)

        try 
        {
            [string]$strLanguage = $oLocalized.Query($strLanguageQuery)
            [Globalization.CultureInfo]$oCulture = [Globalization.CultureInfo]::GetCultureInfo($strCulture)

            if ($null -ceq $oCulture) 
            {
                throw 'The MSI culture could not be resolved.'
            }

            if ($strLanguage -ceq $strBaseLanguage) 
            {
                # Some intermediate packages use the English LANGID to pass ICE24 validation.
                # Set both ProductLanguage and the language in the Template Summary before creating the MST.
                [string]$strLanguage = [string]$oCulture.LCID
                [string]$strLanguageUpdate = 'UPDATE `Property` SET `Value` = ''{0}'' WHERE `Property` = ''ProductLanguage''' -f $strLanguage
                $oLocalized.Execute($strLanguageUpdate)
                $oLocalized.SetTemplateLanguage($oCulture.LCID)
            }

            # Use a culture tag for LCID 4096, which is shared by supplemental locales.
            # Use the numeric LANGID as the storage name for other locales.
            [string]$strSelector = if ($strLanguage -ceq '4096') { $strCulture } else { $strLanguage }
            [bool]$bDuplicateSelector = $oSelectors.Contains($strSelector)
            if ($bDuplicateSelector) {
                [string]$strDuplicateMessage = "Duplicate MSI transform selector $strSelector ($strCulture)."
                throw $strDuplicateMessage
            }

            $oSelectors.Add($strSelector)

            # Burn detects and services the same product regardless of the initial language.
            $oLocalized.Execute($strProductUpdate)

            # Select direction, scale, and optional font family before committing the working MSI.
            # Hindi has its own scale. The listed Indic locales use Nirmala UI for their scripts.
            [bool]$bRightToLeft = $oCulture.TextInfo.IsRightToLeft
            [bool]$bHindi = $oCulture.TwoLetterISOLanguageName -ieq 'hi'
            [bool]$bUseNirmala = $bHindi -or $strCulture -iin 'bn-BD', 'mr-IN', 'ne-NP', 'pa-IN', 'ta-IN', 'kn-IN', 'ml-IN', 'as-IN', 'or-IN', 'sa-IN'
            [double]$dblFontScale = if ($bHindi) { 1.6 } else { Get-InstallerFontScale -oCulture $oCulture }

            if ($bUseNirmala) 
            {
                [string]$strFontName = 'Nirmala UI'
                $oLocalized.ScaleInterface(
                    $dblFontScale,
                    $bRightToLeft,
                    $strFontName
                )
            } else 
            {
                $oLocalized.ScaleInterface($dblFontScale, $bRightToLeft)
            }
            $oLocalized.Commit()
        } finally 
        {
            $oLocalized.Dispose()
        }

        [string]$strName = "$strSelector.mst"
        [string]$strTransform = Join-Path $oWork.FullName $strName

        # Diff the English reference against the localized copy. WiX's -val r checks ProductCode
        # when the transform is applied. The -serr f flag allows a code page change.
        [string[]]$astrWixArguments = @(
            'msi', 'transform', '-val', 'r', '-serr', 'f',
            $strReferenceFile, $strLocalizedFile, '-o', $strTransform
        )
        [string]$strProgress = "Building transform ($strCulture): $strName"
        Write-Output $strProgress
        & $strWix @astrWixArguments

        if ($LASTEXITCODE -cne 0) 
        {
            [string]$strWixError = "WiX could not create the $strCulture transform."
            throw $strWixError
        }

        # Apply the MST to an English test copy and verify its resulting language and product identity.
        # Closing without Commit discards the test changes so the next transform gets the same base.
        [InstallerDatabase]$oValidation = [InstallerDatabase]::new($strValidationFile, $true)
        try 
        {
            $oValidation.Apply($strTransform)
            [string]$strValidatedLanguage = $oValidation.Query($strLanguageQuery)
            [string]$strValidatedProductCode = $oValidation.Query($strProductCodeQuery)
            if ($strValidatedLanguage -cne $strLanguage -or $strValidatedProductCode -cne $strProductCode) {
                [string]$strValidationError = "The $strCulture transform does not preserve the product identity and expected language."
                throw $strValidationError
            }
        } finally 
        {
            $oValidation.Dispose()
        }

        # Store only validated transforms in the staged MSI's _Storages table.
        $oDatabase.Embed($strName, $strTransform)
    }
    # Keep the base MSI template language. Advertising the translated languages
    # here makes Windows Installer probe for implicit decimal-LANGID storages
    # before it applies the explicit TRANSFORMS property.
    $oDatabase.Commit()
} finally 
{
    $oDatabase.Dispose()
}

# Publish only after committing and closing the staged database. Replace an existing output
# in one operation, or move the staged package into place for the first build.
[string]$strOutputDirectory = Split-Path -Parent $strOutputFile
[void](New-Item `
    -ItemType Directory `
    -Force `
    -Path $strOutputDirectory)

[bool]$bOutputExists = Test-Path -LiteralPath $strOutputFile

if ($bOutputExists) 
{
    [IO.File]::Replace(
        $strStaged,
        $strOutputFile,
        [NullString]::Value
    )
} else 
{
    [IO.File]::Move($strStaged, $strOutputFile)
}

[string]$strResult = "MSI with $($oSelectors.Count - 1) embedded transforms: $strOutputFile"
Write-Output $strResult
