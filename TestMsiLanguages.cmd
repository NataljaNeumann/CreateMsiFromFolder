@echo off
setlocal

rem Skript for starting localized MSI in each supported language
rem Copyright(c) 2026 NataljaNeumann@gmx.de

rem Permission is hereby granted, free of charge, to any person obtaining a copy
rem of this software and associated documentation files(the "Software"), to deal
rem in the Software without restriction, including without limitation the rights
rem to use, copy, modify, merge, publish, distribute, sublicense, and /or sell
rem copies of the Software, and to permit persons to whom the Software is
rem furnished to do so, subject to the following conditions :

rem The above copyright notice and this permission notice shall be included in all
rem copies or substantial portions of the Software.

rem THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
rem IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
rem FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.IN NO EVENT SHALL THE
rem AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
rem LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
rem OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
rem SOFTWARE.

rem Manually preview each supported language in the standalone Windows Installer package.
rem Run TestMsiLanguages.cmd [path-to-setup.msi]
rem The script opens the real installer. Close each window after checking it.
rem It waits for the process to exit before prompting for the next language.

rem Resolve the default release path relative to this script. An explicit path overrides it.
set "installer=%~dp0CreateMsiFromFolder.Setup\bin\x86\Release\CreateMsiFromFolder.Setup.msi"
if not "%~1"=="" set "installer=%~f1"
if not exist "%installer%" (
    echo Setup MSI not found: "%installer%"
    exit /b 1
)

echo Testing the MSI in 95 languages: English plus 94 embedded transforms.
echo Close each setup window to return to this list.

rem Each preview entry supplies the English display name, the MSI transform selector,
rem and the Windows culture tag. Keep the entries sorted by English display name.
rem Use the selector matching the storage name inside the MSI, without the .mst extension.
rem Update the language and transform counts above when changing this list.
call :preview "Afrikaans (South Africa)" 1078 af-ZA
call :preview "Albanian (Albania)" 1052 sq-AL
call :preview "Amharic (Ethiopia)" 1118 am-ET
call :preview "Arabic (Saudi Arabia)" 1025 ar-SA
call :preview "Armenian (Armenia)" 1067 hy-AM
call :preview "Assamese (India)" 1101 as-IN
call :preview "Azerbaijani (Latin, Azerbaijan)" 1068 az-Latn-AZ
call :preview "Belarusian (Belarus)" 1059 be-BY
call :preview "Bengali (Bangladesh)" 2117 bn-BD
call :preview "Bosnian (Latin, Bosnia and Herzegovina)" 5146 bs-Latn-BA
call :preview "Bulgarian (Bulgaria)" 1026 bg-BG
call :preview "Burmese (Myanmar)" 1109 my-MM
call :preview "Catalan (Catalan)" 1027 ca-ES
call :preview "Central Kurdish (Iraq)" 1170 ku-Arab-IQ
call :preview "Chinese (Simplified, Mainland China)" 2052 zh-CN
call :preview "Chinese (Traditional, Taiwan)" 1028 zh-TW
call :preview "Croatian (Croatia)" 1050 hr-HR
call :preview "Czech (Czechia)" 1029 cs-CZ
call :preview "Danish (Denmark)" 1030 da-DK
call :preview "Dari (Afghanistan)" 1164 fa-AF
call :preview "Dutch (Netherlands)" 1043 nl-NL
call :preview "Dzongkha (Bhutan)" 3153 dz-BT
call :preview "English (United States)" 1033 en-US
call :preview "Esperanto" eo eo
call :preview "Estonian (Estonia)" 1061 et-EE
call :preview "Filipino (Philippines)" 1124 fil-PH
call :preview "Finnish (Finland)" 1035 fi-FI
call :preview "French (France)" 1036 fr-FR
call :preview "Georgian (Georgia)" 1079 ka-GE
call :preview "German (Germany)" 1031 de-DE
call :preview "Greek (Greece)" 1032 el-GR
call :preview "Hausa (Latin, Nigeria)" 1128 ha-Latn-NG
call :preview "Hebrew (Israel)" 1037 he-IL
call :preview "Hindi (India)" 1081 hi-IN
call :preview "Hungarian (Hungary)" 1038 hu-HU
call :preview "Icelandic (Iceland)" 1039 is-IS
call :preview "Igbo (Nigeria)" 1136 ig-NG
call :preview "Indonesian (Indonesia)" 1057 id-ID
call :preview "Irish (Ireland)" 2108 ga-IE
call :preview "Italian (Italy)" 1040 it-IT
call :preview "Japanese (Japan)" 1041 ja-JP
call :preview "Kannada (India)" 1099 kn-IN
call :preview "Kazakh (Kazakhstan)" 1087 kk-KZ
call :preview "Khmer (Cambodia)" 1107 km-KH
call :preview "Kinyarwanda (Rwanda)" 1159 rw-RW
call :preview "Korean (Korea)" 1042 ko-KR
call :preview "Kyrgyz (Kyrgyzstan)" 1088 ky-KG
call :preview "Lao (Laos)" 1108 lo-LA
call :preview "Latin" 118 la
call :preview "Latvian (Latvia)" 1062 lv-LV
call :preview "Lingala (DR Congo)" ln-CD ln-CD
call :preview "Lithuanian (Lithuania)" 1063 lt-LT
call :preview "Macedonian (North Macedonia)" 1071 mk-MK
call :preview "Malay (Malaysia)" 1086 ms-MY
call :preview "Malayalam (India)" 1100 ml-IN
call :preview "Maltese (Malta)" 1082 mt-MT
call :preview "Maori (New Zealand)" 1153 mi-NZ
call :preview "Marathi (India)" 1102 mr-IN
call :preview "Mongolian (Mongolia)" 1104 mn-MN
call :preview "Nepali (Nepal)" 1121 ne-NP
call :preview "Norwegian Bokmal (Norway)" 1044 nb-NO
call :preview "Odia (India)" 1096 or-IN
call :preview "Pashto (Afghanistan)" 1123 ps-AF
call :preview "Persian (Iran)" 1065 fa-IR
call :preview "Polish (Poland)" 1045 pl-PL
call :preview "Portuguese (Brazil)" 1046 pt-BR
call :preview "Portuguese (Portugal)" 2070 pt-PT
call :preview "Punjabi (Gurmukhi, India)" 1094 pa-IN
call :preview "Punjabi (Shahmukhi, Pakistan)" 2118 pa-Arab-PK
call :preview "Quechua (Peru)" 3179 quz-PE
call :preview "Romanian (Romania)" 1048 ro-RO
call :preview "Russian (Russia)" 1049 ru-RU
call :preview "Sanskrit (India)" 1103 sa-IN
call :preview "Serbian (Latin, Serbia)" 9242 sr-Latn-RS
call :preview "Sindhi (Arabic)" 31833 sd-Arab
call :preview "Slovak (Slovakia)" 1051 sk-SK
call :preview "Slovenian (Slovenia)" 1060 sl-SI
call :preview "Somali (Somalia)" 1143 so-SO
call :preview "Spanish (Spain, International Sort)" 3082 es-ES
call :preview "Swahili (Kenya)" 1089 sw-KE
call :preview "Swedish (Sweden)" 1053 sv-SE
call :preview "Tajik (Cyrillic, Tajikistan)" 1064 tg-Cyrl-TJ
call :preview "Tamil (India)" 1097 ta-IN
call :preview "Thai (Thailand)" 1054 th-TH
call :preview "Tibetan (China)" 1105 bo-CN
call :preview "Tigrinya (Ethiopia)" 1139 ti-ET
call :preview "Turkish (Turkey)" 1055 tr-TR
call :preview "Turkmen (Turkmenistan)" 1090 tk-TM
call :preview "Ukrainian (Ukraine)" 1058 uk-UA
call :preview "Urdu (Pakistan)" 1056 ur-PK
call :preview "Uyghur (China)" 1152 ug-CN
call :preview "Uzbek (Latin, Uzbekistan)" 1091 uz-Latn-UZ
call :preview "Vietnamese (Vietnam)" 1066 vi-VN
call :preview "Wolof (Senegal)" 1160 wo-SN
call :preview "Yoruba (Nigeria)" 1130 yo-NG

rem End the main script here so execution does not fall through into the preview routine.
echo.
echo All languages have been shown.
pause >nul
exit /b 0

rem Preview routine arguments are display name, selector, and culture tag.
rem Pause before launching so the operator can stop the sequence with Ctrl+C.
:preview
echo.
echo Next language: %~1 [%~3, selector %~2]
echo Press any key to start this language, or Ctrl+C to stop.
pause >nul

rem English is the base package. The other selectors identify embedded transforms.
rem The colon before the storage name tells Windows Installer to load it from inside the MSI.
rem The direct msiexec call waits for the installer window to close.
if "%~2"=="1033" (
    "%SystemRoot%\System32\msiexec.exe" /i "%installer%"
) else (
    "%SystemRoot%\System32\msiexec.exe" /i "%installer%" TRANSFORMS=:%~2.mst
)

rem Return to the language list after each preview regardless of the installer exit code.
exit /b 0
