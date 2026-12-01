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

using BH.Tests.Engine.Versioning.Helpers;
using FluentAssertions;
using NUnit.Framework;
using System.IO;
using System.Linq;
using Converter = BH.Engine.Versioning.Objects.Converter;

namespace BH.Tests.Engine.Versioning.Converters
{
    [Category(Categories.Integration)]
    [NonParallelizable]
    [Description("Test plan §C (integration rows) - Query.Converter on the installed upgrade files.")]
    public class ConverterIntegrationTests
    {
        /***************************************************/
        /**** Setup                                     ****/
        /***************************************************/

        [SetUp]
        public void SetUp()
        {
            TestEnvironment.RequireUpgrades();
        }


        /***************************************************/
        /**** Content                                   ****/
        /***************************************************/

        // Minimum counts from the inventory of test plan §1.3 (Type + Namespace are merged, so the larger of the two is a lower bound)
        // We will have to see if this has the potential to be a pain but good to keep for now
        [TestCase("3.0", 5, 4, 0, 0, 0, 2)]
        [TestCase("3.1", 6, 1, 0, 0, 0, 0)]
        [TestCase("3.2", 21, 19, 0, 0, 0, 22)]
        [TestCase("3.3", 12, 64, 2, 0, 0, 2)]
        [TestCase("4.0", 49, 161, 32, 207, 16, 29)]
        [TestCase("4.1", 5, 53, 23, 3, 0, 10)]
        [TestCase("4.2", 5, 63, 2, 31, 1, 3)]
        [TestCase("4.3", 15, 67, 1, 14, 2, 3)]
        [TestCase("5.0", 3, 20, 2, 7, 2, 3)]
        [TestCase("5.1", 7, 152, 1, 51, 1, 0)]
        [TestCase("5.2", 0, 21, 0, 116, 0, 4)]
        [TestCase("5.3", 3, 43, 1, 151, 0, 26)]
        [TestCase("6.0", 5, 21, 1, 284, 0, 4)]
        [TestCase("6.1", 3, 47, 1, 47, 9, 0)]
        [TestCase("6.2", 5, 51, 7, 356, 2, 7)]
        [TestCase("6.3", 22, 103, 0, 68, 1, 0)]
        [TestCase("7.0", 4, 35, 2, 33, 0, 6)]
        [TestCase("7.1", 10, 19, 17, 44, 0, 0)]
        [TestCase("7.2", 60, 64, 0, 1, 3, 0)]
        [TestCase("7.3", 3, 19, 1, 45, 1, 0)]
        [TestCase("8.0", 25, 14, 0, 1, 0, 0)]
        [TestCase("8.1", 7, 22, 0, 58, 17, 9)]
        [TestCase("8.2", 4, 31, 0, 11, 0, 57)]
        [TestCase("8.3", 0, 19, 0, 44, 0, 0)]
        [TestCase("9.0", 0, 112, 11, 14, 0, 2)]
        [TestCase("9.1", 1, 19, 0, 26, 0, 2)]
        [TestCase("9.2", 9, 24, 0, 59, 15, 5)]
        [TestCase("9.3", 2, 16, 4, 11, 0, 6)]
        [TestCase("10.0", 3, 14, 2, 9, 0, 4)]
        [Description("C-01 - every released version loads, with at least the number of entries of the inventory, and the custom upgraders registered by BHoMUpgrades.dll (also covers D-10).")]
        public void EveryVersion_Loads(string version, int types, int methods, int properties, int deleted, int noUpgrade, int customs)
        {
            Converter converter = BH.Engine.Versioning.Query.Converter(version);

            converter.Should().NotBeNull();
            converter.ToNewType.Count.Should().BeGreaterOrEqualTo(types);
            converter.ToNewMethod.Count.Should().BeGreaterOrEqualTo(methods);
            converter.ToNewProperty.Count.Should().BeGreaterOrEqualTo(properties);
            converter.MessageForDeleted.Count.Should().BeGreaterOrEqualTo(deleted);
            converter.MessageForNoUpgrade.Count.Should().BeGreaterOrEqualTo(noUpgrade);

            if (version == TestEnvironment.CurrentVersion)
                converter.ToNewObject.Count.Should().BeGreaterOrEqualTo(customs, "the current version is still being developed");
            else
                converter.ToNewObject.Count.Should().Be(customs, "this is the number of VersioningTarget attributes in Versioning_Toolkit CustomUpgrades/v{0}.cs - if it differs, the installed BHoMUpgrades.dll is probably out of date", version.Replace(".", ""));
        }

        /***************************************************/

        [Test]
        [Description("C-02b - in the real 3.3 upgrade file, the renames of the Namespace and Type sections both end up in ToNewType.")]
        public void TypeAndNamespace_Merged()
        {
            Converter converter = BH.Engine.Versioning.Query.Converter("3.3");

            converter.ToNewType["BH.oM.Environment.Gains"].Should().Be("BH.oM.Environment.SpaceCriteria", "from the Namespace section");
            converter.ToNewType["BH.oM.Climate.WeatherFile"].Should().Be("BH.oM.Environment.Climate.WeatherFile", "from the Type section");
        }

        /***************************************************/

        [Test]
        [Description("C-03 - the values of the Method section are loaded as BsonDocuments describing the new method, ready to replace the old one.")]
        public void MethodValues_AreDocuments()
        {
            var method = BH.Engine.Versioning.Query.Converter("6.1").ToNewMethod["BH.Engine.Serialiser.Create.MethodBase(System.Type, System.String, System.Collections.Generic.List<System.String>)"];

            method["MethodName"].AsString.Should().Be("MethodBase");
            method["TypeName"].AsString.Should().Contain("BH.Engine.Reflection.Create");
        }

        /***************************************************/

        [Test]
        [Description("C-04 - property values with and without the type prefix. Both forms found in the real upgrade files are loaded into ToNewProperty as written: \"Type.NewName\" (7.1, Bar.StartNode) and the bare \"NewName\" (4.0, Duct.StartNode) (also covers C-05).")]
        public void PropertyValues_Loaded()
        {
            BH.Engine.Versioning.Query.Converter("7.1").ToNewProperty["BH.oM.Structure.Elements.Bar.StartNode"].Should().Be("BH.oM.Structure.Elements.Bar.Start");
            BH.Engine.Versioning.Query.Converter("4.0").ToNewProperty["BH.oM.MEP.Elements.Duct.StartNode"].Should().Be("StartPoint");
        }

        /***************************************************/

        [Test]
        [Description("C-06 - the MessageForDeleted and MessageForNoUpgrade sections of the real upgrade files are loaded into the converter.")]
        public void Messages_Loaded()
        {
            BH.Engine.Versioning.Query.Converter("4.3").MessageForDeleted.Keys.Should().Contain("BH.oM.Humans.ViewQuality.ViewCone");
            BH.Engine.Versioning.Query.Converter("9.2").MessageForNoUpgrade.Keys.Should().Contain("BH.oM.Tagging.PointTagHost");
        }

        /***************************************************/

        [Test]
        [Description("C-07 - custom upgraders are attached to the converter of their version (also covers C-08).")]
        public void CustomUpgraders_Attached()
        {
            BH.Engine.Versioning.Query.Converter("3.3").ToNewObject.Keys.Should().Contain("BH.oM.Structure.Elements.FramingElement");
            BH.Engine.Versioning.Query.Converter(TestEnvironment.CurrentVersion).ToNewObject.Keys.Should().Contain("BH.Revit.oM.UI.UIManagementSettings");
            BH.Engine.Versioning.Query.Converter("6.3").ToNewObject.Should().BeEmpty();
        }


        /***************************************************/
        /**** Versions without files and caching        ****/
        /***************************************************/

        [Test]
        [Description("C-09 - a version without upgrade file gives an empty converter, which is cached.")]
        public void VersionWithoutFile_EmptyAndCached()
        {
            Converter converter = BH.Engine.Versioning.Query.Converter("2.1");

            converter.ToNewType.Should().BeEmpty();
            converter.ToNewMethod.Should().BeEmpty();
            converter.ToNewObject.Should().BeEmpty();
            BH.Engine.Versioning.Query.Converter("2.1").Should().BeSameAs(converter);
        }

        /***************************************************/

        [Test]
        [Description("C-10 - Converter loads each upgrade file only once: a second call returns the cached instance.")]
        public void Converter_IsCached()
        {
            BH.Engine.Versioning.Query.Converter("5.0").Should().BeSameAs(BH.Engine.Versioning.Query.Converter("5.0"));
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("C-16b - current behaviour: the converter of '0.0' (used for documents without version) loads v100.json, " +
            "so the upgrades of the current version are applied first to unversioned documents, before 3.0 (also covers N-16).")]
        public void VersionZero_LoadsCurrentVersionFile()
        {
            Converter zero = BH.Engine.Versioning.Query.Converter("0.0");
            Converter current = BH.Engine.Versioning.Query.Converter("10.0");

            zero.ToNewType.Should().NotBeEmpty();
            zero.ToNewType.Should().BeEquivalentTo(current.ToNewType);
            zero.ToNewMethod.Keys.Should().BeEquivalentTo(current.ToNewMethod.Keys);
        }

        /***************************************************/

        [Test]
        [Description("C-17b - the installed upgrade files sit in a sub-folder of the upgrades folder and are found.")]
        public void InstalledFiles_InSubFolder()
        {
            Directory.GetFiles(TestEnvironment.UpgradesFolder, "v33.json", SearchOption.TopDirectoryOnly).Should().BeEmpty();
            Directory.GetFiles(TestEnvironment.UpgradesFolder, "v33.json", SearchOption.AllDirectories).Should().NotBeEmpty();
            BH.Engine.Versioning.Query.Converter("3.3").ToNewType.Should().NotBeEmpty();
        }

        /***************************************************/
    }
}
