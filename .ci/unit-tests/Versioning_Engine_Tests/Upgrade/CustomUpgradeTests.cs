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
    [Description("Test plan §L (unit rows) - custom (explicit) object upgraders.")]
    public class CustomUpgradeTests
    {
        /***************************************************/
        /**** Setup                                     ****/
        /***************************************************/

        [SetUp]
        [Description("Clears the recorded events, so that each test only sees its own.")]
        public void SetUp()
        {
            Events.Clear();
        }


        /***************************************************/
        /**** Result handling                           ****/
        /***************************************************/

        [Test]
        [Description("L-01 - when a custom upgrader returns a dictionary, the document is replaced entirely by that dictionary; fields not in it are not carried over.")]
        public void ReturnsNewDictionary_DocumentReplaced()
        {
            Converter converter = Custom("A.Old", x => new Dictionary<string, object> { { "_t", "A.New" }, { "X", 1 } });
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.Old', Y: 2 }"), converter).Equals(Doc("{ _t: 'A.New', X: 1 }")).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("L-02 - when the old object was a BHoMObject, the BHoM properties dropped by the upgrader are copied back.")]
        public void DropsBHoMProperties_CopiedBack()
        {
            Converter converter = Custom("A.Old", x => new Dictionary<string, object> { { "_t", "A.New" } });
            BsonDocument old = Doc("{ _t: 'A.Old', BHoM_Guid: 'g', CustomData: { a: 1 }, Name: 'n', Tags: ['t'], Fragments: [], Other: 1 }");

            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(old, converter);

            result.Equals(Doc("{ _t: 'A.New', BHoM_Guid: 'g', CustomData: { a: 1 }, Name: 'n', Tags: ['t'], Fragments: [] }")).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("L-03 - without BHoM_Guid, nothing is copied back. The BHoM_Guid is how the engine recognises that the old object was a BHoMObject; without it, the Name and Tags dropped by the upgrader stay dropped.")]
        public void DropsBHoMProperties_NoGuid_NothingCopied()
        {
            Converter converter = Custom("A.Old", x => new Dictionary<string, object> { { "_t", "A.New" } });
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.Old', Name: 'n', Tags: ['t'] }"), converter).Equals(Doc("{ _t: 'A.New' }")).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("L-04 - a BHoM property set by the upgrader is not overwritten.")]
        public void SetsBHoMProperty_Kept()
        {
            Converter converter = Custom("A.Old", x => new Dictionary<string, object> { { "_t", "A.New" }, { "Name", "new" } });
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.Old', BHoM_Guid: 'g', Name: 'old' }"), converter)["Name"].AsString.Should().Be("new");
        }

        /***************************************************/

        [Test]
        [Description("L-05 - returning null leaves the document unchanged, and the renames of the same version are not applied.")]
        public void ReturnsNull_UnchangedAndNoRenames()
        {
            Converter converter = new ConverterBuilder()
                .Object("A.Old", x => null)
                .Type("A.Old", "A.New")
                .Property("A.Old.P", "A.Old.Q");

            BsonDocument doc = Doc("{ _t: 'A.Old', P: 1 }");
            BH.Engine.Versioning.Modify.Upgrade(doc, converter).ShouldBeNotUpgraded(doc);
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("L-06 - current behaviour: an exception thrown by the upgrader is swallowed silently: document unchanged, nothing recorded.")]
        public void Throws_SwallowedSilently()
        {
            Converter converter = Custom("A.Old", x => throw new InvalidOperationException("boom"));
            BsonDocument doc = Doc("{ _t: 'A.Old', P: 1 }");

            BsonDocument result = null;
            Action act = () => result = BH.Engine.Versioning.Modify.Upgrade(doc, converter);

            act.Should().NotThrow();
            result.ShouldBeNotUpgraded(doc);
            Events.Current().Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("L-07 - current behaviour: a NoUpdateException thrown by the upgrader is swallowed too, so the user never gets the 'No upgrade for' message.")]
        public void ThrowsNoUpdateException_Swallowed()
        {
            Converter converter = Custom("A.Old", x => throw new NoUpdateException("No upgrade for A.Old. Custom reason."));
            BsonDocument doc = Doc("{ _t: 'A.Old', P: 1 }");

            BsonDocument result = null;
            Action act = () => result = BH.Engine.Versioning.Modify.Upgrade(doc, converter);

            act.Should().NotThrow();
            result.ShouldBeNotUpgraded(doc);
        }

        /***************************************************/

        [Test]
        [Description("L-08 - a type rename for a type that has a custom upgrader is ignored.")]
        public void CustomAndTypeRename_RenameIgnored()
        {
            Converter converter = new ConverterBuilder()
                .Object("A.Old", x => { x["Touched"] = true; return x; })
                .Type("A.Old", "A.Renamed");

            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.Old' }"), converter);

            result["_t"].AsString.Should().Be("A.Old");
            result["Touched"].AsBoolean.Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("L-09 - the content returned by the upgrader is then upgraded with the same converter.")]
        public void ResultChildren_UpgradedAfterwards()
        {
            Converter converter = new ConverterBuilder()
                .Object("A.Old", x => new Dictionary<string, object>
                {
                    { "_t", "A.New" },
                    { "Child", new Dictionary<string, object> { { "_t", "A.OldChild" } } }
                })
                .Type("A.OldChild", "A.NewChild");

            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.Old' }"), converter)["Child"]["_t"].AsString.Should().Be("A.NewChild");
        }

        /***************************************************/

        [Test]
        [Description("L-10a - an upgrader keyed on a generic type is found from a discriminator with assembly information.")]
        public void GenericKey_MatchedOnCleanedDiscriminator()
        {
            Converter converter = Custom("BH.oM.Forms.InputTree`1[[System.Object]]", x => { x["Matched"] = true; return x; });
            BsonDocument doc = Doc("{ _t: 'BH.oM.Forms.InputTree`1[[System.Object, mscorlib, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089]]' }");

            BH.Engine.Versioning.Modify.Upgrade(doc, converter)["Matched"].AsBoolean.Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("L-11 - a discriminator with assembly information returned by the upgrader is kept as is.")]
        public void ReturnsAssemblyQualifiedType_Kept()
        {
            Converter converter = Custom("A.Old", x => new Dictionary<string, object> { { "_t", "A.New, Asm" } });
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.Old' }"), converter)["_t"].AsString.Should().Be("A.New, Asm");
        }


        /***************************************************/
        /**** Value conversion contract                 ****/
        /***************************************************/

        [TestCase("'s'", typeof(string), Description = "L-12a string - a string value reaches the custom upgrader as a System.String.")]
        [TestCase("1.5", typeof(double), Description = "L-12b double - a double value reaches the custom upgrader as a System.Double.")]
        [TestCase("NumberInt(1)", typeof(int), Description = "L-12c int - a 32-bit integer reaches the custom upgrader as a System.Int32.")]
        [TestCase("NumberLong(1)", typeof(long), Description = "L-12d long - a 64-bit integer reaches the custom upgrader as a System.Int64.")]
        [TestCase("true", typeof(bool), Description = "L-12e bool - a boolean reaches the custom upgrader as a System.Boolean.")]
        [TestCase("{ a: 1 }", typeof(Dictionary<string, object>), Description = "L-12f document - a sub-document reaches the custom upgrader as a Dictionary<string, object>.")]
        [TestCase("[ 1, 2 ]", typeof(object[]), Description = "L-12g array - an array reaches the custom upgrader as an object[].")]
        [TestCase("[ { a: 1 } ]", typeof(object[]), Description = "L-12h array of documents (not a List) - an array of sub-documents also reaches the custom upgrader as an object[].")]
        [TestCase("ISODate('2020-01-01T00:00:00Z')", typeof(DateTime), Description = "L-12i date - a date reaches the custom upgrader as a System.DateTime.")]
        [TestCase("BinData(4, 'AAAAAAAAAAAAAAAAAAAAAA==')", typeof(Guid), Description = "L-12j guid (standard representation, as written by the Serialiser_Engine) - a guid reaches the custom upgrader as a System.Guid.")]
        [Description("Each kind of BSON value of a property reaches a custom upgrader as the .NET type of the test case.")]
        public void Values_ArriveAsDotNetTypes(string json, Type expected)
        {
            object received = null;
            Converter converter = Custom("A.Old", x => { received = x["V"]; return x; });

            BH.Engine.Versioning.Modify.Upgrade(Doc($"{{ _t: 'A.Old', V: {json} }}"), converter);

            received.Should().BeOfType(expected);
        }

        /***************************************************/

        [Test]
        [Description("L-12k - null arrives as null.")]
        public void NullValue_ArrivesAsNull()
        {
            bool called = false;
            object received = "not null";
            Converter converter = Custom("A.Old", x => { called = true; received = x["V"]; return x; });

            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.Old', V: null }"), converter);

            called.Should().BeTrue();
            received.Should().BeNull();
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static Converter Custom(string type, CustomVersioningMethod upgrader)
        {
            return new ConverterBuilder().Object(type, upgrader);
        }

        /***************************************************/
    }
}

