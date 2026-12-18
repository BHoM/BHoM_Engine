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

using BH.oM.Versioning;
using BH.Tests.Engine.Versioning.Helpers;
using FluentAssertions;
using MongoDB.Bson;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using static BH.Tests.Engine.Versioning.Helpers.Docs;
using Converter = BH.Engine.Versioning.Objects.Converter;

namespace BH.Tests.Engine.Versioning.ToNewVersion
{
    [Category(Categories.Unit)]
    [NonParallelizable]
    [Description("Test plan §N - Convert.ToNewVersion orchestration, events and errors. " +
        "The converters of every version called are replaced by hand-made ones (GlobalState.InjectConverters), so these tests do not depend on the upgrade files.")]
    public class ToNewVersionTests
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
        /**** Results and events                        ****/
        /***************************************************/

        [Test]
        [Description("N-01 - ToNewVersion of a null document returns null and records no event.")]
        public void NullDocument_ReturnsNull()
        {
            BH.Engine.Versioning.Convert.ToNewVersion((BsonDocument)null).Should().BeNull();
            Events.Current().Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("N-02a - nothing to upgrade: same content, no event (also covers N-10).")]
        public void NothingToUpgrade_NoEvent()
        {
            BsonDocument doc = Doc("{ _t: 'A.Current', X: 1, _bhomVersion: '9.2' }");
            BsonDocument result = Run(doc, "9.2", ("9.3", new ConverterBuilder().Type("A.Other", "A.Renamed")));

            result.Equals(doc).Should().BeTrue();
            Events.Current().Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("N-03 - an upgrade records exactly one Note event, giving the old and new type and the old and new version.")]
        public void SingleStep_OneEvent()
        {
            BsonDocument result = Run(Doc("{ _t: 'A.Old', _bhomVersion: '9.2' }"), "9.2", ("9.3", new ConverterBuilder().Type("A.Old", "A.New")));

            result["_t"].AsString.Should().Be("A.New");
            VersioningEvent e = Events.Versioning().Should().ContainSingle().Subject;
            e.OldDocument.Should().Be("A.Old");
            e.NewDocument.Should().Be("A.New");
            e.OldVersion.Should().Be("9.2");
            e.NewVersion.Should().Be(TestEnvironment.CurrentVersion);
            e.Message.Should().Be($"A.Old from version 9.2 has been upgraded to A.New (version {TestEnvironment.CurrentVersion})");
            e.Type.Should().Be(BH.oM.Base.Debugging.EventType.Note);
        }

        /***************************************************/

        [Test]
        [Description("N-04a - one event for the whole chain, from the original to the final document.")]
        public void MultiStep_OneEvent()
        {
            BsonDocument result = Run(Doc("{ _t: 'A.V1', _bhomVersion: '9.1' }"), "9.1",
                ("9.1", new ConverterBuilder().Type("A.V1", "A.V2")),
                ("9.2", new ConverterBuilder().Type("A.V2", "A.V3")),
                ("9.3", new ConverterBuilder().Type("A.V3", "A.V4")));

            result["_t"].AsString.Should().Be("A.V4");
            VersioningEvent e = Events.Versioning().Should().ContainSingle().Subject;
            e.OldDocument.Should().Be("A.V1");
            e.NewDocument.Should().Be("A.V4");
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("N-05 - current behaviour: a document without version starts from 0.0, records a format error, and its event reports version '?.?'.")]
        public void NoVersion_ErrorAndUnknownOldVersion()
        {
            GlobalState.ResetUpgradersToCall();

            BsonDocument result = Run(Doc("{ _t: 'A.Old' }"), "", ("3.0", new ConverterBuilder().Type("A.Old", "A.New")));

            result["_t"].AsString.Should().Be("A.New");
            Events.Errors().Should().ContainSingle(x => x.Message.Contains("Version provided doesn't fit the format"));
            Events.Versioning().Should().ContainSingle().Which.OldVersion.Should().Be("?.?");
        }

        /***************************************************/

        [Test]
        [Description("N-06 - an explicit version overrides the version of the document.")]
        public void ExplicitVersion_OverridesDocumentVersion()
        {
            BsonDocument result = Run(Doc("{ _t: 'A.Old', _bhomVersion: '9.3' }"), "9.2", ("9.2", new ConverterBuilder().Type("A.Old", "A.New")));

            result["_t"].AsString.Should().Be("A.New");
            Events.Versioning().Should().ContainSingle().Which.OldVersion.Should().Be("9.2");
        }

        /***************************************************/

        [Test]
        [Description("N-15 - the event describes types and methods with their versioning keys.")]
        public void Event_UsesVersioningKeys()
        {
            Run(TypeDoc("A.Old, Asm"), "9.3", ("9.3", new ConverterBuilder().Type("A.Old", "A.New")));
            VersioningEvent typeEvent = Events.Versioning().Should().ContainSingle().Subject;
            typeEvent.OldDocument.Should().Be("A.Old");
            typeEvent.NewDocument.Should().Be("A.New");

            Events.Clear();
            Run(Method(false, "A.Query", "Foo", "A.Old"), "9.3", ("9.3", new ConverterBuilder().Type("A.Old", "A.New")));
            VersioningEvent methodEvent = Events.Versioning().Should().ContainSingle().Subject;
            methodEvent.OldDocument.Should().Be("A.Query.Foo(A.Old)");
            methodEvent.NewDocument.Should().Be("A.Query.Foo(A.New)");
        }

        /***************************************************/

        [Test]
        [Description("N-17 - the _bhomVersion of the document is not updated by versioning.")]
        public void BHoMVersion_Preserved()
        {
            BsonDocument result = Run(Doc("{ _t: 'A.Old', _bhomVersion: '9.2' }"), "9.2", ("9.3", new ConverterBuilder().Type("A.Old", "A.New")));
            result["_bhomVersion"].AsString.Should().Be("9.2");
        }


        /***************************************************/
        /**** Failures                                  ****/
        /***************************************************/

        [Test]
        [Description("N-07a - no upgrade: error recorded, event without new document, original document returned.")]
        public void NoUpgrade_ErrorEventAndOriginalReturned()
        {
            BsonDocument doc = Doc("{ _t: 'A.Old', X: 1, _bhomVersion: '9.3' }");
            BsonDocument result = Run(doc, "9.3", ("9.3", new ConverterBuilder().NoUpgrade("A.Old", "msg")));

            result.Equals(doc).Should().BeTrue();
            string message = "No upgrade for A.Old. This object type cannot be upgraded automatically.\nmsg";
            Events.Errors().Should().ContainSingle().Which.Message.Should().Be(message);
            VersioningEvent e = Events.Versioning().Should().ContainSingle().Subject;
            e.NewDocument.Should().BeNull();
            e.Message.Should().Be(message);
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("N-08 - current behaviour: after a no-upgrade, the following versions are still applied, " +
            "but the event still reports the no-upgrade message and no new document.")]
        public void NoUpgradeThenUpgrade_UpgradedButEventReportsFailure()
        {
            BsonDocument result = Run(Doc("{ _t: 'A.Old', _bhomVersion: '9.2' }"), "9.2",
                ("9.2", new ConverterBuilder().NoUpgrade("A.Old", "msg")),
                ("9.3", new ConverterBuilder().Type("A.Old", "A.New")));

            result["_t"].AsString.Should().Be("A.New");
            VersioningEvent e = Events.Versioning().Should().ContainSingle().Subject;
            e.NewDocument.Should().BeNull();
            e.Message.Should().StartWith("No upgrade for A.Old");
        }

        /***************************************************/

        [Test]
        [Description("N-09 - any other exception is recorded as an error and the following versions are still applied.")]
        public void UpgraderException_RecordedAndLoopContinues()
        {
            Converter broken = new Converter { ToNewType = null };

            BsonDocument result = Run(Doc("{ _t: 'A.Old', _bhomVersion: '9.2' }"), "9.2",
                ("9.2", broken),
                ("9.3", new ConverterBuilder().Type("A.Old", "A.New")));

            result["_t"].AsString.Should().Be("A.New");
            Events.Errors().Should().ContainSingle().Which.Message.Should().Contain("BHoMUpgrader exception:");
            Events.Versioning().Should().ContainSingle().Which.NewDocument.Should().Be("A.New");
        }


        /***************************************************/
        /**** String overload                           ****/
        /***************************************************/

        [Test]
        [Description("N-11 - the json string overload parses the json, upgrades the document and returns it as json.")]
        public void Json_Upgraded()
        {
            string result;
            using (GlobalState.InjectConverters("9.3", Converters(("9.3", new ConverterBuilder().Type("A.Old", "A.New")))))
                result = BH.Engine.Versioning.Convert.ToNewVersion("{ \"_t\": \"A.Old\", \"_bhomVersion\": \"9.3\" }");

            BsonDocument.Parse(result)["_t"].AsString.Should().Be("A.New");
        }

        /***************************************************/

        [Test]
        [Description("N-12 - nothing to upgrade: the json is re-serialised, so whitespace may differ from the input.")]
        public void Json_NothingToUpgrade_Reserialised()
        {
            string json = "{\"_t\":\"A.Current\",   \"_bhomVersion\":\"9.3\"}";
            string result;
            using (GlobalState.InjectConverters("9.3", null))
                result = BH.Engine.Versioning.Convert.ToNewVersion(json);

            BsonDocument.Parse(result).Equals(BsonDocument.Parse(json)).Should().BeTrue();
            result.Should().Be(BsonDocument.Parse(json).ToJson());
        }

        /***************************************************/

        [Test]
        [Description("N-13 - invalid json is not upgraded: an error is recorded and the input string is returned unchanged (same instance).")]
        public void Json_Invalid_ErrorAndInputReturned()
        {
            string json = "{ not json";
            BH.Engine.Versioning.Convert.ToNewVersion(json).Should().BeSameAs(json);
            Events.Errors().Should().ContainSingle().Which.Message.Should().Be("The string provided is not a supported json format");
        }

        /***************************************************/

        [Test]
        [Description("N-14 - a null string is reported as invalid json and returned as is.")]
        public void Json_Null_ErrorAndNullReturned()
        {
            string result = "not null";
            Action act = () => result = BH.Engine.Versioning.Convert.ToNewVersion((string)null);

            act.Should().NotThrow();
            result.Should().BeNull();
            Events.Errors().Should().ContainSingle().Which.Message.Should().Be("The string provided is not a supported json format");
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static BsonDocument Run(BsonDocument doc, string version, params (string Version, Converter Converter)[] converters)
        {
            using (GlobalState.InjectConverters(version, Converters(converters)))
                return BH.Engine.Versioning.Convert.ToNewVersion(doc, version);
        }

        /***************************************************/

        private static Dictionary<string, Converter> Converters(params (string Version, Converter Converter)[] converters)
        {
            Dictionary<string, Converter> result = new Dictionary<string, Converter>();
            foreach (var item in converters)
                result[item.Version] = item.Converter;
            return result;
        }

        /***************************************************/
    }
}

