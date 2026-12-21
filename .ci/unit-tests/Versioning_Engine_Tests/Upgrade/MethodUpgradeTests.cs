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
using static BH.Tests.Engine.Versioning.Helpers.Docs;

namespace BH.Tests.Engine.Versioning.Upgrade
{
    [Category(Categories.Unit)]
    [Description("Test plan §I - upgrade of MethodBase documents. Every case runs with parameters in the legacy (json) and the new (text) format.")]
    public class MethodUpgradeTests
    {
        /***************************************************/
        /**** Direct replacement                        ****/
        /***************************************************/

        [Test]
        [Description("I-01 - a method whose key is in the converter's method upgrades is replaced by the stored method document, in both parameter formats.")]
        public void ExactKey_ReturnsReplacement([Values] bool isLegacy)
        {
            BsonDocument replacement = Method(true, "A.NewQuery", "Bar", "A.P");
            Converter converter = new ConverterBuilder().Method("A.Query.Foo(A.P)", replacement);

            BH.Engine.Versioning.Modify.Upgrade(Method(isLegacy, "A.Query", "Foo", "A.P"), converter).Should().BeSameAs(replacement);
        }

        /***************************************************/

        [Test]
        [Description("I-02a - a constructor is matched by its \"Type(Parameters)\" key, without \".ctor\", and replaced.")]
        public void ConstructorKey_ReturnsReplacement([Values] bool isLegacy)
        {
            BsonDocument replacement = Method(true, "A.NewAdapter", ".ctor");
            Converter converter = new ConverterBuilder().Method("A.XAdapter(A.FileSettings, A.XMLSettings)", replacement);

            BH.Engine.Versioning.Modify.Upgrade(Method(isLegacy, "A.XAdapter", ".ctor", "A.FileSettings", "A.XMLSettings"), converter).Should().BeSameAs(replacement);
        }

        /***************************************************/

        [Test]
        [Description("I-03a - a method without parameters is matched by its \"Type.Method()\" key and replaced.")]
        public void NoParameterKey_ReturnsReplacement([Values] bool isLegacy)
        {
            BsonDocument replacement = Method(true, "A.NewQuery", "Foo");
            Converter converter = new ConverterBuilder().Method("A.Query.Foo()", replacement);

            BH.Engine.Versioning.Modify.Upgrade(Method(isLegacy, "A.Query", "Foo"), converter).Should().BeSameAs(replacement);
        }

        /***************************************************/

        [Test]
        [Description("I-04a - a method with a generic parameter is matched by a key written with '<' and '>', as in the upgrade files (real case from the Robot toolkit).")]
        public void GenericParameterKey_ReturnsReplacement([Values] bool isLegacy)
        {
            BsonDocument replacement = Method(true, "BH.Engine.Adapters.Robot.Compute", "GroupBarsByLength");
            Converter converter = new ConverterBuilder().Method(
                "BH.Engine.External.Robot.Compute.GroupBarsByLength(System.Collections.Generic.IEnumerable<BH.oM.Structure.Elements.Bar>, System.Double)", replacement);

            BsonDocument method = Method(isLegacy, "BH.Engine.External.Robot.Compute", "GroupBarsByLength",
                "System.Collections.Generic.IEnumerable<BH.oM.Structure.Elements.Bar>", "System.Double");

            BH.Engine.Versioning.Modify.Upgrade(method, converter).Should().BeSameAs(replacement);
        }


        /***************************************************/
        /**** Renames                                   ****/
        /***************************************************/

        [Test]
        [Description("I-05a - when the declaring type's namespace is renamed, the method keeps its name and parameters and only its declaring type changes.")]
        public void DeclaringTypeNamespaceRenamed([Values] bool isLegacy)
        {
            Converter converter = new ConverterBuilder().Type("BH.Engine.Common", "BH.Engine.Spatial");
            BsonDocument method = Method(isLegacy, "BH.Engine.Common.Query", "Foo", "System.Double");

            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(method, converter);

            Key(result).Should().Be("BH.Engine.Spatial.Query.Foo(System.Double)");
            result["MethodName"].AsString.Should().Be("Foo");
            result["Parameters"].Equals(method["Parameters"]).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("I-06 - renamed types are renamed inside the parameter types, generic arguments included, and each parameter keeps its format (json or text).")]
        public void ParameterTypeRenamed([Values] bool isLegacy)
        {
            Converter converter = new ConverterBuilder().Type("A.Old", "A.New");
            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(Method(isLegacy, "A.Query", "Foo", "System.Collections.Generic.List<A.Old>", "System.Double"), converter);

            Key(result).Should().Be("A.Query.Foo(System.Collections.Generic.List<A.New>, System.Double)");
            result["Parameters"][0].AsString.TrimStart().StartsWith("{").Should().Be(isLegacy, "the parameter format is preserved");
        }

        /***************************************************/

        [Test]
        [Description("I-07 - after renaming the parameter types, the new key is looked up in the method upgrades.")]
        public void ParameterRenamedThenKeyFound_ReturnsReplacement([Values] bool isLegacy)
        {
            BsonDocument replacement = Method(true, "A.Query", "Bar", "A.New");
            Converter converter = new ConverterBuilder()
                .Type("A.Old", "A.New")
                .Method("A.Query.Foo(A.New)", replacement);

            BH.Engine.Versioning.Modify.Upgrade(Method(isLegacy, "A.Query", "Foo", "A.Old"), converter).Should().BeSameAs(replacement);
        }

        /***************************************************/

        [Test]
        [Description("I-08 - a declaring type written as text is upgraded and stays text (not produced by the Serialiser_Engine today).")]
        public void DeclaringTypeAsText_RenamedAndStaysText()
        {
            BsonDocument method = new BsonDocument
            {
                { "_t", "System.Reflection.MethodBase" },
                { "TypeName", "A.Old.Query" },
                { "MethodName", "Foo" },
                { "Parameters", new BsonArray() }
            };

            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(method, new ConverterBuilder().Type("A.Old", "A.New"));

            result["TypeName"].AsString.Should().Be("A.New.Query");
        }


        /***************************************************/
        /**** Deleted and no-upgrade                    ****/
        /***************************************************/

        [Test]
        [Description("I-09a - a method listed as deleted throws a NoUpdateException whose message names the method key and gives the explanation from the upgrade file.")]
        public void DeletedMethod_Throws([Values] bool isLegacy)
        {
            Converter converter = new ConverterBuilder().Deleted("A.Query.Foo(A.P)", "msg");
            Action act = () => BH.Engine.Versioning.Modify.Upgrade(Method(isLegacy, "A.Query", "Foo", "A.P"), converter);

            act.Should().Throw<NoUpdateException>().Which.Message.Should().Be("No upgrade for A.Query.Foo(A.P). This method has been deleted without replacement.\nmsg");
        }

        /***************************************************/

        [Test]
        [Description("I-10a - a method listed as not upgradable throws a NoUpdateException whose message names the method key and gives the explanation from the upgrade file.")]
        public void NoUpgradeMethod_Throws([Values] bool isLegacy)
        {
            Converter converter = new ConverterBuilder().NoUpgrade("A.Query.Foo(A.P)", "msg");
            Action act = () => BH.Engine.Versioning.Modify.Upgrade(Method(isLegacy, "A.Query", "Foo", "A.P"), converter);

            act.Should().Throw<NoUpdateException>().Which.Message.Should().Be("No upgrade for A.Query.Foo(A.P). This method cannot be upgraded automatically.\nmsg");
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("I-11 - current behaviour (#30): a method both replaced and deleted in the same version is replaced, because the replacement is checked before the deletion. " +
            "Types and objects do the opposite (G-16a). Once fixed, the deletion should win and this should throw the NoUpdateException.")]
        public void ReplacedAndDeleted_ReplacementWins([Values] bool isLegacy)
        {
            BsonDocument replacement = Method(true, "A.NewQuery", "Foo", "A.P");
            Converter converter = new ConverterBuilder()
                .Method("A.Query.Foo(A.P)", replacement)
                .Deleted("A.Query.Foo(A.P)", "msg");

            BH.Engine.Versioning.Modify.Upgrade(Method(isLegacy, "A.Query", "Foo", "A.P"), converter).Should().BeSameAs(replacement);
        }

        /***************************************************/

        [Test]
        [Description("I-12a - a deleted type used in a parameter, even inside a generic, makes the method fail with the type's NoUpdateException.")]
        public void DeletedParameterType_Throws([Values] bool isLegacy)
        {
            Converter converter = new ConverterBuilder().Deleted("A.Dead", "msg");
            Action act = () => BH.Engine.Versioning.Modify.Upgrade(Method(isLegacy, "A.Query", "Foo", "System.Collections.Generic.List<A.Dead>"), converter);

            act.Should().Throw<NoUpdateException>().Which.Message.Should().StartWith("No upgrade for A.Dead. This type has been deleted");
        }

        /***************************************************/

        [Test]
        [Description("I-12b - a deleted declaring type fails the method.")]
        public void DeletedDeclaringType_Throws([Values] bool isLegacy)
        {
            Converter converter = new ConverterBuilder().Deleted("A.Query", "msg");
            Action act = () => BH.Engine.Versioning.Modify.Upgrade(Method(isLegacy, "A.Query", "Foo"), converter);

            act.Should().Throw<NoUpdateException>().Which.Message.Should().StartWith("No upgrade for A.Query. This type has been deleted");
        }


        /***************************************************/
        /**** Edge cases                                ****/
        /***************************************************/

        [TestCase("TypeName")]
        [TestCase("MethodName")]
        [TestCase("Parameters")]
        [Category(Categories.KnownIssue)]
        [Description("I-13 - current behaviour: a missing element throws instead of returning null (the null checks are dead code, see defect #15).")]
        public void MissingElement_Throws(string element)
        {
            BsonDocument method = Method(true, "A.Query", "Foo", "A.P");
            method.Remove(element);

            Action act = () => BH.Engine.Versioning.Modify.Upgrade(method, new ConverterBuilder().Type("A.P", "A.Q"));
            act.Should().Throw<KeyNotFoundException>();
        }

        /***************************************************/

        [Test]
        [NonParallelizable]
        [Category(Categories.KnownIssue)]
        [Description("I-20 - a method whose Parameters is not an array is not upgraded (returns null) rather than throwing. " +
            "Current behaviour (defect #27): this happens silently. Modify.Upgrade returns null without recording anything, " +
            "so ToNewVersion returns the document unchanged with no error and no event, although an upgrade applies to its declaring type. " +
            "Expected: an error saying that the method cannot be upgraded because its Parameters are not a list.")]
        public void ParametersNotAnArray_SilentlyNotUpgraded()
        {
            BsonDocument method = Method(true, "A.Query", "Foo", "A.P");
            method["Parameters"] = "A.P";
            Converter converter = new ConverterBuilder().Type("A.Query", "A.NewQuery");

            BH.Engine.Versioning.Modify.Upgrade(method, converter).Should().BeNull();

            Events.Clear();
            BsonDocument result;
            using (GlobalState.InjectConverters("9.3", new Dictionary<string, Converter> { { "9.3", converter } }))
                result = BH.Engine.Versioning.Convert.ToNewVersion(method, "9.3");

            result.Equals(method).Should().BeTrue();
            Events.Current().Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("I-14 - a method whose key, declaring type and parameter types match no rename, replacement or deletion returns null; entries for other methods are ignored.")]
        public void NothingApplicable_ReturnsNull([Values] bool isLegacy)
        {
            Converter converter = new ConverterBuilder()
                .Type("A.Old", "A.New")
                .Method("A.Query.Bar(A.P)", Method(true, "A.Query", "Baz"))
                .Deleted("A.Query.Foo(A.Other)", "msg");

            BH.Engine.Versioning.Modify.Upgrade(Method(isLegacy, "A.Query", "Foo", "A.P"), converter).Should().BeNull();
        }

        /***************************************************/

        [Test]
        [Description("I-15 - only the mapped overload is upgraded.")]
        public void Overloads_OnlyMappedOneUpgraded([Values] bool isLegacy)
        {
            BsonDocument replacement = Method(true, "A.Query", "Bar", "A.P");
            Converter converter = new ConverterBuilder().Method("A.Query.Foo(A.P)", replacement);

            BH.Engine.Versioning.Modify.Upgrade(Method(isLegacy, "A.Query", "Foo", "A.P"), converter).Should().BeSameAs(replacement);
            BH.Engine.Versioning.Modify.Upgrade(Method(isLegacy, "A.Query", "Foo", "A.Q"), converter).Should().BeNull();
            BH.Engine.Versioning.Modify.Upgrade(Method(isLegacy, "A.Query", "Foo", "A.P", "A.P"), converter).Should().BeNull();
        }


        /***************************************************/
        /**** Across versions                           ****/
        /***************************************************/

        [Test]
        [NonParallelizable]
        [Description("I-16 - the _bhomVersion carried by a replacement is ignored: ToNewVersion computes the list of versions once, from the source version, and applies every one of them. " +
            "The replacement from 9.2 carries the current version, so a loop that stopped on it, or restarted or jumped from it, would skip 9.3 and end on A.Middle. " +
            "In the real files a replacement carries the version of its own file, so the rule matters less in practice than this test suggests.")]
        public void ReplacementWithVersion_LaterVersionsStillApplied([Values] bool isLegacy)
        {
            BsonDocument middle = Method(true, "A.Middle", "Foo");
            middle["_bhomVersion"] = TestEnvironment.CurrentVersion;
            BsonDocument last = Method(true, "A.Last", "Foo");

            Dictionary<string, Converter> converters = new Dictionary<string, Converter>
            {
                { "9.2", new ConverterBuilder().Method("A.First.Foo()", middle) },
                { "9.3", new ConverterBuilder().Method("A.Middle.Foo()", last) },
            };

            BsonDocument result;
            using (GlobalState.InjectConverters("9.2", converters))
                result = BH.Engine.Versioning.Convert.ToNewVersion(Method(isLegacy, "A.First", "Foo"), "9.2");

            Key(result).Should().Be("A.Last.Foo()");
        }

        /***************************************************/

        [Test]
        [NonParallelizable]
        [Category(Categories.KnownIssue)]
        [Description("I-19 - current behaviour (defect #27): a method whose TypeName cannot be read is silently not upgraded. " +
            "Its lookup key loses the declaring type (\".Foo()\"), so the upgrade registered for it is never found, and ToNewVersion returns the document unchanged without any error or event. " +
            "Expected: an error saying the declaring type of the method cannot be read.")]
        public void MalformedTypeName_SilentlyNotUpgraded()
        {
            BsonDocument method = Method(true, "A.Query", "Foo");
            method["TypeName"] = "{ bad";

            Dictionary<string, Converter> converters = new Dictionary<string, Converter>
            {
                { "9.3", new ConverterBuilder().Method("A.Query.Foo()", Method(true, "A.NewQuery", "Foo")) },
            };

            Events.Clear();
            BsonDocument result;
            using (GlobalState.InjectConverters("9.3", converters))
                result = BH.Engine.Versioning.Convert.ToNewVersion(method, "9.3");

            result.Equals(method).Should().BeTrue();
            Events.Current().Should().BeEmpty();
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static string Key(BsonDocument doc)
        {
            doc.Should().NotBeNull();
            return BH.Engine.Versioning.Compute.VersioningKey(doc);
        }

        /***************************************************/
    }
}

