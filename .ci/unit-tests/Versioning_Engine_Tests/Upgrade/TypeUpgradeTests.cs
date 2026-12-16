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
    [Description("Test plan §G - upgrade of System.Type documents.")]
    public class TypeUpgradeTests
    {
        /***************************************************/
        /**** Renames                                   ****/
        /***************************************************/

        [Test]
        [Description("G-01a - a type whose full name is a key of the converter's type renames gets the new name.")]
        public void ExactRename()
        {
            BH.Engine.Versioning.Modify.Upgrade(TypeDoc("A.B.C"), Map("A.B.C", "X.Y.Z"))["Name"].AsString.Should().Be("X.Y.Z");
        }

        /***************************************************/

        [Test]
        [Description("G-02 - assembly information is dropped from the upgraded name.")]
        public void AssemblyQualifiedName_Renamed()
        {
            BH.Engine.Versioning.Modify.Upgrade(TypeDoc("A.B.C, Asm, Version=3.0.0.0, Culture=neutral, PublicKeyToken=null"), Map("A.B.C", "X.Y.Z"))["Name"].AsString.Should().Be("X.Y.Z");
        }

        /***************************************************/

        [Test]
        [Description("G-03a - a namespace rename also applies to types further down that namespace: the matching prefix is replaced and the rest of the name is kept.")]
        public void PartialNamespace_Renamed()
        {
            BH.Engine.Versioning.Modify.Upgrade(TypeDoc("A.B.C.D"), Map("A.B", "N.M"))["Name"].AsString.Should().Be("N.M.C.D");
        }

        /***************************************************/

        [Test]
        [Description("G-04 - when several namespace renames match, the longest (most specific) one is used.")]
        public void PartialNamespace_LongestPrefixWins()
        {
            Converter converter = new ConverterBuilder().Type("A.B", "P").Type("A.B.C", "Q");
            BH.Engine.Versioning.Modify.Upgrade(TypeDoc("A.B.C.D"), converter)["Name"].AsString.Should().Be("Q.D");
        }

        /***************************************************/

        [Test]
        [Description("G-05 - a namespace prefix only matches on whole segments. A rename of A.B does not apply to A.Bx.C.")]
        public void PartialNamespace_NoMatchOnPartialSegment()
        {
            BH.Engine.Versioning.Modify.Upgrade(TypeDoc("A.Bx.C"), Map("A.B", "P")).Should().BeNull();
        }

        /***************************************************/

        [Test]
        [Description("G-06 - a namespace key whose last part is also the name of a class in it renames every type below it, not only that class. " +
            "Real case from v40: the namespace BH.Adapter.FileAdapter (which held the class FileAdapter) became BH.Adapter.File.")]
        public void NamespaceKey_RenamesTypesBelowIt()
        {
            BH.Engine.Versioning.Modify.Upgrade(TypeDoc("BH.Adapter.FileAdapter.X"), Map("BH.Adapter.FileAdapter", "BH.Adapter.File"))["Name"].AsString.Should().Be("BH.Adapter.File.X");
        }

        /***************************************************/

        [Test]
        [Description("G-07 - the generic arity marker is kept when the key has none. A rename of NS.Load also applies to NS.Load`1, which becomes NS.IElementLoad`1.")]
        public void BacktickGeneric_KeyWithoutArity()
        {
            BH.Engine.Versioning.Modify.Upgrade(TypeDoc("NS.Load`1"), Map("NS.Load", "NS.IElementLoad"))["Name"].AsString.Should().Be("NS.IElementLoad`1");
        }

        /***************************************************/

        [Test]
        [Description("G-08a - a generic type definition is renamed through a key that includes its arity (`1), as written in the upgrade files.")]
        public void BacktickGeneric_KeyWithArity()
        {
            BH.Engine.Versioning.Modify.Upgrade(TypeDoc("NS.Load`1"), Map("NS.Load`1", "NS.IElementLoad`2"))["Name"].AsString.Should().Be("NS.IElementLoad`2");
        }


        /***************************************************/
        /**** Generic arguments                         ****/
        /***************************************************/

        [Test]
        [Description("G-09 - a renamed type used as a generic argument is renamed inside the GenericArguments; the outer type, and its assembly name, are left unchanged.")]
        public void GenericArgument_Renamed()
        {
            BsonDocument doc = TypeDoc("System.Collections.Generic.List`1, mscorlib", TypeDoc("A.B.C"));
            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(doc, Map("A.B.C", "X"));

            result.Should().NotBeNull();
            result["Name"].AsString.Should().Be("System.Collections.Generic.List`1, mscorlib", "the outer type is untouched, assembly information included");
            result["GenericArguments"][0]["Name"].AsString.Should().Be("X");
        }

        /***************************************************/

        [Test]
        [Description("G-10 - a generic type and its generic argument are both renamed in one upgrade when both have a rename.")]
        public void OuterAndGenericArgument_BothRenamed()
        {
            Converter converter = new ConverterBuilder().Type("A.Old`1", "A.New`1").Type("A.OldArg", "A.NewArg");
            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(TypeDoc("A.Old`1", TypeDoc("A.OldArg")), converter);

            result["Name"].AsString.Should().Be("A.New`1");
            result["GenericArguments"][0]["Name"].AsString.Should().Be("A.NewArg");
        }

        /***************************************************/

        [Test]
        [Description("G-11 - the rename reaches generic arguments nested at any depth.")]
        public void NestedGenericArgument_Renamed()
        {
            BsonDocument doc = TypeDocFromText("System.Collections.Generic.List<System.Collections.Generic.List<A.Old>>");
            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(doc, Map("A.Old", "A.New"));

            result["GenericArguments"][0]["GenericArguments"][0]["Name"].AsString.Should().Be("A.New");
        }

        /***************************************************/

        [Test]
        [Description("G-12 - a generic type where neither the type nor its arguments have an upgrade returns null (nothing to do).")]
        public void GenericArgument_NothingToUpgrade_ReturnsNull()
        {
            BH.Engine.Versioning.Modify.Upgrade(TypeDoc("System.Collections.Generic.List`1", TypeDoc("A.Unknown")), Map("A.Old", "A.New")).Should().BeNull();
        }


        /***************************************************/
        /**** Deleted and no-upgrade                    ****/
        /***************************************************/

        [Test]
        [Description("G-13a - a type listed as deleted throws a NoUpdateException whose message names the type and gives the explanation from the upgrade file.")]
        public void DeletedType_Throws()
        {
            Converter converter = new ConverterBuilder().Deleted("A.B.C", "msg");
            Action act = () => BH.Engine.Versioning.Modify.Upgrade(TypeDoc("A.B.C"), converter);

            act.Should().Throw<NoUpdateException>().Which.Message.Should().Be("No upgrade for A.B.C. This type has been deleted without replacement.\nmsg");
        }

        /***************************************************/

        [Test]
        [Description("G-14 - a type listed as not upgradable throws a NoUpdateException whose message names the type and gives the explanation from the upgrade file.")]
        public void NoUpgradeType_Throws()
        {
            Converter converter = new ConverterBuilder().NoUpgrade("A.B.C", "msg");
            Action act = () => BH.Engine.Versioning.Modify.Upgrade(TypeDoc("A.B.C"), converter);

            act.Should().Throw<NoUpdateException>().Which.Message.Should().Be("No upgrade for A.B.C. This type cannot be upgraded automatically.\nmsg");
        }

        /***************************************************/

        [Test]
        [Description("G-15 - the deleted check ignores assembly information.")]
        public void DeletedType_AssemblyQualified_Throws()
        {
            Converter converter = new ConverterBuilder().Deleted("A.B.C", "msg");
            Action act = () => BH.Engine.Versioning.Modify.Upgrade(TypeDoc("A.B.C, Asm, Version=1.0.0.0"), converter);

            act.Should().Throw<NoUpdateException>();
        }

        /***************************************************/

        [Test]
        [Description("G-16a - deletion is checked before renames. A type both renamed and deleted in the same version throws the deletion NoUpdateException instead of being renamed.")]
        public void RenamedAndDeleted_DeletionWins()
        {
            Converter converter = new ConverterBuilder().Type("A.B.C", "X").Deleted("A.B.C", "msg");
            Action act = () => BH.Engine.Versioning.Modify.Upgrade(TypeDoc("A.B.C"), converter);

            act.Should().Throw<NoUpdateException>();
        }

        /***************************************************/

        [Test]
        [Description("G-13b - a deleted generic argument fails the whole type.")]
        public void DeletedGenericArgument_Throws()
        {
            Converter converter = new ConverterBuilder().Deleted("A.Dead", "msg");
            Action act = () => BH.Engine.Versioning.Modify.Upgrade(TypeDoc("System.Collections.Generic.List`1", TypeDoc("A.Dead")), converter);

            act.Should().Throw<NoUpdateException>().WithMessage("No upgrade for A.Dead.*");
        }


        /***************************************************/
        /**** Edge cases                                ****/
        /***************************************************/

        [Test]
        [Description("G-17 - a System.Type document without a Name returns null rather than throwing.")]
        public void NoName_ReturnsNull()
        {
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'System.Type' }"), Map("A.Old", "A.New")).Should().BeNull();
        }

        /***************************************************/

        [Test]
        [Description("G-18a - a self-mapping entry reports the type as upgraded although nothing changed.")]
        public void SelfMapping_ReturnsDocument()
        {
            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(TypeDoc("A.X"), Map("A.X", "A.X"));

            result.Should().NotBeNull();
            result["Name"].AsString.Should().Be("A.X");
        }

        /***************************************************/

        [Test]
        [Description("G-19a - only the Name of a type is upgraded: its Constraints are left as written. " +
            "The input is synthetic: the serialiser only writes Constraints for a generic parameter (Name \"T\"), see G-19b for the real shape.")]
        public void Constraints_NotUpgraded()
        {
            BsonDocument doc = TypeDoc("A.Old");
            doc["Constraints"] = new BsonArray { TypeDoc("A.Old") };

            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(doc, Map("A.Old", "A.New"));

            result["Name"].AsString.Should().Be("A.New");
            result["Constraints"][0]["Name"].AsString.Should().Be("A.Old");
        }

        /***************************************************/

        [Test]
        [Description("G-19b - a generic parameter (Name \"T\", the only type the serialiser writes Constraints for) whose constraint has an old name is not upgraded: Upgrade returns null. " +
            "This is harmless by design: the deserialiser ignores constraints (a generic parameter always comes back as null) and upgrades each constraint on its own when it reads it.")]
        public void OnlyConstraintOld_ReturnsNull()
        {
            BsonDocument doc = TypeDoc("T");
            doc["Constraints"] = new BsonArray { TypeDoc("A.Old") };

            BH.Engine.Versioning.Modify.Upgrade(doc, Map("A.Old", "A.New")).Should().BeNull();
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

