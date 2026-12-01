/*
 * This file is part of the Buildings and Habitats object Model (BHoM)
 * Copyright (c) 2015 - 2026, the respective contributors. All rights reserved.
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

using MongoDB.Bson;
using NUnit.Framework;
using System.Collections.Generic;
using DescriptionAttribute = System.ComponentModel.DescriptionAttribute;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace BH.Tests.Engine.Versioning.Helpers
{
    [Description("TestCaseSource providers over the datasets and the upgrade files (test plan §2.3 helpers 9 and 10). " +
        "When the source folder is missing, a single ignored case is returned so the test shows as skipped rather than failed.")]
    public static class TestSources
    {
        /***************************************************/
        /**** Datasets                                  ****/
        /***************************************************/

        [Description("One test case per non-empty line of Datasets/<version>/<file> (e.g. Objects.json, Methods.json, Adapters.json, Datasets.txt). " +
            "Lines matching the exclude pattern are skipped. Each case receives (string version, int lineNumber, string line).")]
        public static IEnumerable<TestCaseData> DatasetLines(string version, string file, string exclude = DefaultDatasetExclusion)
        {
            string folder = TestEnvironment.DatasetsFolder;
            if (folder == null)
            {
                yield return Ignored($"{version}/{file}", "Versioning test datasets not found.");
                yield break;
            }

            string path = Path.Combine(folder, version, file);
            if (!File.Exists(path))
            {
                yield return Ignored($"{version}/{file}", $"Dataset file not found: {path}");
                yield break;
            }

            Regex excludeRegex = string.IsNullOrEmpty(exclude) ? null : new Regex(exclude);
            string[] lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line) || (excludeRegex != null && excludeRegex.IsMatch(line)))
                    continue;

                yield return new TestCaseData(version, i + 1, line).SetName($"{{m}}({version}/{file}:{i + 1})");
            }
        }

        /***************************************************/

        [Description("Versions that have a dataset folder, sorted by version number (not alphabetically).")]
        public static IEnumerable<string> DatasetVersions()
        {
            string folder = TestEnvironment.DatasetsFolder;
            if (folder == null)
                return Enumerable.Empty<string>();

            return Directory.GetDirectories(folder)
                .Select(x => Path.GetFileName(x))
                .Where(x => Regex.IsMatch(x, @"^\d+\.\d+$"))
                .OrderBy(x => int.Parse(x.Split('.')[0]))
                .ThenBy(x => int.Parse(x.Split('.')[1]));
        }

        /***************************************************/

        public const string DefaultDatasetExclusion = "Grasshopper|Rhinoceros";


        /***************************************************/
        /**** Upgrade files                             ****/
        /***************************************************/

        [Description("One test case per entry of the given section of every upgrade json file (e.g. section \"Type\", direction \"ToNew\"). " +
            "Sections without a direction (MessageForDeleted, MessageForNoUpgrade) are read with direction = null. " +
            "Each case receives (string file, string key, BsonValue value).")]
        public static IEnumerable<TestCaseData> UpgradeEntries(string section, string direction = "ToNew")
        {
            string folder = TestEnvironment.UpgradesFolder;
            if (!TestEnvironment.HasUpgrades())
            {
                yield return Ignored(section, $"BHoM upgrade files not found in {folder}.");
                yield break;
            }

            foreach (string path in Directory.GetFiles(folder, "v*.json", SearchOption.AllDirectories).OrderBy(x => x))
            {
                string file = Path.GetFileName(path);
                if (!BsonDocument.TryParse(File.ReadAllText(path), out BsonDocument upgrades))
                    continue;

                BsonDocument entries = upgrades.Contains(section) ? upgrades[section] as BsonDocument : null;
                if (entries != null && direction != null)
                    entries = entries.Contains(direction) ? entries[direction] as BsonDocument : null;
                if (entries == null)
                    continue;

                foreach (BsonElement entry in entries)
                    yield return new TestCaseData(file, entry.Name, entry.Value).SetName($"{{m}}({file}: {entry.Name})");
            }
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static TestCaseData Ignored(string name, string reason)
        {
            return new TestCaseData(null, 0, null).SetName($"{{m}}({name})").Ignore(reason);
        }

        /***************************************************/
    }
}
