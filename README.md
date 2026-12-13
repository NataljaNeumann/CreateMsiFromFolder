<img width="1254" height="1254" alt="Softwarebox" src="https://github.com/user-attachments/assets/a8e2d91b-d009-4d92-b4bb-e3325046f804" />

# CreateMsiFromFolder

[English](#english) · [Deutsch](#deutsch) · [Español](#español) · [Français](#français) · [Português do Brasil](#português-do-brasil) · [日本語](#日本語) · [简体中文](#简体中文)

## English

CreateMsiFromFolder generates a WiX setup project and a native Windows installer launcher from the files in an application's Release output directory. It scans that directory and writes the installer source files. Building the generated projects produces a localized MSI and an optional standalone setup EXE.

The MSI supports **95 installer cultures** through an English base package and 94 embedded Windows Installer transforms (MSTs). The setup EXE embeds the complete MSI without compressing it again. It shows a language picker and then opens the standard Windows Installer interface.

### Requirements
If you are a Windows developer, then you probably already have all requirements present on your device, no matter for which purpose.

- **To install an application:** you need Windows with Windows Installer. Release packages can be launched directly, with the setup EXE, or with an included language launcher.
- **To run the generator:** Windows with .NET Framework 4.8 and an already built application release folder containing an EXE.
- **To build the generated projects:** Visual Studio or Visual Studio Build Tools with MSBuild, the .NET tooling your application requires, and package restore for the generated WiX 4.0.5 project. The WiX project uses the WiX UI extension.
- **To build the setup EXE:** Install the Visual Studio **Desktop development with C++** workload, including MSVC tools for Win32 and a Windows SDK. The MSI build uses Windows PowerShell for the localization steps.

### How to Generate Installer Projects

1. Build your application in Release configuration. Place every file and subdirectory you want to ship in the Release output directory. The generator scans that directory recursively.
2. Provide an RTF license. By default, the generator looks for `license.rtf` in the release folder. Use `--licensefile` for another file or `--localizedlicense en-US <path>` for an explicit English license.
3. Run the generator. Specify the application project file and the exact Release output directory, including any target framework or runtime subdirectory.

The following PowerShell example uses an existing application, solution, and German license. Remove the German license argument if you have only an English RTF.

```powershell
& 'C:\Tools\CreateMsiFromFolder.exe' `
    --releasedir 'C:\Work\SampleApp\SampleApp\bin\Release' `
    --outputdir 'C:\Work\SampleApp\SampleApp.Setup' `
    --startupproj 'C:\Work\SampleApp\SampleApp\SampleApp.csproj' `
    --solution 'C:\Work\SampleApp\SampleApp.sln' `
    --wixproj 'SampleApp.Setup.wixproj' `
    --wxsfile 'Product.wxs' `
    --applicationname 'Sample App' `
    --productname 'Sample App Professional' `
    --companyname 'Example Company' `
    --version '1.2.3' `
    --localizedlicense de-DE 'C:\Work\SampleApp\Licenses\German.rtf'
```

Open the solution in Visual Studio, select Release configuration, and build. Newly registered installer projects are enabled for solution builds in Release. The WiX project uses x86 and the bundle uses Win32. The generated bundle references the WiX project, which references the application project. This lets MSBuild build the application, the MSI, and the launcher in dependency order. The initial application build is still needed for the generator to discover the payload.

To build the generated projects directly, run this from a Visual Studio Developer PowerShell in your solution directory:

```powershell
msbuild .\SampleApp.Setup.Bundle\SampleApp.Setup.Bundle.vcxproj /restore /p:Configuration=Release /p:Platform=Win32
```

 - The MSI is published to `SampleApp.Setup\bin\x86\Release\SampleApp.Setup.msi`.
 - MSBuild writes the setup EXE to `SampleApp.Setup.Bundle\bin\Win32\Release\SampleApp.Setup.Bundle.exe`.

 The resource compiler reads the MSI from the setup output directory and embeds it directly in the Setup EXE.

### Command-line Options

| Option | Meaning and default |
| --- | --- |
| `--releasedir <directory>` | Application build output directory to scan. Defaults to the current working directory. This directory needs at least one EXE for metadata discovery. |
| `--outputdir <directory>` | Destination for the WiX project and generated setup sources. Defaults to the parent of the working directory at startup. Set it explicitly if the working directory differs from the intended project location. |
| `--startupproj <project>` | Application project referenced by WiX. Use a project path or its filename. A bare filename can refer to a neighboring application project directory with the same basename. The generator attempts to infer a project name if the option is omitted. |
| `--wixproj <filename.wixproj>` | Setup project filename. Defaults to `<startup-project>.Setup.wixproj`. Its basename is also the MSI filename stem. |
| `--wxsfile <filename.wxs>` | WiX package source filename. Defaults to `<startup-project>.wxs`. |
| `--bundleproject <name-or-path>`, `--bundleproj <name-or-path>` | C++ bundle project name or path. The default appends `.Bundle` to the setup directory and WiX project basename. A bare name selects a sibling directory and project filename. A qualified relative path is resolved from the working directory. |
| `--solution <path.sln>` | Existing Visual Studio solution to update. With no override, the generator searches the application project directory and then its parent if that directory contains no solutions. A unique match is used. With multiple matches, specify the solution explicitly. Projects are still generated when automatic discovery finds no solution. |
| `--applicationname <name>` | Name used for the installed application, including its folder and shortcut-related identifiers. It defaults to the discovered application name. |
| `--productname <name>` | Product display name for the MSI and bundle language picker. Defaults to the application name. |
| `--companyname <name>` | Manufacturer name and basis for the publisher folder and registry entries. Defaults to the company found in the executable metadata, if available. |
| `--version <version>` | MSI product version. Defaults to the version found in the executable metadata, if available. |
| `--guid <upgrade-code>` | MSI UpgradeCode for a new WXS. Keep the same GUID for successive releases. A new GUID is generated if none is supplied when the package source is created. |
| `--licensefile <path>`, `--licencefile <path>` | Default RTF license. Defaults to `license.rtf`. Relative paths are resolved against the release directory. |
| `--localizedlicense <culture> <path>` | RTF for an individual installer culture. Repeat for each translation. Relative paths are resolved against the working directory. |
| `--skippdb yes\|no` | Skip new PDB entries when scanning the payload. Defaults to `yes`. |
| `--help`, `-?`, `/?` | Display usage and license information. |
| `--license`, `--licence` | Display license and usage information. With no arguments, the tool also takes this path. |
| `--versioning yes\|no` | Recognized by the current command-line parser. It has no effect on generated files. Use `--version` to select the MSI version. |

The generator reads product, company, and version metadata from a release executable. Explicit metadata options take precedence. It initializes missing project and source files, then updates the WXS version and adds payload entries. Review the WXS when you remove files from the application's output directory. An existing payload entry is retained even if its source file has disappeared from the release folder.

### Generated Files and Localization Build

| File or directory | Purpose |
| --- | --- |
| `<name>.wixproj` and `<source>.wxs` | WiX project and package authoring. The default WXS uses the directory-selection UI. A comment in the generated source shows how to select WiX's feature-tree UI instead. |
| `Localization\Product.*.wxl` | Culture-specific strings and references to license RTFs. |
| `Licenses\` | Copies of the default license and any explicitly supplied translations. |
| `Build\` | Build helpers for language databases, typography and text direction, and transform generation and validation. |
| `InstallMsiLocalized.ps1` | Launches the MSI using the best available match for the Windows UI culture. The build stages it alongside the generated MSI. |
| `TestMsiLanguages.cmd` | Opens the MSI in each supported culture for manual checks. It defaults to the MSI in the setup project's Release output and accepts an explicit MSI path. |
| `<name>.Bundle.vcxproj` and native sources | Standalone setup launcher. The project includes its own C++ sources, language-picker translations, and dialog resources. |

WiX packages the real application files once, in the English base MSI. It also builds small per-culture databases from the same package source with placeholder application files. Comparing those databases produces the language transforms. The build tests each transform against a copy of the complete base MSI before embedding it. An unchanged build can reuse the language databases.

Full Windows Installer ICE validation is opt-in. Use `/t:Rebuild /p:SuppressValidation=false` on the WiX project to run it. Per-transform application and validation remain part of a normal build.

### Install a Release

- **Setup EXE:** Run the `*_Setup_v<version>.exe` release asset and choose an installer language. The picker starts with the best available match to the Windows UI culture. The launcher extracts the MSI into a unique folder under `%LOCALAPPDATA%`, runs Windows Installer, and attempts to remove the extracted file and folder when it exits. Windows Installer manages its own cache and uninstall registration.
- **MSI with automatic language selection:** Keep `InstallMsiLocalized_v<version>.ps1` or `InstallMsiLocalized_v<version>.cmd` alongside the matching versioned MSI. An explicit MSI path overrides the default.
- **MSI with a specific language:** Open the MSI for the English base UI, or pass an embedded transform to Windows Installer. For example, the German transform selector is `1031`:

```powershell
msiexec.exe /i ".\CreateMsiFromFolder_v1.2.3.msi" "TRANSFORMS=:1031.mst"
```

The leading colon tells Windows Installer to read the transform from inside the MSI. The culture table below lists the selectors. US English uses the base MSI directly.

### Supported Installer Cultures

The list covers the installer GUI. Application translations come from the application itself. Each culture may have its own license RTF. In newly generated projects, cultures without a supplied translation use the English RTF. WiX localization fallback groups can also use another culture for individual missing installer strings.

| Installer language | Culture tag | Embedded MST selector |
| --- | --- | --- |
| Afrikaans (South Africa) | `af-ZA` | `1078` |
| Albanian (Albania) | `sq-AL` | `1052` |
| Amharic (Ethiopia) | `am-ET` | `1118` |
| Arabic (Saudi Arabia) | `ar-SA` | `1025` |
| Armenian (Armenia) | `hy-AM` | `1067` |
| Assamese (India) | `as-IN` | `1101` |
| Azerbaijani (Latin, Azerbaijan) | `az-Latn-AZ` | `1068` |
| Belarusian (Belarus) | `be-BY` | `1059` |
| Bengali (Bangladesh) | `bn-BD` | `2117` |
| Bosnian (Latin, Bosnia and Herzegovina) | `bs-Latn-BA` | `5146` |
| Bulgarian (Bulgaria) | `bg-BG` | `1026` |
| Burmese (Myanmar) | `my-MM` | `1109` |
| Catalan (Catalan) | `ca-ES` | `1027` |
| Central Kurdish (Iraq) | `ku-Arab-IQ` | `1170` |
| Chinese (Simplified, Mainland China) | `zh-CN` | `2052` |
| Chinese (Traditional, Taiwan) | `zh-TW` | `1028` |
| Croatian (Croatia) | `hr-HR` | `1050` |
| Czech (Czechia) | `cs-CZ` | `1029` |
| Danish (Denmark) | `da-DK` | `1030` |
| Dari (Afghanistan) | `fa-AF` | `1164` |
| Dutch (Netherlands) | `nl-NL` | `1043` |
| Dzongkha (Bhutan) | `dz-BT` | `3153` |
| English (United States) | `en-US` | Base MSI |
| Esperanto | `eo` | `eo` |
| Estonian (Estonia) | `et-EE` | `1061` |
| Filipino (Philippines) | `fil-PH` | `1124` |
| Finnish (Finland) | `fi-FI` | `1035` |
| French (France) | `fr-FR` | `1036` |
| Georgian (Georgia) | `ka-GE` | `1079` |
| German (Germany) | `de-DE` | `1031` |
| Greek (Greece) | `el-GR` | `1032` |
| Hausa (Latin, Nigeria) | `ha-Latn-NG` | `1128` |
| Hebrew (Israel) | `he-IL` | `1037` |
| Hindi (India) | `hi-IN` | `1081` |
| Hungarian (Hungary) | `hu-HU` | `1038` |
| Icelandic (Iceland) | `is-IS` | `1039` |
| Igbo (Nigeria) | `ig-NG` | `1136` |
| Indonesian (Indonesia) | `id-ID` | `1057` |
| Irish (Ireland) | `ga-IE` | `2108` |
| Italian (Italy) | `it-IT` | `1040` |
| Japanese (Japan) | `ja-JP` | `1041` |
| Kannada (India) | `kn-IN` | `1099` |
| Kazakh (Kazakhstan) | `kk-KZ` | `1087` |
| Khmer (Cambodia) | `km-KH` | `1107` |
| Kinyarwanda (Rwanda) | `rw-RW` | `1159` |
| Korean (Korea) | `ko-KR` | `1042` |
| Kyrgyz (Kyrgyzstan) | `ky-KG` | `1088` |
| Lao (Laos) | `lo-LA` | `1108` |
| Latin | `la` | `118` |
| Latvian (Latvia) | `lv-LV` | `1062` |
| Lingala (DR Congo) | `ln-CD` | `ln-CD` |
| Lithuanian (Lithuania) | `lt-LT` | `1063` |
| Macedonian (North Macedonia) | `mk-MK` | `1071` |
| Malay (Malaysia) | `ms-MY` | `1086` |
| Malayalam (India) | `ml-IN` | `1100` |
| Maltese (Malta) | `mt-MT` | `1082` |
| Maori (New Zealand) | `mi-NZ` | `1153` |
| Marathi (India) | `mr-IN` | `1102` |
| Mongolian (Mongolia) | `mn-MN` | `1104` |
| Nepali (Nepal) | `ne-NP` | `1121` |
| Norwegian Bokmal (Norway) | `nb-NO` | `1044` |
| Odia (India) | `or-IN` | `1096` |
| Pashto (Afghanistan) | `ps-AF` | `1123` |
| Persian (Iran) | `fa-IR` | `1065` |
| Polish (Poland) | `pl-PL` | `1045` |
| Portuguese (Brazil) | `pt-BR` | `1046` |
| Portuguese (Portugal) | `pt-PT` | `2070` |
| Punjabi (Gurmukhi, India) | `pa-IN` | `1094` |
| Punjabi (Shahmukhi, Pakistan) | `pa-Arab-PK` | `2118` |
| Quechua (Peru) | `quz-PE` | `3179` |
| Romanian (Romania) | `ro-RO` | `1048` |
| Russian (Russia) | `ru-RU` | `1049` |
| Sanskrit (India) | `sa-IN` | `1103` |
| Serbian (Latin, Serbia) | `sr-Latn-RS` | `9242` |
| Sindhi (Arabic) | `sd-Arab` | `31833` |
| Slovak (Slovakia) | `sk-SK` | `1051` |
| Slovenian (Slovenia) | `sl-SI` | `1060` |
| Somali (Somalia) | `so-SO` | `1143` |
| Spanish (Spain, International Sort) | `es-ES` | `3082` |
| Swahili (Kenya) | `sw-KE` | `1089` |
| Swedish (Sweden) | `sv-SE` | `1053` |
| Tajik (Cyrillic, Tajikistan) | `tg-Cyrl-TJ` | `1064` |
| Tamil (India) | `ta-IN` | `1097` |
| Thai (Thailand) | `th-TH` | `1054` |
| Tibetan (China) | `bo-CN` | `1105` |
| Tigrinya (Ethiopia) | `ti-ET` | `1139` |
| Turkish (Turkey) | `tr-TR` | `1055` |
| Turkmen (Turkmenistan) | `tk-TM` | `1090` |
| Ukrainian (Ukraine) | `uk-UA` | `1058` |
| Urdu (Pakistan) | `ur-PK` | `1056` |
| Uyghur (China) | `ug-CN` | `1152` |
| Uzbek (Latin, Uzbekistan) | `uz-Latn-UZ` | `1091` |
| Vietnamese (Vietnam) | `vi-VN` | `1066` |
| Wolof (Senegal) | `wo-SN` | `1160` |
| Yoruba (Nigeria) | `yo-NG` | `1130` |

### Build CreateMsiFromFolder itself

Open `CreateMsiFromFolder.sln` in Visual Studio. The solution contains the .NET Framework generator, its own WiX setup, the language UI project, and the native uncompressed bundle. Build **Release** to produce the installer projects. The GitHub Actions release workflow builds the MSI, signs it when signing credentials are available on `main`, embeds it in the native bundle, and signs the bundle separately. It publishes the versioned installer and launchers as release assets.

### License

CreateMsiFromFolder is distributed under the MIT License. The license RTFs supplied to the generator describe the license of the application being packaged.

## Deutsch

CreateMsiFromFolder erzeugt aus den Dateien im Release-Ausgabeverzeichnis einer Anwendung ein WiX-Setup-Projekt und einen nativen Windows-Installer-Launcher. Der Generator durchsucht dieses Verzeichnis und erstellt daraus die Quelldateien für den Installer. Beim Build der erzeugten Projekte entstehen ein lokalisiertes MSI und optional eine eigenständige Setup-EXE.

Das MSI unterstützt **95 Installationskulturen**. Es enthält ein englisches Basispaket und 94 eingebettete Windows-Installer-Transformationen (MSTs). Die Setup-EXE bettet das vollständige MSI ohne erneute Komprimierung ein. Sie zeigt eine Sprachauswahl und öffnet anschließend die Standardoberfläche von Windows Installer.

### Voraussetzungen
Wenn Sie ein Windows-Entwickler sind, dann haben Sie wahrscheinlich bereits alle Voraussetzungen erfüllt auf Ihrem Gerät, unabhängig für welchen der Zwecke.

- **Anwendung installieren:** braucht Windows mit Windows Installer. Release-Pakete lassen sich direkt, über die Setup-EXE oder mit einem mitgelieferten Sprachlauncher öffnen.
- **Generator ausführen:** Windows mit .NET Framework 4.8 und das Ausgabeverzeichnis einer bereits kompilierten Anwendung mit mindestens einer EXE-Datei.
- **Erzeugte Projekte bauen:** Visual Studio oder Visual Studio Build Tools mit MSBuild, die von der Anwendung benötigten .NET-Werkzeuge und Paketwiederherstellung für das WiX-4.0.5-Projekt. Das WiX-Projekt verwendet die WiX-UI-Erweiterung.
- **Setup-EXE bauen:** Visual-Studio-Workload **Desktopentwicklung mit C++** einschließlich MSVC für Win32 und einem Windows SDK. Der MSI-Build nutzt Windows PowerShell für die Lokalisierung.

### Installer-Projekte erzeugen

1. Bauen Sie die Anwendung in der Konfiguration **Release**. Legen Sie alle auszuliefernden Dateien und Unterverzeichnisse in das Release-Ausgabeverzeichnis. Der Generator durchsucht dieses Verzeichnis rekursiv.
2. Stellen Sie eine RTF-Lizenz bereit. Standardmäßig sucht der Generator im Release-Ordner nach `license.rtf`. Wählen Sie mit `--licensefile` eine andere Datei oder mit `--localizedlicense en-US <path>` ausdrücklich eine englische Lizenz.
3. Geben Sie beim Aufruf des Generators die Anwendungsprojektdatei und das genaue Release-Ausgabeverzeichnis an. Berücksichtigen Sie dabei vorhandene Unterverzeichnisse für das Zielframework oder die Laufzeit.

Das PowerShell-Beispiel setzt eine vorhandene Anwendung, Solution und deutsche Lizenz voraus. Falls nur die englische RTF-Datei vorliegt, lassen Sie das Argument für die deutsche Lizenz weg.

```powershell
& 'C:\Tools\CreateMsiFromFolder.exe' `
    --releasedir 'C:\Work\SampleApp\SampleApp\bin\Release' `
    --outputdir 'C:\Work\SampleApp\SampleApp.Setup' `
    --startupproj 'C:\Work\SampleApp\SampleApp\SampleApp.csproj' `
    --solution 'C:\Work\SampleApp\SampleApp.sln' `
    --wixproj 'SampleApp.Setup.wixproj' `
    --wxsfile 'Product.wxs' `
    --applicationname 'Sample App' `
    --productname 'Sample App Professional' `
    --companyname 'Example Company' `
    --version '1.2.3' `
    --localizedlicense de-DE 'C:\Work\SampleApp\Licenses\German.rtf'
```

Öffnen Sie die Projektmappe in Visual Studio, wählen Sie **Release** und starten Sie den Build. Neu hinzugefügte Installer-Projekte werden in Release mitgebaut. Das WiX-Projekt verwendet x86, das Bundle Win32. Die Verweise sorgen dafür, dass MSBuild zuerst die Anwendung baut, danach das MSI und schließlich den Launcher. Damit der Generator die zu paketierenden Dateien erfassen kann, muss die Anwendung vorher einmal gebaut worden sein.

Wenn Sie die Projekte direkt bauen möchten, öffnen Sie Visual Studio Developer PowerShell im Verzeichnis der Projektmappe.

```powershell
msbuild .\SampleApp.Setup.Bundle\SampleApp.Setup.Bundle.vcxproj /restore /p:Configuration=Release /p:Platform=Win32
```

- Das MSI erscheint unter `SampleApp.Setup\bin\x86\Release\SampleApp.Setup.msi`.
- Die EXE erscheint unter `SampleApp.Setup.Bundle\bin\Win32\Release\SampleApp.Setup.Bundle.exe`.

Der Ressourcencompiler liest das MSI aus dem Setup-Ausgabeordner und bettet es direkt in die Setup-EXE ein.

### Kommandozeilenoptionen

| Option | Bedeutung und Standardwert |
| --- | --- |
| `--releasedir <directory>` | Ausgabeverzeichnis der Anwendung, das der Generator durchsucht. Standardmäßig verwendet er das aktuelle Arbeitsverzeichnis. Für die Metadatenerkennung muss dort mindestens eine EXE liegen. |
| `--outputdir <directory>` | Zielordner für das WiX-Projekt und seine Quellen. Standard ist der Elternordner des Arbeitsverzeichnisses beim Start. |
| `--startupproj <project>` | Pfad oder Dateiname des von WiX referenzierten Anwendungsprojekts. Ein bloßer Dateiname kann auf ein gleichnamiges Nachbarverzeichnis verweisen. Ohne Angabe versucht der Generator den Namen zu ermitteln. |
| `--wixproj <filename.wixproj>` | Dateiname des Setup-Projekts. Standard ist `<startup-project>.Setup.wixproj`. Sein Basisname ist zugleich der MSI-Dateiname ohne Endung. |
| `--wxsfile <filename.wxs>` | Dateiname der WiX-Quelle. Standard ist `<startup-project>.wxs`. |
| `--bundleproject <name-or-path>`, `--bundleproj <name-or-path>` | Name oder Pfad des C++-Bundle-Projekts. Standardmäßig wird `.Bundle` an Setup-Ordner und WiX-Projektbasisname angehängt. Ein bloßer Name bestimmt Nachbarordner und Projektdatei. Relative Pfade mit Ordneranteil beziehen sich auf das Arbeitsverzeichnis. |
| `--solution <path.sln>` | Vorhandene Visual-Studio-Solution. Automatisch wird im Anwendungsprojektordner und bei keinem Treffer im Elternordner gesucht. Geben Sie bei mehreren Treffern den Pfad zur gewünschten Projektmappe ausdrücklich an. Ohne Treffer werden die Projekte trotzdem erzeugt. |
| `--applicationname <name>` | Name der installierten Anwendung für Ordner und Verknüpfungskennungen. Standard ist der ermittelte Anwendungsname. |
| `--productname <name>` | Anzeigename des Produkts für MSI und Bundle-Sprachauswahl. Standard ist der Anwendungsname. |
| `--companyname <name>` | Hersteller für Herausgeberordner und Registrierungseinträge. Standard ist der Hersteller aus den EXE-Metadaten, sofern vorhanden. |
| `--version <version>` | MSI-Produktversion. Standard ist die Version aus den EXE-Metadaten, sofern vorhanden. |
| `--guid <upgrade-code>` | UpgradeCode für eine neue WXS. Verwenden Sie dieselbe GUID für aufeinanderfolgende Releases. Ohne Angabe wird bei der Erzeugung der Paketquelle eine neue GUID erstellt. |
| `--licensefile <path>`, `--licencefile <path>` | Standardlizenz als RTF. Standard ist `license.rtf`. Relative Pfade beziehen sich auf den Release-Ordner. |
| `--localizedlicense <culture> <path>` | RTF für eine Installer-Kultur. Wiederholen Sie die Option für jede Übersetzung. Relative Pfade beziehen sich auf das Arbeitsverzeichnis. |
| `--skippdb yes\|no` | Neue PDB-Einträge auslassen. Standard ist `yes`. |
| `--help`, `-?`, `/?` | Zeigt Verwendung und Lizenz an. |
| `--license`, `--licence` | Zeigt Lizenz und Verwendung an. Das gilt auch beim Start ohne Argumente. |
| `--versioning yes\|no` | Wird erkannt und hat derzeit keine Auswirkung auf die erzeugten Dateien. Die MSI-Version legen Sie mit `--version`. |

Der Generator liest Produktname, Hersteller und Version aus einer Release-EXE. Ausdrücklich übergebene Metadaten haben Vorrang. Er legt fehlende Projekt- und Quelldateien an, aktualisiert anschließend die WXS-Version und ergänzt Dateieinträge. Prüfen Sie die WXS-Datei, wenn Sie Dateien aus dem Ausgabeverzeichnis der Anwendung entfernen. Vorhandene Dateieinträge bleiben auch dann erhalten, wenn ihre Quelldatei nicht mehr im Release-Ordner liegt.

### Erzeugte Dateien und Lokalisierungsbuild

| Datei oder Ordner | Zweck |
| --- | --- |
| `<name>.wixproj` und `<source>.wxs` | WiX-Projekt und Paketquelle. Die WXS verwendet den Verzeichnisauswahldialog. Ein Kommentar in der WXS-Datei erläutert, wie Sie zur Funktionsauswahl wechseln. |
| `Localization\Product.*.wxl` | Kulturspezifische Texte und Verweise auf Lizenz-RTFs. |
| `Licenses\` | Kopien der Standardlizenz und aller angegebenen Übersetzungen. |
| `Build\` | Build-Helfer für Sprachdatenbanken, Typografie, Schreibrichtung sowie Erzeugung und Prüfung der Transformationen. |
| `InstallMsiLocalized.ps1` | Wählt unter den verfügbaren Installationssprachen die beste Entsprechung zur Windows-Anzeigesprache und startet das MSI. Der Build legt das Skript neben das MSI. |
| `TestMsiLanguages.cmd` | Öffnet das MSI zur manuellen Prüfung in jeder unterstützten Kultur. Standardmäßig verwendet das Skript das MSI aus dem Release-Ausgabeverzeichnis des Setup-Projekts. Ein MSI-Pfad kann ausdrücklich übergeben werden. |
| `<name>.Bundle.vcxproj` und native Quellen | Eigenständiger Setup-Launcher mit C++-Quellen, Übersetzungen der Sprachauswahl und Dialogressourcen. |

WiX paketiert die echten Anwendungsdateien einmal im englischen Basis-MSI. Aus derselben Paketquelle baut es kleine Sprachdatenbanken mit Platzhaltern für die Anwendungsdateien. Ihr Vergleich erzeugt die Sprachtransformationen. Vor dem Einbetten prüft der Build jede Transformation an einer Kopie des vollständigen Basis-MSI. Bei einem unveränderten Build lassen sich die Sprachdatenbanken wiederverwenden.

Die vollständige ICE-Validierung von Windows Installer ist optional. Führen Sie sie im WiX-Projekt mit `/t:Rebuild /p:SuppressValidation=false`. Das Anwenden und Prüfen jeder Transformation gehört weiterhin zum normalen Build.

### Eine veröffentlichte Version installieren

- **Setup-EXE:** Starten Sie `*_Setup_v<version>.exe` und wählen Sie die Installationssprache. Die Vorauswahl richtet sich nach der Windows-Anzeigesprache. Der Launcher extrahiert das MSI in einen eindeutigen Ordner unter `%LOCALAPPDATA%`, startet Windows Installer und versucht beim Beenden, Datei und Ordner zu löschen. Windows Installer verwaltet seinen eigenen Cache und die Deinstallationsregistrierung.
- **MSI mit automatischer Sprachwahl:** Legen Sie `InstallMsiLocalized_v<version>.ps1` oder `InstallMsiLocalized_v<version>.cmd` neben das MSI derselben Version. Ein ausdrücklich angegebener MSI-Pfad hat Vorrang.
- **MSI in einer bestimmten Sprache:** Öffnen Sie das MSI für die englische Oberfläche oder übergeben Sie Windows Installer eine eingebettete Transformation. Für Deutsch lautet der Selektor beispielsweise `1031`:

```powershell
msiexec.exe /i ".\CreateMsiFromFolder_v1.2.3.msi" "TRANSFORMS=:1031.mst"
```

Der führende Doppelpunkt weist Windows Installer an, die Transformation aus dem MSI zu laden. Die Tabelle enthält die Selektoren. US-Englisch verwendet direkt das Basis-MSI.

### Unterstützte Installationskulturen

Die Liste gilt für die Installer-Oberfläche. Übersetzungen der Anwendung werden von der Anwendung selbst bereitgestellt. Jede Kultur kann eine eigene RTF-Lizenz erhalten. In neu erzeugten Projekten verwenden Kulturen ohne eigene Übersetzung die englische RTF. Für einzelne fehlende Installer-Texte kann WiX auf eine andere Kultur derselben Fallback-Gruppe zurückgreifen.

| Installationssprache | Kulturcode | Selektor der eingebetteten MST |
| --- | --- | --- |
| Afrikaans | `af-ZA` | `1078` |
| Albanisch | `sq-AL` | `1052` |
| Amharisch | `am-ET` | `1118` |
| Arabisch | `ar-SA` | `1025` |
| Armenisch | `hy-AM` | `1067` |
| Assamesisch | `as-IN` | `1101` |
| Aserbaidschanisch (lateinisch) | `az-Latn-AZ` | `1068` |
| Belarussisch | `be-BY` | `1059` |
| Bengalisch | `bn-BD` | `2117` |
| Bosnisch (lateinisch) | `bs-Latn-BA` | `5146` |
| Bulgarisch | `bg-BG` | `1026` |
| Birmanisch | `my-MM` | `1109` |
| Katalanisch | `ca-ES` | `1027` |
| Zentralkurdisch | `ku-Arab-IQ` | `1170` |
| Chinesisch (vereinfacht) | `zh-CN` | `2052` |
| Chinesisch (traditionell) | `zh-TW` | `1028` |
| Kroatisch | `hr-HR` | `1050` |
| Tschechisch | `cs-CZ` | `1029` |
| Dänisch | `da-DK` | `1030` |
| Dari | `fa-AF` | `1164` |
| Niederländisch | `nl-NL` | `1043` |
| Dzongkha | `dz-BT` | `3153` |
| Englisch (USA) | `en-US` | Basis-MSI |
| Esperanto | `eo` | `eo` |
| Estnisch | `et-EE` | `1061` |
| Filipino | `fil-PH` | `1124` |
| Finnisch | `fi-FI` | `1035` |
| Französisch | `fr-FR` | `1036` |
| Georgisch | `ka-GE` | `1079` |
| Deutsch | `de-DE` | `1031` |
| Griechisch | `el-GR` | `1032` |
| Hausa (lateinisch) | `ha-Latn-NG` | `1128` |
| Hebräisch | `he-IL` | `1037` |
| Hindi | `hi-IN` | `1081` |
| Ungarisch | `hu-HU` | `1038` |
| Isländisch | `is-IS` | `1039` |
| Igbo | `ig-NG` | `1136` |
| Indonesisch | `id-ID` | `1057` |
| Irisch | `ga-IE` | `2108` |
| Italienisch | `it-IT` | `1040` |
| Japanisch | `ja-JP` | `1041` |
| Kannada | `kn-IN` | `1099` |
| Kasachisch | `kk-KZ` | `1087` |
| Khmer | `km-KH` | `1107` |
| Kinyarwanda | `rw-RW` | `1159` |
| Koreanisch | `ko-KR` | `1042` |
| Kirgisisch | `ky-KG` | `1088` |
| Laotisch | `lo-LA` | `1108` |
| Latein | `la` | `118` |
| Lettisch | `lv-LV` | `1062` |
| Lingala | `ln-CD` | `ln-CD` |
| Litauisch | `lt-LT` | `1063` |
| Mazedonisch | `mk-MK` | `1071` |
| Malaiisch | `ms-MY` | `1086` |
| Malayalam | `ml-IN` | `1100` |
| Maltesisch | `mt-MT` | `1082` |
| Māori | `mi-NZ` | `1153` |
| Marathi | `mr-IN` | `1102` |
| Mongolisch | `mn-MN` | `1104` |
| Nepalesisch | `ne-NP` | `1121` |
| Norwegisch (Bokmål) | `nb-NO` | `1044` |
| Odia | `or-IN` | `1096` |
| Paschtu | `ps-AF` | `1123` |
| Persisch | `fa-IR` | `1065` |
| Polnisch | `pl-PL` | `1045` |
| Portugiesisch (Brasilien) | `pt-BR` | `1046` |
| Portugiesisch (Portugal) | `pt-PT` | `2070` |
| Punjabi (Gurmukhi, Indien) | `pa-IN` | `1094` |
| Punjabi (Shahmukhi, Pakistan) | `pa-Arab-PK` | `2118` |
| Quechua | `quz-PE` | `3179` |
| Rumänisch | `ro-RO` | `1048` |
| Russisch | `ru-RU` | `1049` |
| Sanskrit | `sa-IN` | `1103` |
| Serbisch (lateinisch) | `sr-Latn-RS` | `9242` |
| Sindhi (arabisch) | `sd-Arab` | `31833` |
| Slowakisch | `sk-SK` | `1051` |
| Slowenisch | `sl-SI` | `1060` |
| Somali | `so-SO` | `1143` |
| Spanisch (internationale Sortierung) | `es-ES` | `3082` |
| Suaheli | `sw-KE` | `1089` |
| Schwedisch | `sv-SE` | `1053` |
| Tadschikisch (kyrillisch) | `tg-Cyrl-TJ` | `1064` |
| Tamil | `ta-IN` | `1097` |
| Thailändisch | `th-TH` | `1054` |
| Tibetisch | `bo-CN` | `1105` |
| Tigrinya | `ti-ET` | `1139` |
| Türkisch | `tr-TR` | `1055` |
| Turkmenisch | `tk-TM` | `1090` |
| Ukrainisch | `uk-UA` | `1058` |
| Urdu | `ur-PK` | `1056` |
| Uigurisch | `ug-CN` | `1152` |
| Usbekisch (lateinisch) | `uz-Latn-UZ` | `1091` |
| Vietnamesisch | `vi-VN` | `1066` |
| Wolof | `wo-SN` | `1160` |
| Yoruba | `yo-NG` | `1130` |

### CreateMsiFromFolder selbst bauen

Öffnen Sie `CreateMsiFromFolder.sln` in Visual Studio. Die Projektmappe enthält den .NET-Framework-Generator, sein eigenes WiX-Setup, das Projekt für die Sprachauswahl und das native unkomprimierte Bundle. Wählen Sie für den Installer-Build **Release**. Der GitHub-Actions-Workflow baut das MSI, signiert es bei verfügbaren Signierdaten auf `main`, bettet es in das native Bundle ein und signiert dieses separat. Installer und Launcher werden als versionierte Release-Dateien veröffentlicht.

### Lizenz

CreateMsiFromFolder steht unter der MIT-Lizenz. Die an den Generator übergebenen RTF-Dateien beschreiben die Lizenz der paketierten Anwendung.

## Español

CreateMsiFromFolder genera un proyecto de instalación de WiX y un iniciador nativo para Windows a partir de la compilación de una aplicación. Examina la carpeta de salida y escribe los archivos fuente del instalador. Al compilar los proyectos generados se obtiene un MSI localizado y, opcionalmente, un EXE de instalación independiente.

El MSI admite **95 configuraciones regionales del instalador**. Contiene un paquete base en inglés y 94 transformaciones de Windows Installer (MST) integradas. El EXE incorpora el MSI completo sin volver a comprimirlo. Muestra un selector de idioma y abre después la interfaz estándar de Windows Installer.

### Requisitos

- **Instalar una aplicación:** Windows con Windows Installer. Los paquetes publicados se pueden abrir directamente, mediante el EXE de instalación o con uno de los iniciadores de idioma incluidos.
- **Ejecutar el generador:** Windows con .NET Framework 4.8 y una carpeta de salida de la aplicación ya compilada que contenga un EXE.
- **Compilar los proyectos generados:** Visual Studio o Visual Studio Build Tools con MSBuild, las herramientas .NET que requiera la aplicación y la restauración de paquetes del proyecto WiX 4.0.5. El proyecto utiliza la extensión de interfaz de WiX.
- **Compilar el EXE de instalación:** Instale la carga de trabajo **Desarrollo para el escritorio con C++** de Visual Studio, incluidas las herramientas MSVC para Win32 y un SDK de Windows. La compilación del MSI utiliza Windows PowerShell para la localización.

### Generar los proyectos de instalación

1. Compile la aplicación con la configuración **Release**. Incluya todos los archivos y subdirectorios que deban distribuirse en el MSI. El generador recorre la carpeta de forma recursiva.
2. Proporcione una licencia RTF. De forma predeterminada, el generador busca `license.rtf` en la carpeta de salida. Use `--licensefile` para indicar otro archivo o `--localizedlicense en-US <path>` para indicar explícitamente una licencia en inglés.
3. Ejecute el generador indicando la ruta del proyecto de la aplicación y el directorio exacto de salida de la compilación Release. Esto es importante si hay subdirectorios del entorno de destino o de ejecución.

El siguiente ejemplo de PowerShell usa una aplicación, una solución y una licencia alemana existentes. Omita el argumento de la licencia alemana si solo dispone de un RTF en inglés.

```powershell
& 'C:\Tools\CreateMsiFromFolder.exe' `
    --releasedir 'C:\Work\SampleApp\SampleApp\bin\Release' `
    --outputdir 'C:\Work\SampleApp\SampleApp.Setup' `
    --startupproj 'C:\Work\SampleApp\SampleApp\SampleApp.csproj' `
    --solution 'C:\Work\SampleApp\SampleApp.sln' `
    --wixproj 'SampleApp.Setup.wixproj' `
    --wxsfile 'Product.wxs' `
    --applicationname 'Sample App' `
    --productname 'Sample App Professional' `
    --companyname 'Example Company' `
    --version '1.2.3' `
    --localizedlicense de-DE 'C:\Work\SampleApp\Licenses\German.rtf'
```

Abra la solución en Visual Studio, seleccione **Release** y ejecute la compilación. Los proyectos de instalación recién agregados se incluyen en las compilaciones de Release. El proyecto WiX usa x86 y el bundle usa Win32. Las referencias permiten a MSBuild compilar en orden la aplicación, el MSI y el iniciador. Es necesario compilar la aplicación una primera vez para que el generador pueda localizar los archivos que debe incluir.

Para compilar los proyectos directamente, abra PowerShell para desarrolladores de Visual Studio en la carpeta de la solución:

```powershell
msbuild .\SampleApp.Setup.Bundle\SampleApp.Setup.Bundle.vcxproj /restore /p:Configuration=Release /p:Platform=Win32
```

- El MSI se publica en `SampleApp.Setup\bin\x86\Release\SampleApp.Setup.msi`.
- El EXE se escribe en `SampleApp.Setup.Bundle\bin\Win32\Release\SampleApp.Setup.Bundle.exe`.

El compilador de recursos lee el MSI de la carpeta de salida del proyecto de instalación y lo integra directamente en el EXE.

Con estos pasos ya puedes crear tu primer MSI. Las secciones siguientes ofrecen más detalles.

### Opciones de línea de comandos

| Opción | Significado y valor predeterminado |
| --- | --- |
| `--releasedir <directory>` | Directorio de salida de compilación de la aplicación que examina el generador. Por defecto es el directorio de trabajo actual. Debe contener al menos un EXE para obtener metadatos. |
| `--outputdir <directory>` | Destino del proyecto WiX y de sus fuentes. Por defecto es el directorio superior al directorio de trabajo al iniciar el programa. |
| `--startupproj <project>` | Proyecto de aplicación referenciado por WiX. Admite una ruta o un nombre de archivo. Un nombre sin ruta puede referirse a un directorio vecino del mismo nombre. Si se omite, el generador intenta deducirlo. |
| `--wixproj <filename.wixproj>` | Nombre del proyecto de instalación. El valor predeterminado es `<startup-project>.Setup.wixproj`. Su nombre base también se usa para el MSI. |
| `--wxsfile <filename.wxs>` | Nombre del archivo fuente de WiX. El valor predeterminado es `<startup-project>.wxs`. |
| `--bundleproject <name-or-path>`, `--bundleproj <name-or-path>` | Nombre o ruta del proyecto de bundle de C++. Por defecto se añade `.Bundle` al directorio de instalación y al nombre base de WiX. Un nombre sin ruta selecciona un directorio vecino y un nombre de proyecto. Una ruta relativa con directorio se resuelve desde el directorio de trabajo. |
| `--solution <path.sln>` | Solución existente de Visual Studio. Si se omite, se busca en el directorio del proyecto de aplicación y, si allí no hay ninguna, en su directorio superior. Si hay varias, indique la solución expresamente. Los proyectos se generan aunque no se encuentre ninguna. |
| `--applicationname <name>` | Nombre de la aplicación instalada, utilizado para su carpeta y los identificadores de accesos directos. Por defecto se usa el nombre detectado. |
| `--productname <name>` | Nombre visible del producto en el MSI y en el selector de idioma. Por defecto se usa el nombre de la aplicación. |
| `--companyname <name>` | Nombre del fabricante para la carpeta del editor y las entradas del Registro. Se usa el fabricante de los metadatos del EXE si está disponible. |
| `--version <version>` | Versión del producto MSI. Por defecto se usa la versión de los metadatos del EXE, si está disponible. |
| `--guid <upgrade-code>` | UpgradeCode del MSI para un nuevo WXS. Conserve el mismo GUID entre versiones. Si se omite, se genera uno nuevo al crear el código fuente del paquete. |
| `--licensefile <path>`, `--licencefile <path>` | Licencia RTF predeterminada. Se usa `license.rtf` por defecto. Las rutas relativas se resuelven desde la carpeta de salida. |
| `--localizedlicense <culture> <path>` | RTF para una configuración regional. Repita la opción para cada traducción. Las rutas relativas se resuelven desde el directorio de trabajo. |
| `--skippdb yes\|no` | Omite entradas nuevas de PDB durante el examen de la salida. El valor predeterminado es `yes`. |
| `--help`, `-?`, `/?` | Muestra el uso y la licencia. |
| `--license`, `--licence` | Muestra la licencia y el uso. También se aplica al ejecutar el programa sin argumentos. |
| `--versioning yes\|no` | El analizador reconoce esta opción, que actualmente no afecta a los archivos generados. Use `--version` para elegir la versión del MSI. |

El generador lee el nombre del producto, el fabricante y la versión de un EXE de Release. Los valores indicados explícitamente tienen prioridad. Crea los archivos de proyecto y de código fuente que falten, actualiza la versión del WXS y añade entradas para los archivos de la aplicación. Revise el archivo WXS si elimina archivos del directorio de salida de la aplicación. Las entradas existentes se conservan aunque el archivo de origen ya no esté presente.

### Archivos generados y compilación de la localización

| Archivo o carpeta | Finalidad |
| --- | --- |
| `<name>.wixproj` y `<source>.wxs` | Proyecto WiX y fuentes del paquete. El WXS usa el selector de directorio por defecto. Un comentario indica cómo cambiar al árbol de selección de características de WiX. |
| `Localization\Product.*.wxl` | Textos por configuración regional y referencias a las licencias RTF. |
| `Licenses\` | Copias de la licencia predeterminada y de las traducciones indicadas expresamente. |
| `Build\` | Herramientas para bases de datos de idiomas, tipografía, dirección del texto y generación y validación de transformaciones. |
| `InstallMsiLocalized.ps1` | Abra el MSI en el idioma disponible que mejor coincide con la interfaz de Windows. La compilación lo sitúa junto al MSI. |
| `TestMsiLanguages.cmd` | Abra el MSI en cada idioma para comprobarlo manualmente. Use por defecto el MSI de Release y permite indicar una ruta explícita. |
| `<name>.Bundle.vcxproj` y fuentes nativas | Iniciador de instalación independiente con código fuente C++, traducciones del selector de idioma y recursos de diálogo propios. |

WiX empaqueta los archivos reales de la aplicación una sola vez en el MSI base en inglés. A partir del mismo código fuente, genera pequeñas bases de datos por configuración regional con archivos de marcador de posición. Las transformaciones se obtienen comparando estas bases. Antes de integrar cada transformación, la compilación la prueba sobre una copia del MSI base completo. Si las entradas no cambian, se pueden reutilizar las bases de datos de idiomas.

La validación ICE completa de Windows Installer es opcional. Para ejecutarla, use `/t:Rebuild /p:SuppressValidation=false` en el proyecto WiX. La aplicación y la comprobación de cada transformación siguen formando parte de la compilación normal.

### Instalar una versión publicada

- **EXE de instalación:** Ejecute `*_Setup_v<version>.exe` y seleccione el idioma. El selector propone la mejor coincidencia con el idioma de la interfaz de Windows. El iniciador extrae el MSI a una carpeta única bajo `%LOCALAPPDATA%`, ejecuta Windows Installer e intenta eliminar el archivo y la carpeta al salir. Windows Installer administra su propia caché y el registro de desinstalación.
- **MSI con selección automática de idioma:** Coloque `InstallMsiLocalized_v<version>.ps1` o `InstallMsiLocalized_v<version>.cmd` junto al MSI de la misma versión. Una ruta MSI indicada explícitamente tiene prioridad.
- **MSI en un idioma específico:** Abra el MSI para usar la interfaz base en inglés o indique una transformación integrada a Windows Installer. Por ejemplo, el selector de alemán es `1031`:

```powershell
msiexec.exe /i ".\CreateMsiFromFolder_v1.2.3.msi" "TRANSFORMS=:1031.mst"
```

Los dos puntos iniciales indican a Windows Installer que lea la transformación del propio MSI. Los selectores figuran en la tabla. El inglés de Estados Unidos usa directamente el MSI base.

### Configuraciones regionales admitidas

La lista corresponde a la interfaz del instalador. Las traducciones de la aplicación proceden de la propia aplicación. Cada configuración regional puede tener su propia licencia RTF. En los proyectos recién generados, las que carecen de traducción usan el RTF en inglés. WiX puede recurrir a otra configuración regional del grupo para textos específicos del instalador que falten.

| Idioma del instalador | Etiqueta regional | Selector de MST integrado |
| --- | --- | --- |
| Afrikáans | `af-ZA` | `1078` |
| Albanés | `sq-AL` | `1052` |
| Amárico | `am-ET` | `1118` |
| Árabe | `ar-SA` | `1025` |
| Armenio | `hy-AM` | `1067` |
| Asamés | `as-IN` | `1101` |
| Azerbaiyano (latino) | `az-Latn-AZ` | `1068` |
| Bielorruso | `be-BY` | `1059` |
| Bengalí | `bn-BD` | `2117` |
| Bosnio (latino) | `bs-Latn-BA` | `5146` |
| Búlgaro | `bg-BG` | `1026` |
| Birmano | `my-MM` | `1109` |
| Catalán | `ca-ES` | `1027` |
| Kurdo central | `ku-Arab-IQ` | `1170` |
| Chino (simplificado) | `zh-CN` | `2052` |
| Chino (tradicional) | `zh-TW` | `1028` |
| Croata | `hr-HR` | `1050` |
| Checo | `cs-CZ` | `1029` |
| Danés | `da-DK` | `1030` |
| Darí | `fa-AF` | `1164` |
| Neerlandés | `nl-NL` | `1043` |
| Dzongkha | `dz-BT` | `3153` |
| Inglés (Estados Unidos) | `en-US` | MSI base |
| Esperanto | `eo` | `eo` |
| Estonio | `et-EE` | `1061` |
| Filipino | `fil-PH` | `1124` |
| Finés | `fi-FI` | `1035` |
| Francés | `fr-FR` | `1036` |
| Georgiano | `ka-GE` | `1079` |
| Alemán | `de-DE` | `1031` |
| Griego | `el-GR` | `1032` |
| Hausa (latino) | `ha-Latn-NG` | `1128` |
| Hebreo | `he-IL` | `1037` |
| Hindi | `hi-IN` | `1081` |
| Húngaro | `hu-HU` | `1038` |
| Islandés | `is-IS` | `1039` |
| Igbo | `ig-NG` | `1136` |
| Indonesio | `id-ID` | `1057` |
| Irlandés | `ga-IE` | `2108` |
| Italiano | `it-IT` | `1040` |
| Japonés | `ja-JP` | `1041` |
| Canarés | `kn-IN` | `1099` |
| Kazajo | `kk-KZ` | `1087` |
| Jemer | `km-KH` | `1107` |
| Kinyarwanda | `rw-RW` | `1159` |
| Coreano | `ko-KR` | `1042` |
| Kirguís | `ky-KG` | `1088` |
| Lao | `lo-LA` | `1108` |
| Latín | `la` | `118` |
| Letón | `lv-LV` | `1062` |
| Lingala | `ln-CD` | `ln-CD` |
| Lituano | `lt-LT` | `1063` |
| Macedonio | `mk-MK` | `1071` |
| Malayo | `ms-MY` | `1086` |
| Malayalam | `ml-IN` | `1100` |
| Maltés | `mt-MT` | `1082` |
| Maorí | `mi-NZ` | `1153` |
| Maratí | `mr-IN` | `1102` |
| Mongol | `mn-MN` | `1104` |
| Nepalí | `ne-NP` | `1121` |
| Noruego (bokmål) | `nb-NO` | `1044` |
| Odia | `or-IN` | `1096` |
| Pastún | `ps-AF` | `1123` |
| Persa | `fa-IR` | `1065` |
| Polaco | `pl-PL` | `1045` |
| Portugués (Brasil) | `pt-BR` | `1046` |
| Portugués (Portugal) | `pt-PT` | `2070` |
| Punyabí (gurmukhi, India) | `pa-IN` | `1094` |
| Punyabí (shahmukhi, Pakistán) | `pa-Arab-PK` | `2118` |
| Quechua | `quz-PE` | `3179` |
| Rumano | `ro-RO` | `1048` |
| Ruso | `ru-RU` | `1049` |
| Sánscrito | `sa-IN` | `1103` |
| Serbio (latino) | `sr-Latn-RS` | `9242` |
| Sindhi (árabe) | `sd-Arab` | `31833` |
| Eslovaco | `sk-SK` | `1051` |
| Esloveno | `sl-SI` | `1060` |
| Somalí | `so-SO` | `1143` |
| Español (orden internacional) | `es-ES` | `3082` |
| Suajili | `sw-KE` | `1089` |
| Sueco | `sv-SE` | `1053` |
| Tayiko (cirílico) | `tg-Cyrl-TJ` | `1064` |
| Tamil | `ta-IN` | `1097` |
| Tailandés | `th-TH` | `1054` |
| Tibetano | `bo-CN` | `1105` |
| Tigriña | `ti-ET` | `1139` |
| Turco | `tr-TR` | `1055` |
| Turcomano | `tk-TM` | `1090` |
| Ucraniano | `uk-UA` | `1058` |
| Urdu | `ur-PK` | `1056` |
| Uigur | `ug-CN` | `1152` |
| Uzbeko (latino) | `uz-Latn-UZ` | `1091` |
| Vietnamita | `vi-VN` | `1066` |
| Wólof | `wo-SN` | `1160` |
| Yoruba | `yo-NG` | `1130` |

### Compilar CreateMsiFromFolder

Abra `CreateMsiFromFolder.sln` en Visual Studio. La solución contiene el generador para .NET Framework, su instalador WiX, el proyecto del selector de idioma y el bundle nativo sin compresión adicional. Compile en **Release**. El flujo de GitHub Actions construye el MSI, lo firma cuando hay credenciales de firma disponibles en `main`, lo integra en el bundle nativo y firma este por separado. Publica el instalador y los iniciadores con sus números de versión.

### Licencia

CreateMsiFromFolder se distribuye bajo la licencia MIT. Los archivos RTF proporcionados al generador describen la licencia de la aplicación empaquetada.

## Français

CreateMsiFromFolder génère un projet d’installation WiX et un lanceur Windows natif à partir des fichiers compilés d’une application. Il parcourt le dossier de sortie de la compilation Release et génère les fichiers sources de l’installateur. La compilation des projets générés produit un MSI localisé et, si nécessaire, un EXE d’installation autonome.

Le MSI prend en charge **95 paramètres régionaux de l’installateur**. Il contient un package de base en anglais et 94 transformations Windows Installer (MST) intégrées. L’EXE incorpore le MSI complet sans le recompresser. Il affiche un sélecteur de langue, puis ouvre l’interface standard de Windows Installer.

### Prérequis

- **Installer une application :** Windows avec Windows Installer. Les packages publiés peuvent être ouverts directement, avec l’EXE d’installation ou avec un lanceur de langue fourni.
- **Exécuter le générateur :** Windows avec .NET Framework 4.8 et un dossier de sortie contenant au moins un EXE de l’application déjà compilée.
- **Compiler les projets générés :** Visual Studio ou Visual Studio Build Tools avec MSBuild, les outils .NET nécessaires à l’application et la restauration des packages du projet WiX 4.0.5. Le projet utilise l’extension d’interface de WiX.
- **Compiler l’EXE d’installation :** Installez la charge de travail Visual Studio **Développement Desktop en C++** avec les outils MSVC pour Win32 et un SDK Windows. La compilation du MSI utilise Windows PowerShell pour la localisation.

### Générer les projets d’installation

1. Compilez l’application en configuration **Release**. Incluez tous les fichiers et sous-dossiers à distribuer dans le MSI. Le générateur parcourt le dossier de sortie de façon récursive.
2. Fournissez une licence RTF. Par défaut, le générateur recherche `license.rtf` dans le dossier Release. Utilisez `--licensefile` pour choisir un autre fichier ou `--localizedlicense en-US <path>` pour préciser une licence anglaise.
3. Exécutez le générateur en indiquant le chemin du projet d’application ainsi que le dossier exact de sortie de la compilation Release, en particulier si cette dernière contient des sous-dossiers propres au framework cible ou à l’environnement d’exécution.

L’exemple PowerShell utilise une application, une solution et une licence allemande existantes. Omettez l’argument de licence allemande si vous disposez uniquement d’un RTF anglais.

```powershell
& 'C:\Tools\CreateMsiFromFolder.exe' `
    --releasedir 'C:\Work\SampleApp\SampleApp\bin\Release' `
    --outputdir 'C:\Work\SampleApp\SampleApp.Setup' `
    --startupproj 'C:\Work\SampleApp\SampleApp\SampleApp.csproj' `
    --solution 'C:\Work\SampleApp\SampleApp.sln' `
    --wixproj 'SampleApp.Setup.wixproj' `
    --wxsfile 'Product.wxs' `
    --applicationname 'Sample App' `
    --productname 'Sample App Professional' `
    --companyname 'Example Company' `
    --version '1.2.3' `
    --localizedlicense de-DE 'C:\Work\SampleApp\Licenses\German.rtf'
```

Ouvrez la solution dans Visual Studio, sélectionnez **Release** et lancez la compilation. Les projets d’installation nouvellement ajoutés sont inclus dans la compilation Release de la solution. Le projet WiX utilise x86 et le bundle Win32. Grâce aux références, MSBuild compile d’abord l’application, puis le MSI et enfin le lanceur. Une première compilation de l’application reste nécessaire pour que le générateur puisse inventorier les fichiers à empaqueter.

Pour compiler les projets directement, ouvrez le PowerShell développeur de Visual Studio dans le dossier de la solution :

```powershell
msbuild .\SampleApp.Setup.Bundle\SampleApp.Setup.Bundle.vcxproj /restore /p:Configuration=Release /p:Platform=Win32
```

- Le MSI est généré dans `SampleApp.Setup\bin\x86\Release\SampleApp.Setup.msi`.
- L’EXE d’installation est généré dans `SampleApp.Setup.Bundle\bin\Win32\Release\SampleApp.Setup.Bundle.exe`.

Le compilateur de ressources lit le MSI dans le dossier de sortie du projet d’installation et l’intègre directement à l’EXE.

Vous pouvez maintenant créer votre premier MSI. Les sections suivantes donnent davantage de détails.

### Options de ligne de commande

| Option | Signification et valeur par défaut |
| --- | --- |
| `--releasedir <directory>` | Dossier de sortie de la compilation que le générateur doit parcourir. Par défaut, le répertoire de travail courant est utilisé. Il doit contenir au moins un EXE pour lire les métadonnées. |
| `--outputdir <directory>` | Destination du projet WiX et de ses sources. Par défaut, le parent du répertoire de travail au démarrage est utilisé. |
| `--startupproj <project>` | Projet d’application référencé par WiX. Indiquez un chemin ou un nom de fichier. Un nom seul peut désigner un projet dans un dossier voisin du même nom. Si l’option est omise, le générateur tente de déduire le nom. |
| `--wixproj <filename.wixproj>` | Nom de fichier du projet d’installation. La valeur par défaut est `<startup-project>.Setup.wixproj`. Son nom de base sert aussi pour le MSI. |
| `--wxsfile <filename.wxs>` | Nom du fichier source WiX. Par défaut, `<startup-project>.wxs` est utilisé. |
| `--bundleproject <name-or-path>`, `--bundleproj <name-or-path>` | Nom ou chemin du projet de bundle C++. Par défaut, `.Bundle` est ajouté au dossier d’installation et au nom de base du projet WiX. Un nom seul désigne un dossier voisin et un fichier de projet. Un chemin relatif contenant un dossier part du répertoire de travail. |
| `--solution <path.sln>` | Solution Visual Studio existante. Sans indication, le générateur cherche dans le dossier du projet d’application puis dans son parent si le premier ne contient aucune solution. En cas de résultats multiples, indiquez la solution explicitement. Les projets sont générés même si aucune solution n’est trouvée. |
| `--applicationname <name>` | Nom de l’application installée pour son dossier et les identifiants de raccourcis. Le nom détecté est utilisé par défaut. |
| `--productname <name>` | Nom d’affichage du produit dans le MSI et le sélecteur de langue. Le nom de l’application est utilisé par défaut. |
| `--companyname <name>` | Nom de l’éditeur pour son dossier et les entrées du Registre. Par défaut, le nom lu dans les métadonnées de l’EXE est utilisé s’il est disponible. |
| `--version <version>` | Version du produit MSI. Par défaut, la version lue dans les métadonnées de l’EXE est utilisée si elle est disponible. |
| `--guid <upgrade-code>` | UpgradeCode MSI d’un nouveau WXS. Conservez le même GUID pour les versions successives. Si aucun GUID n’est fourni, le générateur en crée un lors de la création des sources. |
| `--licensefile <path>`, `--licencefile <path>` | Licence RTF par défaut. Le fichier `license.rtf` est utilisé par défaut. Les chemins relatifs sont résolus depuis le dossier de sortie. |
| `--localizedlicense <culture> <path>` | RTF pour un paramètre régional. Répétez l’option pour chaque traduction. Les chemins relatifs sont résolus depuis le répertoire de travail. |
| `--skippdb yes\|no` | Ignore les nouvelles entrées PDB lors du parcours de la sortie. La valeur par défaut est `yes`. |
| `--help`, `-?`, `/?` | Affiche l’aide et la licence. |
| `--license`, `--licence` | Affiche la licence et l’aide. Ce comportement s’applique aussi sans argument. |
| `--versioning yes\|no` | L’option est reconnue et n’a actuellement aucun effet sur les fichiers générés. Utilisez `--version` pour définir la version du MSI. |

Le générateur lit le nom du produit, l’éditeur et la version dans un EXE de Release. Les valeurs explicites priment. Il crée les fichiers de projet et les sources manquants, met à jour la version dans le WXS et ajoute les entrées des fichiers de l’application. Vérifiez le WXS si vous supprimez des fichiers du dossier de sortie de la compilation. Les entrées existantes sont conservées même si leur fichier source a disparu.

### Fichiers générés et compilation de la localisation

| Fichier ou dossier | Rôle |
| --- | --- |
| `<name>.wixproj` et `<source>.wxs` | Projet WiX et sources du package. Le WXS utilise le sélecteur de dossier par défaut. Un commentaire indique comment sélectionner l’arborescence des fonctionnalités. |
| `Localization\Product.*.wxl` | Textes par paramètre régional et références aux licences RTF. |
| `Licenses\` | Copies de la licence par défaut et des traductions fournies explicitement. |
| `Build\` | Outils pour les bases linguistiques, la typographie, le sens du texte, ainsi que la génération et la validation des transformations. |
| `InstallMsiLocalized.ps1` | Lance le MSI dans la langue disponible qui correspond le mieux à l’interface de Windows. La compilation place le script à côté du MSI. |
| `TestMsiLanguages.cmd` | Ouvre le MSI dans chaque langue prise en charge pour une vérification manuelle. Le MSI de Release est utilisé par défaut et un chemin explicite est accepté. |
| `<name>.Bundle.vcxproj` et sources natives | Lanceur d’installation autonome avec ses sources C++, les traductions du sélecteur de langue et les ressources des dialogues. |

WiX empaquette les véritables fichiers de l’application une seule fois dans le MSI de base anglais. À partir de la même source, il crée de petites bases de données par paramètre régional avec des fichiers de substitution. Leur comparaison produit les transformations. Chaque transformation est appliquée à une copie du MSI de base complet pour la vérifier avant son intégration. Les bases linguistiques peuvent être réutilisées si les entrées restent identiques.

La validation ICE complète de Windows Installer est facultative. Pour l’exécuter, utilisez `/t:Rebuild /p:SuppressValidation=false` sur le projet WiX. L’application et la vérification de chaque transformation font toujours partie d’une compilation normale.

### Installer une version publiée

- **EXE d’installation :** Exécutez `*_Setup_v<version>.exe` et choisissez la langue. Le sélecteur propose la meilleure correspondance avec la langue d’affichage de Windows. Le lanceur extrait le MSI dans un dossier unique sous `%LOCALAPPDATA%`, démarre Windows Installer et tente de supprimer le fichier et le dossier à la sortie. Windows Installer gère son propre cache et l’enregistrement de la désinstallation.
- **MSI avec sélection automatique de la langue :** Placez `InstallMsiLocalized_v<version>.ps1` ou `InstallMsiLocalized_v<version>.cmd` à côté du MSI de même version. Un chemin vers le MSI fourni explicitement est prioritaire.
- **MSI dans une langue précise :** Ouvrez le MSI pour utiliser l’interface anglaise de base ou transmettez une transformation intégrée à Windows Installer. Par exemple, le sélecteur de l’allemand est `1031` :

```powershell
msiexec.exe /i ".\CreateMsiFromFolder_v1.2.3.msi" "TRANSFORMS=:1031.mst"
```

Les deux-points initiaux indiquent à Windows Installer de lire la transformation dans le MSI. Le tableau donne les sélecteurs. L’anglais des États-Unis utilise directement le MSI de base.

### Paramètres régionaux pris en charge

La liste concerne l’interface de l’installateur. Les traductions de l’application sont fournies par l’application elle-même. Chaque paramètre régional peut posséder sa propre licence RTF. Dans les nouveaux projets, les paramètres régionaux sans traduction utilisent le RTF anglais. WiX peut utiliser un autre paramètre du groupe de repli pour certains textes manquants de l’installateur.

| Langue de l'installateur | Code régional | Sélecteur de MST intégré |
| --- | --- | --- |
| Afrikaans | `af-ZA` | `1078` |
| Albanais | `sq-AL` | `1052` |
| Amharique | `am-ET` | `1118` |
| Arabe | `ar-SA` | `1025` |
| Arménien | `hy-AM` | `1067` |
| Assamais | `as-IN` | `1101` |
| Azéri (latin) | `az-Latn-AZ` | `1068` |
| Biélorusse | `be-BY` | `1059` |
| Bengali | `bn-BD` | `2117` |
| Bosnien (latin) | `bs-Latn-BA` | `5146` |
| Bulgare | `bg-BG` | `1026` |
| Birman | `my-MM` | `1109` |
| Catalan | `ca-ES` | `1027` |
| Kurde central | `ku-Arab-IQ` | `1170` |
| Chinois (simplifié) | `zh-CN` | `2052` |
| Chinois (traditionnel) | `zh-TW` | `1028` |
| Croate | `hr-HR` | `1050` |
| Tchèque | `cs-CZ` | `1029` |
| Danois | `da-DK` | `1030` |
| Dari | `fa-AF` | `1164` |
| Néerlandais | `nl-NL` | `1043` |
| Dzongkha | `dz-BT` | `3153` |
| Anglais (États-Unis) | `en-US` | MSI de base |
| Espéranto | `eo` | `eo` |
| Estonien | `et-EE` | `1061` |
| Filipino | `fil-PH` | `1124` |
| Finnois | `fi-FI` | `1035` |
| Français | `fr-FR` | `1036` |
| Géorgien | `ka-GE` | `1079` |
| Allemand | `de-DE` | `1031` |
| Grec | `el-GR` | `1032` |
| Haoussa (latin) | `ha-Latn-NG` | `1128` |
| Hébreu | `he-IL` | `1037` |
| Hindi | `hi-IN` | `1081` |
| Hongrois | `hu-HU` | `1038` |
| Islandais | `is-IS` | `1039` |
| Igbo | `ig-NG` | `1136` |
| Indonésien | `id-ID` | `1057` |
| Irlandais | `ga-IE` | `2108` |
| Italien | `it-IT` | `1040` |
| Japonais | `ja-JP` | `1041` |
| Kannada | `kn-IN` | `1099` |
| Kazakh | `kk-KZ` | `1087` |
| Khmer | `km-KH` | `1107` |
| Kinyarwanda | `rw-RW` | `1159` |
| Coréen | `ko-KR` | `1042` |
| Kirghize | `ky-KG` | `1088` |
| Lao | `lo-LA` | `1108` |
| Latin | `la` | `118` |
| Letton | `lv-LV` | `1062` |
| Lingala | `ln-CD` | `ln-CD` |
| Lituanien | `lt-LT` | `1063` |
| Macédonien | `mk-MK` | `1071` |
| Malais | `ms-MY` | `1086` |
| Malayalam | `ml-IN` | `1100` |
| Maltais | `mt-MT` | `1082` |
| Maori | `mi-NZ` | `1153` |
| Marathi | `mr-IN` | `1102` |
| Mongol | `mn-MN` | `1104` |
| Népalais | `ne-NP` | `1121` |
| Norvégien (bokmål) | `nb-NO` | `1044` |
| Odia | `or-IN` | `1096` |
| Pachto | `ps-AF` | `1123` |
| Persan | `fa-IR` | `1065` |
| Polonais | `pl-PL` | `1045` |
| Portugais (Brésil) | `pt-BR` | `1046` |
| Portugais (Portugal) | `pt-PT` | `2070` |
| Pendjabi (gurmukhi, Inde) | `pa-IN` | `1094` |
| Pendjabi (shahmukhi, Pakistan) | `pa-Arab-PK` | `2118` |
| Quechua | `quz-PE` | `3179` |
| Roumain | `ro-RO` | `1048` |
| Russe | `ru-RU` | `1049` |
| Sanskrit | `sa-IN` | `1103` |
| Serbe (latin) | `sr-Latn-RS` | `9242` |
| Sindhi (arabe) | `sd-Arab` | `31833` |
| Slovaque | `sk-SK` | `1051` |
| Slovène | `sl-SI` | `1060` |
| Somali | `so-SO` | `1143` |
| Espagnol (tri international) | `es-ES` | `3082` |
| Swahili | `sw-KE` | `1089` |
| Suédois | `sv-SE` | `1053` |
| Tadjik (cyrillique) | `tg-Cyrl-TJ` | `1064` |
| Tamoul | `ta-IN` | `1097` |
| Thaï | `th-TH` | `1054` |
| Tibétain | `bo-CN` | `1105` |
| Tigrigna | `ti-ET` | `1139` |
| Turc | `tr-TR` | `1055` |
| Turkmène | `tk-TM` | `1090` |
| Ukrainien | `uk-UA` | `1058` |
| Ourdou | `ur-PK` | `1056` |
| Ouïghour | `ug-CN` | `1152` |
| Ouzbek (latin) | `uz-Latn-UZ` | `1091` |
| Vietnamien | `vi-VN` | `1066` |
| Wolof | `wo-SN` | `1160` |
| Yoruba | `yo-NG` | `1130` |

### Compiler CreateMsiFromFolder

Ouvrez `CreateMsiFromFolder.sln` dans Visual Studio. La solution contient le générateur .NET Framework, son propre installateur WiX, le projet du sélecteur de langue et le bundle natif sans compression supplémentaire. Compilez en **Release**. Le workflow GitHub Actions construit le MSI, le signe si les identifiants de signature sont disponibles sur `main`, l’intègre au bundle natif puis signe ce dernier séparément. Le programme d’installation et les lanceurs sont publiés avec leurs numéros de version.

### Licence

CreateMsiFromFolder est distribué sous licence MIT. Les fichiers RTF fournis au générateur décrivent la licence de l’application empaquetée.

## Português do Brasil

O CreateMsiFromFolder gera um projeto de instalação WiX e um inicializador nativo para Windows a partir dos arquivos compilados de um aplicativo. O gerador examina a pasta de saída da compilação Release e cria os arquivos-fonte do instalador. A compilação dos projetos gerados produz um MSI localizado e, opcionalmente, um EXE de instalação independente.

O MSI oferece **95 localidades do instalador**, com um pacote base em inglês e 94 transformações (MSTs) do Windows Installer incorporadas. O EXE integra o MSI completo sem compactá-lo novamente, apresenta um seletor de idioma e abre a interface padrão do Windows Installer.

### Requisitos

- **Para instalar um aplicativo:** Windows com Windows Installer. Os pacotes podem ser abertos diretamente, pelo EXE de instalação ou por um inicializador de idioma incluído.
- **Para executar o gerador:** Windows com .NET Framework 4.8 e uma pasta de saída do aplicativo já compilado contendo um EXE.
- **Para compilar os projetos gerados:** Visual Studio ou Visual Studio Build Tools com MSBuild, as ferramentas .NET exigidas pelo aplicativo e a restauração dos pacotes do projeto WiX 4.0.5. O projeto usa a extensão de interface do WiX.
- **Para compilar o EXE de instalação:** Instale a carga de trabalho **Desenvolvimento para desktop com C++**, com MSVC para Win32 e um SDK do Windows. A compilação do MSI usa Windows PowerShell para a localização.

### Gerar os projetos de instalação

1. Compile o aplicativo em **Release**. Inclua todos os arquivos e subdiretórios que devem ser distribuídos no MSI. O gerador percorre a pasta recursivamente.
2. Forneça uma licença RTF. Por padrão, o gerador procura `license.rtf` na pasta de saída. Use `--licensefile` para indicar outro arquivo ou `--localizedlicense en-US <path>` para informar explicitamente a licença em inglês.
3. Execute o gerador com os caminho do projeto e a pasta exata de saída da compilação Release, especialmente se houver subdiretórios por framework de destino ou ambiente de execução.

O exemplo usa um aplicativo, uma solução e uma licença em alemão que já existem. Omita o argumento da licença alemã caso tenha apenas o RTF em inglês.

```powershell
& 'C:\Tools\CreateMsiFromFolder.exe' `
    --releasedir 'C:\Work\SampleApp\SampleApp\bin\Release' `
    --outputdir 'C:\Work\SampleApp\SampleApp.Setup' `
    --startupproj 'C:\Work\SampleApp\SampleApp\SampleApp.csproj' `
    --solution 'C:\Work\SampleApp\SampleApp.sln' `
    --wixproj 'SampleApp.Setup.wixproj' `
    --wxsfile 'Product.wxs' `
    --applicationname 'Sample App' `
    --productname 'Sample App Professional' `
    --companyname 'Example Company' `
    --version '1.2.3' `
    --localizedlicense de-DE 'C:\Work\SampleApp\Licenses\German.rtf'
```

Abra a solução no Visual Studio, selecione **Release** e compile. Os projetos de instalação adicionados à solução são compilados em Release. O projeto WiX usa x86 e o bundle usa Win32. As referências permitem ao MSBuild compilar primeiro o aplicativo, depois o MSI e, por fim, o inicializador. O aplicativo precisa ser compilado uma primeira vez para que o gerador encontre os arquivos a empacotar.

Para compilar diretamente, abra o PowerShell para Desenvolvedores do Visual Studio na pasta da solução:

```powershell
msbuild .\SampleApp.Setup.Bundle\SampleApp.Setup.Bundle.vcxproj /restore /p:Configuration=Release /p:Platform=Win32
```

- O MSI é gerado em `SampleApp.Setup\bin\x86\Release\SampleApp.Setup.msi`.
- O EXE de instalação é gerado em `SampleApp.Setup.Bundle\bin\Win32\Release\SampleApp.Setup.Bundle.exe`.

O compilador de recursos lê o MSI da pasta de saída do projeto de instalação e o incorpora diretamente ao EXE.

### Opções de linha de comando

| Opção | Significado e valor padrão |
| --- | --- |
| `--releasedir <directory>` | Pasta de saída da compilação que o gerador deve examinar. O padrão é o diretório de trabalho atual. Deve conter pelo menos um EXE para a leitura dos metadados. |
| `--outputdir <directory>` | Destino do projeto WiX e dos fontes gerados. O padrão é o diretório pai da pasta de trabalho na inicialização. |
| `--startupproj <project>` | Projeto do aplicativo referenciado pelo WiX. Aceita caminho ou nome de arquivo. Um nome simples pode indicar um projeto em uma pasta vizinha com o mesmo nome. Sem a opção, o gerador tenta deduzir o nome. |
| `--wixproj <filename.wixproj>` | Nome do projeto de instalação. O padrão é `<startup-project>.Setup.wixproj`. Seu nome base também é usado para o MSI. |
| `--wxsfile <filename.wxs>` | Nome do arquivo-fonte do WiX. O padrão é `<startup-project>.wxs`. |
| `--bundleproject <name-or-path>`, `--bundleproj <name-or-path>` | Nome ou caminho do projeto C++ do bundle. Por padrão, `.Bundle` é acrescentado ao nome da pasta do setup e ao nome base do projeto WiX. Um nome simples seleciona uma pasta vizinha e o nome do projeto. Caminhos relativos com pasta partem do diretório de trabalho. |
| `--solution <path.sln>` | Solução existente do Visual Studio. Sem a opção, a busca começa na pasta do projeto do aplicativo e segue para a pasta pai se não houver solução na primeira. Se houver várias, indique a solução. Sem um resultado único, os projetos ainda são gerados. |
| `--applicationname <name>` | Nome do aplicativo instalado, usado na pasta e nos identificadores de atalhos. O padrão é o nome detectado. |
| `--productname <name>` | Nome de exibição do produto no MSI e no seletor de idioma. O padrão é o nome do aplicativo. |
| `--companyname <name>` | Fabricante usado na pasta do fornecedor e nas entradas do Registro. O padrão vem dos metadados do EXE, quando disponível. |
| `--version <version>` | Versão do produto MSI. O padrão vem dos metadados do EXE, quando disponível. |
| `--guid <upgrade-code>` | UpgradeCode do MSI para um novo WXS. Mantenha o mesmo GUID entre versões. Se omitido, o gerador cria um GUID ao criar os fontes do pacote. |
| `--licensefile <path>`, `--licencefile <path>` | Licença RTF padrão. O padrão é `license.rtf`. Caminhos relativos partem da pasta de saída. |
| `--localizedlicense <culture> <path>` | RTF para uma localidade. Repita a opção para cada tradução. Caminhos relativos partem do diretório de trabalho. |
| `--skippdb yes\|no` | Ignora novas entradas PDB ao examinar a saída. O padrão é `yes`. |
| `--help`, `-?`, `/?` | Exibe a ajuda e a licença. |
| `--license`, `--licence` | Exibe a licença e a ajuda. Também se aplica ao executar sem argumentos. |
| `--versioning yes\|no` | A opção é reconhecida, mas atualmente não altera os arquivos gerados. Use `--version` para definir a versão do MSI. |

O gerador lê o nome do produto, o fabricante e a versão de um EXE de Release. Valores explícitos têm prioridade. Ele cria os arquivos de projeto e os fontes que faltam, atualiza a versão no WXS e acrescenta as entradas dos arquivos do aplicativo. Revise o arquivo WXS se remover arquivos da pasta de saída da compilação. As entradas existentes são mantidas mesmo quando os arquivos de origem já não estão presentes.

### Arquivos gerados e compilação da localização

| Arquivo ou pasta | Finalidade |
| --- | --- |
| `<name>.wixproj` e `<source>.wxs` | Projeto WiX e fonte do pacote. Por padrão, o WXS usa o seletor de diretório. Um comentário mostra como trocar para a árvore de seleção de recursos do WiX. |
| `Localization\Product.*.wxl` | Textos por localidade e referências a licenças RTF. |
| `Licenses\` | Cópias da licença padrão e das traduções fornecidas explicitamente. |
| `Build\` | Ferramentas de compilação para bases linguísticas, tipografia, direção de texto e geração e validação de transformações. |
| `InstallMsiLocalized.ps1` | Inicia o MSI no idioma disponível que melhor corresponde ao do Windows. A compilação coloca o script junto do MSI. |
| `TestMsiLanguages.cmd` | Abre o MSI em cada localidade para verificação manual. Usa por padrão o MSI de Release e aceita um caminho explícito. |
| `<name>.Bundle.vcxproj` e fontes nativos | Inicializador independente com fontes C++, traduções do seletor de idioma e recursos de diálogo próprios. |

O WiX empacota os arquivos reais do aplicativo uma única vez, no MSI base em inglês. A partir da mesma fonte, cria pequenas bases de dados por localidade com arquivos de substituição. A comparação dessas bases produz as transformações. A compilação aplica cada transformação a uma cópia do MSI base completo para verificá-la antes de incorporá-la. Quando as entradas permanecem iguais, as bases linguísticas podem ser reutilizadas.

A validação ICE completa do Windows Installer é opcional. Para executá-la, use `/t:Rebuild /p:SuppressValidation=false` no projeto WiX. A aplicação e a verificação de cada transformação continuam fazendo parte da compilação normal.

### Instalar uma versão publicada

- **EXE de instalação:** Execute `*_Setup_v<version>.exe` e escolha um idioma. A seleção inicial usa a melhor correspondência com o idioma da interface do Windows. O inicializador extrai o MSI para uma pasta exclusiva em `%LOCALAPPDATA%`, executa o Windows Installer e tenta remover o arquivo e a pasta ao sair. O Windows Installer gerencia seu próprio cache e o registro de desinstalação.
- **MSI com seleção automática:** Coloque `InstallMsiLocalized_v<version>.ps1` ou `InstallMsiLocalized_v<version>.cmd` junto do MSI da mesma versão. Um caminho para o MSI passado explicitamente tem prioridade.
- **MSI em um idioma específico:** Abra o MSI para usar a interface base em inglês ou passe uma transformação incorporada ao Windows Installer. O seletor de alemão, por exemplo, é `1031`:

```powershell
msiexec.exe /i ".\CreateMsiFromFolder_v1.2.3.msi" "TRANSFORMS=:1031.mst"
```

Os dois-pontos iniciais indicam que a transformação está dentro do MSI. A tabela lista os seletores. O inglês dos Estados Unidos usa diretamente o MSI base.

### Localidades do instalador disponíveis

A lista se refere à interface do instalador. As traduções do aplicativo são fornecidas pelo próprio aplicativo. Cada localidade pode ter um RTF de licença. Nos projetos recém-gerados, as localidades sem tradução usam o RTF em inglês. Para textos específicos ausentes, o WiX pode recorrer a outra localidade do mesmo grupo.

| Idioma do instalador | Código da localidade | Seletor de MST incorporado |
| --- | --- | --- |
| Africâner | `af-ZA` | `1078` |
| Albanês | `sq-AL` | `1052` |
| Amárico | `am-ET` | `1118` |
| Árabe | `ar-SA` | `1025` |
| Armênio | `hy-AM` | `1067` |
| Assamês | `as-IN` | `1101` |
| Azerbaijano (latino) | `az-Latn-AZ` | `1068` |
| Bielorrusso | `be-BY` | `1059` |
| Bengali | `bn-BD` | `2117` |
| Bósnio (latino) | `bs-Latn-BA` | `5146` |
| Búlgaro | `bg-BG` | `1026` |
| Birmanês | `my-MM` | `1109` |
| Catalão | `ca-ES` | `1027` |
| Curdo central | `ku-Arab-IQ` | `1170` |
| Chinês (simplificado) | `zh-CN` | `2052` |
| Chinês (tradicional) | `zh-TW` | `1028` |
| Croata | `hr-HR` | `1050` |
| Tcheco | `cs-CZ` | `1029` |
| Dinamarquês | `da-DK` | `1030` |
| Dari | `fa-AF` | `1164` |
| Neerlandês | `nl-NL` | `1043` |
| Dzonga | `dz-BT` | `3153` |
| Inglês (Estados Unidos) | `en-US` | MSI base |
| Esperanto | `eo` | `eo` |
| Estoniano | `et-EE` | `1061` |
| Filipino | `fil-PH` | `1124` |
| Finlandês | `fi-FI` | `1035` |
| Francês | `fr-FR` | `1036` |
| Georgiano | `ka-GE` | `1079` |
| Alemão | `de-DE` | `1031` |
| Grego | `el-GR` | `1032` |
| Hauçá (latino) | `ha-Latn-NG` | `1128` |
| Hebraico | `he-IL` | `1037` |
| Hindi | `hi-IN` | `1081` |
| Húngaro | `hu-HU` | `1038` |
| Islandês | `is-IS` | `1039` |
| Igbo | `ig-NG` | `1136` |
| Indonésio | `id-ID` | `1057` |
| Irlandês | `ga-IE` | `2108` |
| Italiano | `it-IT` | `1040` |
| Japonês | `ja-JP` | `1041` |
| Canarês | `kn-IN` | `1099` |
| Cazaque | `kk-KZ` | `1087` |
| Khmer | `km-KH` | `1107` |
| Quiniaruanda | `rw-RW` | `1159` |
| Coreano | `ko-KR` | `1042` |
| Quirguiz | `ky-KG` | `1088` |
| Laosiano | `lo-LA` | `1108` |
| Latim | `la` | `118` |
| Letão | `lv-LV` | `1062` |
| Lingala | `ln-CD` | `ln-CD` |
| Lituano | `lt-LT` | `1063` |
| Macedônio | `mk-MK` | `1071` |
| Malaio | `ms-MY` | `1086` |
| Malaiala | `ml-IN` | `1100` |
| Maltês | `mt-MT` | `1082` |
| Maori | `mi-NZ` | `1153` |
| Marata | `mr-IN` | `1102` |
| Mongol | `mn-MN` | `1104` |
| Nepalês | `ne-NP` | `1121` |
| Norueguês (bokmål) | `nb-NO` | `1044` |
| Odia | `or-IN` | `1096` |
| Pachto | `ps-AF` | `1123` |
| Persa | `fa-IR` | `1065` |
| Polonês | `pl-PL` | `1045` |
| Português (Brasil) | `pt-BR` | `1046` |
| Português (Portugal) | `pt-PT` | `2070` |
| Panjabi (gurmukhi, Índia) | `pa-IN` | `1094` |
| Panjabi (shahmukhi, Paquistão) | `pa-Arab-PK` | `2118` |
| Quíchua | `quz-PE` | `3179` |
| Romeno | `ro-RO` | `1048` |
| Russo | `ru-RU` | `1049` |
| Sânscrito | `sa-IN` | `1103` |
| Sérvio (latino) | `sr-Latn-RS` | `9242` |
| Sindi (árabe) | `sd-Arab` | `31833` |
| Eslovaco | `sk-SK` | `1051` |
| Esloveno | `sl-SI` | `1060` |
| Somali | `so-SO` | `1143` |
| Espanhol (ordenação internacional) | `es-ES` | `3082` |
| Suaíli | `sw-KE` | `1089` |
| Sueco | `sv-SE` | `1053` |
| Tajique (cirílico) | `tg-Cyrl-TJ` | `1064` |
| Tâmil | `ta-IN` | `1097` |
| Tailandês | `th-TH` | `1054` |
| Tibetano | `bo-CN` | `1105` |
| Tigrínia | `ti-ET` | `1139` |
| Turco | `tr-TR` | `1055` |
| Turcomeno | `tk-TM` | `1090` |
| Ucraniano | `uk-UA` | `1058` |
| Urdu | `ur-PK` | `1056` |
| Uigur | `ug-CN` | `1152` |
| Uzbeque (latino) | `uz-Latn-UZ` | `1091` |
| Vietnamita | `vi-VN` | `1066` |
| Uólofe | `wo-SN` | `1160` |
| Iorubá | `yo-NG` | `1130` |

### Compilar o CreateMsiFromFolder

Abra `CreateMsiFromFolder.sln` no Visual Studio. A solução contém o gerador .NET Framework, o instalador WiX, o projeto do seletor de idioma e o bundle nativo sem compactação adicional. Compile em **Release**. O fluxo do GitHub Actions compila o MSI, assina-o quando há credenciais disponíveis em `main`, incorpora-o ao bundle nativo e assina o bundle separadamente. O instalador e os inicializadores são publicados com seus números de versão.

### Licença

O CreateMsiFromFolder é distribuído sob a licença MIT. Os arquivos RTF fornecidos ao gerador descrevem a licença do aplicativo empacotado.

## 日本語

CreateMsiFromFolder は、アプリケーションの Release ビルドで出力されたファイルから WiX セットアッププロジェクトと Windows ネイティブのインストーラーランチャーを生成します。Release ビルドの出力フォルダーを再帰的に調べ、インストーラーのソースファイルを作成します。生成されたプロジェクトをビルドすると、多言語対応の MSI と、必要に応じて単体で実行できるセットアップ EXE が得られます。

MSI は **95 のインストーラーロケール**に対応し、英語の基本 MSI と 94 個の Windows Installer トランスフォーム（MST）で構成されます。セットアップ EXE は MSI 全体を再圧縮せずに埋め込み、言語選択画面を表示した後、標準の Windows Installer 画面を開きます。

### 動作要件

- **アプリケーションのインストール:** Windows Installer が利用できる Windows。配布パッケージは直接、セットアップ EXE 経由、または同梱の言語選択ランチャー経由で起動できます。
- **ジェネレーターの実行:** .NET Framework 4.8 がインストールされた Windows と、ビルド済みの EXE を含むアプリケーション出力フォルダー。
- **生成プロジェクトのビルド:** MSBuild を備えた Visual Studio または Visual Studio Build Tools、アプリケーションで必要な .NET ツール、WiX 4.0.5 プロジェクトのパッケージ復元。WiX プロジェクトは WiX UI 拡張機能を使います。
- **セットアップ EXE のビルド:** Visual Studio の **C++ によるデスクトップ開発**ワークロードをインストールしてください。Win32 向け MSVC ツールと Windows SDK が必要です。MSI のローカライズ処理には Windows PowerShell を使います。

### インストーラープロジェクトの生成

1. アプリケーションを **Release** 構成でビルドし、MSI に含めるファイルとサブフォルダーを Release ビルドの出力フォルダーにそろえてください。ジェネレーターは出力フォルダーを再帰的に走査します。
2. RTF 形式のライセンスを用意します。既定ではリリースフォルダーの `license.rtf` を探します。別のファイルは `--licensefile` で、英語のライセンスを明示する場合は `--localizedlicense en-US <path>` で指定します。
3. アプリケーションのプロジェクトファイルと Release ビルドの出力フォルダーのパスを指定して実行してください。ターゲットフレームワーク名やランタイム名のサブフォルダーがある場合は特に注意してください。

以下の PowerShell の例では、既存のアプリケーション、ソリューション、ドイツ語ライセンスを使います。英語の RTF だけを用意する場合は、ドイツ語ライセンスの引数を省略してください。

```powershell
& 'C:\Tools\CreateMsiFromFolder.exe' `
    --releasedir 'C:\Work\SampleApp\SampleApp\bin\Release' `
    --outputdir 'C:\Work\SampleApp\SampleApp.Setup' `
    --startupproj 'C:\Work\SampleApp\SampleApp\SampleApp.csproj' `
    --solution 'C:\Work\SampleApp\SampleApp.sln' `
    --wixproj 'SampleApp.Setup.wixproj' `
    --wxsfile 'Product.wxs' `
    --applicationname 'Sample App' `
    --productname 'Sample App Professional' `
    --companyname 'Example Company' `
    --version '1.2.3' `
    --localizedlicense de-DE 'C:\Work\SampleApp\Licenses\German.rtf'
```

Visual Studio でソリューションを開き、**Release** を選んでビルドします。新たに登録されたインストーラープロジェクトは、ソリューションの Release ビルドの対象になります。WiX プロジェクトは x86、バンドルは Win32 を使用します。プロジェクト参照により、MSBuild はアプリケーション、MSI、ランチャーの順にビルドします。ジェネレーターが収録対象のファイルを見つけるには、その前にアプリケーションを一度ビルドしておく必要があります。

生成されたプロジェクトを直接ビルドする場合は、ソリューションのフォルダーで Visual Studio Developer PowerShell を開き、次を実行します。

```powershell
msbuild .\SampleApp.Setup.Bundle\SampleApp.Setup.Bundle.vcxproj /restore /p:Configuration=Release /p:Platform=Win32
```

- MSI の出力先は `SampleApp.Setup\bin\x86\Release\SampleApp.Setup.msi` です。
- EXE の出力先は `SampleApp.Setup.Bundle\bin\Win32\Release\SampleApp.Setup.Bundle.exe` です。

リソースコンパイラーは、セットアップの出力フォルダーから MSI を読み取り、EXE に直接埋め込みます。

### コマンドラインオプション

| オプション | 意味と既定値 |
| --- | --- |
| `--releasedir <directory>` | ジェネレーターが走査する、アプリケーションのビルド出力フォルダーです。既定は現在の作業ディレクトリです。メタデータの読み取りには EXE が少なくとも 1 つ必要です。 |
| `--outputdir <directory>` | WiX プロジェクトと生成ソースの出力先。既定は起動時の作業ディレクトリの親フォルダーです。 |
| `--startupproj <project>` | WiX が参照するアプリケーションプロジェクト。パスまたはファイル名を指定します。ファイル名だけの場合は、同じ基底名の隣接フォルダーにあるプロジェクトを参照できます。省略すると名前の推定を試みます。 |
| `--wixproj <filename.wixproj>` | セットアッププロジェクトのファイル名。既定は `<startup-project>.Setup.wixproj` です。拡張子を除いた名前は MSI にも使われます。 |
| `--wxsfile <filename.wxs>` | WiX のパッケージソース名。既定は `<startup-project>.wxs` です。 |
| `--bundleproject <name-or-path>`, `--bundleproj <name-or-path>` | C++ バンドルプロジェクトの名前またはパス。既定ではセットアップフォルダーと WiX プロジェクト名に `.Bundle` を加えます。名前のみを指定すると隣接フォルダーとプロジェクト名に使います。フォルダーを含む相対パスは作業ディレクトリを基準とします。 |
| `--solution <path.sln>` | 既存の Visual Studio ソリューション。省略するとアプリケーションプロジェクトのフォルダーを検索し、見つからなければ親フォルダーを検索します。候補が複数なら明示的に指定してください。見つからなくてもプロジェクトは生成されます。 |
| `--applicationname <name>` | インストールするアプリケーション名。フォルダーやショートカットの識別子に使います。既定は検出されたアプリケーション名です。 |
| `--productname <name>` | MSI とバンドルの言語選択画面に表示する製品名。既定はアプリケーション名です。 |
| `--companyname <name>` | 発行元フォルダーやレジストリ項目で使用する製造元名。利用できる場合は EXE のメタデータから取得します。 |
| `--version <version>` | MSI の製品バージョン。利用できる場合は EXE のメタデータから取得します。 |
| `--guid <upgrade-code>` | 新規 WXS の MSI UpgradeCode。後継リリースでも同じ GUID を使います。省略するとパッケージソース作成時に新しい GUID が生成されます。 |
| `--licensefile <path>`, `--licencefile <path>` | 既定の RTF ライセンス。既定は `license.rtf` です。相対パスはリリースフォルダーを基準とします。 |
| `--localizedlicense <culture> <path>` | 各ロケール用の RTF。翻訳ごとに繰り返し指定できます。相対パスは作業ディレクトリを基準とします。 |
| `--skippdb yes\|no` | 出力の走査時に新規 PDB 項目を除外します。既定は `yes` です。 |
| `--help`, `-?`, `/?` | 使い方とライセンスを表示します。 |
| `--license`, `--licence` | ライセンスと使い方を表示します。引数なしで実行した場合も同じです。 |
| `--versioning yes\|no` | 現在の引数解析で認識しますが、生成ファイルには影響しません。MSI のバージョンは `--version` で指定します。 |

ジェネレーターはリリース版の EXE から製品名、発行元、バージョンを読み取ります。明示的に指定した値が優先されます。不足しているプロジェクトやソースを作成し、WXS のバージョンを更新して、収録ファイルの項目を追加します。ビルドの出力フォルダーからファイルを削除した場合は、WXS ファイルに該当する項目が残っていないか確認してください。元のファイルを削除しても、既存の項目は保持されます。

### 生成ファイルとローカライズのビルド

| ファイルまたはフォルダー | 用途 |
| --- | --- |
| `<name>.wixproj` と `<source>.wxs` | WiX プロジェクトとパッケージソース。WXS は既定でインストール先の選択画面を使用します。機能選択ツリーに切り替える方法はコメントに記載されています。 |
| `Localization\Product.*.wxl` | ロケール別の文字列とライセンス RTF への参照。 |
| `Licenses\` | 既定のライセンスと指定された翻訳のコピー。 |
| `Build\` | 言語データベース、書体、文字方向、トランスフォームの生成と検証に使うビルド補助ファイル。 |
| `InstallMsiLocalized.ps1` | Windows の表示言語に最も近い対応言語で MSI を起動します。ビルド時に MSI と同じ場所へ配置されます。 |
| `TestMsiLanguages.cmd` | 手動確認のため、対応ロケールごとに MSI を開きます。既定では Release 出力の MSI を使い、別の MSI パスも指定できます。 |
| `<name>.Bundle.vcxproj` と ネイティブソース | 単体で動作するセットアップランチャー。専用の C++ ソース、言語選択画面の翻訳、ダイアログリソースを含みます。 |

WiX が実際のアプリケーションファイルをパッケージ化するのは、英語の基本 MSI を作成するときの一度だけです。同じパッケージソースから、代替ファイルを使った小さなロケール別データベースを作り、比較してトランスフォームを生成します。埋め込み前に各トランスフォームを基本 MSI のコピーに適用し、検証します。入力に変更がなければ、言語データベースを再利用できます。

Windows Installer の完全な ICE 検証は任意です。実行する場合は WiX プロジェクトに `/t:Rebuild /p:SuppressValidation=false` を指定します。各トランスフォームの適用と検証は通常のビルドでも行われます。

### 配布版のインストール

- **セットアップ EXE:** `*_Setup_v<version>.exe` を起動して言語を選びます。初期選択には Windows の表示言語に最も近い選択肢が使われます。ランチャーは `%LOCALAPPDATA%` 配下の専用フォルダーに MSI を展開して Windows Installer を起動し、終了時にファイルとフォルダーの削除を試みます。インストーラーのキャッシュとアンインストール登録は Windows Installer が管理します。
- **MSI の自動言語選択:** `InstallMsiLocalized_v<version>.ps1` または `InstallMsiLocalized_v<version>.cmd` を同じバージョンの MSI と同じフォルダーに置きます。明示した MSI のパスが優先されます。
- **MSI の言語を指定:** MSI を直接開くと基本の英語 UI が表示されます。別の言語には埋め込みトランスフォームを Windows Installer に指定します。例えばドイツ語のセレクターは `1031` です。

```powershell
msiexec.exe /i ".\CreateMsiFromFolder_v1.2.3.msi" "TRANSFORMS=:1031.mst"
```

先頭のコロンは、MSI 内部のトランスフォームを読み込む指定です。以下の表にセレクターを示します。米国英語では基本 MSI をそのまま使用します。

### 対応インストーラーロケール

一覧はインストーラー画面に対応するロケールです。アプリケーションの翻訳はアプリケーション側で提供します。ロケールごとに RTF ライセンスを指定できます。新規生成したプロジェクトでは、対応する翻訳がない場合に英語の RTF を使用します。個々のインストーラーテキストが不足する場合は、WiX が同じフォールバックグループの別のロケールを使用できます。

| インストーラー言語 | ロケールタグ | 埋め込み MST セレクター |
| --- | --- | --- |
| アフリカーンス語 | `af-ZA` | `1078` |
| アルバニア語 | `sq-AL` | `1052` |
| アムハラ語 | `am-ET` | `1118` |
| アラビア語 | `ar-SA` | `1025` |
| アルメニア語 | `hy-AM` | `1067` |
| アッサム語 | `as-IN` | `1101` |
| アゼルバイジャン語（ラテン文字） | `az-Latn-AZ` | `1068` |
| ベラルーシ語 | `be-BY` | `1059` |
| ベンガル語 | `bn-BD` | `2117` |
| ボスニア語（ラテン文字） | `bs-Latn-BA` | `5146` |
| ブルガリア語 | `bg-BG` | `1026` |
| ビルマ語 | `my-MM` | `1109` |
| カタルーニャ語 | `ca-ES` | `1027` |
| 中央クルド語 | `ku-Arab-IQ` | `1170` |
| 中国語（簡体字） | `zh-CN` | `2052` |
| 中国語（繁体字） | `zh-TW` | `1028` |
| クロアチア語 | `hr-HR` | `1050` |
| チェコ語 | `cs-CZ` | `1029` |
| デンマーク語 | `da-DK` | `1030` |
| ダリー語 | `fa-AF` | `1164` |
| オランダ語 | `nl-NL` | `1043` |
| ゾンカ語 | `dz-BT` | `3153` |
| 英語（米国） | `en-US` | 基本 MSI |
| エスペラント | `eo` | `eo` |
| エストニア語 | `et-EE` | `1061` |
| フィリピノ語 | `fil-PH` | `1124` |
| フィンランド語 | `fi-FI` | `1035` |
| フランス語 | `fr-FR` | `1036` |
| ジョージア語 | `ka-GE` | `1079` |
| ドイツ語 | `de-DE` | `1031` |
| ギリシャ語 | `el-GR` | `1032` |
| ハウサ語（ラテン文字） | `ha-Latn-NG` | `1128` |
| ヘブライ語 | `he-IL` | `1037` |
| ヒンディー語 | `hi-IN` | `1081` |
| ハンガリー語 | `hu-HU` | `1038` |
| アイスランド語 | `is-IS` | `1039` |
| イボ語 | `ig-NG` | `1136` |
| インドネシア語 | `id-ID` | `1057` |
| アイルランド語 | `ga-IE` | `2108` |
| イタリア語 | `it-IT` | `1040` |
| 日本語 | `ja-JP` | `1041` |
| カンナダ語 | `kn-IN` | `1099` |
| カザフ語 | `kk-KZ` | `1087` |
| クメール語 | `km-KH` | `1107` |
| ルワンダ語 | `rw-RW` | `1159` |
| 韓国語 | `ko-KR` | `1042` |
| キルギス語 | `ky-KG` | `1088` |
| ラオ語 | `lo-LA` | `1108` |
| ラテン語 | `la` | `118` |
| ラトビア語 | `lv-LV` | `1062` |
| リンガラ語 | `ln-CD` | `ln-CD` |
| リトアニア語 | `lt-LT` | `1063` |
| マケドニア語 | `mk-MK` | `1071` |
| マレー語 | `ms-MY` | `1086` |
| マラヤーラム語 | `ml-IN` | `1100` |
| マルタ語 | `mt-MT` | `1082` |
| マオリ語 | `mi-NZ` | `1153` |
| マラーティー語 | `mr-IN` | `1102` |
| モンゴル語 | `mn-MN` | `1104` |
| ネパール語 | `ne-NP` | `1121` |
| ノルウェー語（ブークモール） | `nb-NO` | `1044` |
| オディア語 | `or-IN` | `1096` |
| パシュトー語 | `ps-AF` | `1123` |
| ペルシャ語 | `fa-IR` | `1065` |
| ポーランド語 | `pl-PL` | `1045` |
| ポルトガル語（ブラジル） | `pt-BR` | `1046` |
| ポルトガル語（ポルトガル） | `pt-PT` | `2070` |
| パンジャーブ語（グルムキー文字、インド） | `pa-IN` | `1094` |
| パンジャーブ語（シャームキー文字、パキスタン） | `pa-Arab-PK` | `2118` |
| ケチュア語 | `quz-PE` | `3179` |
| ルーマニア語 | `ro-RO` | `1048` |
| ロシア語 | `ru-RU` | `1049` |
| サンスクリット語 | `sa-IN` | `1103` |
| セルビア語（ラテン文字） | `sr-Latn-RS` | `9242` |
| シンド語（アラビア文字） | `sd-Arab` | `31833` |
| スロバキア語 | `sk-SK` | `1051` |
| スロベニア語 | `sl-SI` | `1060` |
| ソマリ語 | `so-SO` | `1143` |
| スペイン語（国際順序） | `es-ES` | `3082` |
| スワヒリ語 | `sw-KE` | `1089` |
| スウェーデン語 | `sv-SE` | `1053` |
| タジク語（キリル文字） | `tg-Cyrl-TJ` | `1064` |
| タミル語 | `ta-IN` | `1097` |
| タイ語 | `th-TH` | `1054` |
| チベット語 | `bo-CN` | `1105` |
| ティグリニャ語 | `ti-ET` | `1139` |
| トルコ語 | `tr-TR` | `1055` |
| トルクメン語 | `tk-TM` | `1090` |
| ウクライナ語 | `uk-UA` | `1058` |
| ウルドゥー語 | `ur-PK` | `1056` |
| ウイグル語 | `ug-CN` | `1152` |
| ウズベク語（ラテン文字） | `uz-Latn-UZ` | `1091` |
| ベトナム語 | `vi-VN` | `1066` |
| ウォロフ語 | `wo-SN` | `1160` |
| ヨルバ語 | `yo-NG` | `1130` |

### CreateMsiFromFolder 自体のビルド

Visual Studio で `CreateMsiFromFolder.sln` を開きます。ソリューションには .NET Framework 版のジェネレーター、WiX セットアップ、言語選択 UI のプロジェクト、再圧縮しないネイティブバンドルが含まれます。インストーラーは **Release** でビルドします。GitHub Actions のリリースワークフローでは、MSI をビルドし、`main` で署名情報を利用できるときに署名します。MSI をネイティブバンドルに埋め込んだ後、バンドルにも個別に署名し、バージョン付きのインストーラーとランチャーを公開します。

### ライセンス

CreateMsiFromFolder は MIT ライセンスで配布されます。ジェネレーターに渡す RTF ファイルには、パッケージ化するアプリケーションのライセンスを記載します。

## 简体中文

CreateMsiFromFolder 根据应用程序 Release 输出目录中的文件生成 WiX 安装项目和 Windows 原生安装启动器。生成器扫描该目录，并创建安装程序的源文件。构建生成的项目即可得到本地化 MSI，也可以生成独立的安装 EXE。

MSI 支持 **95 种安装程序区域设置**，包括英文基础 MSI 和 94 个嵌入式 Windows Installer 转换文件（MST）。安装 EXE 将完整 MSI 嵌入其中，无需再次压缩。它先显示语言选择对话框，再打开标准 Windows Installer 界面。

### 系统要求

- **安装应用程序：** 需要支持 Windows Installer 的 Windows。可以直接打开发布包，也可通过安装 EXE 或随附的语言启动器打开。
- **运行生成器：** 需要安装 .NET Framework 4.8 的 Windows，以及包含已构建 EXE 的应用程序输出文件夹。
- **构建生成的项目：** 需要带有 MSBuild 的 Visual Studio 或 Visual Studio Build Tools、应用所需的 .NET 工具，以及 WiX 4.0.5 项目的包还原。WiX 项目使用 WiX UI 扩展。
- **构建安装 EXE：** 安装 Visual Studio 的 **使用 C++ 的桌面开发**工作负载，包括适用于 Win32 的 MSVC 工具和 Windows SDK。MSI 构建使用 Windows PowerShell 处理本地化。

### 生成安装项目

1. 使用 **Release** 配置构建应用程序。将要随 MSI 分发的所有文件和子文件夹放入 Release 构建的输出目录。生成器会递归扫描该目录。
2. 提供 RTF 许可证。生成器默认在发布文件夹中查找 `license.rtf`。可用 `--licensefile` 指定其他文件，或用 `--localizedlicense en-US <path>` 显式指定英文许可证。
3. 运行生成器，请指定应用程序项目文件及 Release 构建输出目录的实际路径。如果输出包含目标框架或运行时子目录，这一点尤为重要。

下面的 PowerShell 示例使用现有应用程序、解决方案和德语许可证。如果只有英文 RTF，可以省略德语许可证参数。

```powershell
& 'C:\Tools\CreateMsiFromFolder.exe' `
    --releasedir 'C:\Work\SampleApp\SampleApp\bin\Release' `
    --outputdir 'C:\Work\SampleApp\SampleApp.Setup' `
    --startupproj 'C:\Work\SampleApp\SampleApp\SampleApp.csproj' `
    --solution 'C:\Work\SampleApp\SampleApp.sln' `
    --wixproj 'SampleApp.Setup.wixproj' `
    --wxsfile 'Product.wxs' `
    --applicationname 'Sample App' `
    --productname 'Sample App Professional' `
    --companyname 'Example Company' `
    --version '1.2.3' `
    --localizedlicense de-DE 'C:\Work\SampleApp\Licenses\German.rtf'
```

在 Visual Studio 中打开解决方案，选择 **Release** 并构建。新添加的安装项目会参与解决方案的 Release 构建。WiX 项目使用 x86，安装包启动器使用 Win32。凭借项目引用，MSBuild 会依次构建应用程序、MSI 和启动器。为了让生成器发现待打包文件，仍需提前构建一次应用程序。

如要直接构建生成的项目，请在解决方案目录中打开 Visual Studio 开发人员 PowerShell：

```powershell
msbuild .\SampleApp.Setup.Bundle\SampleApp.Setup.Bundle.vcxproj /restore /p:Configuration=Release /p:Platform=Win32
```

- MSI 输出到 `SampleApp.Setup\bin\x86\Release\SampleApp.Setup.msi`。
- EXE 输出到 `SampleApp.Setup.Bundle\bin\Win32\Release\SampleApp.Setup.Bundle.exe`。

资源编译器从安装项目的输出目录读取 MSI 并将其直接嵌入 EXE。

### 命令行选项

| 选项 | 含义和默认值 |
| --- | --- |
| `--releasedir <directory>` | 生成器要扫描的应用程序构建输出目录。默认为当前工作目录。其中至少需要一个 EXE，以便读取元数据。 |
| `--outputdir <directory>` | WiX 项目和生成源文件的目标目录。默认为启动时工作目录的父目录。 |
| `--startupproj <project>` | WiX 引用的应用程序项目。可指定路径或文件名。仅指定文件名时，可以引用同名相邻目录中的项目。省略时，生成器会尝试推断项目名称。 |
| `--wixproj <filename.wixproj>` | 安装项目文件名。默认为 `<startup-project>.Setup.wixproj`。去掉扩展名后的名称也用作 MSI 文件名的主体。 |
| `--wxsfile <filename.wxs>` | WiX 安装包源文件名。默认为 `<startup-project>.wxs`。 |
| `--bundleproject <name-or-path>`, `--bundleproj <name-or-path>` | C++ 安装启动器项目的名称或路径。默认在安装项目目录名和 WiX 项目基本名称后加上 `.Bundle`。仅指定名称时，它同时决定相邻目录和项目文件名。带目录的相对路径以当前工作目录为基准。 |
| `--solution <path.sln>` | 现有的 Visual Studio 解决方案。省略时先搜索应用程序项目目录，没有结果再搜索其父目录。找到多个结果时请明确指定。找不到解决方案也会生成项目。 |
| `--applicationname <name>` | 安装后的应用程序名称，用于目录和快捷方式标识符。默认为检测到的应用程序名称。 |
| `--productname <name>` | MSI 和启动器语言选择界面中的产品显示名称。默认为应用程序名称。 |
| `--companyname <name>` | 用于发布者目录和注册表项的制造商名称。默认使用 EXE 元数据中的制造商名称（如有）。 |
| `--version <version>` | MSI 产品版本。默认使用 EXE 元数据中的版本（如有）。 |
| `--guid <upgrade-code>` | 新建 WXS 的 MSI UpgradeCode。同一产品的后续版本应保留相同 GUID。省略时，在创建安装包源文件时生成新的 GUID。 |
| `--licensefile <path>`, `--licencefile <path>` | 默认 RTF 许可证。默认为 `license.rtf`。相对路径以发布文件夹为基准。 |
| `--localizedlicense <culture> <path>` | 指定区域设置的 RTF。每个翻译可重复使用此选项。相对路径以当前工作目录为基准。 |
| `--skippdb yes\|no` | 扫描输出时跳过新的 PDB 条目。默认为 `yes`。 |
| `--help`, `-?`, `/?` | 显示用法和许可证信息。 |
| `--license`, `--licence` | 显示许可证和用法信息。不带参数运行时也会显示。 |
| `--versioning yes\|no` | 当前可以识别该选项，但它不会改变生成的文件。请用 `--version` 指定 MSI 版本。 |

生成器从发布版 EXE 读取产品名称、制造商和版本。显式提供的值优先。它会创建缺少的项目及源文件、更新 WXS 版本并添加文件项。如果从构建输出目录中移除了文件，请检查 WXS 中是否还保留对应的文件项。即使源文件已经删除，已有的文件项仍会保留。

### 生成的文件与本地化构建

| 文件或目录 | 用途 |
| --- | --- |
| `<name>.wixproj` 和 `<source>.wxs` | WiX 项目和安装包源文件。WXS 默认使用安装目录选择界面，源文件中的注释介绍了如何改用功能树界面。 |
| `Localization\Product.*.wxl` | 各区域设置的文本及许可证 RTF 引用。 |
| `Licenses\` | 默认许可证及显式提供的译本副本。 |
| `Build\` | 用于语言数据库、字体排版、文本方向以及生成和验证转换的构建辅助工具。 |
| `InstallMsiLocalized.ps1` | 以最匹配 Windows 显示语言的可用语言启动 MSI。构建会将脚本放在 MSI 旁边。 |
| `TestMsiLanguages.cmd` | 逐个使用支持的区域设置打开 MSI 以便手动检查。默认使用 Release 输出中的 MSI，也可显式传入路径。 |
| `<name>.Bundle.vcxproj` 和 原生源文件 | 独立安装启动器，包含自己的 C++ 源文件、语言选择界面译文和对话框资源。 |

WiX 只在构建英文基础 MSI 时打包一次真实应用文件。它还从相同的包源构建使用占位文件的小型区域数据库，并通过比较这些数据库生成语言转换。嵌入之前，构建会将每个转换应用于完整基础 MSI 的副本进行验证。输入不变时可以复用语言数据库。

完整的 Windows Installer ICE 验证为可选项。需要运行时，请为 WiX 项目指定 `/t:Rebuild /p:SuppressValidation=false`。正常构建仍会应用并验证每个转换。

### 安装发布版本

- **安装 EXE：** 运行 `*_Setup_v<version>.exe` 并选择安装语言。初始选择优先匹配 Windows 显示语言。启动器将 MSI 解压到 `%LOCALAPPDATA%` 下的独立文件夹，运行 Windows Installer，并在退出时尝试删除文件和文件夹。Windows Installer 自行管理缓存和卸载注册信息。
- **自动选择 MSI 语言：** 将 `InstallMsiLocalized_v<version>.ps1` 或 `InstallMsiLocalized_v<version>.cmd` 放在同版本 MSI 旁边。显式传入的 MSI 路径优先。
- **指定 MSI 语言：** 直接打开 MSI 可使用英文界面，也可将嵌入式转换传给 Windows Installer。例如，德语转换的选择器是 `1031`：

```powershell
msiexec.exe /i ".\CreateMsiFromFolder_v1.2.3.msi" "TRANSFORMS=:1031.mst"
```

开头的冒号指示 Windows Installer 从 MSI 内部读取转换。下表列出了选择器。美国英语直接使用基础 MSI。

### 支持的安装程序区域设置

此列表适用于安装程序界面。应用程序自身的翻译由应用程序提供。每个区域设置都可以使用单独的许可证 RTF。在新生成的项目中，没有提供译本的区域设置会使用英文 RTF。如果某条安装程序文本缺失，WiX 可以使用同一回退组中的另一种区域设置。

| 安装程序语言 | 区域设置标记 | 嵌入式 MST 选择器 |
| --- | --- | --- |
| 南非荷兰语 | `af-ZA` | `1078` |
| 阿尔巴尼亚语 | `sq-AL` | `1052` |
| 阿姆哈拉语 | `am-ET` | `1118` |
| 阿拉伯语 | `ar-SA` | `1025` |
| 亚美尼亚语 | `hy-AM` | `1067` |
| 阿萨姆语 | `as-IN` | `1101` |
| 阿塞拜疆语（拉丁字母） | `az-Latn-AZ` | `1068` |
| 白俄罗斯语 | `be-BY` | `1059` |
| 孟加拉语 | `bn-BD` | `2117` |
| 波斯尼亚语（拉丁字母） | `bs-Latn-BA` | `5146` |
| 保加利亚语 | `bg-BG` | `1026` |
| 缅甸语 | `my-MM` | `1109` |
| 加泰罗尼亚语 | `ca-ES` | `1027` |
| 中部库尔德语 | `ku-Arab-IQ` | `1170` |
| 简体中文 | `zh-CN` | `2052` |
| 繁体中文 | `zh-TW` | `1028` |
| 克罗地亚语 | `hr-HR` | `1050` |
| 捷克语 | `cs-CZ` | `1029` |
| 丹麦语 | `da-DK` | `1030` |
| 达里语 | `fa-AF` | `1164` |
| 荷兰语 | `nl-NL` | `1043` |
| 宗卡语 | `dz-BT` | `3153` |
| 英语（美国） | `en-US` | 基础 MSI |
| 世界语 | `eo` | `eo` |
| 爱沙尼亚语 | `et-EE` | `1061` |
| 菲律宾语 | `fil-PH` | `1124` |
| 芬兰语 | `fi-FI` | `1035` |
| 法语 | `fr-FR` | `1036` |
| 格鲁吉亚语 | `ka-GE` | `1079` |
| 德语 | `de-DE` | `1031` |
| 希腊语 | `el-GR` | `1032` |
| 豪萨语（拉丁字母） | `ha-Latn-NG` | `1128` |
| 希伯来语 | `he-IL` | `1037` |
| 印地语 | `hi-IN` | `1081` |
| 匈牙利语 | `hu-HU` | `1038` |
| 冰岛语 | `is-IS` | `1039` |
| 伊博语 | `ig-NG` | `1136` |
| 印度尼西亚语 | `id-ID` | `1057` |
| 爱尔兰语 | `ga-IE` | `2108` |
| 意大利语 | `it-IT` | `1040` |
| 日语 | `ja-JP` | `1041` |
| 卡纳达语 | `kn-IN` | `1099` |
| 哈萨克语 | `kk-KZ` | `1087` |
| 高棉语 | `km-KH` | `1107` |
| 卢旺达语 | `rw-RW` | `1159` |
| 韩语 | `ko-KR` | `1042` |
| 吉尔吉斯语 | `ky-KG` | `1088` |
| 老挝语 | `lo-LA` | `1108` |
| 拉丁语 | `la` | `118` |
| 拉脱维亚语 | `lv-LV` | `1062` |
| 林加拉语 | `ln-CD` | `ln-CD` |
| 立陶宛语 | `lt-LT` | `1063` |
| 马其顿语 | `mk-MK` | `1071` |
| 马来语 | `ms-MY` | `1086` |
| 马拉雅拉姆语 | `ml-IN` | `1100` |
| 马耳他语 | `mt-MT` | `1082` |
| 毛利语 | `mi-NZ` | `1153` |
| 马拉地语 | `mr-IN` | `1102` |
| 蒙古语 | `mn-MN` | `1104` |
| 尼泊尔语 | `ne-NP` | `1121` |
| 挪威语（书面挪威语） | `nb-NO` | `1044` |
| 奥迪亚语 | `or-IN` | `1096` |
| 普什图语 | `ps-AF` | `1123` |
| 波斯语 | `fa-IR` | `1065` |
| 波兰语 | `pl-PL` | `1045` |
| 葡萄牙语（巴西） | `pt-BR` | `1046` |
| 葡萄牙语（葡萄牙） | `pt-PT` | `2070` |
| 旁遮普语（古木基字母，印度） | `pa-IN` | `1094` |
| 旁遮普语（沙木基字母，巴基斯坦） | `pa-Arab-PK` | `2118` |
| 克丘亚语 | `quz-PE` | `3179` |
| 罗马尼亚语 | `ro-RO` | `1048` |
| 俄语 | `ru-RU` | `1049` |
| 梵语 | `sa-IN` | `1103` |
| 塞尔维亚语（拉丁字母） | `sr-Latn-RS` | `9242` |
| 信德语（阿拉伯字母） | `sd-Arab` | `31833` |
| 斯洛伐克语 | `sk-SK` | `1051` |
| 斯洛文尼亚语 | `sl-SI` | `1060` |
| 索马里语 | `so-SO` | `1143` |
| 西班牙语（国际排序） | `es-ES` | `3082` |
| 斯瓦希里语 | `sw-KE` | `1089` |
| 瑞典语 | `sv-SE` | `1053` |
| 塔吉克语（西里尔字母） | `tg-Cyrl-TJ` | `1064` |
| 泰米尔语 | `ta-IN` | `1097` |
| 泰语 | `th-TH` | `1054` |
| 藏语 | `bo-CN` | `1105` |
| 提格里尼亚语 | `ti-ET` | `1139` |
| 土耳其语 | `tr-TR` | `1055` |
| 土库曼语 | `tk-TM` | `1090` |
| 乌克兰语 | `uk-UA` | `1058` |
| 乌尔都语 | `ur-PK` | `1056` |
| 维吾尔语 | `ug-CN` | `1152` |
| 乌兹别克语（拉丁字母） | `uz-Latn-UZ` | `1091` |
| 越南语 | `vi-VN` | `1066` |
| 沃洛夫语 | `wo-SN` | `1160` |
| 约鲁巴语 | `yo-NG` | `1130` |

### 构建 CreateMsiFromFolder 本身

在 Visual Studio 中打开 `CreateMsiFromFolder.sln`。解决方案包含 .NET Framework 生成器、WiX 安装项目、语言选择界面项目，以及不进行额外压缩的原生安装包启动器。使用 **Release** 构建。GitHub Actions 发布工作流会构建 MSI，在 `main` 上有签名凭据时对 MSI 签名，将其嵌入原生安装包并对 EXE 单独签名。工作流发布带版本号的安装程序和启动器。

### 许可证

CreateMsiFromFolder 按 MIT 许可证发布。提供给生成器的 RTF 文件描述被打包应用程序的许可证。
