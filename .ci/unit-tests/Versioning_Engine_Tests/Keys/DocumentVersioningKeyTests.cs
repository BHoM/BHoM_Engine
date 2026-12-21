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

using BH.Tests.Engine.Versioning.Helpers;
using FluentAssertions;
using MongoDB.Bson;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using static BH.Tests.Engine.Versioning.Helpers.Docs;

namespace BH.Tests.Engine.Versioning.Keys
{
    [Category(Categories.Unit)]
    [Description("Test plan §E-01 to E-11 - Compute.VersioningKey(BsonDocument).")]
    public class DocumentVersioningKeyTests
    {
        /***************************************************/
        /**** Objects and types                         ****/
        /***************************************************/

        [Test]
        [Description("E-01 - a document without _t cannot be identified, so its key is the \"Unknown type\" placeholder rather than an error.")]
        public void NoDiscriminator_ReturnsUnknownType()
        {
            BH.Engine.Versioning.Compute.VersioningKey(Doc("{ a: 1 }")).Should().Be("Unknown type");
        }

        /***************************************************/

        [Test]
        [Description("E-02 - assembly information is kept for objects. The key of an object document is its _t exactly as stored, with assembly, version, culture and public key token.")]
        public void Object_ReturnsFullDiscriminator()
        {
            string t = "BH.oM.Geometry.Point, Geometry_oM, Version=10.0.0.0, Culture=neutral, PublicKeyToken=null";
            BH.Engine.Versioning.Compute.VersioningKey(new BsonDocument { { "_t", t }, { "X", 1.0 } }).Should().Be(t);
        }

        /***************************************************/

        [Test]
        [Description("E-03 - assembly information is removed for types. The key of a System.Type document is its Name without the assembly.")]
        public void Type_ReturnsNameWithoutAssembly()
        {
            BH.Engine.Versioning.Compute.VersioningKey(TypeDoc("BH.oM.Geometry.Point, Geometry_oM")).Should().Be("BH.oM.Geometry.Point");
        }


        /***************************************************/
        /**** Methods - legacy (json) parameter format  ****/
        /***************************************************/

        [Test]
        [Description("E-04 - a constructor (.ctor) is keyed by its declaring type alone, with the assembly name dropped: \"Type()\".")]
        public void LegacyMethod_ConstructorWithoutParameters()
        {
            BsonDocument method = Method(true, "BH.Adapter.X.XAdapter, X_Adapter", ".ctor");
            BH.Engine.Versioning.Compute.VersioningKey(method).Should().Be("BH.Adapter.X.XAdapter()");
        }

        /***************************************************/

        [Test]
        [Description("E-05 - a legacy method is keyed as \"Type.Method(Parameter)\", with the assembly names dropped from both the declaring type and the parameters.")]
        public void LegacyMethod_NamedWithParameter()
        {
            BsonDocument method = Method(true, "BH.Engine.Geometry.Query, Geometry_Engine", "Length", "BH.oM.Geometry.Line, Geometry_oM");
            BH.Engine.Versioning.Compute.VersioningKey(method).Should().Be("BH.Engine.Geometry.Query.Length(BH.oM.Geometry.Line)");
        }

        /***************************************************/

        [Test]
        [Description("E-06 - a legacy generic parameter, stored as a json type with GenericArguments, is written in the key with '<' and '>' as in C#.")]
        public void LegacyMethod_GenericParameter()
        {
            BsonDocument method = Method(true, "BH.Engine.Geometry.Compute, Geometry_Engine", "Foo", "System.Collections.Generic.List<BH.oM.Geometry.Point>");

            BH.Engine.Versioning.Compute.VersioningKey(method).Should().Be("BH.Engine.Geometry.Compute.Foo(System.Collections.Generic.List<BH.oM.Geometry.Point>)");
        }

        /***************************************************/

        [Test]
        [Description("E-07 - same as E-06 with generics nested inside each other, with several arguments separated by \", \".")]
        public void LegacyMethod_NestedGenericParameter()
        {
            BsonDocument method = Method(true, "BH.Engine.Geometry.Compute, Geometry_Engine", "Foo",
                "System.Collections.Generic.Dictionary<System.String, System.Collections.Generic.List<BH.oM.Geometry.Point>>");

            BH.Engine.Versioning.Compute.VersioningKey(method).Should().Be("BH.Engine.Geometry.Compute.Foo(System.Collections.Generic.Dictionary<System.String, System.Collections.Generic.List<BH.oM.Geometry.Point>>)");
        }

        /***************************************************/

        [Test]
        [Description("E-19a - several parameters are separated by ', '.")]
        public void LegacyMethod_SeveralParameters()
        {
            BsonDocument method = Method(true, "BH.Engine.Geometry.Create, Geometry_Engine", "Line", "BH.oM.Geometry.Point, Geometry_oM", "BH.oM.Geometry.Point, Geometry_oM");

            BH.Engine.Versioning.Compute.VersioningKey(method).Should().Be("BH.Engine.Geometry.Create.Line(BH.oM.Geometry.Point, BH.oM.Geometry.Point)");
        }


        /***************************************************/
        /**** Methods - text parameter format           ****/
        /***************************************************/

        [Test]
        [Description("E-08 - in the new format, parameters are already text and are copied into the key as they are.")]
        public void TextMethod_ParametersUsedVerbatim()
        {
            BsonDocument method = Method(false, "BH.Engine.Geometry.Compute", "Foo", "System.Collections.Generic.List<BH.oM.Geometry.Point>");

            BH.Engine.Versioning.Compute.VersioningKey(method).Should().Be("BH.Engine.Geometry.Compute.Foo(System.Collections.Generic.List<BH.oM.Geometry.Point>)");
        }

        /***************************************************/

        [Test]
        [Description("E-09 - the same method gives the same key in the legacy format, in the new format, and with both formats mixed in one parameter list.")]
        public void MixedFormats_RenderedIdentically()
        {
            BsonDocument legacy = Method(true, "BH.Engine.Geometry.Compute", "Foo", "BH.oM.Geometry.Line, Geometry_oM", "System.Collections.Generic.List<BH.oM.Geometry.Point>");
            BsonDocument text = Method(false, "BH.Engine.Geometry.Compute", "Foo", "BH.oM.Geometry.Line", "System.Collections.Generic.List<BH.oM.Geometry.Point>");

            // First parameter in the legacy format, second in the new one
            BsonDocument mixed = text.DeepClone().AsBsonDocument;
            mixed["Parameters"][0] = legacy["Parameters"][0];

            string expected = "BH.Engine.Geometry.Compute.Foo(BH.oM.Geometry.Line, System.Collections.Generic.List<BH.oM.Geometry.Point>)";
            BH.Engine.Versioning.Compute.VersioningKey(legacy).Should().Be(expected);
            BH.Engine.Versioning.Compute.VersioningKey(text).Should().Be(expected);
            BH.Engine.Versioning.Compute.VersioningKey(mixed).Should().Be(expected);
        }


        /***************************************************/
        /**** Methods - malformed documents             ****/
        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("E-10a - a TypeName that is not valid json gives an empty declaring type, without exception. " +
            "Current behaviour (defect #27): the unreadable type is silently replaced by an empty string, so the key \".Length()\" can never match a method upgrade " +
            "and nothing reports why. Expected: no key (null), so that the caller can record an error.")]
        public void MalformedTypeName_SilentlyGivesEmptyDeclaringType()
        {
            BsonDocument method = new BsonDocument
            {
                { "_t", "System.Reflection.MethodBase" },
                { "TypeName", "{ bad" },
                { "MethodName", "Length" },
                { "Parameters", new BsonArray() }
            };

            BH.Engine.Versioning.Compute.VersioningKey(method).Should().Be(".Length()");
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("E-10b - current behaviour (defect #27): a parameter type that is not valid json is silently replaced by an empty string, " +
            "leaving an empty slot in the key (\"Foo(, System.Double)\") that can never match a method upgrade. Expected: no key (null), so that the caller can record an error.")]
        public void MalformedParameter_SilentlyGivesEmptyParameter()
        {
            BsonDocument method = Method(true, "A.Query", "Foo", "System.Double");
            method["Parameters"] = new BsonArray { "{ bad", method["Parameters"][0] };

            BH.Engine.Versioning.Compute.VersioningKey(method).Should().Be("A.Query.Foo(, System.Double)");
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("E-20 - current behaviour (defect #15): a type document without Name throws a KeyNotFoundException, " +
            "because the null check on Name in GetTypeString is dead code (the BsonDocument indexer throws on a missing element). Expected: no key (null).")]
        public void TypeDocumentWithoutName_Throws()
        {
            BsonDocument method = Method(true, "A.Query", "Foo", "System.Double");
            method["Parameters"] = new BsonArray { "{ _t: 'System.Type' }" };

            Action act = () => BH.Engine.Versioning.Compute.VersioningKey(method);
            act.Should().Throw<KeyNotFoundException>();
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("E-11 - current behaviour: GetMethodKey's null check is dead code because the BsonDocument indexer throws on a missing element.")]
        public void MissingParameters_Throws()
        {
            BsonDocument method = Method(true, "BH.Engine.Geometry.Query, Geometry_Engine", "Length");
            method.Remove("Parameters");

            Action act = () => BH.Engine.Versioning.Compute.VersioningKey(method);
            act.Should().Throw<KeyNotFoundException>().WithMessage("*Parameters*");
        }

        /***************************************************/

        [Test]
        [Description("E-21 - Parameters present but not an array gives a null key. " +
            "This is the expected behaviour: VersioningKey has no side effects (it also builds event messages), so it signals a document it cannot key with null, " +
            "and recording the error is the caller's job (see I-20, defect #27).")]
        public void ParametersNotAnArray_ReturnsNull()
        {
            BsonDocument method = Method(true, "BH.Engine.Geometry.Query, Geometry_Engine", "Length");
            method["Parameters"] = "not an array";

            BH.Engine.Versioning.Compute.VersioningKey(method).Should().BeNull();
        }

        /***************************************************/
    }
}

