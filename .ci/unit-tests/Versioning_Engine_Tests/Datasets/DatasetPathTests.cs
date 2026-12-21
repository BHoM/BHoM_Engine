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
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BH.Tests.Engine.Versioning.Datasets
{
    [Category(Categories.Unit)]
    [NonParallelizable]
    [Description("Test plan §O (unit rows) - Library.ValidatePath on hand-made dataset upgrades (GlobalState.InjectDatasetUpgrades). " +
        "A real library name is needed as the valid target, so the installed BHoM datasets are required.")]
    public class DatasetPathTests
    {
        /***************************************************/
        /**** Setup                                     ****/
        /***************************************************/

        [OneTimeSetUp]
        [Description("Initialises the library before any dataset upgrade is injected, so that its old-path aliases are built from the real dataset upgrades, and keeps the first installed library path.")]
        public void OneTimeSetUp()
        {
            // Initialise the library before injecting anything, so its old-path aliases are built from the real dataset upgrades
            m_ValidPath = BH.Engine.Library.Query.LibraryNames().OrderBy(x => x).FirstOrDefault();
        }

        /***************************************************/

        [SetUp]
        [Description("Makes each test inconclusive when no BHoM dataset is installed, and clears the recorded events.")]
        public void SetUp()
        {
            if (m_ValidPath == null)
                Assert.Inconclusive("No BHoM dataset installed.");

            Events.Clear();
        }


        /***************************************************/
        /**** Test Methods                              ****/
        /***************************************************/

        [Test]
        [Description("O-09 - a valid path is returned unchanged, without event.")]
        public void ValidPath_Unchanged()
        {
            using (GlobalState.InjectDatasetUpgrades(new Dictionary<string, string> { { m_ValidPath, "Somewhere\\Else" } }))
                BH.Engine.Library.Query.ValidatePath(m_ValidPath).Should().Be(m_ValidPath, "a valid path is not upgraded even if an upgrade exists for it");

            Events.Current().Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("O-10a - a renamed path returns the new path and raises an event, with the version provided or '?.?'.")]
        public void RenamedPath_EventWithVersion()
        {
            using (GlobalState.InjectDatasetUpgrades(new Dictionary<string, string> { { "Old\\Path", m_ValidPath } }))
            {
                BH.Engine.Library.Query.ValidatePath("Old\\Path", "6.0").Should().Be(m_ValidPath);
                BH.Engine.Library.Query.ValidatePath("Old\\Path").Should().Be(m_ValidPath);
            }

            List<VersioningEvent> events = Events.Versioning();
            events.Should().HaveCount(2);
            events[0].OldDocument.Should().Be("Old\\Path");
            events[0].NewDocument.Should().Be(m_ValidPath);
            events[0].OldVersion.Should().Be("6.0");
            events[0].Message.Should().Be($"Old\\Path from version 6.0 has been upgraded to {m_ValidPath} (version {TestEnvironment.CurrentVersion})");
            events[1].OldVersion.Should().Be("?.?");
            Events.Errors().Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("O-11 - chained renames are followed to the end.")]
        public void ChainedRenames_Followed()
        {
            Dictionary<string, string> toNew = new Dictionary<string, string>
            {
                { "Old\\A", "Old\\B" },
                { "Old\\B", "Old\\C" },
                { "Old\\C", m_ValidPath },
            };

            using (GlobalState.InjectDatasetUpgrades(toNew))
                BH.Engine.Library.Query.ValidatePath("Old\\A").Should().Be(m_ValidPath);

            Events.Versioning().Should().ContainSingle().Which.NewDocument.Should().Be(m_ValidPath);
        }

        /***************************************************/

        [Test]
        [Explicit("Leaves a thread spinning forever: run on its own.")]
        [Category(Categories.KnownIssue)]
        [Description("O-12 - current behaviour: cyclic renames make ValidatePath loop forever.")]
        public void CyclicRenames_InfiniteLoop()
        {
            Dictionary<string, string> toNew = new Dictionary<string, string> { { "Old\\A", "Old\\B" }, { "Old\\B", "Old\\A" } };

            using (GlobalState.InjectDatasetUpgrades(toNew))
            {
                Task<string> task = Task.Run(() => BH.Engine.Library.Query.ValidatePath("Old\\A"));
                task.Wait(TimeSpan.FromSeconds(2)).Should().BeFalse("ValidatePath does not detect cycles");
            }
        }

        /***************************************************/

        [Test]
        [Description("O-13a - a deleted path: error with the message, event, input returned.")]
        public void DeletedPath_ErrorAndEvent()
        {
            using (GlobalState.InjectDatasetUpgrades(null, null, new Dictionary<string, string> { { "Old\\Dead", "msg" } }))
                BH.Engine.Library.Query.ValidatePath("Old\\Dead", "6.3").Should().Be("Old\\Dead");

            Events.Errors().Should().ContainSingle().Which.Message.Should().Be("msg");
            VersioningEvent e = Events.Versioning().Should().ContainSingle().Subject;
            e.NewDocument.Should().Be("Dataset has been removed with the following message: msg");
            e.OldVersion.Should().Be("6.3");
        }

        /***************************************************/

        [Test]
        [Description("O-14 - a path renamed to a path that is then deleted reports the deletion message of the new path.")]
        public void RenamedThenDeleted_MessageOfNewPath()
        {
            using (GlobalState.InjectDatasetUpgrades(
                new Dictionary<string, string> { { "Old\\A", "Old\\B" } },
                null,
                new Dictionary<string, string> { { "Old\\B", "msg" } }))
            {
                BH.Engine.Library.Query.ValidatePath("Old\\A").Should().Be("Old\\A");
            }

            Events.Errors().Should().ContainSingle().Which.Message.Should().Be("msg");
            Events.Versioning().Should().ContainSingle().Which.OldDocument.Should().Be("Old\\A");
        }

        /***************************************************/

        [Test]
        [Description("O-15a - an unknown path without upgrade: error, input returned, no event.")]
        public void UnknownPath_Error()
        {
            using (GlobalState.InjectDatasetUpgrades(null))
                BH.Engine.Library.Query.ValidatePath("Not\\A\\Library").Should().Be("Not\\A\\Library");

            Events.Errors().Should().ContainSingle().Which.Message.Should().Be("The dataset Not\\A\\Library is not a valid full path library and no valid upgrade could be found.");
            Events.Versioning().Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("O-15b - a path renamed to a path that does not exist either: same error, input returned.")]
        public void RenamedToUnknownPath_Error()
        {
            using (GlobalState.InjectDatasetUpgrades(new Dictionary<string, string> { { "Old\\A", "Not\\A\\Library" } }))
                BH.Engine.Library.Query.ValidatePath("Old\\A").Should().Be("Old\\A");

            Events.Errors().Should().ContainSingle().Which.Message.Should().Contain("is not a valid full path library");
            Events.Versioning().Should().BeEmpty();
        }


        /***************************************************/
        /**** Private Fields                            ****/
        /***************************************************/

        private string m_ValidPath;

        /***************************************************/
    }
}

