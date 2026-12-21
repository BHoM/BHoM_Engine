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
    [Description("Test plan §H - upgrade of types written as text (method parameters in the new serialisation format). " +
        "There is no direct entry point, so each case goes through a method document with a single text parameter.")]
    public class TypeTextUpgradeTests
    {
        /***************************************************/
        /**** Test Methods                              ****/
        /***************************************************/

        [TestCase("BH.oM.Old.Point", "BH.oM.Geometry.Point", Description = "H-01 - a type rename applies to a parameter written as text.")]
        [TestCase("System.Collections.Generic.List<BH.oM.Old.Point>", "System.Collections.Generic.List<BH.oM.Geometry.Point>", Description = "H-02 - a type rename applies inside a generic argument written as text.")]
        [TestCase("BH.oM.Old.Point[]", "BH.oM.Geometry.Point[]", Description = "H-03a - a type rename applies to an array type written as text, and the [] is kept.")]
        [TestCase("System.Collections.Generic.Dictionary<System.String, System.Collections.Generic.List<BH.oM.Old.Point>>",
            "System.Collections.Generic.Dictionary<System.String, System.Collections.Generic.List<BH.oM.Geometry.Point>>", Description = "H-05 - a type rename applies inside generics nested in a generic with several arguments.")]
        [TestCase("BH.oM.Old.Point&", "BH.oM.Geometry.Point&", Description = "H-07 - a type rename applies to a by-reference parameter (ref/out), and the & is kept.")]
        [TestCase("System.Collections.Generic.List<BH.oM.Old.Point>[,]", "System.Collections.Generic.List<BH.oM.Geometry.Point>[,]", Description = "H-03b - a type rename applies inside a multi-dimensional array of generics, and the [,] is kept.")]
        [Description("A type rename applies to the type name inside a method parameter written as text, keeping the array, generic and by-reference syntax around it.")]
        public void TypeRename_AppliedInsideText(string parameter, string expected)
        {
            Converter converter = new ConverterBuilder().Type("BH.oM.Old.Point", "BH.oM.Geometry.Point");
            UpgradeParameter(parameter, converter).Should().Be(expected);
        }

        /***************************************************/

        [Test]
        [Description("H-04 - a rename only applies to whole type names. A rename of BH.oM.Old.Point does not touch a parameter of type BH.oM.Old.PointMatrix, whose name merely starts with it.")]
        public void LongerTypeName_NotRenamed()
        {
            Converter converter = new ConverterBuilder().Type("BH.oM.Old.Point", "BH.oM.Geometry.Point");
            BH.Engine.Versioning.Modify.Upgrade(Method(false, "A.Query", "Foo", "BH.oM.Old.PointMatrix"), converter).Should().BeNull();
        }

        /***************************************************/

        [Test]
        [Description("H-06 - a namespace rename applies to types written as text, including inside generics.")]
        public void NamespaceRename_AppliedInsideText()
        {
            Converter converter = new ConverterBuilder().Type("BH.oM.Old", "BH.oM.New");
            UpgradeParameter("System.Collections.Generic.List<BH.oM.Old.X>", converter).Should().Be("System.Collections.Generic.List<BH.oM.New.X>");
        }

        /***************************************************/

        [Test]
        [Description("H-08a - a nested type name ('+') is a single token: renaming the outer type alone does not rename it.")]
        public void NestedType_OuterTypeKey_NotRenamed()
        {
            Converter converter = new ConverterBuilder().Type("BH.oM.Old.Outer", "BH.oM.New.Outer");
            BH.Engine.Versioning.Modify.Upgrade(Method(false, "A.Query", "Foo", "BH.oM.Old.Outer+Inner"), converter).Should().BeNull();
        }

        /***************************************************/

        [Test]
        [Description("H-08b - a nested type is renamed with its exact key or through its namespace.")]
        public void NestedType_ExactKeyOrNamespace_Renamed()
        {
            Converter exact = new ConverterBuilder().Type("BH.oM.Old.Outer+Inner", "BH.oM.New.Outer+Inner");
            UpgradeParameter("BH.oM.Old.Outer+Inner", exact).Should().Be("BH.oM.New.Outer+Inner");

            Converter ns = new ConverterBuilder().Type("BH.oM.Old", "BH.oM.New");
            UpgradeParameter("BH.oM.Old.Outer+Inner", ns).Should().Be("BH.oM.New.Outer+Inner");
        }

        /***************************************************/

        [Test]
        [Description("H-09 - a deleted type inside a generic written as text makes the method fail with the type's NoUpdateException.")]
        public void DeletedTypeInsideGeneric_Throws()
        {
            Converter converter = new ConverterBuilder().Deleted("BH.oM.Dead", "msg");
            Action act = () => BH.Engine.Versioning.Modify.Upgrade(Method(false, "A.Query", "Foo", "System.Collections.Generic.List<BH.oM.Dead>"), converter);

            act.Should().Throw<NoUpdateException>().Which.Message.Should().StartWith("No upgrade for BH.oM.Dead. This type has been deleted");
        }

        /***************************************************/

        [Test]
        [Description("H-10 - a text parameter with no type to rename leaves the method un-upgraded (returns null).")]
        public void NothingToUpgrade_ReturnsNull()
        {
            Converter converter = new ConverterBuilder().Type("BH.oM.Old.Point", "BH.oM.Geometry.Point");
            BH.Engine.Versioning.Modify.Upgrade(Method(false, "A.Query", "Foo", "System.Double"), converter).Should().BeNull();
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static string UpgradeParameter(string parameter, Converter converter)
        {
            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(Method(false, "A.Query", "Foo", parameter), converter);
            result.Should().NotBeNull();
            return result["Parameters"][0].AsString;
        }

        /***************************************************/
    }
}

