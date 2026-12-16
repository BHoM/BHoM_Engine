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
using BH.Tests.Engine.Versioning.Helpers;
using FluentAssertions;
using MongoDB.Bson;
using NUnit.Framework;
using System.Collections.Generic;
using static BH.Tests.Engine.Versioning.Helpers.Docs;

namespace BH.Tests.Engine.Versioning.Upgrade
{
    [Category(Categories.Unit)]
    [Description("Test plan §F - Modify.Upgrade dispatch and invariants.")]
    public class DispatchTests
    {
        /***************************************************/
        /**** Dispatch                                  ****/
        /***************************************************/

        [Test]
        [Description("F-01 - upgrading a null document returns null (no upgrade) rather than throwing.")]
        public void NullDocument_ReturnsNull()
        {
            BH.Engine.Versioning.Modify.Upgrade(null, new Converter()).Should().BeNull();
        }

        /***************************************************/

        [Test]
        [Description("F-02 - a document with neither _t nor k/v is not upgraded, not even its nested objects: Upgrade only recognises objects, types, methods and k/v entries.")]
        public void NoDiscriminatorNorKeyValue_ReturnsNull()
        {
            Converter converter = new ConverterBuilder().Type("A.Old", "A.New");
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ a: 1, b: { _t: 'A.Old' } }"), converter).Should().BeNull();
        }

        /***************************************************/

        [Test]
        [Description("F-03 - a document with _t \"System.Reflection.MethodBase\" is handled as a method: it is replaced by the converter's method entry.")]
        public void MethodDocument_RoutedToMethodUpgrade()
        {
            BsonDocument replacement = Method(true, "A.NewQuery", "Foo");
            Converter converter = new ConverterBuilder().Method("A.Query.Foo()", replacement);

            BH.Engine.Versioning.Modify.Upgrade(Method(true, "A.Query", "Foo"), converter).Should().BeSameAs(replacement);
        }

        /***************************************************/

        [Test]
        [Description("F-04 - a document with _t \"System.Type\" is handled as a type: its Name is renamed.")]
        public void TypeDocument_RoutedToTypeUpgrade()
        {
            Converter converter = new ConverterBuilder().Type("A.Old", "A.New");
            BH.Engine.Versioning.Modify.Upgrade(TypeDoc("A.Old"), converter)["Name"].AsString.Should().Be("A.New");
        }

        /***************************************************/

        [Test]
        [Description("F-05 - a { k, v } dictionary entry (dictionary with non-string keys) has its value upgraded and its key left as is.")]
        public void KeyValueDocument_ValueUpgradedKeyKept()
        {
            Converter converter = new ConverterBuilder().Type("A.Old", "A.New");
            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(Doc("{ k: 'A.Old', v: { _t: 'A.Old', X: 1 } }"), converter);

            result["k"].AsString.Should().Be("A.Old", "keys are not upgraded");
            result["v"]["_t"].AsString.Should().Be("A.New");
            result["v"]["X"].AsInt32.Should().Be(1);
        }


        /***************************************************/
        /**** Invariants                                ****/
        /***************************************************/

        [Test]
        [Description("F-06 - the input document is never modified, whatever the upgrade path.")]
        public void InputDocument_IsNotModified()
        {
            Converter converter = new ConverterBuilder()
                .Type("A.Old", "A.New")
                .Type("A.OldChild", "A.NewChild")
                .Property("A.Old.P", "A.Old.Q")
                .Object("A.Custom", x => { x["Added"] = 1; x.Remove("ToRemove"); return x; });

            BsonDocument input = Doc(@"{
                _t: 'A.Old', P: 1, BHoM_Guid: 'g',
                Child: { _t: 'A.OldChild', Grand: { _t: 'A.OldChild' } },
                List: [ { _t: 'A.OldChild' }, [ { _t: 'A.OldChild' } ], 3 ],
                Group: { _t: 'A.Group`1[[A.OldChild]]', Elements: [ { _t: 'A.OldChild' } ] },
                Custom: { _t: 'A.Custom', ToRemove: 1, Child: { _t: 'A.OldChild' } },
                Type: { _t: 'System.Type', Name: 'A.List`1', GenericArguments: [ { _t: 'System.Type', Name: 'A.Old' } ] },
                Dic: [ { k: 'x', v: { _t: 'A.OldChild' } } ]
            }");
            BsonDocument copy = input.DeepClone().AsBsonDocument;

            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(input, converter);

            result.Should().NotBeNull();
            result.Equals(copy).Should().BeFalse("the test is only meaningful if something was upgraded");
            input.Equals(copy).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("F-07 - with an empty converter, types, methods (both formats) and k/v entries are not upgraded: Upgrade returns null, its signal for \"nothing to upgrade\". " +
            "Objects with _t do not follow this rule, see F-11.")]
        public void EmptyConverter_NothingUpgraded()
        {
            Converter converter = new Converter();

            BH.Engine.Versioning.Modify.Upgrade(TypeDoc("A.Old"), converter).Should().BeNull();
            BH.Engine.Versioning.Modify.Upgrade(Method(true, "A.Query", "Foo", "A.Old"), converter).Should().BeNull();
            BH.Engine.Versioning.Modify.Upgrade(Method(false, "A.Query", "Foo", "A.Old"), converter).Should().BeNull();
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ k: 'x', v: { _t: 'A.Old' } }"), converter).Should().BeNull();
        }

        /***************************************************/

        [Test]
        [Description("F-08 - for a converter without chains, applying it a second time upgrades nothing (renames only). " +
            "Without chains means that no rename target is matched again by a key of the same converter, exactly or as a namespace prefix: " +
            "the rule S-09 checks on the real upgrade files. With a chain, each pass moves one more step (F-12, and F-10 for a rename into its own sub-namespace). " +
            "This matters because the converter of the current version is re-applied to current documents (B-04).")]
        public void Renames_WithoutChain_AreIdempotent()
        {
            Converter converter = new ConverterBuilder()
                .Type("A.Old", "A.New")
                .Type("B.Old", "B.New.Sub")
                .Property("A.Old.P", "A.New.Q");

            BsonDocument doc = Doc("{ _t: 'A.Old', P: 1, Child: { _t: 'B.Old.X' }, Type: { _t: 'System.Type', Name: 'B.Old.Y' } }");
            BsonDocument once = BH.Engine.Versioning.Modify.Upgrade(doc, converter);
            BsonDocument twice = BH.Engine.Versioning.Modify.Upgrade(once, converter);

            once.Should().NotBeNull("the test is only meaningful if the first pass upgraded something (null means nothing to upgrade)");
            once.Equals(doc).Should().BeFalse("the test is only meaningful if the first pass upgraded something");
            twice.ShouldBeNotUpgraded(once);
        }

        /***************************************************/

        [Test]
        [Description("F-12 - a converter does not follow chains: one pass applies one rename per name, so a rename whose target is itself renamed by the same converter " +
            "(exactly, or through a namespace prefix) needs a second pass to reach the end of the chain. " +
            "This is by design (one converter is one version step), which is why upgrade content must not contain chains (S-09).")]
        public void ChainedRenames_OneStepPerPass()
        {
            Converter converter = new ConverterBuilder()
                .Type("A.Old", "A.New")
                .Type("A.New", "A.Newest")
                .Type("B.Old", "B.New.Sub")
                .Type("B.New", "B.Newest");

            BsonDocument doc = Doc("{ _t: 'A.Old', Child: { _t: 'B.Old.X' } }");
            BsonDocument once = BH.Engine.Versioning.Modify.Upgrade(doc, converter);
            BsonDocument twice = BH.Engine.Versioning.Modify.Upgrade(once, converter);

            once["_t"].AsString.Should().Be("A.New");
            once["Child"]["_t"].AsString.Should().Be("B.New.Sub.X");
            twice["_t"].AsString.Should().Be("A.Newest");
            twice["Child"]["_t"].AsString.Should().Be("B.Newest.Sub.X");
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("F-10 - a namespace rename into a sub-namespace of itself is not idempotent. " +
            "Since the converter of the current version is re-applied to documents of the current version (B-04), such an entry in the current upgrade file would be applied on every load.")]
        public void NamespaceRenamedIntoItsOwnSubNamespace_IsNotIdempotent()
        {
            Converter converter = new ConverterBuilder().Type("A.Old", "A.Old.Sub");

            BsonDocument once = BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.Old.X' }"), converter);
            BsonDocument twice = BH.Engine.Versioning.Modify.Upgrade(once, converter);

            once["_t"].AsString.Should().Be("A.Old.Sub.X");
            twice["_t"].AsString.Should().Be("A.Old.Sub.Sub.X");
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("F-09 - current behaviour: the method replacement stored in the converter is returned by reference, " +
            "so a caller modifying the result corrupts every later upgrade of that method.")]
        public void MethodReplacement_IsTheCachedInstance()
        {
            BsonDocument replacement = Method(true, "A.NewQuery", "Foo");
            Converter converter = new ConverterBuilder().Method("A.Query.Foo()", replacement);

            BsonDocument first = BH.Engine.Versioning.Modify.Upgrade(Method(true, "A.Query", "Foo"), converter);
            first.Should().BeSameAs(converter.ToNewMethod["A.Query.Foo()"]);

            first["MethodName"] = "Corrupted";
            BH.Engine.Versioning.Modify.Upgrade(Method(true, "A.Query", "Foo"), converter)["MethodName"].AsString.Should().Be("Corrupted");
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("F-11 - current behaviour (#29): an object with _t that has nothing to upgrade, with an empty converter or with one that does not concern it, " +
            "is returned as a new copy equal to the input instead of null, unlike types, methods and k/v entries (F-07). " +
            "Callers only cope because they also compare the content of the result with the input. " +
            "Once fixed, Upgrade should return null in both cases.")]
        public void ObjectWithNothingToUpgrade_ReturnsEqualCopy()
        {
            BsonDocument obj = Doc("{ _t: 'A.Old', P: 1, Child: { _t: 'A.Old' }, List: [ 1, { _t: 'A.Old' } ] }");
            Converter[] converters = new Converter[] { new Converter(), new ConverterBuilder().Type("B.Old", "B.New").Property("B.Old.P", "B.Old.Q") };

            foreach (Converter converter in converters)
            {
                BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(obj, converter);
                result.Should().NotBeNull();
                result.Should().NotBeSameAs(obj);
                result.Equals(obj).Should().BeTrue();
            }
        }

        /***************************************************/
    }
}

