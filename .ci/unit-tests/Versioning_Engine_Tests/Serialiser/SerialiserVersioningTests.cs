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

using BH.oM.Base;
using BH.oM.Versioning;
using BH.Tests.Engine.Versioning.Helpers;
using FluentAssertions;
using MongoDB.Bson;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using static BH.Tests.Engine.Versioning.Helpers.Docs;

namespace BH.Tests.Engine.Versioning.Serialiser
{
    [Category(Categories.Regression)]
    [NonParallelizable]
    [Description("Test plan §P - versioning triggered by the Serialiser_Engine (FromJson / FromBson) with the installed upgrade files. " +
        "Types that are not referenced by this project are loaded by the serialiser from the BHoM assemblies folder.")]
    public class SerialiserVersioningTests
    {
        /***************************************************/
        /**** Setup                                     ****/
        /***************************************************/

        [OneTimeSetUp]
        [Description("Loads the oM assemblies of the upgraded types used by these tests (Spatial, Data, Physical, Structure), since no assembly resolver is registered in the test host.")]
        public void OneTimeSetUp()
        {
            // No assembly resolver is registered in the test host, so the serialiser only finds types from loaded assemblies.
            // Load the oM assemblies of the upgraded types used below that this project does not reference.
            foreach (string name in new[] { "Spatial_oM", "Data_oM", "Physical_oM", "Structure_oM" })
            {
                string path = System.IO.Path.Combine(BH.Engine.Base.Query.BHoMFolder(), name + ".dll");
                if (System.IO.File.Exists(path))
                    BH.Engine.Base.Compute.LoadAssembly(path);
            }
        }

        /***************************************************/

        [SetUp]
        [Description("Makes each test inconclusive when the BHoM upgrade files are not installed, and clears the recorded events.")]
        public void SetUp()
        {
            TestEnvironment.RequireUpgrades();
            Events.Clear();
        }


        /***************************************************/
        /**** Objects                                   ****/
        /***************************************************/

        [Test]
        [Description("P-01 - an object of a renamed type deserialises to the new type with its properties, and raises a versioning event describing the object returned. " +
            "Input: a 5.0 BH.oM.Geometry.SettingOut.Grid named A with a Line as Curve. Today the only real upgrade it goes through is the 5.1 type rename to BH.oM.Spatial.SettingOut.Grid, " +
            "with Name and Curve unchanged. The final type and the curve property name are not hard-coded, so later upgrade files do not break the test: " +
            "it checks that the object is no longer the old type, that the event's new document is the type returned, and that the name and the line are kept. " +
            "The real type chain is pinned by J-13 between past versions.")]
        public void RenamedObject_NewTypeWithProperties()
        {
            object result = BH.Engine.Serialiser.Convert.FromJson(GridJson("5.0"));

            result.Should().BeAssignableTo<IBHoMObject>().And.NotBeOfType<CustomObject>();
            string newType = result.GetType().FullName;
            newType.Should().NotBe("BH.oM.Geometry.SettingOut.Grid");
            ((IBHoMObject)result).Name.Should().Be("A");
            result.GetType().GetProperties()
                .Where(p => p.GetIndexParameters().Length == 0)
                .Select(p => p.GetValue(result))
                .OfType<BH.oM.Geometry.Line>()
                .Should().Contain(l => l.Start.X == 0 && l.Start.Y == 0 && l.Start.Z == 0 && l.End.X == 1 && l.End.Y == 0 && l.End.Z == 0, "the curve is kept, whatever its property is called");

            Events.Versioning().Should().Contain(e =>
                e.OldDocument == "BH.oM.Geometry.SettingOut.Grid" && e.NewDocument == newType && e.OldVersion == "5.0",
                "other events may come from nested objects upgraded by later files");
            Events.Errors().Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("P-14 - current behaviour: the discriminator of a renamed object is resolved through versioning twice during deserialisation, " +
            "so the same versioning event is recorded twice for a single object. " +
            "Robust to later upgrade files: it does not depend on the final type or on how many objects get upgraded, only on every distinct event being recorded exactly twice, " +
            "including the one for the 5.0 Grid itself.")]
        public void RenamedObject_EventRecordedTwice()
        {
            BH.Engine.Serialiser.Convert.FromJson(GridJson("5.0"));

            List<IGrouping<string, VersioningEvent>> groups = Events.Versioning().GroupBy(x => x.Message).ToList();
            groups.Should().NotBeEmpty();
            groups.Should().OnlyContain(g => g.Count() == 2, "each versioning event is recorded twice");
            groups.Should().Contain(g => g.First().OldDocument == "BH.oM.Geometry.SettingOut.Grid" && g.First().OldVersion == "5.0");
        }

        /***************************************************/

        [Test]
        [Description("P-02 - an object of a deleted type becomes a CustomObject keeping its type and version, with a 'No upgrade for' error.")]
        public void DeletedObject_CustomObject()
        {
            object result = BH.Engine.Serialiser.Convert.FromJson("{ \"_t\": \"BH.oM.Humans.ViewQuality.ViewCone\", \"Radius\": 1.0, \"_bhomVersion\": \"4.2\" }");

            CustomObject custom = result.Should().BeOfType<CustomObject>().Subject;
            custom.CustomData["_t"].Should().Be("BH.oM.Humans.ViewQuality.ViewCone");
            custom.CustomData["_bhomVersion"].Should().Be("4.2");
            Events.Errors().Should().Contain(x => x.Message.StartsWith("No upgrade for BH.oM.Humans.ViewQuality.ViewCone"));
        }

        /***************************************************/

        [Test]
        [Description("P-09 - versioning upgrades the document, but to a type that does not exist in the oM. The serialiser does not know BH.oM.OldStuff.OldVersion, so it calls versioning: " +
            "the 3.0 test fixture renames it to BH.oM.Versioning.NewVersion, then the 4.2 file throws because that type was deleted (error recorded, renamed document kept). " +
            "The serialiser then deserialises the upgraded document with isUpgraded = true, so it does not call versioning again on an unknown type: " +
            "it returns a CustomObject (holding _t NewVersion and the original _bhomVersion 2.4) and records the 'unknown type -> data returned as custom objects' error, without infinite recursion.")]
        public void UpgradedToUnknownType_CustomObject()
        {
            object result = BH.Engine.Serialiser.Convert.FromJson("{ \"_t\": \"BH.oM.OldStuff.OldVersion\", \"A\": 1.0, \"_bhomVersion\": \"2.4\" }");

            CustomObject custom = result.Should().BeOfType<CustomObject>().Subject;
            custom.CustomData["_t"].Should().Be("BH.oM.Versioning.NewVersion", "the 3.0 rename was applied before the 4.2 deletion");
            custom.CustomData["_bhomVersion"].Should().Be("2.4");
            custom.CustomData["A"].Should().Be(1.0);
            Events.Errors().Should().Contain(x => x.Message.Contains("deleted without replacement"));
            Events.Errors().Should().Contain(x => x.Message == "The type BH.oM.Versioning.NewVersion from version 2.4 is unknown -> data returned as custom objects.");
        }

        /***************************************************/

        [Test]
        [Description("P-10 - current objects round trip without any versioning event.")]
        public void CurrentObjects_RoundTripWithoutVersioning()
        {
            List<Type> types = typeof(BH.oM.Geometry.Point).Assembly.GetExportedTypes()
                .Where(x => typeof(IObject).IsAssignableFrom(x) && !x.IsAbstract && !x.IsInterface && !x.IsGenericTypeDefinition && x.GetConstructor(Type.EmptyTypes) != null)
                .ToList();
            types.Should().NotBeEmpty();

            List<string> failures = new List<string>();
            foreach (Type type in types)
            {
                Events.Clear();
                object instance = Activator.CreateInstance(type);
                object copy = BH.Engine.Serialiser.Convert.FromJson(BH.Engine.Serialiser.Convert.ToJson(instance));

                if (copy == null || copy.GetType() != type)
                    failures.Add($"{type.FullName}: returned {copy?.GetType().FullName ?? "null"}");
                else if (Events.Versioning().Any())
                    failures.Add($"{type.FullName}: {Events.Versioning().First().Message}");
            }

            failures.Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("P-11 - ToJson writes the current version on objects, types and methods.")]
        public void ToJson_WritesCurrentVersion()
        {
            string version = TestEnvironment.CurrentVersion;

            BsonDocument.Parse(BH.Engine.Serialiser.Convert.ToJson(new BH.oM.Geometry.Point()))["_bhomVersion"].AsString.Should().Be(version);
            BsonDocument.Parse(BH.Engine.Serialiser.Convert.ToJson(typeof(BH.oM.Geometry.Point)))["_bhomVersion"].AsString.Should().Be(version);
            BsonDocument.Parse(BH.Engine.Serialiser.Convert.ToJson(typeof(Math).GetMethod("Abs", new[] { typeof(double) })))["_bhomVersion"].AsString.Should().Be(version);
        }


        /***************************************************/
        /**** Methods                                   ****/
        /***************************************************/

        [Test]
        [Description("P-03 - a method that was moved deserialises to the current method, with parameters in either format (also covers P-04).")]
        public void MovedMethod_Deserialised([Values] bool isLegacy)
        {
            BsonDocument method = Method(isLegacy, "BH.Engine.Serialiser.Create", "MethodBase",
                "System.Type", "System.String", "System.Collections.Generic.List<System.String>");
            method["TypeName"] = TypeDoc("BH.Engine.Serialiser.Create, Serialiser_Engine").ToJson();
            method["_bhomVersion"] = "6.0";

            object result = BH.Engine.Serialiser.Convert.FromBson(method);

            MethodBase deserialised = result.Should().BeAssignableTo<MethodBase>().Subject;
            deserialised.Name.Should().Be("MethodBase");
            deserialised.DeclaringType.FullName.Should().NotBe("BH.Engine.Serialiser.Create");
        }


        /***************************************************/
        /**** Types                                     ****/
        /***************************************************/

        [Test]
        [Description("P-07a - a type document carrying its own _bhomVersion is upgraded from that version.")]
        public void TypeDocument_OwnVersion()
        {
            object result = BH.Engine.Serialiser.Convert.FromBson(Doc("{ _t: 'System.Type', Name: 'BH.oM.Geometry.SettingOut.Grid', _bhomVersion: '5.0' }"));
            ShouldBeUpgradedGridType((Type)result);
        }

        /***************************************************/

        [Test]
        [Description("P-06 - a type stored as a string property value is upgraded.")]
        public void TypeAsString_Upgraded()
        {
            object result = BH.Engine.Serialiser.Convert.FromJson("{ \"_t\": \"BH.oM.Data.Requests.FilterRequest\", \"Type\": \"BH.oM.Geometry.SettingOut.Grid\", \"_bhomVersion\": \"5.0\" }");
            ShouldBeUpgradedGridType(TypeProperty(result));
        }

        /***************************************************/

        [Test]
        [Description("P-07b - a nested type document with its own version uses it, even when the root claims a later version.")]
        public void NestedTypeDocument_OwnVersionWins()
        {
            object result = BH.Engine.Serialiser.Convert.FromJson("{ \"_t\": \"BH.oM.Data.Requests.FilterRequest\", \"Type\": { \"_t\": \"System.Type\", \"Name\": \"BH.oM.Geometry.SettingOut.Grid\", \"_bhomVersion\": \"5.0\" }, \"_bhomVersion\": \"9.0\" }");
            ShouldBeUpgradedGridType(TypeProperty(result));
        }

        /***************************************************/

        [Test]
        [Description("P-12 - a nested type document without version uses the version of the root: the type is upgraded, the versioning event is from 5.0, and no error is recorded.")]
        public void NestedTypeDocument_RootVersionPassedDown()
        {
            object result = BH.Engine.Serialiser.Convert.FromJson("{ \"_t\": \"BH.oM.Data.Requests.FilterRequest\", \"Type\": { \"_t\": \"System.Type\", \"Name\": \"BH.oM.Geometry.SettingOut.Grid\" }, \"_bhomVersion\": \"5.0\" }");
            ShouldBeUpgradedGridType(TypeProperty(result));
            Events.Versioning().Should().NotBeEmpty().And.Contain(e => e.OldDocument == "BH.oM.Geometry.SettingOut.Grid")
                .And.OnlyContain(e => e.OldVersion == "5.0", "the root version is passed down to the nested type");
            Events.Errors().Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("P-08 - the generic placeholder T is not sent to versioning and raises no error.")]
        public void GenericPlaceholder_NoVersioningNoError()
        {
            BH.Engine.Serialiser.Convert.FromBson(Doc("{ _t: 'System.Type', Name: 'T', _bhomVersion: '5.0' }")).Should().BeNull();

            Events.Errors().Should().BeEmpty();
            Events.Versioning().Should().BeEmpty();
        }

        /***************************************************/

        [TestCase("Column", "BH.oM.Physical.Elements.Column")]
        [TestCase("Brace", "BH.oM.Physical.Elements.Bracing")]
        [TestCase("Beam", "BH.oM.Physical.Elements.Beam")]
        [Category(Categories.KnownIssue)]
        [Description("P-13 - current behaviour: an object whose type has both a type rename and a custom upgrader in the same version (v33 FramingElement) " +
            "is resolved by the serialiser through the type rename only (-> the interface IFramingElement), which it then fails to instantiate: FromJson throws. " +
            "Expected: the custom upgrader runs, as with Convert.ToNewVersion (L-14a to L-14f), giving the expected type.")]
        public void TypeRenamedAndCustomUpgrader_FromJsonThrows(string usage, string expected)
        {
            string json = "{ \"_t\": \"BH.oM.Structure.Elements.FramingElement\", \"Name\": \"n\", \"CustomData\": {}, \"BHoM_Guid\": \"6a2b1b86-8ae3-4bc0-8341-26f220d4d35e\", \"Tags\": [], \"Fragments\": [], " +
                $"\"LocationCurve\": null, \"Property\": null, \"StructuralUsage\": \"{usage}\", \"_bhomVersion\": \"3.2\" }}";

            Action act = () => BH.Engine.Serialiser.Convert.FromJson(json);
            act.Should().Throw<MissingMethodException>().WithMessage("*interface*"); // Only .NET names the type in the message, not .NET Framework

            // What Convert.ToNewVersion gives for the same document
            BH.Engine.Versioning.Convert.ToNewVersion(BsonDocument.Parse(json))["_t"].AsString.Should().EndWith("." + expected.Split('.').Last());
        }


        /***************************************************/
        /**** Nested objects                            ****/
        /***************************************************/

        [Test]
        [Description("P-15 - a document without _t at its root (e.g. a serialised Dictionary<string, T>) is deserialised as a CustomObject, " +
            "and each nested object is versioned on its own as the deserialiser reaches it: an object of a renamed type comes back as the new type. " +
            "Convert.ToNewVersion would leave the same root untouched (F-02), but the deserialiser does not rely on it.")]
        public void RootWithoutType_NestedObjectUpgraded()
        {
            object result = BH.Engine.Serialiser.Convert.FromJson($"{{ \"Grid\": {GridJson("5.0")} }}");

            result.Should().BeOfType<CustomObject>();
            ShouldBeUpgradedGridType(((CustomObject)result).CustomData["Grid"].GetType());
            Events.Errors().Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("P-17 - an object of a renamed type stored in the CustomData of a current parent is upgraded: " +
            "the parent needs no upgrade, so the deserialiser versions the nested object on its own when it reaches it.")]
        public void CustomDataOfCurrentParent_NestedObjectUpgraded()
        {
            object result = BH.Engine.Serialiser.Convert.FromJson(BarJson(TestEnvironment.CurrentVersion, "Start"));

            result.GetType().FullName.Should().Be("BH.oM.Structure.Elements.Bar");
            ShouldBeUpgradedGridType(((IBHoMObject)result).CustomData["Grid"].GetType());
            Events.Errors().Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("P-16 - an object of a renamed type stored in the CustomData of a parent that itself needs an upgrade (a 7.0 Bar with StartNode). " +
            "Current behaviour (defect #28): the nested object is not upgraded. The parent is upgraded through Convert.ToNewVersion, which does not go into CustomData (#16), " +
            "and the result is deserialised with isUpgraded = true, which turns off the serialiser's own versioning for everything inside it. " +
            "The nested object comes back as a CustomObject keeping its old _t and version, with two errors. Expected: the upgraded Grid type, as in P-17.")]
        public void CustomDataOfUpgradedParent_NestedObjectNotUpgraded()
        {
            object result = BH.Engine.Serialiser.Convert.FromJson(BarJson("7.0", "StartNode"));

            result.GetType().FullName.Should().Be("BH.oM.Structure.Elements.Bar");
            result.GetType().GetProperty("Start").GetValue(result).Should().NotBeNull("the parent itself is upgraded (StartNode -> Start)");

            CustomObject grid = ((IBHoMObject)result).CustomData["Grid"].Should().BeOfType<CustomObject>().Subject;
            grid.CustomData["_t"].Should().Be("BH.oM.Geometry.SettingOut.Grid");
            grid.CustomData["_bhomVersion"].Should().Be("5.0");
            Events.Errors().Select(x => x.Message).Should().BeEquivalentTo(
                "Failed to convert the string into a type: BH.oM.Geometry.SettingOut.Grid",
                "The type BH.oM.Geometry.SettingOut.Grid from version 5.0 is unknown -> data returned as custom objects.");
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        // A Bar whose start node is written under the given property name, with a 5.0 Grid (renamed type) in its CustomData
        private static string BarJson(string version, string startProperty)
        {
            return "{ \"_t\": \"BH.oM.Structure.Elements.Bar\", " +
                $"\"{startProperty}\": {{ \"_t\": \"BH.oM.Structure.Elements.Node\", \"_bhomVersion\": \"{version}\" }}, " +
                $"\"CustomData\": {{ \"Grid\": {GridJson("5.0")} }}, " +
                $"\"_bhomVersion\": \"{version}\" }}";
        }

        /***************************************************/

        private static string GridJson(string version)
        {
            return "{ \"_t\": \"BH.oM.Geometry.SettingOut.Grid\", \"Name\": \"A\", " +
                "\"Curve\": { \"_t\": \"BH.oM.Geometry.Line\", \"Start\": { \"_t\": \"BH.oM.Geometry.Point\", \"X\": 0.0, \"Y\": 0.0, \"Z\": 0.0 }, \"End\": { \"_t\": \"BH.oM.Geometry.Point\", \"X\": 1.0, \"Y\": 0.0, \"Z\": 0.0 } }, " +
                $"\"_bhomVersion\": \"{version}\" }}";
        }

        /***************************************************/

        [Description("Asserts that the 5.0 BH.oM.Geometry.SettingOut.Grid was upgraded to an oM type: not null, not the old type, not a CustomObject. " +
            "The final type is not hard-coded, so later upgrade files do not break the tests using it; the real type chain is pinned by J-13 between past versions.")]
        private static void ShouldBeUpgradedGridType(Type type)
        {
            type.Should().NotBeNull();
            type.FullName.Should().NotBe("BH.oM.Geometry.SettingOut.Grid");
            type.Should().NotBe(typeof(CustomObject));
            typeof(IBHoMObject).IsAssignableFrom(type).Should().BeTrue("the Grid is upgraded to an oM type");
        }

        /***************************************************/

        private static Type TypeProperty(object result)
        {
            result.Should().NotBeNull();
            result.GetType().FullName.Should().Be("BH.oM.Data.Requests.FilterRequest");
            Type type = result.GetType().GetProperty("Type").GetValue(result) as Type;
            type.Should().NotBeNull();
            return type;
        }

        /***************************************************/
    }
}

