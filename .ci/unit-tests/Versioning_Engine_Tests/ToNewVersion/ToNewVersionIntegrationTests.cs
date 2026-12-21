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
using static BH.Tests.Engine.Versioning.Helpers.Docs;

namespace BH.Tests.Engine.Versioning.ToNewVersion
{
    [Category(Categories.Integration)]
    [NonParallelizable]
    [Description("Test plan §N (integration rows) - Convert.ToNewVersion with the installed upgrade files.")]
    public class ToNewVersionIntegrationTests
    {
        /***************************************************/
        /**** Setup                                     ****/
        /***************************************************/

        [SetUp]
        [Description("Makes each test inconclusive when the BHoM upgrade files are not installed, and clears the recorded events.")]
        public void SetUp()
        {
            TestEnvironment.RequireUpgrades();
            Events.Clear();
        }


        /***************************************************/
        /**** Test Methods                              ****/
        /***************************************************/

        [Test]
        [Description("N-02b - a current geometry object goes through the current converter unchanged, without event.")]
        public void CurrentObject_NoEvent()
        {
            BsonDocument doc = Doc($"{{ _t: 'BH.oM.Geometry.Point', X: 1.0, Y: 2.0, Z: 3.0, _bhomVersion: '{TestEnvironment.CurrentVersion}' }}");

            BH.Engine.Versioning.Convert.ToNewVersion(doc).Equals(doc).Should().BeTrue();
            Events.Current().Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("N-04b - a multi-version chain (v30 then v51) raises a single event with the real versions (also covers N-03).")]
        public void RealChain_SingleEvent()
        {
            BH.Engine.Versioning.Convert.ToNewVersion(Doc("{ _t: 'BH.oM.Architecture.Elements.Grid', _bhomVersion: '2.4' }"));

            VersioningEvent e = Events.Versioning().Should().ContainSingle().Subject;
            e.OldDocument.Should().Be("BH.oM.Architecture.Elements.Grid");
            e.NewDocument.Should().Be("BH.oM.Spatial.SettingOut.Grid");
            e.OldVersion.Should().Be("2.4");
            Events.Errors().Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("N-07b - a real deleted type: error recorded and original document returned.")]
        public void RealDeleted_OriginalReturned()
        {
            BsonDocument doc = Doc("{ _t: 'BH.oM.Humans.ViewQuality.ViewCone', _bhomVersion: '4.2' }");

            BH.Engine.Versioning.Convert.ToNewVersion(doc).Equals(doc).Should().BeTrue();
            Events.Errors().Should().ContainSingle().Which.Message.Should().StartWith("No upgrade for BH.oM.Humans.ViewQuality.ViewCone. This object type has been deleted");
        }

        /***************************************************/
    }
}

