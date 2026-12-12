using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace CreateMsiFromFolder
{
    //*******************************************************************************************************
    /// <summary>
    /// Registers generated installer projects in an existing Visual Studio solution.
    /// </summary>
    //*******************************************************************************************************
    internal static class SetupSolutionUpdater
    {
        // VS-Internal GUID for Wix projects
        private const string c_strWixProjectType = "{B7DD6F7E-DEF8-4E67-B5B7-07EF123DB6F0}";
        // VS-Internal GUID for Cpp projects
        private const string c_strCppProjectType = "{8BC9CEB8-8B4A-11D0-8D11-00A0C91BC942}";

        //===================================================================================================
        /// <summary>
        /// Resolves an explicit solution or searches from the application project directory.
        /// </summary>
        /// <param name="strExplicitSolution">Absolute solution path, a path relative to the current 
        /// directory, or <see langword="null"/> to search automatically.</param>
        /// <param name="strStartupDirectory">Directory containing the startup project. Automatic discovery 
        /// searches here before considering its parent.</param>
        /// <returns>The selected solution path, or <see langword="null"/> if automatic discovery finds no 
        /// solution or finds multiple matches.</returns>
        //===================================================================================================
        internal static string FindSolution(
            string strExplicitSolution, 
            string strStartupDirectory
            )
        {
            // An explicit choice takes precedence over discovery and must identify an existing solution.
            if (strExplicitSolution != null)
            {
                string strPath = Path.GetFullPath(strExplicitSolution);

                if (!string.Equals(Path.GetExtension(strPath), ".sln", StringComparison.OrdinalIgnoreCase))
                {
                    throw new ArgumentException("Expected a .sln file: " + strPath);
                }

                if (!File.Exists(strPath))
                {
                    throw new FileNotFoundException("Solution file not found: " + strPath, strPath);
                }

                return strPath;
            }

            // Search two levels without recursing. Ambiguity at the first level prevents
            // fallback because the parent cannot resolve which local solution was intended.
            string[] astrDirectories = 
            { 
                strStartupDirectory, 
                Path.GetDirectoryName(strStartupDirectory) 
            };

            foreach (string strDirectory in astrDirectories)
            {
                if (!Directory.Exists(strDirectory))
                    continue;

                string[] astrSolutions = Directory.GetFiles(strDirectory, "*.sln");

                if (astrSolutions.Length == 1)
                    return astrSolutions[0];

                if (astrSolutions.Length > 1)
                {
                    Console.WriteLine("Multiple solutions found in " + strDirectory +
                         ". Use --solution to select one.");
                    return null;
                }
            }

            return null;
        }

        //===================================================================================================
        /// <summary>
        /// Adds absent projects and their configuration mappings while retaining existing entries.
        /// </summary>
        /// <param name="strSolutionPath">Absolute path of the existing .sln file to update.</param>
        /// <param name="strMsiProject">Absolute path of the generated .wixproj file to register as x86.
        /// </param>
        /// <param name="strBundleProject">Absolute path of the generated .vcxproj file to register as Win32.
        /// Its ProjectGuid is reused in the solution.</param>
        //===================================================================================================
        internal static void AddMissingProjects(
            string strSolutionPath, 
            string strMsiProject, 
            string strBundleProject
            )
        {
            string strText;
            Encoding oEncoding;

            // Detect a byte-order mark and reuse the reader's encoding when saving the edited solution.
            using (var oReader = new StreamReader(strSolutionPath, new UTF8Encoding(false), true))
            {
                strText = oReader.ReadToEnd();
                oEncoding = oReader.CurrentEncoding;
            }

            // Match the solution's line-ending convention when joining the edited lines.
            string strNewLine = strText.Contains("\r\n") ? "\r\n" : "\n";
            var oLines = new List<string>(Regex.Split(strText, "\r?\n"));

            int nGlobal = oLines.FindIndex(strLine => strLine.Trim().Equals("Global"));
            int nEndGlobal = oLines.FindIndex(strLine => strLine.Trim().Equals("EndGlobal"));

            if (nGlobal < 0 || nEndGlobal <= nGlobal)
            {
                throw new InvalidOperationException(
                    "Could not find the solution Global section: " + strSolutionPath);
            }

            string strSolutionDirectory = Path.GetDirectoryName(strSolutionPath);
            var oProjectPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var oProjectGuids = new HashSet<Guid>();

            // Project declarations precede Global. Capture the path and instance GUID
            // separately because they serve different purposes during registration.
            foreach (string strLine in oLines.Take(nGlobal))
            {
                Match oProjectMatch = Regex.Match(strLine,
                    @"^\s*Project\(""[^""]+""\)\s*=\s*""[^""]*"",\s*""([^""]+)"",\s*""([^""]+)""");

                if (!oProjectMatch.Success)
                {
                    continue;
                }

                // Normalize relative paths against the solution directory before comparing them.
                oProjectPaths.Add(Path.GetFullPath(
                    Path.Combine(strSolutionDirectory, oProjectMatch.Groups[1].Value)));

                if (Guid.TryParse(oProjectMatch.Groups[2].Value, out Guid oGuid))
                {
                    oProjectGuids.Add(oGuid);
                }
            }

            // Path matching also recognizes a project whose display name was changed in Visual Studio.
            bool bAddMsi = !oProjectPaths.Contains(strMsiProject);
            bool bAddBundle = !oProjectPaths.Contains(strBundleProject);

            if (!bAddMsi && !bAddBundle)
            {
                return;
            }

            // Read the left-hand keys of the solution mappings to cover every solution platform.
            int nSolutionSectionEnd = 
                FindOrCreateSection(oLines, "SolutionConfigurationPlatforms", "preSolution");

            int nSolutionSection = oLines.FindLastIndex(nSolutionSectionEnd,
                strLine => strLine.TrimStart()
                    .StartsWith("GlobalSection(SolutionConfigurationPlatforms)", StringComparison.Ordinal));

            string[] astrConfigurations = oLines
                .Skip(nSolutionSection + 1)
                .Take(nSolutionSectionEnd - nSolutionSection - 1)
                .Select(strLine => strLine.Split('=')[0].Trim())
                .Where(strConfiguration => strConfiguration.Contains("|"))
                .ToArray();

            if (astrConfigurations.Length == 0)
            {
                // Supply standard mappings for an otherwise unconfigured solution.
                astrConfigurations = new[] { "Debug|Any CPU", "Release|Any CPU" };
                oLines.InsertRange(
                    nSolutionSectionEnd,
                    astrConfigurations.Select(
                        strConfiguration => "\t\t" + strConfiguration + " = " + strConfiguration));
            }

            int nProjectSectionEnd = FindOrCreateSection(oLines, "ProjectConfigurationPlatforms", "postSolution");
            var oEntries = new List<string>();
            var oMappings = new List<string>();

            if (bAddMsi)
            {
                // The SDK-style WiX project receives its instance GUID in the solution entry.
                AppendProject(oEntries, oMappings, astrConfigurations, strSolutionDirectory,
                    strMsiProject, c_strWixProjectType, Guid.NewGuid(), "x86");
            }

            if (bAddBundle)
            {
                // The native project declares its own GUID. Reuse it and reject collisions
                // because configuration mappings are keyed by this identifier.
                XDocument oBundle = XDocument.Load(strBundleProject);                
                Guid oBundleGuid = Guid.Parse(oBundle.Descendants(
                    oBundle.Root.Name.Namespace + "ProjectGuid").Single().Value);

                if (oProjectGuids.Contains(oBundleGuid))
                {
                    throw new InvalidOperationException(
                        "The bundle project GUID already belongs to another solution entry.");
                }

                AppendProject(oEntries, oMappings, astrConfigurations, strSolutionDirectory,
                    strBundleProject, c_strCppProjectType, oBundleGuid, "Win32");
            }

            // Insert downstream mappings first so the saved index of Global stays valid.
            oLines.InsertRange(nProjectSectionEnd, oMappings);
            oLines.InsertRange(nGlobal, oEntries);

            // Stage the complete file alongside the solution before replacing it.
            string strTemporaryPath = strSolutionPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
 
            try
            {
                File.WriteAllText(strTemporaryPath, string.Join(strNewLine, oLines), oEncoding);
                File.Replace(strTemporaryPath, strSolutionPath, null);
            }
            finally
            {
                // A failed replace can leave the staging file behind.
                if (File.Exists(strTemporaryPath))
                {
                    File.Delete(strTemporaryPath);
                }
            }
        }

        //===================================================================================================
        /// <summary>
        /// Finds the end of a named global section, creating an empty section if needed.
        /// </summary>
        /// <param name="oLines">Editable solution lines. A new section, if needed, 
        /// is inserted into this list.</param>
        /// <param name="strName">Section name inside the parentheses of its GlobalSection header.</param>
        /// <param name="strPlacement">Solution section phase, such as preSolution or postSolution.</param>
        /// <returns>Zero-based index of the EndGlobalSection line where entries can be inserted.</returns>
        //===================================================================================================
        private static int FindOrCreateSection(
            List<string> oLines, 
            string strName, 
            string strPlacement
            )
        {
            // Return the section terminator so callers append entries inside the section.
            int nStart = oLines.FindIndex(strLine => strLine.TrimStart()
                .StartsWith("GlobalSection(" + strName + ")", StringComparison.Ordinal));
            if (nStart >= 0)
            {
                int nEnd = oLines.FindIndex(nStart + 1, 
                    strLine => strLine.Trim().Equals("EndGlobalSection"));

                if (nEnd < 0)
                {
                    throw new InvalidOperationException("Unterminated solution section: " + strName);
                }

                return nEnd;
            }

            // New sections belong inside Global, immediately before its closing marker.
            int nEndGlobal = oLines.FindIndex(strLine => strLine.Trim() == "EndGlobal");

            oLines.Insert(nEndGlobal, "\tGlobalSection(" + strName + ") = " + strPlacement);
            oLines.Insert(nEndGlobal + 1, "\tEndGlobalSection");

            return nEndGlobal + 1;
        }

        //===================================================================================================
        /// <summary>
        /// Produces a project block and enables the project only in Release solution configurations.
        /// </summary>
        /// <param name="oEntries">Destination list for the Project and EndProject lines.</param>
        /// <param name="oMappings">Destination list for the active configuration and build mappings.</param>
        /// <param name="astrConfigurations">Solution configuration and platform pairs, such as 
        /// Release|Any CPU.</param>
        /// <param name="strSolutionDirectory">Directory used as the base for relative paths 
        /// in the solution.</param>
        /// <param name="strProjectPath">Absolute path to the project file being registered.</param>
        /// <param name="strProjectType">Visual Studio project-type GUID from the solution format.</param>
        /// <param name="oGuid">Instance GUID of this project, used in its declaration and mappings.</param>
        /// <param name="strPlatform">Target platform of the project, such as x86 or Win32.</param>
        //===================================================================================================
        private static void AppendProject(
            List<string> oEntries, 
            List<string> oMappings, 
            string[] astrConfigurations,
            string strSolutionDirectory, 
            string strProjectPath, 
            string strProjectType, 
            Guid oGuid, 
            string strPlatform
            )
        {
            // Prefer a solution-relative path so moving the solution tree preserves its references.
            // Keep the absolute path when the project and solution are on different drives.
            var oSolutionUri = new Uri(strSolutionDirectory.TrimEnd(Path.DirectorySeparatorChar) + 
                Path.DirectorySeparatorChar);

            Uri oProjectUri = oSolutionUri.MakeRelativeUri(new Uri(strProjectPath));

            string strRelativePath = oProjectUri.IsAbsoluteUri ? strProjectPath :
                Uri.UnescapeDataString(oProjectUri.ToString()).Replace('/', Path.DirectorySeparatorChar);

            string strGuid = oGuid.ToString("B").ToUpperInvariant();
            string strName = Path.GetFileNameWithoutExtension(strProjectPath);

            oEntries.Add($"Project(\"{strProjectType}\") = \"{strName}\", \"{strRelativePath}\", \"{strGuid}\"");
            oEntries.Add("EndProject");

            foreach (string strConfiguration in astrConfigurations)
            {
                string strConfigurationName = strConfiguration.Split('|')[0];

                bool bRelease = string.Equals(strConfigurationName, "Release", 
                    StringComparison.OrdinalIgnoreCase);

                string strMapping = (bRelease ? "Release" : "Debug") + "|" + strPlatform;

                // ActiveCfg selects the project configuration in Visual Studio. Build.0
                // opts the project into solution builds and is emitted only for Release.
                oMappings.Add($"\t\t{strGuid}.{strConfiguration}.ActiveCfg = {strMapping}");

                if (bRelease)
                {
                    oMappings.Add($"\t\t{strGuid}.{strConfiguration}.Build.0 = {strMapping}");
                }
            }
        }
    }
}
