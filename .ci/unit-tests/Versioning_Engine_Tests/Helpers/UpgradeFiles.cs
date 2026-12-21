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

using MongoDB.Bson;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace BH.Tests.Engine.Versioning.Helpers
{
    [Description("The installed upgrade files (vXY.json), parsed once and sorted by version (test plan §3.S).")]
    public static class UpgradeFiles
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Every vXY.json under the upgrades folder, sorted by version. Files that do not parse have a null Content.")]
        public static List<UpgradeFile> All()
        {
            if (m_All != null)
                return m_All;

            m_All = Directory.GetFiles(TestEnvironment.UpgradesFolder, "v*.json", SearchOption.AllDirectories)
                .Select(x => new UpgradeFile(x))
                .OrderBy(x => x.Major).ThenBy(x => x.Minor).ThenBy(x => x.Path)
                .ToList();

            return m_All;
        }


        /***************************************************/
        /**** Private Fields                            ****/
        /***************************************************/

        private static List<UpgradeFile> m_All = null;

        /***************************************************/
    }


    /***************************************************/
    /**** Upgrade file                              ****/
    /***************************************************/

    [Description("One installed upgrade file (vXY.json): its name, version and parsed content.")]
    public class UpgradeFile
    {
        /***************************************************/
        /**** Constructor                               ****/
        /***************************************************/

        [Description("Reads and parses the file at the given path. Content stays null when the file does not parse.")]
        public UpgradeFile(string path)
        {
            Path = path;
            Name = System.IO.Path.GetFileName(path);

            Match match = Regex.Match(Name, @"^v(\d+)(\d)\.json$");
            if (match.Success)
            {
                Major = int.Parse(match.Groups[1].Value);
                Minor = int.Parse(match.Groups[2].Value);
                Version = $"{Major}.{Minor}";
            }

            BsonDocument content;
            if (BsonDocument.TryParse(File.ReadAllText(path), out content))
                Content = content;
        }


        /***************************************************/
        /**** Properties                                ****/
        /***************************************************/

        [Description("Full path of the file.")]
        public string Path { get; }

        [Description("File name (e.g. v100.json).")]
        public string Name { get; }

        [Description("Version decoded from the file name: the last digit is the minor, the others the major (v100.json -> 10.0). Null if the name does not follow vXY.json.")]
        public string Version { get; }

        [Description("Major version decoded from the file name, -1 if the name does not follow vXY.json.")]
        public int Major { get; } = -1;

        [Description("Minor version decoded from the file name, -1 if the name does not follow vXY.json.")]
        public int Minor { get; } = -1;

        [Description("Parsed content of the file, null if it does not parse.")]
        public BsonDocument Content { get; }


        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("The entries of Section.ToNew (or of Section itself when direction is null). Empty if missing.")]
        public Dictionary<string, BsonValue> Entries(string section, string direction = "ToNew")
        {
            BsonDocument doc = Content != null && Content.Contains(section) ? Content[section] as BsonDocument : null;
            if (doc != null && direction != null)
                doc = doc.Contains(direction) ? doc[direction] as BsonDocument : null;

            return doc == null ? new Dictionary<string, BsonValue>() : doc.Elements.ToDictionary(x => x.Name, x => x.Value);
        }

        /***************************************************/

        [Description("String entries of Section.ToNew as a dictionary of strings (non-string values are skipped).")]
        public Dictionary<string, string> StringEntries(string section, string direction = "ToNew")
        {
            return Entries(section, direction).Where(x => x.Value.IsString).ToDictionary(x => x.Key, x => x.Value.AsString);
        }

        /***************************************************/

        [Description("The file name, so that test output names the file.")]
        public override string ToString()
        {
            return Name;
        }

        /***************************************************/
    }
}

