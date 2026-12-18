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

using BH.Engine.Versioning.Objects;
using BH.Tests.Engine.Versioning.Helpers;
using FluentAssertions;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Converter = BH.Engine.Versioning.Objects.Converter;

namespace BH.Tests.Engine.Versioning.Converters
{
    [Category(Categories.Unit)]
    [NonParallelizable]
    [Description("Test plan §D - Compute.LoadVersioningAssemblies, using upgrader assemblies compiled at test time. " +
        "Test upgraders use fake versions 91.x, removed from the global caches after each test.")]
    public class CustomUpgraderRegistrationTests
    {
        /***************************************************/
        /**** Setup                                     ****/
        /***************************************************/

        [SetUp]
        [Description("Creates an empty temporary folder for the upgrader assemblies compiled by each test, and clears the recorded events.")]
        public void SetUp()
        {
            m_Folder = new TempFolder();
            Events.Clear();
        }

        /***************************************************/

        [TearDown]
        [Description("Removes the custom upgraders and converters registered under the fake versions 91.x, and deletes the temporary folder.")]
        public void TearDown()
        {
            foreach (string version in GlobalState.CustomUpgrades.Keys.Where(x => x.StartsWith("91.")).ToList())
                GlobalState.CustomUpgrades.Remove(version);
            foreach (string version in GlobalState.Converters.Keys.Where(x => x.StartsWith("91.")).ToList())
                GlobalState.Converters.Remove(version);

            m_Folder.Dispose();
        }


        /***************************************************/
        /**** Registration                              ****/
        /***************************************************/

        [Test]
        [Description("D-01 - a public static method marked [VersioningTarget] in a public static class marked [Upgrader] is registered for its version and type, and is the method that gets called.")]
        public void PublicStaticTarget_Registered()
        {
            Load(@"
                [Upgrader(91, 1)]
                public static class Up
                {
                    [VersioningTarget(""BH.oM.Test.A"")]
                    public static Dictionary<string, object> UpgradeA(Dictionary<string, object> old) { old[""Upgraded""] = true; return old; }
                }");

            CustomVersioningMethod method = GlobalState.CustomUpgrades["91.1"]["BH.oM.Test.A"];
            method.Should().NotBeNull();
            method(new Dictionary<string, object>())["Upgraded"].Should().Be(true);
        }

        /***************************************************/

        [Test]
        [Description("D-02 - one method with several targets is registered for each of them.")]
        public void SeveralTargets_SameMethodForEach()
        {
            Load(@"
                [Upgrader(91, 2)]
                public static class Up
                {
                    [VersioningTarget(""BH.oM.Test.A"")]
                    [VersioningTarget(""BH.oM.Test.B"")]
                    [VersioningTarget(""BH.oM.Test.C"")]
                    public static Dictionary<string, object> Upgrade(Dictionary<string, object> old) { return old; }
                }");

            Dictionary<string, CustomVersioningMethod> container = GlobalState.CustomUpgrades["91.2"];
            container.Keys.Should().BeEquivalentTo("BH.oM.Test.A", "BH.oM.Test.B", "BH.oM.Test.C");
            container.Values.Select(x => x.Method).Distinct().Should().HaveCount(1);
        }

        /***************************************************/

        [Test]
        [Description("D-03 - the same target on two methods: no exception, one of them is registered (the last one reflected).")]
        public void SameTargetTwice_NoException()
        {
            Load(@"
                [Upgrader(91, 3)]
                public static class Up
                {
                    [VersioningTarget(""BH.oM.Test.A"")]
                    public static Dictionary<string, object> First(Dictionary<string, object> old) { return old; }

                    [VersioningTarget(""BH.oM.Test.A"")]
                    public static Dictionary<string, object> Second(Dictionary<string, object> old) { return old; }
                }");

            GlobalState.CustomUpgrades["91.3"].Should().ContainSingle().Which.Value.Method.Name.Should().BeOneOf("First", "Second");
        }

        /***************************************************/

        [Test]
        [Description("D-04a - private and instance methods are ignored.")]
        public void NonPublicOrInstanceMethods_Ignored()
        {
            Load(@"
                [Upgrader(91, 4)]
                public class Up
                {
                    [VersioningTarget(""BH.oM.Test.Private"")]
                    private static Dictionary<string, object> Private(Dictionary<string, object> old) { return old; }

                    [VersioningTarget(""BH.oM.Test.Instance"")]
                    public Dictionary<string, object> Instance(Dictionary<string, object> old) { return old; }

                    [VersioningTarget(""BH.oM.Test.Public"")]
                    public static Dictionary<string, object> Public(Dictionary<string, object> old) { return old; }
                }");

            GlobalState.CustomUpgrades["91.4"].Keys.Should().BeEquivalentTo("BH.oM.Test.Public");
        }

        /***************************************************/

        [Test]
        [Description("D-04b - a class without [Upgrader] is ignored, even with targets.")]
        public void ClassWithoutUpgraderAttribute_Ignored()
        {
            int before = GlobalState.CustomUpgrades.Values.Sum(x => x.Count);

            Load(@"
                public static class NotAnUpgrader
                {
                    [VersioningTarget(""BH.oM.Test.A"")]
                    public static Dictionary<string, object> Upgrade(Dictionary<string, object> old) { return old; }
                }");

            GlobalState.CustomUpgrades.Values.Sum(x => x.Count).Should().Be(before);
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("D-05 - current behaviour: a target on a method with the wrong signature throws out of LoadVersioningAssemblies. " +
            "Since it runs from the static constructor of Global, one bad method in any upgrader dll would break versioning entirely (TypeInitializationException).")]
        public void WrongSignature_Throws()
        {
            Action act = () => Load(@"
                [Upgrader(91, 5)]
                public static class Up
                {
                    [VersioningTarget(""BH.oM.Test.A"")]
                    public static string Upgrade(string old) { return old; }
                }");

            act.Should().Throw<ArgumentException>();
        }

        /***************************************************/

        [Test]
        [Description("D-07 - an empty folder or a non-.NET dll registers nothing and does not throw.")]
        public void EmptyFolderOrInvalidDll_NothingRegistered()
        {
            int before = GlobalState.CustomUpgrades.Values.Sum(x => x.Count);

            string emptyFolder = Directory.CreateDirectory(Path.Combine(m_Folder.Path, "Empty")).FullName;
            Action empty = () => BH.Engine.Versioning.Compute.LoadVersioningAssemblies(emptyFolder);
            empty.Should().NotThrow();

            string invalidFolder = Directory.CreateDirectory(Path.Combine(m_Folder.Path, "Invalid")).FullName;
            File.WriteAllBytes(Path.Combine(invalidFolder, "NotDotNet.dll"), new byte[] { 0x4D, 0x5A, 0x00, 0x01, 0x02, 0x03 });
            Action invalid = () => BH.Engine.Versioning.Compute.LoadVersioningAssemblies(invalidFolder);
            invalid.Should().NotThrow();

            GlobalState.CustomUpgrades.Values.Sum(x => x.Count).Should().Be(before);
            Events.Warnings().Should().Contain(x => x.Message.Contains("NotDotNet.dll"));
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("D-09 - current behaviour: upgraders loaded after the converter of their version was cached are not seen by that converter.")]
        public void LoadedAfterConverterCached_NotSeen()
        {
            Converter cached = BH.Engine.Versioning.Query.Converter("91.9");

            Load(@"
                [Upgrader(91, 9)]
                public static class Up
                {
                    [VersioningTarget(""BH.oM.Test.A"")]
                    public static Dictionary<string, object> Upgrade(Dictionary<string, object> old) { return old; }
                }");

            GlobalState.CustomUpgrades["91.9"].Keys.Should().Contain("BH.oM.Test.A");
            BH.Engine.Versioning.Query.Converter("91.9").Should().BeSameAs(cached);
            cached.ToNewObject.Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("D-11 - a converter built after the upgraders were loaded includes them.")]
        public void LoadedBeforeConverterBuilt_Seen()
        {
            Load(@"
                [Upgrader(91, 8)]
                public static class Up
                {
                    [VersioningTarget(""BH.oM.Test.A"")]
                    public static Dictionary<string, object> Upgrade(Dictionary<string, object> old) { return old; }
                }");

            BH.Engine.Versioning.Query.Converter("91.8").ToNewObject.Keys.Should().Contain("BH.oM.Test.A");
        }


        /***************************************************/
        /**** Installed upgraders                       ****/
        /***************************************************/

        [Test]
        [Category(Categories.Integration)]
        [Description("D-08 - the default folder registers one upgrader class per released version (3.0 to 9.3, and the current version).")]
        public void DefaultFolder_RegistersEveryVersion()
        {
            TestEnvironment.RequireUpgrades();

            BH.Engine.Versioning.Compute.LoadVersioningAssemblies();

            List<string> expected = new List<string>();
            for (int major = 3; major <= 9; major++)
                for (int minor = 0; minor <= 3; minor++)
                    expected.Add($"{major}.{minor}");
            expected.Add(TestEnvironment.CurrentVersion);

            GlobalState.CustomUpgrades.Keys.Should().Contain(expected);
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private void Load(string source)
        {
            string folder = Path.Combine(m_Folder.Path, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            UpgraderAssembly.Compile(folder, "namespace BH.Tests.Upgraders {\n" + source + "\n}");
            BH.Engine.Versioning.Compute.LoadVersioningAssemblies(folder);
        }


        /***************************************************/
        /**** Private Fields                            ****/
        /***************************************************/

        private TempFolder m_Folder;

        /***************************************************/
    }
}

