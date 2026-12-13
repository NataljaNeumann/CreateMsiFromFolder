<#
.SYNOPSIS
Internal script that contains scaling information for different cultures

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

#>


function Test-InstallerLargeTextCulture {
    <#
    .SYNOPSIS
    Identifies locales that use the larger installer body text.

    .PARAMETER oCulture
    Windows culture used to identify Ethiopic and Arabic-script locales.

    .OUTPUTS
    System.Boolean
    #>
    param(
        [Parameter(Mandatory)]
        [Alias('Culture')]
        [Globalization.CultureInfo]$oCulture
    )

    # Windows locale names compare case-insensitively.
    [bool]$bLargeText = $oCulture.Name -imatch '^(am|ar|fa|ps|ti|ug|ur)(-|$)|-Arab(-|$)'
    return $bLargeText
}

function Get-InstallerFontScale {
    <#
    .SYNOPSIS
    Returns the locale-specific scale for MSI fonts and the bundle theme layout.

    .PARAMETER oCulture
    Windows culture whose script determines the font scale.

    .OUTPUTS
    System.Double as scaling factor
    #>
    param(
        [Parameter(Mandatory)]
        [Alias('Culture')]
        [Globalization.CultureInfo]$oCulture
    )

    if ($null -ceq $oCulture) 
    {
        throw 'A culture is required to determine the installer font scale.'
    }

    [bool]$bLargeText = Test-InstallerLargeTextCulture -oCulture $oCulture
    if ($bLargeText) 
    {
        return 1.5
    }

    [double]$dblScale = switch -Regex ($oCulture.Name) 
    {
        '^(bo|dz)(-|$)' { 2.0; break }
        '^zh-(TW|HK|MO|Hant)(-|$)' { 1.5; break }
        '^(as|bn|hi|ja|km|kn|ko|lo|ml|mr|my|ne|or|pa|sa|ta|th|zh)(-|$)' { 1.3; break }
        default { 1.2 }
    }

    return $dblScale
}
