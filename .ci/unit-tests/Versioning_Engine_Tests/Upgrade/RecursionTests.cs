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
    [Description("Test plan §M - recursion into the structure of documents.")]
    public class RecursionTests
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
        /**** Properties and arrays                     ****/
        /***************************************************/

        [Test]
        [Description("M-01 - an object stored in a property of another object is upgraded.")]
        public void PropertyValue_Upgraded()
        {
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', P: { _t: 'A.Old' } }"), Rename)["P"]["_t"].AsString.Should().Be("A.New");
        }

        /***************************************************/

        [Test]
        [Description("M-02 - every object in an array is upgraded, the others are kept, and the order is preserved.")]
        public void ArrayItems_UpgradedInOrder()
        {
            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', L: [ { _t: 'A.Old', i: 0 }, { _t: 'A.Other', i: 1 }, { _t: 'A.Old', i: 2 } ] }"), Rename);

            result["L"].Equals(Doc("{ L: [ { _t: 'A.New', i: 0 }, { _t: 'A.Other', i: 1 }, { _t: 'A.New', i: 2 } ] }")["L"]).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("M-03 - objects inside arrays of arrays are upgraded.")]
        public void NestedArrays_Upgraded()
        {
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', L: [ [ { _t: 'A.Old' } ] ] }"), Rename)["L"][0][0]["_t"].AsString.Should().Be("A.New");
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("M-04 - current behaviour: when an item of an array is upgraded, primitive items (numbers, strings, nulls) are dropped from the array.")]
        public void MixedArray_PrimitivesDroppedWhenUpgraded()
        {
            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', L: [ 1, { _t: 'A.Old' }, 's', null, [ 2, { _t: 'A.Old' } ] ] }"), Rename);

            result["L"].Equals(Doc("{ L: [ { _t: 'A.New' }, [ { _t: 'A.New' } ] ] }")["L"]).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("M-15 - an array where nothing is upgraded is kept as is, primitives included.")]
        public void MixedArray_NothingUpgraded_Kept()
        {
            BsonDocument doc = Doc("{ _t: 'A.T', L: [ 1, { _t: 'A.Other' }, 's', null ] }");
            BH.Engine.Versioning.Modify.Upgrade(doc, Rename).ShouldBeNotUpgraded(doc);
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("M-05 - current behaviour: CustomData (and any Dictionary<string, T>) is serialised as a sub-document without _t, " +
            "which Modify.Upgrade does not recurse into, so the objects it contains are never upgraded.")]
        public void CustomData_ContentNotUpgraded()
        {
            BsonDocument doc = Doc("{ _t: 'A.T', BHoM_Guid: 'g', CustomData: { key: { _t: 'A.Old' }, list: [ { _t: 'A.Old' } ] } }");
            BH.Engine.Versioning.Modify.Upgrade(doc, Rename).ShouldBeNotUpgraded(doc);
        }

        /***************************************************/

        [Test]
        [Description("M-06 - fragments are serialised as an array of objects and are upgraded.")]
        public void Fragments_Upgraded()
        {
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', Fragments: [ { _t: 'A.Old' } ] }"), Rename)["Fragments"][0]["_t"].AsString.Should().Be("A.New");
        }

        /***************************************************/

        [Test]
        [Description("M-07 - dictionaries with non-string keys are serialised as [{ k, v }] and both are upgraded.")]
        public void KeyValueArray_Upgraded()
        {
            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', D: [ { k: { _t: 'A.Old' }, v: { _t: 'A.Old' } } ] }"), Rename);

            result["D"][0]["k"]["_t"].AsString.Should().Be("A.New");
            result["D"][0]["v"]["_t"].AsString.Should().Be("A.New");
        }

        /***************************************************/

        [Test]
        [Description("M-08 - a System.Type stored as a property value is upgraded.")]
        public void TypeValue_Upgraded()
        {
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', P: { _t: 'System.Type', Name: 'A.Old' } }"), Rename)["P"]["Name"].AsString.Should().Be("A.New");
        }

        /***************************************************/

        [Test]
        [Description("M-09 - a method stored as a property value is upgraded, in both parameter formats.")]
        public void MethodValue_Upgraded([Values] bool isLegacy)
        {
            BsonDocument doc = new BsonDocument { { "_t", "A.T" }, { "Method", Method(isLegacy, "A.Query", "Foo", "A.Old") } };
            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(doc, Rename);

            BH.Engine.Versioning.Compute.VersioningKey(result["Method"].AsBsonDocument).Should().Be("A.Query.Foo(A.New)");
        }

        /***************************************************/

        [Test]
        [Description("M-10 - an object nested 10 levels deep is still reached and upgraded.")]
        public void DeepNesting_Upgraded()
        {
            BsonDocument leaf = Doc("{ _t: 'A.Old' }");
            BsonDocument doc = leaf;
            for (int i = 0; i < 10; i++)
                doc = new BsonDocument { { "_t", "A.T" }, { "P", doc } };

            BsonValue result = BH.Engine.Versioning.Modify.Upgrade(doc, Rename);
            for (int i = 0; i < 10; i++)
                result = result["P"];

            result["_t"].AsString.Should().Be("A.New");
        }

        /***************************************************/

        [Test]
        [Description("M-14 - both the generic argument of the discriminator and the elements are upgraded.")]
        public void GenericGroup_TypeAndElementsUpgraded()
        {
            BsonDocument doc = Doc("{ _t: 'BH.oM.Base.BHoMGroup`1[[A.Old, Asm]]', Elements: [ { _t: 'A.Old' } ] }");
            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(doc, Rename);

            result["_t"].AsString.Should().Be("BH.oM.Base.BHoMGroup`1[[A.New]]");
            result["Elements"][0]["_t"].AsString.Should().Be("A.New");
        }


        /***************************************************/
        /**** Failures and no-ops                       ****/
        /***************************************************/

        [Test]
        [Description("M-16 - a deleted child fails the upgrade of its parent.")]
        public void DeletedChild_Throws()
        {
            Converter converter = new ConverterBuilder().Type("A.Parent", "A.NewParent").Deleted("A.Dead", "msg");
            Action act = () => BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.Parent', P: { _t: 'A.Dead' } }"), converter);

            act.Should().Throw<NoUpdateException>();
        }

        /***************************************************/

        [Test]
        [NonParallelizable]
        [Category(Categories.KnownIssue)]
        [Description("M-11 - current behaviour: in ToNewVersion, the rename of the parent in the version where its child is deleted is lost, " +
            "although the renames of the other versions are applied.")]
        public void DeletedChild_ParentRenameOfThatVersionLost()
        {
            Dictionary<string, Converter> converters = new Dictionary<string, Converter>
            {
                { "9.2", new ConverterBuilder().Type("A.Parent", "A.Parent2").Deleted("A.Dead", "msg") },
                { "9.3", new ConverterBuilder().Type("A.Parent", "A.Parent3").Type("A.Parent2", "A.Parent4") },
            };

            BsonDocument result;
            using (GlobalState.InjectConverters("9.2", converters))
                result = BH.Engine.Versioning.Convert.ToNewVersion(Doc("{ _t: 'A.Parent', P: { _t: 'A.Dead' } }"), "9.2");

            result["_t"].AsString.Should().Be("A.Parent3", "the 9.2 rename to A.Parent2 was lost, so 9.3 applies the rename of A.Parent");
            Events.Errors().Should().ContainSingle(x => x.Message.StartsWith("No upgrade for A.Dead"));
        }

        /***************************************************/

        [Test]
        [Description("M-12 - a document with properties, arrays and k/v entries, none of which needs upgrading, is not upgraded at any level: Upgrade returns null, or an equal copy until #29 is fixed.")]
        public void NothingToUpgrade_NotUpgraded()
        {
            BsonDocument doc = Doc("{ _t: 'A.T', P: { _t: 'A.Other' }, L: [ 1, { _t: 'A.Other' } ], D: [ { k: 1, v: { _t: 'A.Other' } } ] }");
            BH.Engine.Versioning.Modify.Upgrade(doc, Rename).ShouldBeNotUpgraded(doc);
        }

        /***************************************************/

        [Test]
        [Description("M-13 - a DBNull document, which is how the Serialiser_Engine writes null, gives null from ToNewVersion rather than an error.")]
        public void DBNullRoot_ToNewVersionReturnsNull()
        {
            BH.Engine.Versioning.Convert.ToNewVersion(Doc("{ _t: 'DBNull' }"), "9.3").Should().BeNull();
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static Converter Rename
        {
            get { return new ConverterBuilder().Type("A.Old", "A.New"); }
        }

        /***************************************************/
    }
}

