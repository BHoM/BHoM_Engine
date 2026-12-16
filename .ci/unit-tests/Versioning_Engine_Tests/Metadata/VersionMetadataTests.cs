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

using BH.Engine.Versioning;
using BH.Tests.Engine.Versioning.Helpers;
using FluentAssertions;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using NUnit.Framework;
using System;
using static BH.Tests.Engine.Versioning.Helpers.Docs;

namespace BH.Tests.Engine.Versioning.Metadata
{
    [Category(Categories.Unit)]
    [Description("Test plan §A - Query.Version, Modify.AddVersion and Modify.RemoveVersion.")]
    public class VersionMetadataTests
    {
        /***************************************************/
        /**** Query.Version                             ****/
        /***************************************************/

        [Test]
        [Description("A-01 - Version returns the _bhomVersion string stored in the document.")]
        public void Version_Present_ReturnsIt()
        {
            Doc("{ _t: 'X', _bhomVersion: '8.2' }").Version().Should().Be("8.2");
        }

        /***************************************************/

        [Test]
        [Description("A-02 - a document without _bhomVersion (saved before versioning existed) gives an empty version rather than an error.")]
        public void Version_Missing_ReturnsEmpty()
        {
            Doc("{ _t: 'X' }").Version().Should().Be("");
        }

        /***************************************************/

        [Test]
        [Description("A-03 - calling Version on a null document returns an empty string instead of throwing.")]
        public void Version_NullDocument_ReturnsEmpty()
        {
            BsonDocument doc = null;
            Func<string> act = () => doc.Version();
            act.Should().NotThrow().Which.Should().Be("");
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("A-04 - current behaviour: a non-string version is returned through BsonValue.ToString(), " +
            "so a double 8.2 becomes \"8.1999999999999993\". UpgradersToCall then fails to parse the minor and silently starts at 8.0.")]
        public void Version_NonString_ReturnsDoubleToString()
        {
            Doc("{ _t: 'X', _bhomVersion: '8.2' }").Version().Should().Be("8.2");
            Doc("{ _t: 'X', _bhomVersion: 8.2 }").Version().Should().Be("8.1999999999999993");
            Doc("{ _t: 'X', _bhomVersion: 8 }").Version().Should().Be("8");
        }


        /***************************************************/
        /**** Modify.AddVersion(BsonDocument)           ****/
        /***************************************************/

        [Test]
        [Description("A-05 - AddVersion stamps an unversioned document with the current BHoM version.")]
        public void AddVersion_NoVersion_AddsCurrent()
        {
            BsonDocument doc = Doc("{ _t: 'X' }");
            doc.AddVersion();
            doc["_bhomVersion"].AsString.Should().Be(TestEnvironment.CurrentVersion);
        }

        /***************************************************/

        [Test]
        [Description("A-06 - AddVersion overwrites an existing version with the current one, without adding a second _bhomVersion field.")]
        public void AddVersion_ExistingVersion_IsReplaced()
        {
            BsonDocument doc = Doc("{ _t: 'X', _bhomVersion: '3.3' }");
            doc.AddVersion();
            doc["_bhomVersion"].AsString.Should().Be(TestEnvironment.CurrentVersion);
            doc.ElementCount.Should().Be(2, "the version is overwritten, not duplicated");
        }

        /***************************************************/

        [Test]
        [Description("A-07 - AddVersion on a null document is a silent no-op.")]
        public void AddVersion_NullDocument_DoesNotThrow()
        {
            BsonDocument doc = null;
            Action act = () => doc.AddVersion();
            act.Should().NotThrow();
        }


        /***************************************************/
        /**** Modify.AddVersion(IBsonWriter)            ****/
        /***************************************************/

        [Test]
        [Description("A-08 - the writer overload of AddVersion writes the current version into the document being written, alongside the fields already written.")]
        public void AddVersion_Writer_WritesCurrentVersion()
        {
            BsonDocument doc = new BsonDocument();
            using (BsonDocumentWriter writer = new BsonDocumentWriter(doc))
            {
                writer.WriteStartDocument();
                writer.WriteName("_t");
                writer.WriteString("X");
                writer.AddVersion();
                writer.WriteEndDocument();
            }

            doc["_t"].AsString.Should().Be("X");
            doc["_bhomVersion"].AsString.Should().Be(TestEnvironment.CurrentVersion);
        }

        /***************************************************/

        [Test]
        [Description("A-09 - the writer overload of AddVersion with a null writer is a silent no-op.")]
        public void AddVersion_NullWriter_DoesNotThrow()
        {
            IBsonWriter writer = null;
            Action act = () => writer.AddVersion();
            act.Should().NotThrow();
        }


        /***************************************************/
        /**** Modify.RemoveVersion                      ****/
        /***************************************************/

        [Test]
        [Description("A-10a - RemoveVersion removes _bhomVersion and leaves the other fields untouched.")]
        public void RemoveVersion_Present_IsRemoved()
        {
            BsonDocument doc = Doc("{ _t: 'X', _bhomVersion: '8.2' }");
            doc.RemoveVersion();
            doc.Contains("_bhomVersion").Should().BeFalse();
            doc["_t"].AsString.Should().Be("X");
        }

        /***************************************************/

        [Test]
        [Description("A-10b - RemoveVersion on a document without a version leaves it unchanged.")]
        public void RemoveVersion_Absent_IsNoOp()
        {
            BsonDocument doc = Doc("{ _t: 'X' }");
            doc.RemoveVersion();
            doc.Equals(Doc("{ _t: 'X' }")).Should().BeTrue();
        }

        /***************************************************/

        [Test]
        [Description("A-10c - RemoveVersion on a null document is a silent no-op.")]
        public void RemoveVersion_NullDocument_DoesNotThrow()
        {
            BsonDocument doc = null;
            Action act = () => doc.RemoveVersion();
            act.Should().NotThrow();
        }


        /***************************************************/
        /**** Round trip                                ****/
        /***************************************************/

        [Test]
        [Description("A-11 - round trip: the version written by AddVersion is the one read back by Version.")]
        public void AddVersion_ThenVersion_ReturnsCurrent()
        {
            BsonDocument doc = Doc("{ _t: 'X' }");
            doc.AddVersion();
            doc.Version().Should().Be(TestEnvironment.CurrentVersion);
        }

        /***************************************************/
    }
}

