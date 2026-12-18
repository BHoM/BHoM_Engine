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

using BH.oM.Versioning;
using BH.Tests.Engine.Versioning.Helpers;
using FluentAssertions;
using NUnit.Framework;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace BH.Tests.Engine.Versioning.Datasets
{
    [Category(Categories.Integration)]
    [NonParallelizable]
    [Description("Test plan §O (integration rows) - dataset path upgrades read from the installed upgrade files, and Library_Engine using them.")]
    public class DatasetIntegrationTests
    {
        /***************************************************/
        /**** Setup                                     ****/
        /***************************************************/

        [SetUp]
        [Description("Makes each test inconclusive when the BHoM upgrade files are not installed, and clears the recorded events.")]
        public void SetUp()
        {
            TestEnvironment.RequireUpgrades();
            Events.Clear();
        }


        /***************************************************/
        /**** Content                                   ****/
        /***************************************************/

        [Test]
        [Description("O-01 - DatasetToNewPaths contains known moves from the real upgrade files (e.g. the European concrete materials moved under Structure).")]
        public void NewPaths_Content()
        {
            Dictionary<string, string> toNew = BH.Engine.Versioning.Query.DatasetToNewPaths();

            toNew["Materials\\MaterialsEurope\\Concrete"].Should().Be("Structure\\Materials\\MaterialsEurope\\Concrete");
            toNew["LifeCycleAssessment\\QuartzElementData"].Should().Be("LifeCycleAssessment\\Quartz");
            toNew.Count.Should().BeGreaterOrEqualTo(74);
        }

        /***************************************************/

        [Test]
        [Description("O-02 - DatasetToOldPaths is the reverse of DatasetToNewPaths: each new path lists the old paths that moved to it.")]
        public void OldPaths_Content()
        {
            Dictionary<string, List<string>> toOld = BH.Engine.Versioning.Query.DatasetToOldPaths();

            toOld["Structure\\Materials\\MaterialsEurope\\Concrete"].Should().Equal("Materials\\MaterialsEurope\\Concrete");
            toOld.Count.Should().BeGreaterOrEqualTo(35);
        }

        /***************************************************/

        [Test]
        [Description("O-03 - DatasetToMessageForDeleted contains known deleted datasets from the real upgrade files.")]
        public void DeletedPaths_Content()
        {
            Dictionary<string, string> deleted = BH.Engine.Versioning.Query.DatasetToMessageForDeleted();

            deleted.Keys.Should().Contain("TestSets\\Structure\\Bars\\01 - Straight planar bars");
            deleted.Keys.Should().Contain("Planning\\Labels\\IssueLabels");
            deleted.Count.Should().BeGreaterOrEqualTo(112);
        }

        /***************************************************/

        [Test]
        [Description("S-15b - following the real renames across all files never cycles and ends on a path that is not renamed again.")]
        public void NewPaths_NoCycle()
        {
            Dictionary<string, string> toNew = BH.Engine.Versioning.Query.DatasetToNewPaths();

            List<string> cycles = new List<string>();
            foreach (string start in toNew.Keys)
            {
                HashSet<string> visited = new HashSet<string> { start };
                string current = start;
                while (toNew.TryGetValue(current, out string next))
                {
                    if (!visited.Add(next))
                    {
                        cycles.Add(start);
                        break;
                    }
                    current = next;
                }
            }

            cycles.Should().BeEmpty("a cycle makes Library.ValidatePath loop forever (O-12)");
        }


        /***************************************************/
        /**** Caching and file order                    ****/
        /***************************************************/

        [Test]
        [Description("O-04 - the three dictionaries are built together on first access and cached.")]
        public void Caches_BuiltTogetherAndCached()
        {
            GlobalState.ResetDatasetCaches();

            Dictionary<string, List<string>> toOld = BH.Engine.Versioning.Query.DatasetToOldPaths();

            GlobalState.DatasetCache("m_DatasetToNewPaths").Should().NotBeNull();
            GlobalState.DatasetCache("m_DatasetToMessageForDeleted").Should().NotBeNull();
            BH.Engine.Versioning.Query.DatasetToOldPaths().Should().BeSameAs(toOld);
            BH.Engine.Versioning.Query.DatasetToNewPaths().Should().BeSameAs(BH.Engine.Versioning.Query.DatasetToNewPaths());
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("O-06 - current behaviour: the dataset upgrades are read in file name order, not version order (v100 before v30), " +
            "so if two versions renamed the same old path, the older version would win. No such conflict exists in the current files.")]
        public void Files_ReadInNameOrder_NoConflictToday()
        {
            List<string> names = Directory.GetFiles(TestEnvironment.UpgradesFolder, "*.json", SearchOption.AllDirectories).Select(x => Path.GetFileName(x)).ToList();
            names.IndexOf("v100.json").Should().BeLessThan(names.IndexOf("v30.json"));

            List<string> conflicts = UpgradeFiles.All()
                .Where(x => x.Content != null)
                .SelectMany(f => f.StringEntries("Dataset").Select(e => new { e.Key, e.Value, File = f.Name }))
                .GroupBy(x => x.Key)
                .Where(g => g.Select(x => x.Value).Distinct().Count() > 1)
                .Select(g => g.Key)
                .ToList();

            conflicts.Should().BeEmpty();
        }


        /***************************************************/
        /**** Library_Engine                            ****/
        /***************************************************/

        [Test]
        [Description("O-10b - a real renamed path. ValidatePath maps the old European concrete materials path (moved under Structure in 6.1, pinned by O-01) to an installed library, " +
            "and records one versioning event with the version given and the path returned. The final path is not hard-coded, so a later move of that dataset does not break the test.")]
        public void ValidatePath_RealRename()
        {
            RequireOldPathUpgraded();

            string result = BH.Engine.Library.Query.ValidatePath(m_OldConcretePath, "6.0");

            result.Should().NotBe(m_OldConcretePath);
            BH.Engine.Library.Query.LibraryNames().Should().Contain(result);
            VersioningEvent e = Events.Versioning().Should().ContainSingle().Subject;
            e.OldVersion.Should().Be("6.0");
            e.OldDocument.Should().Be(m_OldConcretePath);
            e.NewDocument.Should().Be(result);
            Events.Errors().Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("O-13b - a real deleted path. ValidatePath returns the deleted test set path unchanged, records an error pointing to the Test_Toolkit, and a versioning event carrying the removal message. Inconclusive when that test set is installed.")]
        public void ValidatePath_RealDeleted()
        {
            string path = "TestSets\\Structure\\Bars\\01 - Straight planar bars";
            if (BH.Engine.Library.Query.LibraryNames().Contains(path))
                Assert.Inconclusive("The deleted test set is installed on this machine.");

            BH.Engine.Library.Query.ValidatePath(path).Should().Be(path);

            Events.Errors().Should().ContainSingle().Which.Message.Should().Contain("Test_Toolkit");
            Events.Versioning().Should().ContainSingle().Which.NewDocument.Should().StartWith("Dataset has been removed with the following message:");
        }

        /***************************************************/

        [Test]
        [Description("O-16 - a library can be loaded under its old path. Library(old path) returns the same objects as Library(path returned by ValidatePath), " +
            "so it does not depend on where the European concrete materials currently live.")]
        public void Library_LoadedUnderOldPath()
        {
            RequireOldPathUpgraded();

            List<BH.oM.Base.IBHoMObject> byNew = BH.Engine.Library.Query.Library(BH.Engine.Library.Query.ValidatePath(m_OldConcretePath));
            List<BH.oM.Base.IBHoMObject> byOld = BH.Engine.Library.Query.Library(m_OldConcretePath);

            byNew.Should().NotBeEmpty();
            byOld.Select(x => x.BHoM_Guid).Should().BeEquivalentTo(byNew.Select(x => x.BHoM_Guid));
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        [Description("Makes the test inconclusive when no dataset is installed on this machine, when the old European concrete path is itself installed, " +
            "or when the path it is renamed to is not installed (ValidatePath returns the old path unchanged in the last two cases).")]
        private static void RequireOldPathUpgraded()
        {
            List<string> names = BH.Engine.Library.Query.LibraryNames();
            if (names.Count == 0)
                Assert.Inconclusive("No dataset is installed on this machine.");
            if (names.Contains(m_OldConcretePath))
                Assert.Inconclusive($"The old path {m_OldConcretePath} is installed on this machine.");

            // Follows the renames of the upgrade files, as ValidatePath does (stopping on a cycle, see O-12)
            Dictionary<string, string> renames = BH.Engine.Versioning.Query.DatasetToNewPaths();
            HashSet<string> visited = new HashSet<string> { m_OldConcretePath };
            string newPath = m_OldConcretePath;
            while (renames.TryGetValue(newPath, out string next) && visited.Add(next))
                newPath = next;

            if (newPath != m_OldConcretePath && !names.Contains(newPath))
                Assert.Inconclusive($"The path {m_OldConcretePath} is renamed to {newPath}, which is not installed on this machine.");
        }


        /***************************************************/
        /**** Private Fields                            ****/
        /***************************************************/

        private const string m_OldConcretePath = "Materials\\MaterialsEurope\\Concrete";

        /***************************************************/
    }
}

