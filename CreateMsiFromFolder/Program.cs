/* MIT License

Copyright (c) 2025-2026 NataljaNeumann@gmx.de

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
*/

using System;

using System.Collections.Generic;

using System.Diagnostics;

using System.IO;
using System.Linq;
using System.Reflection;

using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;

namespace CreateMsiFromFolder
{
    //*******************************************************************************************************
    /// <summary>
    /// This program creates a .wixproj and a .wxs file
    /// </summary>
    //*******************************************************************************************************
    class Program
    {
        //===================================================================================================
        /// <summary>
        /// Main method of the application
        /// </summary>
        /// <param name="astrArgs">Command line arguments</param>
        //===================================================================================================
        public static void Main(string[] astrArgs)
        {
            // Input parameters
            string strWixProjectFile = "";
            string strBundleProject = null;
            string strSolutionFile = null;
            string strStartupProject = "";
            string strWxsFile = "";
            string strReleaseDir = Environment.CurrentDirectory;
            string strOutputDir = Directory.GetParent(strReleaseDir).FullName;
            string strLicenseFileName = "license.rtf";
            string strProductName = null;
            string strApplicationNameOverride = null;
            string strCompanyNameOverride = null;
            string strVersionOverride = null;
            var oLocalizedLicenses = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string strApplicationName = "MyApplication";
            string strCompanyName = "GNU";
            string strVersion = "1.0.0.0";
            bool bSkipPdb = true;
            string strUpgradeCodeGuid = Guid.NewGuid().ToString().ToUpper();
            bool bVersioning = false;


            if (astrArgs.Length == 0)
            {
                astrArgs = new string[] { "--license" };
            }
            else
            {
                if (astrArgs.FirstOrDefault(x => x.Equals("--releasedir")) == null)
                {
                    // Extract metadata from one of the .NET executables in the release directory
                    var exeFile = Directory.GetFiles(strReleaseDir, "*.exe").FirstOrDefault();
                    if (exeFile == null)
                    {
                        Console.WriteLine("No .exe files found in current directory.");
                        return;
                    }

                    ExtractMetadata(exeFile, ref strApplicationName, ref strCompanyName, ref strVersion, false);
                }
            }

            // Parse command line arguments
            for (int i = 0; i < astrArgs.Length; i++)
            {
                switch (astrArgs[i])
                {
                    case "--wixproj":
                        if (i+1 < astrArgs.Length)
                        {
                            strWixProjectFile = astrArgs[++i];
                        }
                        break;
                    case "--solution":
                        if (i + 1 >= astrArgs.Length || astrArgs[i + 1].StartsWith("--", StringComparison.Ordinal))
                        {
                            Console.Error.WriteLine("Use --solution <path to an existing .sln>.");
                            Environment.ExitCode = 1;
                            return;
                        }
                        strSolutionFile = astrArgs[++i];
                        break;
                    case "--bundleproject":
                    case "--bundleproj":
                        if (i + 1 >= astrArgs.Length || astrArgs[i + 1].StartsWith("--", StringComparison.Ordinal))
                        {
                            Console.Error.WriteLine("Use --bundleproject <name or path to a .vcxproj>.");
                            Environment.ExitCode = 1;
                            return;
                        }
                        strBundleProject = astrArgs[++i];
                        break;
                    case "--startupproj":
                        if (i+1 < astrArgs.Length)
                        {
                            strStartupProject = astrArgs[++i];
                        }
                        break;
                    case "--wxsfile":
                        if (i+1 < astrArgs.Length)
                        {
                            strWxsFile = astrArgs[++i];
                        }
                        break;
                    case "--releasedir":
                        if (i + 1 < astrArgs.Length)
                        {
                            strReleaseDir = Path.GetFullPath(astrArgs[++i]);
                            // Extract metadata from one of the .NET executables in the release directory
                            var strExeFile2 = Directory.GetFiles(strReleaseDir, "*.exe").FirstOrDefault();
                            if (strExeFile2 == null)
                            {
                                Console.WriteLine("No .exe files found in the release directory.");
                                return;
                            }

                            ExtractMetadata(strExeFile2, ref strApplicationName, ref strCompanyName, ref strVersion, true);

                            if (strStartupProject.Equals(""))
                            {
                                strStartupProject = strReleaseDir
                                    .Replace("\\Debug", "")
                                    .Replace("\\Release", "")
                                    .Replace("\\bin", "")
                                    .Replace("\\net8.0", "")
                                    .Replace("\\net8.0-windows", "");
                                strStartupProject = strStartupProject.Substring(strStartupProject.LastIndexOf("\\") + 1);

                            }
                        }
                        break;
                    case "--skippdb":
                        if (i+1 < astrArgs.Length)
                        {
                            bSkipPdb = "yes".Equals(astrArgs[++i]);
                        }
                        break;
                    case "--outputdir":
                        if (i + 1 < astrArgs.Length)
                        {
                            strOutputDir = astrArgs[++i];
                        }
                        break;
                    case "--licensefile":
                    case "--licencefile":
                        if (i + 1 < astrArgs.Length)
                        {
                            strLicenseFileName = astrArgs[++i];
                        }
                        break;
                    case "--localizedlicense":
                        if (i + 2 >= astrArgs.Length || astrArgs[i + 1].StartsWith("--") || astrArgs[i + 2].StartsWith("--"))
                        {
                            Console.Error.WriteLine("Use --localizedlicense <culture> <RTF path>.");
                            Environment.ExitCode = 1;
                            return;
                        }
                        string strLicenseCulture = astrArgs[++i];
                        oLocalizedLicenses[strLicenseCulture] = Path.Combine(strReleaseDir, astrArgs[++i]);
                        break;
                    case "--productname":
                        if (i + 1 < astrArgs.Length)
                        {
                            strProductName = astrArgs[++i];
                        }
                        break;
                    case "--applicationname":
                        if (i + 1 < astrArgs.Length)
                        {
                            strApplicationNameOverride = astrArgs[++i];
                        }
                        break;
                    case "--companyname":
                        if (i + 1 < astrArgs.Length)
                        {
                            strCompanyNameOverride = astrArgs[++i];
                        }
                        break;
                    case "--guid":
                        if (i + 1 < astrArgs.Length)
                        {
                            strUpgradeCodeGuid = astrArgs[++i];
                        }
                        break;
                    case "--version":
                        if (i + 1 < astrArgs.Length)
                        {
                            strVersionOverride = astrArgs[++i];
                        }
                        break;
                    case "--versioning":
                        if (i + 1 < astrArgs.Length)
                        {
                            bVersioning = astrArgs[++i].Equals("yes");
                        }
                        break;
                    case "--help":
                    case "-?":
                    case "/?":
                        try
                        {
                            System.Diagnostics.Process.Start(System.IO.Path.Combine(
                                AppDomain.CurrentDomain.BaseDirectory,
                                "Readme.html"));
                        }
                        catch
                        {
                            // ignore
                        }
                        goto case "--licence";
                    case "--licence":
                    case "--license":
                        Version oVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                        WriteWrappedText(
                            string.Format("CreateMsiFromFolder v{0}.{1} {2} {3}",
                            oVersion.Major, oVersion.Minor,
                            Properties.Resources.CopyrightMessage, "NataljaNeumann@gmx.de"));
                        System.Console.WriteLine();
                        WriteWrappedText(Properties.Resources.LicenseText);
                        System.Console.WriteLine();
                        WriteWrappedText(
                            "CreateMsiFromFolder --releasedir <dir> --outputdir <..\\Template.Setup> --wixproj <template.setup.wixproj> --startupproj <template.csproj> --wxsfile <template.wxs> --licencefile license.rtf --applicationname <ApplicationName>");
                        System.Console.WriteLine();
                        WriteWrappedText(
                            "CreateMsiFromFolder  --releasedir . --outputdir ..\\..\\..\\CreateMsiFromFolder.Setup --wixproj CreateMsiFromFolder.Setup.wixproj --startupproj CreateMsiFromFolder.csproj  --wxsfile Product.wxs --licencefile license.rtf --applicationname CreateMsiFromFolder --skippdb yes");
                        WriteWrappedText("Optional: --productname <display name> --companyname <company name>");
                        WriteWrappedText("Optional: --bundleproject <name or path to a .vcxproj>. By default, the bundle directory and project names are the MSI directory and project names with .Bundle appended.");
                        WriteWrappedText("Optional: --solution <path to an existing .sln>. The default search starts in the startup project directory, then checks its parent.");
                        WriteWrappedText("Repeat --localizedlicense <culture> <RTF path> for each translated license. For example: --localizedlicense de-DE license.de.rtf --localizedlicense ja-JP license.ja.rtf");
                        System.Console.ReadKey();

                        return;
                }
            }

            // Explicit metadata overrides the release executable's metadata in any argument order.
            strApplicationName = strApplicationNameOverride ?? strApplicationName;
            strCompanyName = strCompanyNameOverride ?? strCompanyName;
            strVersion = strVersionOverride ?? strVersion;
            strProductName = strProductName ?? strApplicationName;

            if (string.IsNullOrEmpty(Path.GetExtension(strStartupProject)))
            {
                strStartupProject = (string.IsNullOrEmpty(strStartupProject) ? strApplicationName : strStartupProject) + ".csproj";
            }
            string strStartupName = Path.GetFileNameWithoutExtension(strStartupProject);
            if (string.IsNullOrEmpty(strWixProjectFile) || strWixProjectFile == ".Setup.wixproj")
            {
                strWixProjectFile = strStartupName + ".Setup.wixproj";
            }
            if (string.IsNullOrEmpty(strWxsFile))
            {
                strWxsFile = strStartupName + ".wxs";
            }
            if (string.IsNullOrEmpty(strUpgradeCodeGuid))
            {
                strUpgradeCodeGuid = Guid.NewGuid().ToString("D").ToUpperInvariant();
            }

            string strDefaultLicense = Path.Combine(strReleaseDir, strLicenseFileName);
            if (!File.Exists(strDefaultLicense) && !oLocalizedLicenses.ContainsKey("en-US")
                && !File.Exists(Path.Combine(strOutputDir, "Licenses", "en-US.rtf")))
            {
                Console.Error.WriteLine("License file not found at: " + strDefaultLicense);
                Environment.ExitCode = 1;
                return;
            }

            try
            {
                string strSetupDirectory = Path.GetFullPath(strOutputDir);
                string strStartupPath = Path.GetFullPath(Path.Combine(strSetupDirectory,
                    SetupProjectGenerator.ResolveProjectReference(strSetupDirectory, strStartupProject)));
                string strSolutionPath = SetupSolutionUpdater.FindSolution(strSolutionFile, Path.GetDirectoryName(strStartupPath));

                // Create missing template files
                SetupProjectGenerator.CreateMissingFiles(
                    strSetupDirectory, strWixProjectFile, strWxsFile, strStartupProject,
                    strProductName, strApplicationName, strCompanyName, strVersion, strUpgradeCodeGuid,
                    strDefaultLicense, oLocalizedLicenses);

                // Populate the payload only after the setup sources have been initialized.
                GenerateWxsFileContent(Path.Combine(strOutputDir, strWxsFile), strReleaseDir, strStartupName, bSkipPdb, strVersion);

                // Create also the bundle project (Setup.exe)
                string strBundlePath = SetupProjectGenerator.CreateBundleProject(
                    strSetupDirectory, strWixProjectFile, strBundleProject, strProductName);
                if (strSolutionPath != null)
                    SetupSolutionUpdater.AddMissingProjects(strSolutionPath,
                        Path.Combine(strSetupDirectory, strWixProjectFile), strBundlePath);
            }
            catch (Exception oException) when (oException is IOException || oException is UnauthorizedAccessException
                || oException is ArgumentException || oException is XmlException || oException is InvalidOperationException)
            {
                Console.Error.WriteLine(oException.Message);
                Environment.ExitCode = 1;
            }
        }


        //===================================================================================================
        /// <summary>
        /// Writes wrapped text to console
        /// </summary>
        /// <param name="strText">Text to write</param>
        /// <param name="nWindowWidth">Window width</param>
        /// <param name="bRightAligned">Indicates, if the text shall appear right-aligned</param>
        //===================================================================================================
        static void WriteWrappedText(
            string strText
            )
        {
            // for some languages we don't wrap the text, because it is unclear where the words start and end
            if (!Properties.Resources.UseWordWrap.Equals("Yes", StringComparison.InvariantCultureIgnoreCase))
            {
                System.Console.WriteLine(strText);
                return;
            }

            // first split the lines, if there are several lines
            if (strText.Contains("\n"))
            {
                // then write each line, wrapped
                foreach (string strLine in strText.Replace(Environment.NewLine, "\n").Split('\n'))
                {
                    WriteWrappedText(strLine.TrimEnd());
                }
            }
            else
            {
                // get somme information about the width of the window
                int nWindowWidth = Console.WindowWidth - 1;
                // and if we need to align the text at right, e.g. hebrew or arabic
                bool bRightToLeft = Properties.Resources.RightToLeft.Equals("Yes",
                    StringComparison.InvariantCultureIgnoreCase);

                // now process all words separately
                string[] aWords = strText.Split(' ');
                string strCurrentLine = "";

                foreach (string strWord in aWords)
                {
                    if ((strCurrentLine + strWord).Length < nWindowWidth)
                    {
                        strCurrentLine += strWord + " ";
                    }
                    else
                    {


                        if (bRightToLeft && !strCurrentLine.StartsWith("ResxVsCsv") &&
                            !strCurrentLine.StartsWith("  --") && !strCurrentLine.StartsWith("  [--"))
                        {
                            strCurrentLine = ReverseArabicAndHebrewText(strCurrentLine);

                            strCurrentLine = new string(' ', nWindowWidth - strCurrentLine.Length)
                                + (strCurrentLine.TrimEnd());
                        }
                        else
                            if (bRightToLeft)
                                strCurrentLine = ReverseArabicAndHebrewParts(strCurrentLine);

                        Console.WriteLine(strCurrentLine);

                        strCurrentLine = strWord + " ";
                    }
                }

                // the remaining part of the string
                if (strCurrentLine.Length > 0)
                {

                    if (bRightToLeft && !strCurrentLine.StartsWith("ResxVsCsv") &&
                        !strCurrentLine.StartsWith("  --") && !strCurrentLine.StartsWith("  [--"))
                    {
                        strCurrentLine = ReverseArabicAndHebrewText(strCurrentLine);

                        strCurrentLine = new string(' ', nWindowWidth - strCurrentLine.Length)
                                       + (strCurrentLine.TrimEnd());
                    }
                    else
                    {
                        if (bRightToLeft)
                            strCurrentLine = ReverseArabicAndHebrewParts(strCurrentLine);
                    }


                    Console.WriteLine(strCurrentLine);
                }
            }
        }


        //===================================================================================================
        /// <summary>
        /// This reverses the complete text, except non-arabic and non-hebrew parts, useful for rtl languages
        /// </summary>
        /// <param name="strInput">Input text</param>
        /// <returns>Reversed text</returns>
        //===================================================================================================
        static string ReverseArabicAndHebrewText(string strInput)
        {
            // first reverse the complete line
            char[] aChars = strInput.ToCharArray();
            Array.Reverse(aChars);
            for (int i = aChars.Length - 1; i >= 0; --i)
                switch (aChars[i])
                {
                    case '(':
                        aChars[i] = ')';
                        break;
                    case ')':
                        aChars[i] = '(';
                        break;
                    case '/':
                        aChars[i] = '\\';
                        break;
                    case '\\':
                        aChars[i] = '/';
                        break;
                }
            string strAllReversed = new string(aChars);

            // now reverse non-arabic and non-hebrew back to the normal order
            string strPattern = "[^\u0590-\u05FF\u0600-\u06FF:\\s()\\\"]+";
            return Regex.Replace(strAllReversed, strPattern, new MatchEvaluator(ReverseMatch));
        }


        //===================================================================================================
        /// <summary>
        /// This reverses hebrew and arabic parts, useful for ltr languages
        /// </summary>
        /// <param name="strInput">Input text</param>
        /// <returns>Text with reversed hebrew and arabic parts</returns>
        //===================================================================================================
        static string ReverseArabicAndHebrewParts(string strInput)
        {
            string strPattern = "[\\u0590-\\u05FF\\u0600-\\u06FF\\s,:\\.\\\"\\'\\(\\)]+";
            return Regex.Replace(strInput, strPattern, new MatchEvaluator(ReverseMatch));
        }


        //===================================================================================================
        /// <summary>
        /// Reverses a regex match
        /// </summary>
        /// <param name="match"></param>
        /// <returns></returns>
        //===================================================================================================
        static string ReverseMatch(Match oMatch)
        {
            char[] aChars = oMatch.Value.ToCharArray();
            Array.Reverse(aChars);
            for (int i = aChars.Length - 1; i >= 0; --i)
                switch (aChars[i])
                {
                    case '(':
                        aChars[i] = ')';
                        break;
                    case ')':
                        aChars[i] = '(';
                        break;
                    case '/':
                        aChars[i] = '\\';
                        break;
                    case '\\':
                        aChars[i] = '/';
                        break;
                }
            return new string(aChars);
        }

        //===================================================================================================
        /// <summary>
        /// Tests, if a file can be executed from path variable
        /// </summary>
        /// <param name="strFileName">Name of the file to execute</param>
        /// <returns>true iff the file is in directories of the path variable</returns>
        //===================================================================================================
        static bool IsExecutableInPath(
            string strFileName
            )
        {
            string strPathEnv = Environment.GetEnvironmentVariable("PATH");
            if (string.IsNullOrEmpty(strPathEnv))
                return false;

            string[] aPaths = strPathEnv.Split(';');
            foreach (string strPath in aPaths)
            {
                try
                {
                    string strFullPath = Path.Combine(strPath.Trim(), strFileName);
                    if (File.Exists(strFullPath))
                        return true;
                }
                catch
                {
                    // Ignore invalid paths
                }
            }
            return false;
        }


        //===================================================================================================
        /// <summary>
        /// Extracts metadata from an assembly
        /// </summary>
        /// <param name="strExeFile">The exe file of the assemmbly</param>
        /// <param name="rstrAppName">In/Out application name</param>
        /// <param name="rstrCompany">In/Out company name</param>
        /// <param name="rstrVersion">In/Out version</param>
        //===================================================================================================
        static void ExtractMetadata(
            string strExeFile, 
            ref string rstrAppName, 
            ref string rstrCompany, 
            ref string rstrVersion,
            bool bWriteCopyright)
        {
            try
            {
                try
                {
                    var oAssembly = Assembly.LoadFrom(strExeFile);

                    // Get Product Name
                    var oProductAttribute = oAssembly.GetCustomAttribute<AssemblyProductAttribute>();
                    if (oProductAttribute != null && !string.IsNullOrEmpty(oProductAttribute.Product))
                        rstrAppName = oProductAttribute.Product;

                    // Get Company Name
                    var oCompanyAttribute = oAssembly.GetCustomAttribute<AssemblyCompanyAttribute>();
                    if (oCompanyAttribute != null && !string.IsNullOrEmpty(oCompanyAttribute.Company))
                        rstrCompany = oCompanyAttribute.Company;

                    // Get Version
                    var oVersionAttribute = oAssembly.GetCustomAttribute<AssemblyVersionAttribute>();
                    if (oVersionAttribute != null && !string.IsNullOrEmpty(oVersionAttribute.Version))
                        rstrVersion = oVersionAttribute.Version;
                    else
                    {
                        Regex oRegex = new Regex(".*Version=([\\.0-9A-Za-z]*).*");
                        Match oMatch = oRegex.Match(oAssembly.FullName);
                        if (oMatch.Success)
                        {
                            GroupCollection oGroups = oMatch.Groups;
                            if (oGroups.Count > 1 && oGroups[1].Success)
                            {
                                Group oGroup = oGroups[1];
                                rstrVersion = oGroup.Value;
                            }
                        }
                    }



                    // Get Copyright
                    var oCopyrightAttribute = oAssembly.GetCustomAttribute<AssemblyCopyrightAttribute>();
                    if (oCopyrightAttribute != null)
                    {
                        if (bWriteCopyright)
                            Console.WriteLine(strExeFile + " Copyright: " + oCopyrightAttribute.Copyright);
                    }

                }
                catch (BadImageFormatException)
                {
                    // Native apphosts are not managed assemblies, but may still
                    // contain Windows version-resource metadata.
                    FileVersionInfo oFileVersion = FileVersionInfo.GetVersionInfo(strExeFile);

                    if (!string.IsNullOrWhiteSpace(oFileVersion.ProductName))
                        rstrAppName = oFileVersion.ProductName;

                    if (!string.IsNullOrWhiteSpace(oFileVersion.CompanyName))
                        rstrCompany = oFileVersion.CompanyName;

                    string strFileVersion = !string.IsNullOrWhiteSpace(oFileVersion.FileVersion)
                        ? oFileVersion.FileVersion:
                        oFileVersion.ProductVersion;

                    if (!string.IsNullOrWhiteSpace(strFileVersion))
                        rstrVersion = strFileVersion;

                    if (bWriteCopyright && !string.IsNullOrWhiteSpace(oFileVersion.LegalCopyright))
                        Console.WriteLine(strExeFile + " Copyright: " + oFileVersion.LegalCopyright);
                }

            }
            catch (Exception oEx)
            {
                Console.WriteLine("Error extracting metadata from "+
                    strExeFile + ": " + oEx.Message);
            }
        }

        //===================================================================================================
        /// <summary>
        /// Collects all files in a directory
        /// </summary>
        /// <param name="strDirectory">Directory to scan</param>
        /// <param name="strSubdiectory">Current directory, relative to project output directory</param>
        /// <returns>All files in the </returns>
        //===================================================================================================
        static IEnumerable<string> CollectFiles(string strDirectory, string strSubdiectory)
        {
            foreach (FileInfo fi in new DirectoryInfo(strDirectory).GetFiles()) {
                yield return strSubdiectory != null ? strSubdiectory + "\\"+fi.Name : fi.Name;
            };

            foreach (DirectoryInfo di in new DirectoryInfo(strDirectory).GetDirectories())
            {
                foreach (string str in CollectFiles(di.FullName,
                    strSubdiectory != null ? strSubdiectory + "\\" + di.Name : di.Name))
                {
                    yield return str;
                }
            }
        }

        //===================================================================================================
        /// <summary>
        /// Formats a subpath to an ID
        /// </summary>
        /// <param name="strPath">Path relative to project folder</param>
        /// <returns>Stripped and modified path</returns>
        //===================================================================================================
        public static string MakeId(string strPath)
        {
            return strPath
                .Replace('\\', '_')
                .Replace('/', '_')
                .Replace(" ", "")
                .Replace('.','_')
                .Replace("-","");
        }

        //===================================================================================================
        /// <summary>
        /// Updates the content of the Wxs file
        /// </summary>
        /// <param name="strWxsPath">Path of the Wxs file</param>
        /// <param name="strReleaseDir">Release directory</param>
        /// <param name="strStartupProjectName">Startup project name without the file extension</param>
        /// <param name="bSkipPdb">Indication, if PDB files should not be packaged</param>
        /// <param name="strVersion">The version to set in the package</param>
        //===================================================================================================
        static void GenerateWxsFileContent(
            string strWxsPath, 
            string strReleaseDir, 
            string strStartupProjectName, 
            bool bSkipPdb, 
            string strVersion
            )
        {
            var oNameSpaces = new XmlNamespaceManager(new NameTable());
            oNameSpaces.AddNamespace("w", "http://wixtoolset.org/schemas/v4/wxs");

            XDocument oWxs = XDocument.Load(strWxsPath);
            string strOriginalDocument = oWxs.Root.ToString();

            oWxs.XPathSelectElement("/w:Wix/w:Package", oNameSpaces).SetAttributeValue("Version", strVersion);
            XElement oDirectoryRef = oWxs.XPathSelectElement("/w:Wix/w:Package/w:DirectoryRef[@Id='INSTALLFOLDER']", oNameSpaces);

            if (oDirectoryRef == null)
            {
                throw new XmlException("Could not find the WiX INSTALLFOLDER directory reference.");
            }

            XNamespace oNamespace = oDirectoryRef.Name.Namespace;

            foreach (string strFile in CollectFiles(strReleaseDir, null))
            {
                // If PDBs shall be skipped, then do this
                if (strFile.EndsWith(".pdb",StringComparison.InvariantCultureIgnoreCase) && bSkipPdb)
                {
                    continue;
                };

                string strId = MakeId(strFile).Replace(strStartupProjectName + "_resources_dll", "resources_dll");
                string strSource = "$(var." + strStartupProjectName + ".TargetDir)" + strFile;

                XElement oElement = oDirectoryRef.Elements(oNamespace + "Component")
                    .Elements(oNamespace + "File")
                    .FirstOrDefault(o => (string)o.Attribute("Source") == strSource);

                if (oElement != null)
                {
                    if (oElement.Attribute("Id") == null)
                        oElement.SetAttributeValue("Id", strId);
                    //oElement.SetAttributeValue("Source", "$(var.CreateMsiFromFolder.TargetDir)" + strFile);
                } else
                {
                    string strDir = strFile.Contains('\\')?strFile.Substring(0, strFile.LastIndexOf("\\")):"";
                    string strDirId = MakeId(string.IsNullOrEmpty(strDir)?"_":strDir);

                    XElement oComponentElement = oWxs.XPathSelectElement("/w:Wix/w:Package/w:DirectoryRef[@Id='INSTALLFOLDER']/w:Component[@Id='"+strDirId+"']", oNameSpaces);
                    if (oComponentElement == null)
                    {
                        if (!string.IsNullOrEmpty(strDir))
                        {
                            oDirectoryRef.Add(
                                oComponentElement = new XElement(oNamespace + "Component",
                                    new XAttribute("Id", strDirId),
                                    new XAttribute("Guid", Guid.NewGuid().ToString().ToUpper()),    
                                    new XAttribute("Subdirectory", strDir)
                                ));
                        } else
                        {
                            oDirectoryRef.Add(
                                oComponentElement = new XElement(oNamespace + "Component",
                                    new XAttribute("Id", strDirId),
                                    new XAttribute("Guid", Guid.NewGuid().ToString().ToUpper())
                                ));
                        }

                        // Add the component also to feature
                        XElement oFeatureElement = oWxs.XPathSelectElement("/w:Wix/w:Package/w:Feature/w:ComponentRef[@Id='"+strDirId+"']",oNameSpaces);
                        if (oFeatureElement == null)
                        {
                            oFeatureElement = oWxs.XPathSelectElement("/w:Wix/w:Package/w:Feature",oNameSpaces);
                            oFeatureElement.Add(
                                new XElement(oFeatureElement.Name.Namespace + "ComponentRef",
                                    new XAttribute("Id", strDirId)));
                        }
                    }

                    if (strFile.EndsWith(".exe", StringComparison.InvariantCultureIgnoreCase))
                    {
                        XElement oFileElement =
                        new XElement(oComponentElement.Name.Namespace + "File",
                            new XAttribute("Id", strId),
                            new XAttribute("Source", strSource));


                        XElement oComponentElement2 = oWxs.XPathSelectElement("/w:Wix/w:Package/w:DirectoryRef[@Id='WindowsMenuFolder']/w:Component[@Id='WindowsMenuShortcuts']", oNameSpaces);
                        if (oComponentElement2 == null) {
                            System.Console.WriteLine("Error: couldn't find /Wix/Package/DirectoryRef[@Id='WindowsMenuFolder']/Component[@Id='WindowsMenuShortcuts']");
                        } else
                        {
                            oComponentElement2.Add(
                                new XElement(oComponentElement2.Name.Namespace + "Shortcut",
                                    new XAttribute("Id", strId + "_pfx"),
                                    new XAttribute("Directory", "WindowsMenuFolder"),
                                    new XAttribute("Name", SplitCamelCase(strFile.Substring(strFile.LastIndexOf('\\') + 1).Replace(".exe", ""))),
                                    new XAttribute("Target", "[INSTALLFOLDER]" + strFile),
                                    new XAttribute("WorkingDirectory", "INSTALLFOLDER")
                                ));
                            oComponentElement2.Add(
                                new XElement(oComponentElement2.Name.Namespace + "Shortcut",
                                    new XAttribute("Id", strId + "_2_pfx"),
                                    new XAttribute("Directory", "DesktopFolder"),
                                    new XAttribute("Name", SplitCamelCase(strFile.Substring(strFile.LastIndexOf('\\') + 1).Replace(".exe", ""))),
                                    new XAttribute("Target", "[INSTALLFOLDER]" + strFile),
                                    new XAttribute("WorkingDirectory", "INSTALLFOLDER")
                                ));

                        }

                        if (oComponentElement.XPathSelectElement("w:File[@KeyPath='yes']", oNameSpaces) == null)
                        {

                            oFileElement.Add(new XAttribute("KeyPath", "yes"));

                            /*
                            if (oComponentElement.XPathSelectElement("RemoveFolder", oNameSpaces) == null)
                            {
                                oComponentElement.Add(
                                    new XElement(oComponentElement.Name.Namespace + "RemoveFolder",
                                        new XAttribute("Id", strDirId + "_Remove"),
                                        new XAttribute("Directory", "WindowsMenuFolder"),
                                        new XAttribute("On", "uninstall")
                                    ));
                            }
                            */
                        }
                        oComponentElement.Add(oFileElement);
                    }
                    else
                    {
                        oComponentElement.Add(
                            new XElement(oComponentElement.Name.Namespace + "File",
                                new XAttribute("Id", strId),
                                new XAttribute("Source", strSource)
                            ));
                    }
                }
            }

            string strModifiedDocument = oWxs.Root.ToString();
            if (!strModifiedDocument.Equals(strOriginalDocument))
            {
                File.WriteAllText(strWxsPath, strModifiedDocument, System.Text.Encoding.UTF8);
            }
        }

        //===================================================================================================
        /// <summary>
        /// Splits camel case to single words
        /// </summary>
        /// <param name="input"></param>
        /// <returns>Camelcase split to single words</returns>
        //===================================================================================================
        public static string SplitCamelCase(string strCamelCaseInput)
        {
            string[] astrParts = strCamelCaseInput.Split('_');

            for (int i = 0; i < astrParts.Length; i++)
            {
                if (astrParts[i].Length == 0)
                {
                    continue;
                }

                bool bAllUppercase = true;
                foreach (char c in astrParts[i])
                {
                    if (!char.IsUpper(c))
                    {
                        bAllUppercase = false;
                        break;
                    }
                }

                if (bAllUppercase)
                {
                    astrParts[i] = astrParts[i][0] +
                               astrParts[i].Substring(1).ToLower();
                }
                else
                {
                    astrParts[i] = char.ToUpper(astrParts[i][0]) + astrParts[i].Substring(1);
                }
            }

            return Regex.Replace(string.Join(" ", astrParts), "([a-z])([A-Z])", "$1 $2");
        }

        //===================================================================================================
        /// <summary>
        /// Executes a command line command with arguments
        /// </summary>
        /// <param name="strApp">App to start</param>
        /// <param name="strParameters">the command line arguments</param>
        //===================================================================================================
        static void Execute(
            string strApp,
            string strParameters
            )
        {
            System.Console.WriteLine(strApp + " " + strParameters);

            ProcessStartInfo oProcessStartInfo = new ProcessStartInfo();
            oProcessStartInfo.FileName = strApp; // Replace with your target executable
            oProcessStartInfo.Arguments = strParameters; // Add arguments if needed
            oProcessStartInfo.UseShellExecute = false;
            oProcessStartInfo.RedirectStandardOutput = true;
            oProcessStartInfo.CreateNoWindow = true;

            using (Process process = new Process())
            {
                process.StartInfo = oProcessStartInfo;
                process.Start();

                // Read output line by line and write to your console
                while (!process.StandardOutput.EndOfStream)
                {
                    string line = process.StandardOutput.ReadLine();
                    Console.WriteLine(line);
                }

                process.WaitForExit();
            }
        }

        static void CompileAndLinkWiX(
            string strWxsFilePath, 
            string strOutputDir, 
            string strApplicationName
            )
        {
            try
            {
                string strWxsFileName = Path.GetFileNameWithoutExtension(strWxsFilePath);
                string strWixObjFilePath = Path.Combine(strOutputDir, strWxsFileName + ".wixobj");
                string strMsiFilePath = Path.Combine(strOutputDir, strApplicationName + ".msi");

                string strEnWxlFile = Path.Combine(strOutputDir, "en-us.wxl");
                string strDeWxlFile = Path.Combine(strOutputDir, "de-de.wxl");

                Console.WriteLine("Compiling with WiX candle.exe...");
                Execute("candle.exe", "-o \"" + strWixObjFilePath + "\" \"" + strWxsFilePath + "\"");

                Console.WriteLine("Linking with WiX light.exe...");
                Execute("light.exe", "-out \"" + strMsiFilePath + "\" \"" + strWixObjFilePath + "\" -loc \"" + strEnWxlFile + "\" -loc \"" + strDeWxlFile + "\"");

                Console.WriteLine("Installer created at: " + strMsiFilePath);
            }
            catch (Exception oEx)
            {
                Console.Error.WriteLine(oEx);
            }
        }
    }

}
