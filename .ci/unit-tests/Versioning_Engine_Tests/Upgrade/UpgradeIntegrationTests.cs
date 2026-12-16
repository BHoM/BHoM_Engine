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
using BH.oM.Versioning;
using BH.Tests.Engine.Versioning.Helpers;
using FluentAssertions;
using MongoDB.Bson;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using static BH.Tests.Engine.Versioning.Helpers.Docs;

namespace BH.Tests.Engine.Versioning.Upgrade
{
    [Category(Categories.Integration)]
    [NonParallelizable]
    [Description("Test plan §G-§M (integration rows) - real upgrade entries applied through Query.Converter and Convert.ToNewVersion. " +
        "Requires the BHoM upgrades to be installed.")]
    public class UpgradeIntegrationTests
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
        /**** §G - Types                                ****/
        /***************************************************/

        [TestCase("3.3", "BH.oM.Climate.WeatherFile", "BH.oM.Environment.Climate.WeatherFile", Description = "G-01b - with the real 3.3 upgrade file, a type is renamed by its exact name (Climate.WeatherFile).")]
        [TestCase("3.3", "BH.oM.Environment.Gains.Equipment", "BH.oM.Environment.SpaceCriteria.Equipment", Description = "G-03b - with the real 3.3 upgrade file, a type is renamed through its namespace (Environment.Gains to Environment.SpaceCriteria).")]
        [TestCase("3.3", "BH.oM.Structure.Loads.Load`1", "BH.oM.Structure.Loads.IElementLoad`1", Description = "G-08b - with the real 3.3 upgrade file, a generic type is renamed through a key with its arity (Load`1 to IElementLoad`1).")]
        [TestCase("5.1", "BH.oM.LifeCycleAssessment.LifeCycleAssessmentScope", "BH.oM.LifeCycleAssessment.LifeCycleAssessmentScope", Description = "G-18b self-mapping - with the real 5.1 upgrade file, LifeCycleAssessmentScope is mapped to itself: like G-18a, it is reported as upgraded (not null) although its name does not change.")]
        [Description("With the real upgrade file of the given version, a System.Type document of the old name is upgraded to the new name.")]
        public void Type_Renamed(string version, string oldName, string newName)
        {
            BsonDocument result = Upgrade(TypeDoc(oldName), version);

            result.Should().NotBeNull("a matching entry reports the type as upgraded, even a self-mapping (G-18)");
            result["Name"].AsString.Should().Be(newName);
        }

        /***************************************************/

        [TestCase("4.0", "BH.oM.Adapters.Revit.Generic.RevitFilePreview", "cannot be upgraded automatically", Description = "G-16b renamed and no-upgrade - with the real 4.0 upgrade file, RevitFilePreview is both renamed and marked as not upgradable: the no-upgrade NoUpdateException wins over the rename.")]
        [TestCase("9.2", "BH.Revit.oM.Tagging.ModelData", "has been deleted without replacement", Description = "G-16c renamed and deleted - with the real 9.2 upgrade file, Tagging.ModelData is both renamed and deleted: the deletion NoUpdateException wins over the rename.")]
        [Description("With the real upgrade file of the given version, a System.Type document of a type that is both renamed and deleted or not upgradable throws a NoUpdateException with the given wording: the message wins over the rename.")]
        public void Type_RenamedAndNoUpgrade_NoUpgradeWins(string version, string name, string wording)
        {
            Action act = () => Upgrade(TypeDoc(name), version);
            act.Should().Throw<NoUpdateException>().Which.Message.Should().Contain(wording);
        }


        /***************************************************/
        /**** §I - Methods                              ****/
        /***************************************************/

        [Test]
        [Description("I-02b - with the real 3.2 upgrade file, the XMLAdapter(FileSettings, XMLSettings) constructor is replaced by XMLAdapter(FileSettings), dropping the XMLSettings parameter. " +
            "The result is the method stored in that file, in both parameter formats.")]
        public void Method_Constructor_Replaced([Values] bool isLegacy)
        {
            BsonDocument method = Method(isLegacy, "BH.Adapter.XML.XMLAdapter", ".ctor", "BH.oM.Adapter.FileSettings", "BH.oM.XML.Settings.XMLSettings");
            Upgrade(method, "3.2").Should().BeSameAs(BH.Engine.Versioning.Query.Converter("3.2").ToNewMethod["BH.Adapter.XML.XMLAdapter(BH.oM.Adapter.FileSettings, BH.oM.XML.Settings.XMLSettings)"]);
        }

        /***************************************************/

        [Test]
        [Description("I-03b - with the real 5.0 upgrade file, Reflection Query.BHoMInterfaceList(), a method without parameters, is matched by its \"Type.Method()\" key " +
            "and replaced by Query.BHoMInterfaceTypeList(), the method stored in that file.")]
        public void Method_NoParameter_Replaced([Values] bool isLegacy)
        {
            Upgrade(Method(isLegacy, "BH.Engine.Reflection.Query", "BHoMInterfaceList"), "5.0").Should().BeSameAs(BH.Engine.Versioning.Query.Converter("5.0").ToNewMethod["BH.Engine.Reflection.Query.BHoMInterfaceList()"]);
        }

        /***************************************************/

        [Test]
        [Description("I-04b - with the real 3.2 upgrade file, Robot GroupBarsByLength(IEnumerable<Bar>, Double), a method with a generic parameter, is found by its key " +
            "and moved from BH.Engine.External.Robot.Compute to BH.Engine.Adapters.Robot.Compute, with the same name and parameters.")]
        public void Method_GenericParameter_Replaced([Values] bool isLegacy)
        {
            BsonDocument method = Method(isLegacy, "BH.Engine.External.Robot.Compute", "GroupBarsByLength",
                "System.Collections.Generic.IEnumerable<BH.oM.Structure.Elements.Bar>", "System.Double");

            Key(Upgrade(method, "3.2")).Should().StartWith("BH.Engine.Adapters.Robot.Compute.GroupBarsByLength(");
        }

        /***************************************************/

        [Test]
        [Description("I-05b - with the real 3.2 upgrade file, the namespace rename BH.Engine.Common -> BH.Engine.Spatial moves the declaring type of a method in that namespace " +
            "(Query.SomeQuery, a made-up method: the rename applies to any method there).")]
        public void Method_DeclaringTypeNamespaceRenamed([Values] bool isLegacy)
        {
            BsonDocument method = Method(isLegacy, "BH.Engine.Common.Query", "SomeQuery", "System.Double");
            Key(Upgrade(method, "3.2")).Should().Be("BH.Engine.Spatial.Query.SomeQuery(System.Double)");
        }

        /***************************************************/

        [Test]
        [Description("I-09b - with the real 4.0 upgrade file, Grasshopper Compute.IRenderMeshes(IGeometry, GH_PreviewMeshArgs) is listed as deleted " +
            "(it was made internal to the Grasshopper toolkit) and throws the deleted-method NoUpdateException.")]
        public void Method_Deleted_Throws([Values] bool isLegacy)
        {
            BsonDocument method = Method(isLegacy, "BH.Engine.Grasshopper.Compute", "IRenderMeshes", "BH.oM.Geometry.IGeometry", "Grasshopper.Kernel.GH_PreviewMeshArgs");
            Action act = () => Upgrade(method, "4.0");

            act.Should().Throw<NoUpdateException>().Which.Message.Should().Contain("This method has been deleted without replacement.");
        }

        /***************************************************/

        [Test]
        [Description("I-10b - with the real 4.0 upgrade file, Reflection Modify.SetPropertyValue(List<IBHoMObject>, Type, String, Object) is listed as not upgradable " +
            "(its message points to the SetPropertyValue(object, string, object) overload) and throws the no-upgrade NoUpdateException.")]
        public void Method_NoUpgrade_Throws([Values] bool isLegacy)
        {
            BsonDocument method = Method(isLegacy, "BH.Engine.Reflection.Modify", "SetPropertyValue",
                "System.Collections.Generic.List<BH.oM.Base.IBHoMObject>", "System.Type", "System.String", "System.Object");
            Action act = () => Upgrade(method, "4.0");

            act.Should().Throw<NoUpdateException>().Which.Message.Should().Contain("This method cannot be upgraded automatically.");
        }

        /***************************************************/

        [Test]
        [Description("I-21 - with the real 4.3 and 6.3 upgrade files, the methods RevitPullConfig(…, Boolean) and InstallBasePythonEnvironment(Boolean) are upgraded to their replacements: " +
            "the 4.3 file replaces RevitPullConfig(Discipline, Boolean, PullGeometryConfig, PullRepresentationConfig, Boolean) with a version that has an extra Boolean as its third parameter, " +
            "and the 6.3 file replaces InstallBasePythonEnvironment(Boolean) with BasePythonEnvironment(Boolean). " +
            "Both are also listed in MessageForDeleted with a message describing the replacement (S-07, #13), so today this only passes because methods check the replacement first (I-11, #30). " +
            "Once #30 is fixed, it fails until those two leftover messages are removed, so the engine fix cannot go in without the content clean-up.")]
        public void RealReplacedMethods_AreUpgraded([Values] bool isLegacy)
        {
            BsonDocument revit = Method(isLegacy, "BH.Engine.Adapters.Revit.Create", "RevitPullConfig",
                "BH.oM.Adapters.Revit.Enums.Discipline", "System.Boolean", "BH.oM.Adapters.Revit.PullGeometryConfig", "BH.oM.Adapters.Revit.PullRepresentationConfig", "System.Boolean");
            Upgrade(revit, "4.3").Should().NotBeNull();

            BsonDocument python = Method(isLegacy, "BH.Engine.Python.Compute", "InstallBasePythonEnvironment", "System.Boolean");
            Upgrade(python, "6.3").Should().NotBeNull();
        }

        /***************************************************/

        [Test]
        [Description("I-17 - a method replaced in one version is then renamed through a namespace upgrade of a later version. " +
            "The 3.0 file replaces PullCaller.Pull with a new signature (same declaring type, new parameters); the 3.3 file renames the BH.UI.Components namespace. " +
            "The 3.3 file also has a method entry for the original signature, giving the same final key: the result must come from the namespace rename, not from that entry, " +
            "which a document coming from before 3.0 never reaches since 3.0 has already changed its signature.")]
        public void Method_ReplacedThenNamespaceRenamed([Values] bool isLegacy)
        {
            string originalKey = "BH.UI.Components.PullCaller.Pull(BH.Adapter.BHoMAdapter, BH.oM.Data.Requests.IRequest, System.Collections.Generic.Dictionary<System.String, System.Object>, System.Boolean)";
            string newParameters = "(BH.Adapter.BHoMAdapter, System.Object, BH.oM.Adapter.PullType, BH.oM.Adapter.ActionConfig, System.Boolean)";
            BsonDocument method = Method(isLegacy, "BH.UI.Components.PullCaller", "Pull",
                "BH.Adapter.BHoMAdapter", "BH.oM.Data.Requests.IRequest", "System.Collections.Generic.Dictionary<System.String, System.Object>", "System.Boolean");
            Key(method).Should().Be(originalKey, "the input must match the key of the 3.0 entry");

            BsonDocument v30 = Upgrade(method, "3.0");
            v30.Should().BeSameAs(BH.Engine.Versioning.Query.Converter("3.0").ToNewMethod[originalKey]);
            Key(v30).Should().Be("BH.UI.Components.PullCaller.Pull" + newParameters);

            BsonDocument v33 = Upgrade(v30, "3.3");
            Key(v33).Should().Be("BH.UI.Base.Components.PullCaller.Pull" + newParameters);
            v33.Should().NotBeSameAs(BH.Engine.Versioning.Query.Converter("3.3").ToNewMethod[originalKey], "the 3.3 result comes from the namespace rename, not from the 3.3 entry for the original signature");
        }

        /***************************************************/

        [Test]
        [Description("I-18 - a method replaced in one version and deleted in a later one ends with the deletion message. " +
            "Robot GroupBarsByLength is replaced in 3.2 (moved from BH.Engine.External.Robot.Compute to BH.Engine.Adapters.Robot.Compute, as in I-04b), " +
            "and the replacement is deleted in 4.0: ToNewVersion from 3.2 records a single event, named after the 3.2 replacement, with the 4.0 deletion message.")]
        public void Method_ReplacedThenDeleted_DeletionMessage([Values] bool isLegacy)
        {
            BsonDocument method = Method(isLegacy, "BH.Engine.External.Robot.Compute", "GroupBarsByLength",
                "System.Collections.Generic.IEnumerable<BH.oM.Structure.Elements.Bar>", "System.Double");

            BH.Engine.Versioning.Convert.ToNewVersion(method, "3.2");

            VersioningEvent e = Events.Versioning().Should().ContainSingle().Subject;
            e.NewDocument.Should().BeNull();
            e.Message.Should().StartWith("No upgrade for BH.Engine.Adapters.Robot.Compute.GroupBarsByLength(").And.Contain("has been deleted without replacement");
        }


        /***************************************************/
        /**** §J - Object types                         ****/
        /***************************************************/

        [TestCase("3.1", "BH.oM.Adapters.ETABS.EtabsConfig", "BH.oM.Adapters.ETABS.EtabsSettings", Description = "J-01b - with the real 3.1 upgrade file, an object is renamed by its exact type (EtabsConfig to EtabsSettings).")]
        [TestCase("4.0", "BH.oM.MEP.MaterialFragments.SomeFragment", "BH.oM.MEP.System.MaterialFragments.SomeFragment", Description = "J-03b - with the real 4.0 upgrade file, an object is renamed through its namespace (MEP.MaterialFragments).")]
        [Description("With the real upgrade file of the given version, an object of the old type is upgraded to the new type.")]
        public void Object_Renamed(string version, string oldType, string newType)
        {
            Upgrade(Doc($"{{ _t: '{oldType}', X: 1 }}"), version)["_t"].AsString.Should().Be(newType);
        }

        /***************************************************/

        [TestCase("4.3", "BH.oM.Humans.ViewQuality.ViewCone", "has been deleted without replacement", Description = "J-08b - with the real 4.3 upgrade file, an object whose type is listed as deleted throws the deleted-type NoUpdateException.")]
        [TestCase("4.3", "BH.oM.Humans.ViewQuality.Avalue", "cannot be upgraded automatically", Description = "J-09b - with the real 4.3 upgrade file, an object whose type is listed as not upgradable throws the no-upgrade NoUpdateException.")]
        [Description("With the real upgrade file of the given version, an object whose type is deleted or not upgradable throws a NoUpdateException with the given wording.")]
        public void Object_NoUpgrade_Throws(string version, string type, string wording)
        {
            Action act = () => Upgrade(Doc($"{{ _t: '{type}' }}"), version);
            act.Should().Throw<NoUpdateException>().Which.Message.Should().Contain($"This object type {wording}");
        }

        /***************************************************/

        [TestCase("BH.oM.OldStuff.OldVersion", "3.0", "BH.oM.Versioning.NewVersion", Description = "J-11 - v30 test fixture: upgrading from 2.4 to 3.0 renames BH.oM.OldStuff.OldVersion to BH.oM.Versioning.NewVersion, a test entry of the real 3.0 upgrade file. NewVersion is deleted in 4.2 (J-18), hence the stop at 3.0.")]
        [TestCase("BH.oM.Deprecated.Foo", "3.0", "BH.oM.Versioning.Foo", Description = "J-12 - v30 test fixture: upgrading from 2.4 to 3.0 renames BH.oM.Deprecated.Foo to BH.oM.Versioning.Foo, a test entry of the real 3.0 upgrade file.")]
        [TestCase("BH.oM.Architecture.Elements.Grid", "5.1", "BH.oM.Spatial.SettingOut.Grid", Description = "J-13 - chain v30 then v51: upgrading from 2.4 to 5.1 renames the Architecture Grid to Geometry.SettingOut.Grid in 3.0 and to Spatial.SettingOut.Grid in 5.1.")]
        [Description("An object saved with 2.4 and upgraded with the real upgrade files up to the given version gets the new type.")]
        public void Object_UpgradedFrom24(string oldType, string toVersion, string newType)
        {
            UpgradeBetween(Doc($"{{ _t: '{oldType}' }}"), "2.4", toVersion)["_t"].AsString.Should().Be(newType);
        }

        /***************************************************/

        [Test]
        [Description("J-18 - the v30 test fixture type BH.oM.Versioning.NewVersion (the target of J-11 and the type of L-13) is deleted by the real 4.2 upgrade file, " +
            "as it was only used in the initial testing of the versioning toolkit: upgrading it with 4.2 throws the deleted-type NoUpdateException. " +
            "This is why J-11 and L-13 stop at 3.0.")]
        public void Object_FixtureTypeDeletedIn42()
        {
            Action act = () => Upgrade(Doc("{ _t: 'BH.oM.Versioning.NewVersion', AplusB: 4.0, AminusB: 2.0 }"), "4.2");
            act.Should().Throw<NoUpdateException>().Which.Message.Should().Contain("This object type has been deleted without replacement.");
        }

        /***************************************************/

        [Test]
        [Description("J-14 - a later version can rename the original type directly. The 3.0 file renames Architecture.Elements.Grid to Geometry.SettingOut.Grid, " +
            "and the 5.1 file renames both Geometry.SettingOut.Grid and the original Architecture.Elements.Grid to Spatial.SettingOut.Grid. " +
            "A document from 4.0 skips 3.0 and still reaches Spatial.SettingOut.Grid through the 5.1 key for the original name (upgraded from 4.0 to 5.1).")]
        public void Object_ShortcutKeyInLaterVersion()
        {
            UpgradeBetween(Doc("{ _t: 'BH.oM.Architecture.Elements.Grid' }"), "4.0", "5.1")["_t"].AsString.Should().Be("BH.oM.Spatial.SettingOut.Grid");
        }

        /***************************************************/

        [Test]
        [Description("J-15 - rename chain across versions: the 3.2 file renames Revit.Generic.ParameterMap to Revit.Parameters.ParameterMap, " +
            "and the 4.3 file renames that to Revit.Mapping.ParameterMap. A document upgraded from 3.1 to 4.3 goes through both.")]
        public void Object_RenameChain()
        {
            UpgradeBetween(Doc("{ _t: 'BH.oM.Adapters.Revit.Generic.ParameterMap' }"), "3.1", "4.3")["_t"].AsString
                .Should().Be("BH.oM.Adapters.Revit.Mapping.ParameterMap");
        }

        /***************************************************/

        [Test]
        [Description("J-16 - a document claiming a version past the renames is not upgraded: Revit.Generic.ParameterMap is only renamed in 3.2 (then 4.3, J-15), " +
            "so with _bhomVersion 5.0 neither version is applied and the old type is kept. A wrong _bhomVersion defeats versioning. " +
            "It goes through ToNewVersion up to the current version on purpose: reading the version from the document is what it checks.")]
        public void Object_WrongVersion_NotUpgraded()
        {
            BH.Engine.Versioning.Convert.ToNewVersion(Doc("{ _t: 'BH.oM.Adapters.Revit.Generic.ParameterMap', _bhomVersion: '5.0' }"))["_t"].AsString
                .Should().Be("BH.oM.Adapters.Revit.Generic.ParameterMap");
        }


        /***************************************************/
        /**** §K - Properties                           ****/
        /***************************************************/

        [Test]
        [Description("K-01b - with the real 3.3 upgrade file, the RigidLink property MasterNode is renamed PrimaryNode. " +
            "The same file renames SlaveNodes to SecondaryNodes; only MasterNode is used here.")]
        public void Property_Renamed()
        {
            BsonDocument result = Upgrade(Doc("{ _t: 'BH.oM.Structure.Elements.RigidLink', MasterNode: { _t: 'BH.oM.Structure.Elements.Node' } }"), "3.3");

            result.Contains("PrimaryNode").Should().BeTrue();
            result.Contains("MasterNode").Should().BeFalse();
        }

        /***************************************************/

        [Test]
        [Description("K-15 - with the real 4.2 upgrade file, GradientOptions is moved to the Colours namespace and its From and To properties are renamed LowerBound and UpperBound. " +
            "The target of To is written BH.oM.Graphics.Enums.GradientOptions.UpperBound (a typo for Colours, see #13): it works because only the last segment of the target is used (K-14).")]
        public void Property_GradientOptions_RenamedWithType()
        {
            BsonDocument result = Upgrade(Doc("{ _t: 'BH.oM.Graphics.GradientOptions', From: 1.0, To: 2.0 }"), "4.2");

            result["_t"].AsString.Should().Be("BH.oM.Graphics.Colours.GradientOptions");
            result["LowerBound"].AsDouble.Should().Be(1.0);
            result["UpperBound"].AsDouble.Should().Be(2.0);
            result.Contains("From").Should().BeFalse();
            result.Contains("To").Should().BeFalse();
        }

        /***************************************************/

        [Test]
        [Description("K-06b - with the real 9.3 upgrade file, GlobalTagSettings.UseExclusionZones is listed as a deleted property (\"removed during a code refactor\"): " +
            "it is removed and the other properties are kept.")]
        public void Property_Deleted()
        {
            BsonDocument result = Upgrade(Doc("{ _t: 'BH.oM.Tagging.Settings.GlobalTagSettings', UseExclusionZones: true, Other: 1 }"), "9.3");

            result.Contains("UseExclusionZones").Should().BeFalse();
            result["Other"].AsInt32.Should().Be(1);
        }

        /***************************************************/

        [Test]
        [Description("K-12 - the 7.1 file renames the Bar property StartNode to Start (and EndNode to End). " +
            "Upgraded from 7.0 to 7.1, StartNode is renamed to Start.")]
        public void Property_BarStartNode_FromVersion70()
        {
            BsonDocument result = UpgradeBetween(Doc("{ _t: 'BH.oM.Structure.Elements.Bar', StartNode: { _t: 'BH.oM.Structure.Elements.Node' } }"), "7.0", "7.1");

            result.Contains("Start").Should().BeTrue();
            result.Contains("StartNode").Should().BeFalse();
        }


        /***************************************************/
        /**** §L - Custom upgraders                     ****/
        /***************************************************/

        [Test]
        [Description("L-10b - the 6.2 file has a custom upgrader keyed on the generic type BH.oM.Forms.InputTree`1[[System.Object]]. " +
            "It turns an InputTree<object> and its children into a BH.oM.Data.Collections.Tree<object>. This test only checks that the converter registers it under that key.")]
        public void Custom_GenericKey_Registered()
        {
            BH.Engine.Versioning.Query.Converter("6.2").ToNewObject.Keys.Should().Contain("BH.oM.Forms.InputTree`1[[System.Object]]");
        }

        /***************************************************/

        [Test]
        [Description("L-13 - v30 test fixture. Upgrading from 2.4 to 3.0 runs the 3.0 test upgrader on BH.oM.Versioning.NewVersion, which replaces A and B with AplusB (A + B) and AminusB (A - B). " +
            "The type is deleted in 4.2 (J-18), hence the stop at 3.0.")]
        public void Custom_Fixture()
        {
            BsonDocument result = UpgradeBetween(Doc("{ _t: 'BH.oM.Versioning.NewVersion', A: 3.0, B: 1.0, _bhomVersion: '2.4' }"), "2.4", "3.0");

            result.Equals(Doc("{ _t: 'BH.oM.Versioning.NewVersion', AplusB: 4.0, AminusB: 2.0 }")).Should().BeTrue();
        }

        /***************************************************/

        [TestCase("Column", "BH.oM.Physical.Elements.Column", Description = "L-14a - the v33 FramingElement upgrader turns a StructuralUsage of Column into a Column, keeping the other properties.")]
        [TestCase("Brace", "BH.oM.Physical.Elements.Bracing", Description = "L-14b - the v33 FramingElement upgrader turns a StructuralUsage of Brace into a Bracing.")]
        [TestCase("Cable", "BH.oM.Physical.Elements.Cable", Description = "L-14c - the v33 FramingElement upgrader turns a StructuralUsage of Cable into a Cable.")]
        [TestCase("Pile", "BH.oM.Physical.Elements.Pile", Description = "L-14d - the v33 FramingElement upgrader turns a StructuralUsage of Pile into a Pile.")]
        [TestCase("Beam", "BH.oM.Physical.Elements.Beam", Description = "L-14e - the v33 FramingElement upgrader turns a StructuralUsage of Beam into a Beam.")]
        [TestCase(null, "BH.oM.Physical.Elements.Beam", Description = "L-14f - missing usage: the v33 FramingElement upgrader turns an element without StructuralUsage into a Beam.")]
        [Description("The real v33 FramingElement custom upgrader picks the new type from the StructuralUsage of the object, and keeps its Name.")]
        public void Custom_BranchingOnContent(string usage, string expected)
        {
            BsonDocument doc = Doc("{ _t: 'BH.oM.Structure.Elements.FramingElement', Name: 'n', CustomData: {}, BHoM_Guid: 'g', Tags: [], Fragments: [], LocationCurve: null, Property: null }");
            if (usage != null)
                doc["StructuralUsage"] = usage;

            BsonDocument result = Upgrade(doc, "3.3");

            result["_t"].AsString.Should().Be(expected);
            result["Name"].AsString.Should().Be("n");
        }

        /***************************************************/

        [Test]
        [Description("L-20 - the 3.3 FramingElement upgrader picks the new type from StructuralUsage (L-14) and copies Name, CustomData, BHoM_Guid, Tags, Fragments, LocationCurve and Property " +
            "without checking they exist. A document without them makes it throw, and the object is not upgraded. " +
            "The exception is currently swallowed without any error (#4, pinned by L-06); once #4 is fixed, this test should also check that the error is reported.")]
        public void Custom_MissingExpectedProperty_NotUpgraded()
        {
            BsonDocument doc = Doc("{ _t: 'BH.oM.Structure.Elements.FramingElement', StructuralUsage: 'Column' }");
            Upgrade(doc, "3.3").ShouldBeNotUpgraded(doc);
        }

        /***************************************************/

        [TestCase(true, "BH.oM.CFD.Harpoon.VolumeHarpoonObject", Description = "L-15a - the v41 HarpoonObject upgrader turns an object with a Center into a VolumeHarpoonObject, moving Center to Location.")]
        [TestCase(false, "BH.oM.CFD.Harpoon.SurfaceHarpoonObject", Description = "L-15b - the v41 HarpoonObject upgrader turns an object without a Center into a SurfaceHarpoonObject.")]
        [Description("The real v41 HarpoonObject custom upgrader picks the new type depending on whether the object has a Center, which it moves to Location.")]
        public void Custom_ChangingTypeFamily(bool hasCenter, string expected)
        {
            BsonDocument doc = Doc("{ _t: 'BH.oM.CFD.Harpoon.HarpoonObject', BHoM_Guid: 'g' }");
            if (hasCenter)
                doc["Center"] = Doc("{ _t: 'BH.oM.Geometry.Point', X: 1.0, Y: 2.0, Z: 3.0 }");

            BsonDocument result = Upgrade(doc, "4.1");

            result["_t"].AsString.Should().Be(expected);
            result.Contains("Center").Should().BeFalse();
            result.Contains("Location").Should().Be(hasCenter);
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("L-19 - current behaviour: the v41 Audit upgrader expects Issues as List<Dictionary<string, object>> but arrays arrive as object[] (L-12g), " +
            "so IssueNumbers is never filled and the issues are simply removed.")]
        public void Custom_AuditIssueNumbersLost()
        {
            BsonDocument doc = Doc("{ _t: 'BH.oM.Inspection.Audit', BHoM_Guid: 'g', Issues: [ { _t: 'BH.oM.Inspection.Issue', IssueNumber: '42' } ] }");

            BsonDocument result = Upgrade(doc, "4.1");

            result.Contains("Issues").Should().BeFalse();
            result.Contains("IssueNumbers").Should().BeFalse("expected ['42'] once the upgrader handles object[]");
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static BsonDocument Upgrade(BsonDocument doc, string version)
        {
            return BH.Engine.Versioning.Modify.Upgrade(doc, BH.Engine.Versioning.Query.Converter(version));
        }

        /***************************************************/

        [Description("Applies the real converters of every version from fromVersion to toVersion (both included, both past versions), as ToNewVersion does, but stops at toVersion " +
            "so later upgrade files cannot change the result. Unlike ToNewVersion, a version that throws (e.g. a NoUpdateException for a deleted type) fails the test instead of being recorded and skipped.")]
        private static BsonDocument UpgradeBetween(BsonDocument doc, string fromVersion, string toVersion)
        {
            List<string> versions = BH.Engine.Versioning.Query.UpgradersToCall(fromVersion);
            versions.Should().Contain(toVersion, "toVersion must be between fromVersion and the current version");

            foreach (string version in versions.Take(versions.IndexOf(toVersion) + 1))
            {
                Converter converter = BH.Engine.Versioning.Query.Converter(version);
                BsonDocument result = converter == null ? null : BH.Engine.Versioning.Modify.Upgrade(doc, converter);
                if (result != null)
                    doc = result;
            }

            return doc;
        }

        /***************************************************/

        private static string Key(BsonDocument doc)
        {
            doc.Should().NotBeNull();
            return BH.Engine.Versioning.Compute.VersioningKey(doc);
        }

        /***************************************************/
    }
}

