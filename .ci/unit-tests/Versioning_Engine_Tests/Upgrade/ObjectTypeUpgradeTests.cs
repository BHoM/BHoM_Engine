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
using static BH.Tests.Engine.Versioning.Helpers.Docs;

namespace BH.Tests.Engine.Versioning.Upgrade
{
    [Category(Categories.Unit)]
    [Description("Test plan §J (unit rows) - upgrade of the type (_t) of object documents.")]
    public class ObjectTypeUpgradeTests
    {
        /***************************************************/
        /**** Renames                                   ****/
        /***************************************************/

        [Test]
        [Description("J-01a - a renamed object type gets its new _t, and every other property is kept unchanged.")]
        public void ExactRename_OtherPropertiesUntouched()
        {
            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.Old', X: 1, Y: 'y', Z: [1, 2] }"), Map("A.Old", "A.New"));

            result.Equals(Doc("{ _t: 'A.New', X: 1, Y: 'y', Z: [1, 2] }")).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("J-02a - assembly information is dropped from the upgraded discriminator.")]
        public void AssemblyQualified_Renamed()
        {
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.Old, Asm, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null' }"), Map("A.Old", "A.New"))["_t"].AsString.Should().Be("A.New");
        }

        /***************************************************/

        [Test]
        [Description("J-02b - a discriminator with assembly information that is not renamed is not upgraded: null, or an equal copy until #29 is fixed.")]
        public void AssemblyQualified_NotRenamed_Kept()
        {
            BsonDocument doc = Doc("{ _t: 'A.Other, Asm, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null' }");
            BH.Engine.Versioning.Modify.Upgrade(doc, Map("A.Old", "A.New")).ShouldBeNotUpgraded(doc);
        }

        /***************************************************/

        [Test]
        [Description("J-03a - a namespace rename also applies to the object types in that namespace (real case from the MEP toolkit).")]
        public void NamespaceRename()
        {
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'BH.oM.MEP.MaterialFragments.X' }"), Map("BH.oM.MEP.MaterialFragments", "BH.oM.MEP.System.MaterialFragments"))["_t"].AsString
                .Should().Be("BH.oM.MEP.System.MaterialFragments.X");
        }


        /***************************************************/
        /**** Generics                                  ****/
        /***************************************************/

        [Test]
        [Description("J-04 - the generic argument is renamed and its assembly information dropped.")]
        public void GenericArgument_Renamed()
        {
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'NS.Group`1[[A.Old, Asm, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]' }"), Map("A.Old", "A.New"))["_t"].AsString
                .Should().Be("NS.Group`1[[A.New]]");
        }

        /***************************************************/

        [Test]
        [Description("J-05 - the outer type of a generic _t is renamed and its generic arguments are kept.")]
        public void GenericOuterType_Renamed()
        {
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'NS.Old`1[[NS.A]]' }"), Map("NS.Old", "NS.New"))["_t"].AsString.Should().Be("NS.New`1[[NS.A]]");
        }

        /***************************************************/

        [Test]
        [Description("J-06 - each generic argument of a _t is upgraded on its own: only the renamed one changes. The assembly names are dropped from all of them.")]
        public void TwoGenericArguments_EachCheckedIndependently()
        {
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'NS.Dict`2[[NS.A, x],[NS.B, y]]' }"), Map("NS.B", "NS.C"))["_t"].AsString.Should().Be("NS.Dict`2[[NS.A],[NS.C]]");
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("J-07 - current behaviour: nested multi-argument generics are split naively on '],[' and the parsing throws. " +
            "Expected: 'NS.List`1[[NS.Dict`2[[NS.New],[NS.B]]]]'.")]
        public void GenericOfGeneric_Throws()
        {
            BsonDocument doc = Doc("{ _t: 'NS.List`1[[NS.Dict`2[[NS.A, x],[NS.B, y]], z]]' }");
            Action act = () => BH.Engine.Versioning.Modify.Upgrade(doc, Map("NS.A", "NS.New"));

            act.Should().Throw<ArgumentOutOfRangeException>();
        }

        /***************************************************/

        [Test]
        [Description("J-17 - a single-argument generic of a generic works. The generic argument nested inside another generic is renamed, and the assembly names are dropped at every level.")]
        public void GenericOfSingleArgumentGeneric_Renamed()
        {
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'NS.List`1[[NS.Group`1[[NS.A, x]], z]]' }"), Map("NS.Group", "NS.Set"))["_t"].AsString
                .Should().Be("NS.List`1[[NS.Set`1[[NS.A]]]]");
        }


        /***************************************************/
        /**** Deleted and no-upgrade                    ****/
        /***************************************************/

        [Test]
        [Description("J-08a - an object whose type is listed as deleted throws a NoUpdateException whose message names the type (without its assembly) and gives the explanation from the upgrade file.")]
        public void DeletedType_Throws()
        {
            Converter converter = new ConverterBuilder().Deleted("A.Old", "msg");
            Action act = () => BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.Old, Asm' }"), converter);

            act.Should().Throw<NoUpdateException>().Which.Message.Should().Be("No upgrade for A.Old. This object type has been deleted without replacement.\nmsg");
        }

        /***************************************************/

        [Test]
        [Description("J-09a - an object whose type is listed as not upgradable throws a NoUpdateException whose message names the type and gives the explanation from the upgrade file.")]
        public void NoUpgradeType_Throws()
        {
            Converter converter = new ConverterBuilder().NoUpgrade("A.Old", "msg");
            Action act = () => BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.Old' }"), converter);

            act.Should().Throw<NoUpdateException>().Which.Message.Should().Be("No upgrade for A.Old. This object type cannot be upgraded automatically.\nmsg");
        }

        /***************************************************/

        [Test]
        [Description("J-10 - an object whose type has no upgrade is not upgraded: Upgrade returns null, or an equal copy until #29 is fixed (pinned by F-11).")]
        public void UnknownType_Unchanged()
        {
            BsonDocument doc = Doc("{ _t: 'A.Unknown', X: 1 }");
            BH.Engine.Versioning.Modify.Upgrade(doc, Map("A.Old", "A.New")).ShouldBeNotUpgraded(doc);
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static Converter Map(string oldName, string newName)
        {
            return new ConverterBuilder().Type(oldName, newName);
        }

        /***************************************************/
    }
}

