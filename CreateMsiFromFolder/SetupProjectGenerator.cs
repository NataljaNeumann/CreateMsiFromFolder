using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;

namespace CreateMsiFromFolder
{
    //*******************************************************************************************************
    /// <summary>
    /// Creates missing setup sources from the same templates used by the repository's MSI build.
    /// </summary>
    //*******************************************************************************************************
    internal static class SetupProjectGenerator
    {
        //===================================================================================================
        /// <summary>
        /// Manifest resource prefix shared by the embedded setup templates.
        /// </summary>
        private const string c_strTemplatePrefix = "SetupTemplate/";

        //===================================================================================================
        /// <summary>
        /// Culture of the base MSI and the default license.
        /// </summary>
        private const string c_strEnglishCulture = "en-US";

        //===================================================================================================
        /// <summary>
        /// Assembly containing the project, localization, and build-script templates.
        /// </summary>
        private static readonly Assembly c_oTemplates = typeof(SetupProjectGenerator).Assembly;

        //===================================================================================================
        /// <summary>
        /// Writes setup sources, stages the supplied licenses, and leaves payload authoring to
        /// Program.GenerateWxsFileContent. An explicit localized license also updates its WXL.
        /// </summary>
        /// <param name="strOutputDir">Setup project directory. It also serves as the base for staged
        /// licenses and generated build helpers.</param>
        /// <param name="strWixProjectFile">Filename, including the .wixproj extension, 
        /// of the setup project.</param>
        /// <param name="strWxsFile">Filename, including the .wxs extension, 
        /// of the package source.</param>
        /// <param name="strStartupProject">Application project filename or path.
        /// The project basename is used in the WiX TargetDir variable.</param>
        /// <param name="strProductName">Display name of the MSI package and its main feature.</param>
        /// <param name="strApplicationName">Application name used for folders, WiX identifiers,
        /// and launcher lookup.</param>
        /// <param name="strCompanyName">MSI manufacturer name used also in the publisher folder
        /// and registry key.</param>
        /// <param name="strVersion">Version written into a newly generated MSI package source.</param>
        /// <param name="strUpgradeCode">Upgrade code identifying releases of the same product.</param>
        /// <param name="strDefaultLicense">Path to the default RTF copied when no English license
        /// is staged.</param>
        /// <param name="oLocalizedLicenses">RTF paths keyed by primary installer culture.
        /// An en-US entry overrides the default English license.</param>
        /// <exception cref="ArgumentException">A project filename is invalid
        /// or a license culture is unsupported.</exception>
        /// <exception cref="FileNotFoundException">A supplied license path does not 
        /// identify an existing file.</exception>
        //===================================================================================================
        internal static void CreateMissingFiles(
            string strOutputDir,
            string strWixProjectFile,
            string strWxsFile,
            string strStartupProject,
            string strProductName,
            string strApplicationName,
            string strCompanyName,
            string strVersion,
            string strUpgradeCode,
            string strDefaultLicense,
            IDictionary<string, string> oLocalizedLicenses
            )
        {
            ValidateFilename(strWixProjectFile, ".wixproj");
            ValidateFilename(strWxsFile, ".wxs");

            XDocument oProject = ReadXml("CreateMsiFromFolder.Setup.wixproj");
            XElement oProperties = oProject.Root.Element("PropertyGroup");

            // The setup filename determines the MSI basename. The startup filename
            // determines the WiX TargetDir variable used for the application's files.
            string strOutputName = Path.GetFileNameWithoutExtension(strWixProjectFile);
            string strStartupName = Path.GetFileNameWithoutExtension(strStartupProject);
            string strProjectReference = ResolveProjectReference(strOutputDir, strStartupProject);

            // Each group produces one MSI for its primary culture. Later entries are WiX fallbacks.
            string[] astrCultures = oProperties.Element("MsiLanguageGroups").Value.Split(';')
                .Select(strGroup => strGroup.Split(',')[0]).ToArray();

            // Validate every override before creating or replacing any file.
            foreach (KeyValuePair<string, string> oLicense in oLocalizedLicenses)
            {
                if (!astrCultures.Contains(oLicense.Key, StringComparer.OrdinalIgnoreCase))
                {
                    throw new ArgumentException("Unsupported installer license culture: " + oLicense.Key);
                }

                if (!File.Exists(oLicense.Value))
                {
                    throw new FileNotFoundException("Localized license file not found: " + oLicense.Value);
                }
            }

            Directory.CreateDirectory(strOutputDir);
            foreach (string strCulture in astrCultures)
            {
                // Explicit overrides replace the staged RTF. The default only fills a missing English RTF.
                string strLicense;
                if (oLocalizedLicenses.TryGetValue(strCulture, out strLicense))
                {
                    CopyLicense(strLicense, 
                        Path.Combine(strOutputDir, LicenseResourcePath(strCulture)), true);
                }
                else if (strCulture.Equals(c_strEnglishCulture))
                {
                    CopyLicense(strDefaultLicense, 
                        Path.Combine(strOutputDir, LicenseResourcePath(strCulture)), false);
                }

                // WXL template filenames use lowercase culture tags, while staged RTF
                // filenames use the primary culture as written in the project.
                string strWxl = "Localization/Product." + strCulture.ToLowerInvariant() + ".wxl";
                string strDestination = Path.Combine(strOutputDir, strWxl);

                bool bExistingWxl = File.Exists(strDestination);
                bool bExplicitLicense = oLocalizedLicenses.ContainsKey(strCulture);
                bool bNewEnglishFallback = oLocalizedLicenses.ContainsKey(c_strEnglishCulture);

                // Keep existing WXL files unless an explicit license could change their RTF reference.
                if (bExistingWxl && !bExplicitLicense && !bNewEnglishFallback)
                {
                    continue;
                }

                XDocument oLocalization = bExistingWxl ? XDocument.Load(strDestination) : ReadXml(strWxl);
                if (bExistingWxl && !bExplicitLicense)
                {
                    // Redirect only the repository template's original English fallback.
                    // Preserve existing WXL entries that already point at their own license.
                    XElement oExistingLicense = GetLocalizationString(oLocalization, "LicenseRtf");

                    if ((string)oExistingLicense?.Attribute("Value") != "license.rtf")
                    {
                        continue;
                    }
                }

                if (!bExistingWxl)
                {
                    SetLocalizationString(oLocalization, "ShortcutName", Program.SplitCamelCase(strApplicationName));
                }

                // Use a single shared English RTF for cultures without their own staged file.
                bool bHasLocalizedLicense = 
                    File.Exists(Path.Combine(strOutputDir, LicenseResourcePath(strCulture)));

                SetLocalizationString(oLocalization, "LicenseRtf",
                    LicenseResourcePath(bHasLocalizedLicense ? strCulture : c_strEnglishCulture));

                SaveXml(oLocalization, strDestination);
            }

            // Copy helpers verbatim so generated builds share fixes with the repository's own build.
            foreach (string strResource in c_oTemplates.GetManifestResourceNames())
            {
                if (!strResource.StartsWith(c_strTemplatePrefix + "Build/", StringComparison.Ordinal))
                {
                    continue;
                }

                string strDestination = Path.Combine(strOutputDir, strResource.Substring(c_strTemplatePrefix.Length));

                WriteMissing(strDestination, () =>
                {
                    // Copy the original bytes to preserve script encodings and line endings.
                    using (Stream oSource = c_oTemplates.GetManifestResourceStream(strResource))
                    using (FileStream oDestination = File.Create(strDestination))
                        oSource.CopyTo(oDestination);
                });
            }

            string strLauncherPath = Path.Combine(strOutputDir, "InstallMsiLocalized.ps1");
            WriteMissing(strLauncherPath, () =>
            {
                using (var oReader = new StreamReader(OpenTemplate("InstallMsiLocalized.ps1")))
                {
                    // MSI lookup paths are single-quoted PowerShell literals in the template.
                    string strLauncher = oReader.ReadToEnd()
                        .Replace("CreateMsiFromFolder.Setup.msi", strOutputName.Replace("'", "''") + ".msi")
                        .Replace("CreateMsiFromFolder_v*.msi", strApplicationName.Replace("'", "''") + "_v*.msi");

                    // The BOM lets Windows PowerShell recognize UTF-8 even for non-ASCII names.
                    File.WriteAllText(strLauncherPath, strLauncher, new System.Text.UTF8Encoding(true));
                }
            });

            string strTestScriptPath = Path.Combine(strOutputDir, "TestMsiLanguages.cmd");
            WriteMissing(strTestScriptPath, () =>
            {
                using (StreamReader oReader = 
                    new StreamReader(OpenTemplate("TestMsiLanguages.cmd")))
                {
                    // The generated script sits in the setup project directory. Double percent
                    // signs in the filename so CMD treats them as literal characters.
                    string strDefaultMsi = @"%~dp0bin\x86\Release\" + strOutputName.Replace("%", "%%") + ".msi";
                    string strTestScript = oReader.ReadToEnd()
                        .Replace(@"%~dp0CreateMsiFromFolder.Setup\bin\x86\Release\CreateMsiFromFolder.Setup.msi", strDefaultMsi);
                    File.WriteAllText(strTestScriptPath, strTestScript, new System.Text.UTF8Encoding(false));
                }
            });

            string strProjectPath = Path.Combine(strOutputDir, strWixProjectFile);
            WriteMissing(strProjectPath, () =>
            {
                // Keep the template's build targets and point them at this project's names and inputs.
                oProperties.SetElementValue("OutputName", strOutputName);
                oProperties.SetElementValue("InstallerSource", strWxsFile);
                oProperties.SetElementValue("PayloadProjectName", strStartupName);

                // Generated projects resolve staged license resources from their own directory.
                oProperties.SetElementValue("ApplicationDirectory", ".");

                XElement oApplicationReference = oProject.Root.Descendants("ProjectReference").Single();

                oApplicationReference.SetAttributeValue("Include", strProjectReference);

                UseApplicationDefaultPlatform(oApplicationReference);

                oProject.Root.Descendants("_MsiLicenseSource").Single()
                    .SetAttributeValue("Include", @"Licenses\*.rtf");

                SaveXml(oProject, strProjectPath);
            });

            // Older generated setup projects already have the reference, but standalone
            // builds inherited the MSI's x86 platform even for AnyCPU applications.
            XDocument oExistingSetup = XDocument.Load(strProjectPath, LoadOptions.PreserveWhitespace);
            if (".".Equals((string)oExistingSetup.Root.Descendants("ApplicationDirectory").FirstOrDefault()))
            {
                XElement oApplicationReference = 
                    oExistingSetup.Root.Descendants("ProjectReference")
                    .FirstOrDefault(o => strProjectReference.Equals((string)o.Attribute("Include")) );

                if (oApplicationReference != null && 
                    UseApplicationDefaultPlatform(oApplicationReference))
                {
                    oExistingSetup.Save(strProjectPath, SaveOptions.DisableFormatting);
                }
            }

            string strSourcePath = Path.Combine(strOutputDir, strWxsFile);
            WriteMissing(strSourcePath, () =>
            {
                // Set values through XML attributes so the writer escapes product and company names.
                XDocument oSource = ReadXml("Product.wxs");
                XNamespace oNamespace = oSource.Root.Name.Namespace;
                XElement oPackage = oSource.Root.Element(oNamespace + "Package");

                oPackage.SetAttributeValue("Name", strProductName);
                oPackage.SetAttributeValue("Manufacturer", strCompanyName);
                oPackage.SetAttributeValue("Version", strVersion);
                oPackage.SetAttributeValue("UpgradeCode", strUpgradeCode);

                SetDirectoryName(oPackage, oNamespace, "PublisherFolder", strCompanyName);
                SetDirectoryName(oPackage, oNamespace, "INSTALLFOLDER", strApplicationName);
                SetDirectoryName(oPackage, oNamespace, "WindowsMenuFolder", strApplicationName);

                XNamespace oUiNamespace = oSource.Root.GetNamespaceOfPrefix("ui");
                oPackage.Element(oUiNamespace + "WixUI").AddAfterSelf(
                    new XComment(" Use this instead of WixUI_InstallDir if you need feature"+
                                " selection: <ui:WixUI Id=\"WixUI_FeatureTree\" /> "));

                // Keep the entry points used by the payload generator. Remove the template's
                // application files, PATH edit, payload component reference and shortcuts.
                oPackage.Elements(oNamespace + "DirectoryRef")
                    .Single(o => "INSTALLFOLDER".Equals((string)o.Attribute("Id")))
                    .RemoveNodes();

                XElement oShortcuts = oPackage.Descendants(oNamespace + "Component")
                    .Single(o => "WindowsMenuShortcuts".Equals((string)o.Attribute("Id")));

                oShortcuts.Elements(oNamespace + "Shortcut").Remove();

                // Give this product its own shortcut component identity and registry key path.
                oShortcuts.SetAttributeValue("Guid", Guid.NewGuid().ToString("D").ToUpperInvariant());

                oShortcuts.Element(oNamespace + "RegistryValue").SetAttributeValue("Key",
                    @"Software\" + strCompanyName + "\\" + strApplicationName);

                XElement oFeature = oPackage.Element(oNamespace + "Feature");
                oFeature.SetAttributeValue("Id", Program.MakeId(strApplicationName));
                oFeature.SetAttributeValue("Title", strProductName);
                oFeature.SetAttributeValue("AllowAbsent", "no");
                oFeature.SetAttributeValue("AllowAdvertise", "no");
                oFeature.SetAttributeValue("ConfigurableDirectory", "INSTALLFOLDER");

                // Keep the shortcut component linked and let payload generation add the file components.
                oFeature.Elements(oNamespace + "ComponentRef")
                    .Where(o => (string)o.Attribute("Id") != "WindowsMenuShortcuts")
                    .Remove();

                SaveXml(oSource, strSourcePath);
            });
        }

        //===================================================================================================
        /// <summary>
        /// Creates a native bundle project and its local launcher sources.
        /// </summary>
        /// <param name="strMsiDirectory">Absolute path to the WiX project directory.</param>
        /// <param name="strWixProjectFile">WiX project filename, including .wixproj. 
        /// Its basename determines the MSI filename and the default bundle project name.</param>
        /// <param name="strBundleProject">Optional bare name or qualified path. A bare name selects a 
        /// sibling directory, while a qualified relative path is resolved from the current directory.</param>
        /// <param name="strProductName">Product name inserted into the initial and localized 
        /// language-picker captions.</param>
        /// <returns>Absolute path of the generated or existing C++ project.</returns>
        //===================================================================================================
        internal static string CreateBundleProject(
            string strMsiDirectory, string strWixProjectFile, string strBundleProject, string strProductName)
        {
            string strMsiName = Path.GetFileNameWithoutExtension(strWixProjectFile);
            string strBundlePath;

            if (string.IsNullOrEmpty(strBundleProject))
            {
                // Derive the folder and the project filename independently. 
                // Their MSI counterparts can have different names.
                var oMsiDirectory = new DirectoryInfo(strMsiDirectory);

                if (oMsiDirectory.Parent == null)
                {
                    throw new ArgumentException(
                        "Specify --bundleproject when the MSI project directory is a drive root.");
                }

                strBundlePath = Path.Combine(
                    oMsiDirectory.Parent.FullName, 
                    oMsiDirectory.Name + ".Bundle",
                    strMsiName + ".Bundle.vcxproj");
            }
            else
            {
                // A bare name defines both the sibling directory and the project filename.
                string strFilename = Path.GetFileName(strBundleProject);

                if (!strFilename.EndsWith(".vcxproj", StringComparison.OrdinalIgnoreCase))
                {
                    strFilename += ".vcxproj";
                }

                ValidateFilename(strFilename, ".vcxproj");

                string strDirectory = Path.GetDirectoryName(strBundleProject);

                if (string.IsNullOrEmpty(strDirectory))
                {
                    strDirectory = Path.Combine(Path.GetDirectoryName(strMsiDirectory),
                        Path.GetFileNameWithoutExtension(strFilename));
                }

                strBundlePath = Path.GetFullPath(Path.Combine(strDirectory, strFilename));
            }

            string strBundleDirectory = Path.GetDirectoryName(strBundlePath);

            // Use one relative setup path for both the build reference and the resource input.
            Uri oBundleUri = new Uri(strBundleDirectory + Path.DirectorySeparatorChar);

            Uri oMsiUri = new Uri(strMsiDirectory.TrimEnd(
                    Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar);

            Uri oRelativeUri = oBundleUri.MakeRelativeUri(oMsiUri);

            string strMsiBase = oRelativeUri.IsAbsoluteUri ? strMsiDirectory :
                Uri.UnescapeDataString(oRelativeUri.ToString()).Replace('/', Path.DirectorySeparatorChar);
 
            string strWixReference = Path.Combine(strMsiBase, strWixProjectFile);
            string strMsiFilename = strMsiName + ".msi";
 
            // The product name becomes a C++ string argument, 
            // while the localized caption remains a separate format argument.
            string strProductLiteral = strProductName
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", " ")
                .Replace("\n", " ");

            // These are the only native sources needed by the standalone launcher.
            foreach (string strSource in new[] 
                { "BundleLanguageUi.cpp", 
                  "BundleLanguageUi.rc",
                  "BundleLanguageDialogText.h",
                  "MsiLauncher.inl" })
            {
                string strDestination = Path.Combine(strBundleDirectory, strSource);

                WriteMissing(strDestination, () =>
                {
                    using (var oReader = new StreamReader(OpenTemplate("Bundle/" + strSource)))
                    {
                        string strContents = oReader.ReadToEnd();
                        if (strSource.Equals("BundleLanguageUi.cpp"))
                        {
                            strContents = strContents.Replace("L\"CreateMsiFromFolder - %ls\", pTranslation->pwszTitle",
                                "L\"%ls - %ls\", L\"" + strProductLiteral + "\", pTranslation->pwszTitle");
                        }
                        else if (strSource == "BundleLanguageUi.rc")
                        {
                            strContents = strContents.Replace("CreateMsiFromFolder - Setup language",
                                strProductName.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + " - Setup language");
                        }
                        else if (strSource == "MsiLauncher.inl")
                        {
                            // Use the generated MSI identity for both the extracted filename and its temporary directory prefix.
                            strContents = strContents.Replace("CreateMsiFromFolder.Setup.msi", strMsiFilename)
                                .Replace("L\"CreateMsiFromFolder-\"", "L\"" + strMsiName + "-\"");
                        }

                        // RC accepts UTF-16 resources, and MSVC detects UTF-8 C++ files via the BOM.
                        File.WriteAllText(strDestination, strContents,
                            strSource == "BundleLanguageUi.rc" ? System.Text.Encoding.Unicode : new System.Text.UTF8Encoding(true));
                    }
                });
            }

            WriteMissing(strBundlePath, () =>
            {
                XDocument oProject = ReadXml("Bundle/CreateMsiFromFolder.MsiBundleUncompressed.vcxproj");
                XNamespace oNamespace = oProject.Root.Name.Namespace;

                // Assign a project instance GUID when creating the file. Subsequent runs reuse the saved project.
                oProject.Descendants(oNamespace + "ProjectGuid").Single().Value = Guid.NewGuid().ToString("B").ToUpperInvariant();
                oProject.Descendants(oNamespace + "AdditionalIncludeDirectories").Remove();

                // The repository project shares sources with sibling projects. The generated project compiles local copies.
                foreach (XAttribute oInclude in oProject
                    .Descendants()
                    .Attributes("Include")
                    .Where(o => o.Value.StartsWith("$(MSBuildThisFileDirectory)", StringComparison.Ordinal)))
                {
                    oInclude.Value = Path.GetFileName(oInclude.Value);
                }

                oProject.Descendants(oNamespace + "ClInclude").Single().Parent.Add(
                    new XElement(oNamespace + "ClInclude", 
                        new XAttribute("Include", "BundleLanguageDialogText.h")));

                // Anchor the resource input at the bundle project directory so RC can open the MSI regardless of its working directory.
                string strResourceBase = Path.IsPathRooted(strMsiBase) ? strMsiBase :
                    Path.Combine("$(MSBuildProjectDirectory)", strMsiBase);

                oProject.Descendants(oNamespace + "LocalizedMsi").Single().Value =
                    Path.Combine(strResourceBase, @"bin\x86\$(Configuration)", strMsiFilename);

                AddBundleSetupReference(oProject, strWixReference, strBundleDirectory);

                SaveXml(oProject, strBundlePath);
            });

            // Repair bundles generated before build references were emitted, retaining files
            // and user settings in the existing project.
            XDocument oExistingProject = XDocument.Load(strBundlePath, LoadOptions.PreserveWhitespace);

            if (AddBundleSetupReference(oExistingProject, strWixReference, strBundleDirectory))
            {
                oExistingProject.Save(strBundlePath, SaveOptions.DisableFormatting);
            }

            return strBundlePath;
        }

        //===================================================================================================
        /// <summary>
        /// Adds a build-only reference from the Win32 launcher to the x86 WiX project.
        /// </summary>
        /// <param name="oProject">Bundle project to update.</param>
        /// <param name="strWixReference">Path to the WiX project, either absolute or relative 
        /// to the bundle directory.</param>
        /// <param name="strBundleDirectory">Base directory used to normalize the requested 
        /// and existing project references for comparison.</param>
        /// <returns>Whether a new reference was added.</returns>
        //===================================================================================================
        private static bool AddBundleSetupReference(
            XDocument oProject, 
            string strWixReference, 
            string strBundleDirectory
            )
        {
            XNamespace oNamespace = oProject.Root.Name.Namespace;
            string strSetupPath = Path.GetFullPath(Path.Combine(strBundleDirectory, strWixReference));

            // Compare Windows paths so an existing absolute or relative reference to the same project is retained.
            if (oProject.Descendants(oNamespace + "ProjectReference").Any(o =>
                string.Equals(Path.GetFullPath(
                        Path.Combine(strBundleDirectory, (string)o.Attribute("Include") ?? "")),
                    strSetupPath, 
                    StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }

            // The RC target reads LocalizedMsi directly. The project reference only builds it.
            // Map the Win32 launcher to the WiX x86 build and disable linking and copy-local for the MSI.
            oProject.Root.Elements(oNamespace + "Import").Last().AddBeforeSelf(
                new XText(Environment.NewLine + "  "),
                new XElement(oNamespace + "ItemGroup",
                    new XElement(oNamespace + "ProjectReference", new XAttribute("Include", strWixReference),
                        new XElement(oNamespace + "SetPlatform", "Platform=x86"),
                        new XElement(oNamespace + "ReferenceOutputAssembly", "false"),
                        new XElement(oNamespace + "LinkLibraryDependencies", "false"),
                        new XElement(oNamespace + "Private", "false"))),
                new XText(Environment.NewLine + "  "));

            return true;
        }

        //===================================================================================================
        /// <summary>
        /// Keeps the application project on its own platform outside a solution mapping.
        /// </summary>
        /// <param name="oReference">WiX reference to the application project. Existing platform or property-removal metadata takes precedence.</param>
        /// <returns>Whether the standalone platform rule was added.</returns>
        //===================================================================================================
        private static bool UseApplicationDefaultPlatform(XElement oReference)
        {
            if (oReference.Element("SetPlatform") != null ||
                oReference.Attribute("SetPlatform") != null ||
                oReference.Element("GlobalPropertiesToRemove") != null || 
                oReference.Attribute("GlobalPropertiesToRemove") != null)
            {
                return false;
            }

            // Drop the installer's x86 platform when building outside a solution mapping.
            // A standalone application build can then choose its own default, such as AnyCPU.
            oReference.Add(
                new XElement("GlobalPropertiesToRemove",
                    new XAttribute("Condition", "'$(CurrentSolutionConfigurationContents)' == ''"), "Platform"));

            return true;
        }

        //===================================================================================================
        /// <summary>
        /// A bare startup-project name keeps the historical sibling-directory convention.
        /// An explicitly supplied path can point to a different project layout.
        /// </summary>
        /// <param name="strOutputDir">Setup project directory used for relative paths that do not resolve from the current directory.</param>
        /// <param name="strStartupProject">Absolute path, caller-relative path, or bare filename of an application project in its usual sibling directory.</param>
        /// <returns>The path to write into the WiX ProjectReference element.</returns>
        //===================================================================================================
        internal static string ResolveProjectReference(
            string strOutputDir, 
            string strStartupProject
            )
        {
            // An existing command-line path is relative to the caller's working directory.
            if (File.Exists(strStartupProject))
            {
                return Path.GetFullPath(strStartupProject);
            }

            // A bare filename also supports the historical neighboring project convention.
            if (strStartupProject.Equals(Path.GetFileName(strStartupProject)))
            {
                return Path.Combine("..", Path.GetFileNameWithoutExtension(strStartupProject), strStartupProject);
            }

            return Path.IsPathRooted(strStartupProject)
                ? strStartupProject
                : Path.GetFullPath(Path.Combine(strOutputDir, strStartupProject));
        }

        //===================================================================================================
        /// <summary>
        /// Requires a nonempty filename with the expected extension.
        /// </summary>
        /// <param name="strFilename">Candidate filename without directory segments.</param>
        /// <param name="strExtension">Required extension, including the leading period.</param>
        /// <exception cref="ArgumentException">The filename is empty, contains invalid characters, or has the wrong extension.</exception>
        //===================================================================================================
        private static void ValidateFilename(
            string strFilename, 
            string strExtension
            )
        {
            // Accept extension casing used by the caller while rejecting directory separators.
            if (string.IsNullOrWhiteSpace(strFilename) || 
                strFilename.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || 
                !string.Equals(Path.GetExtension(strFilename), strExtension, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Expected a " + strExtension + " filename: " + strFilename);
            }
        }

        //===================================================================================================
        /// <summary>
        /// Builds the path of a culture's staged RTF within the setup project.
        /// </summary>
        /// <param name="strCulture">Primary installer culture used as the filename stem.</param>
        /// <returns>The project-relative path used by the WXL LicenseRtf entry.</returns>
        //===================================================================================================
        private static string LicenseResourcePath(
            string strCulture
            )
        {
            return Path.Combine("Licenses", strCulture + ".rtf");
        }

        //===================================================================================================
        /// <summary>
        /// Stages an RTF in the setup project.
        /// </summary>
        /// <param name="strSource">Path to the supplied RTF.</param>
        /// <param name="strDestination">Path to the staged copy.</param>
        /// <param name="bOverwrite">Whether to replace an existing staged copy.</param>
        //===================================================================================================
        private static void CopyLicense(
            string strSource, 
            string strDestination, 
            bool bOverwrite
            )
        {
            // The caller can supply a file that is already staged at the destination.
            if (string.Equals(Path.GetFullPath(strSource), Path.GetFullPath(strDestination), StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // The license directory may be missing on the first run or after a partial cleanup.
            Directory.CreateDirectory(Path.GetDirectoryName(strDestination));

            if (bOverwrite || !File.Exists(strDestination))
            {
                File.Copy(strSource, strDestination, bOverwrite);
            }
        }

        //===================================================================================================
        /// <summary>
        /// Adds or updates a WiX localization string in a WXL document.
        /// </summary>
        /// <param name="oDocument">WXL document to modify.</param>
        /// <param name="strId">WiX string identifier.</param>
        /// <param name="strValue">Value to assign to the string.</param>
        //===================================================================================================
        private static void SetLocalizationString(
            XDocument oDocument, 
            string strId, 
            string strValue
            )
        {
            XElement oString = GetLocalizationString(oDocument, strId);

            if (oString == null)
            {
                // New entries use the same WiX localization namespace as the document root.
                oString = new XElement(oDocument.Root.Name.Namespace + "String", new XAttribute("Id", strId));
                oDocument.Root.Add(oString);
            }

            oString.SetAttributeValue("Value", strValue);
        }

        //===================================================================================================
        /// <summary>
        /// Finds a WXL string by its exact identifier in the document's namespace.
        /// </summary>
        /// <param name="oDocument">WXL document to search.</param>
        /// <param name="strId">WiX string identifier to match.</param>
        /// <returns>The matching String element, or <see langword="null"/> if absent.</returns>
        /// <exception cref="InvalidOperationException">The identifier occurs more than once.</exception>
        //===================================================================================================
        private static XElement GetLocalizationString(
            XDocument oDocument,
            string strId
            )
        {
            return oDocument.Root.Elements(oDocument.Root.Name.Namespace + "String")
                .SingleOrDefault(o => strId.Equals((string)o.Attribute("Id")) );
        }

        //===================================================================================================
        /// <summary>
        /// Sets the name of a directory identified by its WiX ID.
        /// </summary>
        /// <param name="oPackage">Package element containing the directory tree.</param>
        /// <param name="oNamespace">WiX source namespace used by the Directory elements.</param>
        /// <param name="strId">Exact ID of the Directory element to update.</param>
        /// <param name="strName">Directory name to write into the package source.</param>
        /// <exception cref="InvalidOperationException">The ID does not identify exactly one directory.</exception>
        //===================================================================================================
        private static void SetDirectoryName(
            XElement oPackage, 
            XNamespace oNamespace, 
            string strId, 
            string strName
            )
        {
            oPackage.Descendants(oNamespace + "Directory")
                .Single(o => strId.Equals((string)o.Attribute("Id")) )
                .SetAttributeValue("Name", strName);
        }

        //===================================================================================================
        /// <summary>
        /// Opens a setup template embedded in the generator assembly.
        /// </summary>
        /// <param name="strName">Template name relative to the manifest resource prefix.</param>
        /// <returns>A readable stream that the caller must dispose.</returns>
        /// <exception cref="InvalidOperationException">The assembly does not contain the requested template.</exception>
        //===================================================================================================
        private static Stream OpenTemplate(
            string strName
            )
        {
            // Retain the requested template name in the diagnostic if the resource is missing.
            Stream oStream = c_oTemplates.GetManifestResourceStream(c_strTemplatePrefix + strName);

            if (oStream == null)
            {
                throw new InvalidOperationException("Missing embedded setup template: " + strName);
            }

            return oStream;
        }

        //===================================================================================================
        /// <summary>
        /// Loads an embedded XML template into a document for editing.
        /// </summary>
        /// <param name="strName">Template name relative to the manifest resource prefix.</param>
        /// <returns>The parsed XML document.</returns>
        //===================================================================================================
        private static XDocument ReadXml(
            string strName
            )
        {
            // XDocument loads the XML before returning, so the manifest stream can be closed here.
            using (Stream oStream = OpenTemplate(strName))
            {
                return XDocument.Load(oStream);
            }
        }

        //===================================================================================================
        /// <summary>
        /// Creates any required parent directories and saves the XML document.
        /// </summary>
        /// <param name="oDocument">XML document to write.</param>
        /// <param name="strPath">Destination filename including its parent directory.</param>
        //===================================================================================================
        private static void SaveXml(
            XDocument oDocument, 
            string strPath
            )
        {
            Directory.CreateDirectory(Path.GetDirectoryName(strPath));
            oDocument.Save(strPath);
        }

        //===================================================================================================
        /// <summary>
        /// Creates a missing setup file through its supplied writer.
        /// </summary>
        /// <param name="strPath">Destination filename to check and prepare.</param>
        /// <param name="dWrite">Action that writes the destination file once its parent directory exists.</param>
        //===================================================================================================
        private static void WriteMissing(
            string strPath, 
            Action dWrite
            )
        {
            // Skip the writer for existing files to keep local changes to generated sources.
            if (File.Exists(strPath))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(strPath));

            dWrite();
        }
    }
}
