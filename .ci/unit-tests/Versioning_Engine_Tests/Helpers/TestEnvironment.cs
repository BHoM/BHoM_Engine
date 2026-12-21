/*
 * This file is part of the Buildings and Habitats object Model (BHoM)
 * Copyright (c) 2015 - 2027, the respective contributors. All rights reserved.
 *
 * Each contributor holds copyright over their respective contributions.
 * The project versioning (Git) records all such contribution source information.
 *                                           
 *                                                                              
 * The BHoM is free software: you can redistribute it and/or modify         
 * it under the terms of the GNU Lesser General Public License as published by  
 * the Free Software Foundation, either version 3.0 of the License, or          
 * (at your option) any later version.                                          
 *                                                                              
 * The BHoM is distributed in the hope that it will be useful,              
 * but WITHOUT ANY WARRANTY; without even the implied warranty of               
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the                 
 * GNU Lesser General Public License for more details.                          
 *                                                                            
 * You should have received a copy of the GNU Lesser General Public License     
 * along with this code. If not, see <https://www.gnu.org/licenses/lgpl-3.0.html>.      
 */

using NUnit.Framework;
using System;
using DescriptionAttribute = System.ComponentModel.DescriptionAttribute;
using System.IO;
using System.Linq;

namespace BH.Tests.Engine.Versioning.Helpers
{
    [Description("Versions and external folders the tests depend on (test plan §2.1 and §2.3 helper 8).")]
    public static class TestEnvironment
    {
        /***************************************************/
        /**** Versions                                  ****/
        /***************************************************/

        [Description("Version the engine upgrades to. Never hard-code it in expectations.")]
        public static string CurrentVersion
        {
            get { return BH.Engine.Base.Query.BHoMVersion(); }
        }

        /***************************************************/

        public static int CurrentMajor
        {
            get { return int.Parse(CurrentVersion.Split('.')[0]); }
        }

        /***************************************************/

        public static int CurrentMinor
        {
            get { return int.Parse(CurrentVersion.Split('.')[1]); }
        }


        /***************************************************/
        /**** Folders                                   ****/
        /***************************************************/

        [Description("Folder the engine reads upgrade files and upgrader dlls from (C:\\ProgramData\\BHoM\\Upgrades).")]
        public static string UpgradesFolder
        {
            get { return BH.Engine.Base.Query.BHoMFolderUpgrades(); }
        }

        /***************************************************/

        [Description("Folder of the Versioning_Toolkit test datasets (one sub-folder per version). " +
            "Resolved from the BHOM_VERSIONING_DATASETS environment variable, then the VersioningDatasets .runsettings parameter, " +
            "then the default Versioning_Toolkit clone location, then the installed copy.")]
        public static string DatasetsFolder
        {
            get
            {
                string[] candidates = new string[]
                {
                    Environment.GetEnvironmentVariable(DatasetsEnvironmentVariable),
                    TestContext.Parameters.Get(DatasetsRunSettingsParameter),
                    @"C:\GitHub\Versioning_Toolkit\.ci\code\Versioning_Test\Datasets",
                    Path.Combine(BH.Engine.Base.Query.BHoMFolderDatasets(), "TestSets", "Versioning"),
                };

                return candidates.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x) && Directory.Exists(x));
            }
        }

        /***************************************************/

        public const string DatasetsEnvironmentVariable = "BHOM_VERSIONING_DATASETS";

        public const string DatasetsRunSettingsParameter = "VersioningDatasets";


        /***************************************************/
        /**** Requirements                              ****/
        /***************************************************/

        [Description("True when the upgrades folder contains at least one vXY.json file.")]
        public static bool HasUpgrades()
        {
            string folder = UpgradesFolder;
            return Directory.Exists(folder) && Directory.GetFiles(folder, "v*.json", SearchOption.AllDirectories).Any();
        }

        /***************************************************/

        [Description("True when the folder of the Versioning_Toolkit datasets was found.")]
        public static bool HasDatasets()
        {
            return DatasetsFolder != null;
        }

        /***************************************************/

        [Description("Makes the calling test inconclusive when the BHoM upgrade files are not installed.")]
        public static void RequireUpgrades()
        {
            if (!HasUpgrades())
                Assert.Inconclusive($"BHoM upgrade files not found in {UpgradesFolder}. Install Versioning_Toolkit to run this test.");
        }

        /***************************************************/

        [Description("Makes the calling test inconclusive when the Versioning_Toolkit datasets cannot be found.")]
        public static void RequireDatasets()
        {
            if (!HasDatasets())
                Assert.Inconclusive($"Versioning test datasets not found. Set the {DatasetsEnvironmentVariable} environment variable or the {DatasetsRunSettingsParameter} run setting.");
        }

        /***************************************************/
    }
}

