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
using System.Linq;
using static BH.Tests.Engine.Versioning.Helpers.Docs;

namespace BH.Tests.Engine.Versioning.Upgrade
{
    [Category(Categories.Unit)]
    [Description("Test plan §K (unit rows) - renaming and deleting properties of object documents.")]
    public class PropertyUpgradeTests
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
        /**** Renames                                   ****/
        /***************************************************/

        [Test]
        [Description("K-01a - a property rename written \"Type.OldName\" -> \"Type.NewName\" renames the property and keeps its value.")]
        public void Rename_FullValue()
        {
            Converter converter = new ConverterBuilder().Property("A.T.Old", "A.T.New");
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', Old: 1 }"), converter).Equals(Doc("{ _t: 'A.T', New: 1 }")).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("K-02 - a property rename whose new value is only the property name (\"Type.Old\" -> \"New\") works the same as K-01a.")]
        public void Rename_ValueWithoutTypePrefix()
        {
            Converter converter = new ConverterBuilder().Property("A.T.Old", "New");
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', Old: 1 }"), converter).Equals(Doc("{ _t: 'A.T', New: 1 }")).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("K-13 - the property key ignores the assembly information of the discriminator.")]
        public void Rename_AssemblyQualifiedDiscriminator()
        {
            Converter converter = new ConverterBuilder().Property("A.T.Old", "A.T.New");
            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T, Asm', Old: 1 }"), converter);

            result.Contains("New").Should().BeTrue();
            result.Contains("Old").Should().BeFalse();
        }

        /***************************************************/

        [Test]
        [Description("K-03 - when the target property already exists, the rename is skipped so the existing value is not overwritten: the old property is kept alongside it, " +
            "and a warning names both properties. The warning is the only trace, since the document is not upgraded and ToNewVersion records no versioning event.")]
        public void Rename_TargetExists_SkippedWithWarning()
        {
            Converter converter = new ConverterBuilder().Property("A.T.Old", "A.T.New");
            BsonDocument doc = Doc("{ _t: 'A.T', Old: 1, New: 2 }");

            BH.Engine.Versioning.Modify.Upgrade(doc, converter).ShouldBeNotUpgraded(doc);
            Events.Warnings().Should().ContainSingle(x => x.Message.Contains("`A.T.Old`") && x.Message.Contains("`New`") && x.Message.Contains("already exists"));
        }

        /***************************************************/

        [Test]
        [Description("K-04 - the property key uses the old type name, and the type is renamed after the properties. " +
            "The type part of the target (A.U here) is not used: only its last segment is (K-14).")]
        public void RenamePropertyAndType_SameVersion()
        {
            Converter converter = new ConverterBuilder()
                .Type("A.T", "A.U")
                .Property("A.T.Old", "A.U.New");

            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', Old: 1 }"), converter).Equals(Doc("{ _t: 'A.U', New: 1 }")).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("K-14 - only the last segment of the target is used: a target whose type part matches neither the old nor the new type still renames the property, " +
            "and does not change the type of the document. A real target of this kind exists in v42 (K-15).")]
        public void TargetTypePart_Ignored()
        {
            Converter converter = new ConverterBuilder().Property("A.T.Old", "B.Z.New");

            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', Old: 1 }"), converter).Equals(Doc("{ _t: 'A.T', New: 1 }")).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("K-05 - a property key using the new type name is not applied.")]
        public void RenameKeyedOnNewType_NotApplied()
        {
            Converter converter = new ConverterBuilder()
                .Type("A.T", "A.U")
                .Property("A.U.Old", "A.U.New");

            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', Old: 1 }"), converter).Equals(Doc("{ _t: 'A.U', Old: 1 }")).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("K-08 - renamed properties are moved to the end of the document, in their original order.")]
        public void SeveralRenames_AllAppliedAndAppended()
        {
            Converter converter = new ConverterBuilder()
                .Property("A.T.A", "A.T.A2")
                .Property("A.T.C", "C2");

            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', A: 1, B: 2, C: 3 }"), converter);

            result.Names.Should().Equal("_t", "B", "A2", "C2");
            result["A2"].AsInt32.Should().Be(1);
            result["C2"].AsInt32.Should().Be(3);
        }

        /***************************************************/

        [Test]
        [Description("K-09 - the value is upgraded and the property renamed. A renamed property holding an object of a renamed type gets both upgrades in the same pass.")]
        public void RenamedPropertyWithOldValue_BothUpgraded()
        {
            Converter converter = new ConverterBuilder()
                .Type("A.OldChild", "A.NewChild")
                .Property("A.T.Old", "A.T.New");

            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', Old: { _t: 'A.OldChild' } }"), converter);

            result.Equals(Doc("{ _t: 'A.T', New: { _t: 'A.NewChild' } }")).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("K-10 - renames are not applied to a type that has a custom upgrader in the same version.")]
        public void RenameOnTypeWithCustomUpgrader_NotApplied()
        {
            Converter converter = new ConverterBuilder()
                .Property("A.T.Old", "A.T.New")
                .Object("A.T", x => x);

            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', Old: 1 }"), converter).Equals(Doc("{ _t: 'A.T', Old: 1 }")).Should().BeTrue();
        }

        /***************************************************/

        [TestCase("BHoM_Guid")]
        [TestCase("_bhomVersion")]
        [TestCase("Name")]
        [Description("K-11 - there is no special casing of BHoM or versioning properties. BHoM_Guid, _bhomVersion and Name are renamed by a property rename like any other property.")]
        public void ReservedPropertyNames_RenamedLikeAnyOther(string property)
        {
            Converter converter = new ConverterBuilder().Property($"A.T.{property}", "Renamed");
            BsonDocument result = BH.Engine.Versioning.Modify.Upgrade(Doc($"{{ _t: 'A.T', {property}: 'x' }}"), converter);

            result.Contains(property).Should().BeFalse();
            result["Renamed"].AsString.Should().Be("x");
        }


        /***************************************************/
        /**** Deleted properties                        ****/
        /***************************************************/

        [Test]
        [Description("K-06a - a deleted property is removed without exception.")]
        public void DeletedProperty_Removed()
        {
            Converter converter = new ConverterBuilder().Deleted("A.T.Prop", "msg");
            BH.Engine.Versioning.Modify.Upgrade(Doc("{ _t: 'A.T', Prop: 1, Other: 2 }"), converter).Equals(Doc("{ _t: 'A.T', Other: 2 }")).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [NonParallelizable]
        [Description("K-07 - removing a property alone counts as an upgrade for ToNewVersion.")]
        public void DeletedPropertyOnly_RaisesUpgradeEvent()
        {
            Dictionary<string, Converter> converters = new Dictionary<string, Converter>
            {
                { "9.3", new ConverterBuilder().Deleted("A.T.Prop", "msg") }
            };

            BsonDocument result;
            using (GlobalState.InjectConverters("9.3", converters))
                result = BH.Engine.Versioning.Convert.ToNewVersion(Doc("{ _t: 'A.T', Prop: 1, Other: 2 }"), "9.3");

            result.Contains("Prop").Should().BeFalse();
            Events.Versioning().Should().ContainSingle().Which.NewDocument.Should().Be("A.T");
            Events.Errors().Should().BeEmpty();
        }

        /***************************************************/
    }
}

