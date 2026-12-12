<#
.SYNOPSIS
Generates the localized WiX bundle themes, language catalog, and payload declarations.

.DESCRIPTION
MSBuild runs this script before compiling the bundle. It combines the primary MSI cultures
with the cultures in BundleLanguages.txt. For each distinct culture it generates a WixStdBA
localization file and a scaled copy of the base theme. It also writes the language picker
catalog and the WiX includes that connect those resources and the embedded MSI transforms.

.PARAMETER strMsiProject
WiX project containing the MSI culture groups.

.PARAMETER strLayoutFile
Base bundle theme XML used for each localized layout.

.PARAMETER strBundleFile
Bundle source from which the product name is read for the localized introduction.

.PARAMETER strOutputDirectory
Directory for the generated WXL, theme, catalog, and WiX include files.

.EXAMPLE
.\BuildBundleLocalization.ps1 -MsiProject '..\..\CreateMsiFromFolder.Setup\CreateMsiFromFolder.Setup.wixproj' -LayoutFile '..\BundleLayout.xml' -BundleFile '..\Bundle.wxs' -OutputDirectory '..\obj\Release\Localization'

.NOTES
Run the example from the Build directory. The script writes these artifacts to the output directory.

- Selector-named .wxl and .xml files supply the translated captions and dialog layout.
- BundleLanguages.tsv contains the selector and Windows culture tag for each picker entry.
- ThemePayloads.wxi maps the generated resources and license files into the bundle.
- MsiTransforms.wxi selects an embedded transform when Burn first installs the MSI.
#>
param(
    [Parameter(Mandatory)]
    [Alias('MsiProject')]
    [string]$strMsiProject,
    [Parameter(Mandatory)]
    [Alias('LayoutFile')]
    [string]$strLayoutFile,
    [Parameter(Mandatory)]
    [Alias('BundleFile')]
    [string]$strBundleFile,
    [Parameter(Mandatory)]
    [Alias('OutputDirectory')]
    [string]$strOutputDirectory
)

$ErrorActionPreference = 'Stop'

# Import the font scaling rules shared with the MSI build.
. (Join-Path $PSScriptRoot '..\..\CreateMsiFromFolder.Setup\Build\InstallerTypography.ps1')

# Project-authored text keyed by WixStdBA's localization IDs.
[Collections.Specialized.OrderedDictionary]$oDefaults = [ordered]@{
    Caption = 'Install [WixBundleName]'
    Title = '[WixBundleName]'
    CheckingForUpdatesLabel = 'Looking for a newer release'
    UpdateButton = 'Get version [WixStdBAUpdateAvailable]'
    InstallVersion = 'Release [WixBundleVersion]'
    ConfirmCancelMessage = 'Stop the current setup operation?'
    ExecuteUpgradeRelatedBundleMessage = 'Updating an earlier installation'
    HelpHeader = 'Setup commands'
    HelpText = 'Use /install, /repair or /uninstall to choose an action. Use /layout to save the installation files. Add /passive for progress only or /quiet for a background run.'
    HelpCloseButton = 'Close'
    InstallAcceptCheckbox = 'I accept the license terms.'
    InstallOptionsButton = 'Options'
    InstallInstallButton = 'Install'
    InstallCancelButton = 'Cancel'
    OptionsHeader = 'Choose a destination'
    OptionsLocationLabel = 'Install into this folder'
    OptionsBrowseButton = 'Browse'
    OptionsOkButton = 'Apply'
    InstallIntroduction = ''
    OptionsCancelButton = 'Cancel'
    ProgressHeader = 'Setup progress'
    ProgressLabel = 'Current task'
    OverallProgressPackageText = 'Processing'
    ProgressCancelButton = 'Cancel'
    ModifyHeader = 'Manage your installation'
    ModifyRepairButton = 'Repair'
    ModifyUninstallButton = 'Remove'
    ModifyCancelButton = 'Cancel'
    SuccessHeader = 'Setup completed'
    SuccessLaunchButton = 'Open application'
    SuccessRestartText = 'Restart the computer to apply the changes.'
    SuccessUninstallRestartText = 'Restart the computer to finish removing the application.'
    SuccessRestartButton = 'Restart'
    SuccessCloseButton = 'Close'
    FailureHeader = 'Setup could not finish'
    FailureHyperlinkLogText = '<a href="#">Open the setup log</a>'
    FailureRestartText = 'Restart the computer before trying again.'
    FailureRestartButton = 'Restart'
    FailureCloseButton = 'Close'
    FilesInUseTitle = 'Open files'
    FilesInUseLabel = 'Some files are open in other applications.'
    FilesInUseNetfxCloseRadioButton = 'Close the applications and reopen them after setup'
    FilesInUseCloseRadioButton = 'Close the applications'
    FilesInUseDontCloseRadioButton = 'Leave the applications open'
    FilesInUseRetryButton = 'Try again'
    FilesInUseIgnoreButton = 'Continue'
    FilesInUseExitButton = 'Exit'
}

# WixStdBA can request different status header IDs for each supported action.
# Give those IDs the same localized success and failure text.
[string]$strAction = ''
foreach ($strAction in 'Cache','Install','Layout','Modify','Repair','Uninstall','UnsafeUninstall')
{
    [string]$strSuccessKey = "Success${strAction}Header"
    $oDefaults[$strSuccessKey] = $oDefaults.SuccessHeader
    [string]$strFailureKey = "Failure${strAction}Header"
    $oDefaults[$strFailureKey] = $oDefaults.FailureHeader
}

[xml]$oBaseLayout = [xml][IO.File]::ReadAllText($strLayoutFile)
[xml]$oBundle = [xml][IO.File]::ReadAllText($strBundleFile)
[string]$strProductName = $oBundle.Wix.Bundle.Name
[xml]$oProject = [xml][IO.File]::ReadAllText($strMsiProject)

# The first locale in each WiX culture group identifies the MSI transform.
[string]$strGroup = ''
[string[]]$astrMsiCultures = @(
    foreach ($strGroup in ($oProject.Project.PropertyGroup.MsiLanguageGroups -split ';'))
    {
        ($strGroup -split ',', 2)[0]
    }
)

# Load the pipe-delimited translation table by culture and reject duplicate rows.
[hashtable]$oTranslations = @{}

[string]$strTranslationsPath = Join-Path $PSScriptRoot 'BundleLanguages.txt'

[psobject[]]$aoTranslationRows = Import-Csv `
    -Delimiter '|' `
    -LiteralPath $strTranslationsPath `
    -Encoding UTF8

[psobject]$oRow = $null

foreach ($oRow in $aoTranslationRows)
{
    [bool]$bDuplicateCulture = $oTranslations.ContainsKey($oRow.Culture)
    if ($bDuplicateCulture)
    {
        [string]$strDuplicateError = "Duplicate bundle culture $($oRow.Culture)."
        throw $strDuplicateError
    }
    $oTranslations.Add($oRow.Culture, $oRow)
}

[Collections.Generic.List[string]]$oLanguages = [System.Collections.Generic.List[string]]::new()
[Collections.Generic.List[string]]$oNamedConditions = [System.Collections.Generic.List[string]]::new()
[Collections.Generic.List[string]]$oPayloads = [System.Collections.Generic.List[string]]::new()
[Collections.Generic.List[string]]$oCatalog = [System.Collections.Generic.List[string]]::new()

[void](New-Item `
    -ItemType Directory `
    -Force `
    -Path $strOutputDirectory)

[string]$strNamespace = 'http://wixtoolset.org/schemas/v4/wxl'

# Include both MSI cultures and bundle-only cultures in the picker. Sorting keeps the catalog stable.
[string[]]$astrBundleCultures = @($astrMsiCultures + @($oTranslations.Keys) | Sort-Object -Unique)
[string]$strCulture = ''

foreach ($strCulture in $astrBundleCultures)
{
    [Globalization.CultureInfo]$oCulture = `
        [Globalization.CultureInfo]::GetCultureInfo($strCulture)

    [int]$nLanguageId = $oCulture.LCID

    # Use decimal Windows language IDs for most selectors. Supplemental locales share
    # LCID 4096, so use their culture tags to distinguish their payloads and transforms.
    [string]$strSelector = if ($nLanguageId -ceq 4096) { $strCulture } else { [string]$nLanguageId }
    [string]$strCatalogEntry = "$strSelector`t$strCulture"

    $oCatalog.Add($strCatalogEntry)

    # Only non-English cultures with an MSI package need a transform condition.
    if ($strCulture -iin $astrMsiCultures -and $strCulture -ine 'en-US')
    {
        if ($nLanguageId -ceq 4096)
        {
            [string]$strNamedCondition = 'CmfMsiTransformSelector ~= &quot;{0}&quot;' -f $strCulture
            $oNamedConditions.Add($strNamedCondition)
        } else
        {
            $oLanguages.Add([string]$nLanguageId)
        }
    }

    [xml]$oLocalized = [xml]"<WixLocalization xmlns='$strNamespace' />"
    $oLocalized.DocumentElement.SetAttribute('Culture', $strCulture)
    $oLocalized.DocumentElement.SetAttribute('Language', [string]$nLanguageId)

    [psobject]$oTranslation = $oTranslations[$strCulture]
    [string]$strIntroduction = $oTranslation.InstallIntroduction
    [bool]$bHasBundleName = $strIntroduction.Contains('[WixBundleName]')
    [bool]$bHasOptionsButton = $strIntroduction.Contains('[OptionsButton]')

    # A translated confirmation caption and both introduction placeholders are required.
    if (!$oTranslation.OptionsOkButton -or !$bHasBundleName -or !$bHasOptionsButton)
    {
        [string]$strTranslationError = "Missing setup introduction or confirmation button for $strCulture."
        throw $strTranslationError
    }

    # Map WixStdBA string IDs to translation columns. Several controls share a caption.
    # Use the project defaults for optional entries without a translation.
    [bool]$bRightToLeft = $oCulture.TextInfo.IsRightToLeft
    [string]$strKey = ''

    foreach ($strKey in $oDefaults.Keys) {
        [string]$strColumn = switch -CaseSensitive -Regex ($strKey)
        {
            '^Success.*Header$' { 'Success'; break }
            '^Failure.*Header$' { 'Failure'; break }
            'CancelButton$|^FilesInUseExitButton$' { 'Cancel'; break }
            'CloseButton$' { 'Close'; break }
            'RestartButton$' { 'Restart'; break }
            'RestartText$' { 'RestartText'; break }
            '^OptionsHeader$' { 'InstallOptionsButton'; break }
            '^OptionsLocationLabel$' { 'Folder'; break }
            '^ProgressHeader$|^OverallProgressPackageText$' { 'Progress'; break }
            default { $strKey }
        }

        [string]$strValue = if ($oTranslation -and $oTranslation.$strColumn)
        {
            $oTranslation.$strColumn
        } else
        {
            $oDefaults[$strKey]
        }

        if ($bRightToLeft -and $strKey -cin 'InstallIntroduction', 'OptionsHeader', 'OptionsLocationLabel', 'OptionsBrowseButton')
        {
            # Wrap selected captions in right-to-left marks. Isolate the product name
            # within those captions so its Latin spelling retains its reading order.
            [string]$strRtl = [string][char]0x202B
            [string]$strLtr = [string][char]0x202A
            [string]$strEnd = [string][char]0x202C
            [string]$strRtlMark = [string][char]0x200F
            [string]$strValue = $strRtl + $strValue.Replace('[WixBundleName]', $strLtr + '[WixBundleName]' + $strEnd) + $strRtlMark + $strEnd
        }

        # Resolve the introduction placeholders using the product name and the visible Options caption.
        if ($strKey -ceq 'InstallIntroduction')
        {
            [string]$strOptionsButton = if ($oTranslation.InstallOptionsButton) { $oTranslation.InstallOptionsButton } else { $oDefaults.InstallOptionsButton }
            [string]$strValue = $strValue.Replace('[WixBundleName]', $strProductName).Replace('[OptionsButton]', $strOptionsButton)
        }

        [Xml.XmlElement]$oEntry = $oLocalized.CreateElement('String', $strNamespace)

        $oEntry.SetAttribute('Id', $strKey)
        $oEntry.SetAttribute('Value', $strValue)

        [void]$oLocalized.DocumentElement.AppendChild($oEntry)
    }

    [string]$strFile = Join-Path $strOutputDirectory "$strSelector.wxl"
    $oLocalized.Save($strFile)

    [string]$strWxlPayload = '  <Payload Name="{0}\thm.wxl" SourceFile="{1}" />' -f $strSelector, [Security.SecurityElement]::Escape($strFile)
    $oPayloads.Add($strWxlPayload)

    [xml]$oLayout = $oBaseLayout.Clone()
    if ($bRightToLeft)
    {
        # BS_MULTILINE | BS_RIGHT | BS_LEFTTEXT
        [Xml.XmlElement]$oAccept = $oLayout.SelectSingleNode('//*[@Name="EulaAcceptCheckbox"]')
        $oAccept.SetAttribute('HexStyle', '2220')
    }

    if ($null -ceq $oCulture)
    {
        throw 'The bundle culture could not be resolved.'
    }

    [double]$dblFontScale = Get-InstallerFontScale -oCulture $oCulture
    [double]$dblLayoutScale = [Math]::Min($dblFontScale, 1.4)
    
    # Scale the layout independently from the font so larger text gets room without
    # enlarging the entire window by the same factor.
    [bool]$bLargeText = Test-InstallerLargeTextCulture -oCulture $oCulture

    if ($bLargeText)
    {
        # The theme uses logical pixels. Its body font is 12 pixels at 96 DPI.
        [double]$dblFontScale = 4.0 / 3.0
    }

    [Xml.XmlElement]$oFont = $null
    foreach ($oFont in $oLayout.Theme.Font)
    {
        $oFont.SetAttribute('Height', [string][int][Math]::Round([int]$oFont.Height * $dblFontScale))
    }

    [Xml.XmlElement]$oControl = $null
    [Xml.XmlAttribute]$oAttribute = $null

    foreach ($oControl in $oLayout.Theme.Window.SelectNodes('descendant-or-self::*[@Width or @Height or @X or @Y]'))
    {
        foreach ($oAttribute in $oControl.Attributes)
        {
            if ($oAttribute.Name -cin 'X', 'Y', 'Width', 'Height')
            {
                $oAttribute.Value = [string][int][Math]::Round([int]$oAttribute.Value * $dblLayoutScale)
            }
        }
    }

    [string]$strLayoutPath = Join-Path $strOutputDirectory "$strSelector.xml"
    $oLayout.Save($strLayoutPath)

    [string]$strThemePayload = '  <Payload Name="{0}\thm.xml" SourceFile="{1}" />' -f $strSelector, [Security.SecurityElement]::Escape($strLayoutPath)
    $oPayloads.Add($strThemePayload)

    # Include a license at each selector path so Burn uses the selected language's payload.
    # The German selector uses the German license file. The other selectors use the English file.
    [string]$strLicense = if ($strCulture -ieq 'de-DE') { '$(var.GermanLicense)' } else { '$(var.EnglishLicense)' }
    [string]$strLicenseId = $strSelector -creplace '-', '_'
    [string]$strLicensePayload = '  <Payload Id="License_{0}" Name="{1}\license.rtf" SourceFile="{2}" />' -f $strLicenseId, $strSelector, $strLicense
    $oPayloads.Add($strLicensePayload)
}

# Write the catalog and the two include files consumed by the bundle project.
[string]$strCatalogPath = Join-Path $strOutputDirectory 'BundleLanguages.tsv'
[IO.File]::WriteAllLines($strCatalogPath, $oCatalog)
[string]$strPayloadsPath = Join-Path $strOutputDirectory 'ThemePayloads.wxi'
[string]$strTransformsPath = Join-Path $strOutputDirectory 'MsiTransforms.wxi'
[string]$strLanguageId = ''

[string[]]$astrNumericConditions = @(
    foreach ($strLanguageId in $oLanguages) {
        [string]$strNumericClause = "WixStdBALanguageId = $strLanguageId"
        $strNumericClause
    }
)

# Match ordinary transforms by the language ID supplied by WixStdBA.
[string]$strNumericCondition = $astrNumericConditions -join ' OR '
[string]$strCondition = $strNumericCondition

# A shared locale ID also needs the named selector supplied by the language picker.
if ($oNamedConditions.Count)
{
    $strCondition += ' OR (WixStdBALanguageId = 4096 AND (' + ($oNamedConditions -join ' OR ') + '))'
}

[IO.File]::WriteAllLines($strPayloadsPath, @('<Include xmlns="http://wixtoolset.org/schemas/v4/wxs">') + $oPayloads + @('</Include>'))
# Restrict transform selection to the initial installation. The colon addresses a storage inside the MSI.
[string]$strTransformProperty = '  <MsiProperty Name="TRANSFORMS" Value=":[CmfMsiTransformSelector].mst" Condition="NOT WixBundleInstalled AND ({0})" />' -f $strCondition

[IO.File]::WriteAllLines($strTransformsPath, @(
    '<Include xmlns="http://wixtoolset.org/schemas/v4/wxs">',
    $strTransformProperty,
    '</Include>'
))
