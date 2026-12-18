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
using NUnit.Framework;
using System.Collections.Generic;

namespace BH.Tests.Engine.Versioning.Keys
{
    [Category(Categories.Integration)]
    [Description("Test plan §E-17 and E-18 - Compute.VersioningKey(declaringType, methodName) over the methods loaded in the domain.")]
    public class KeyLookupTests
    {
        /***************************************************/
        /**** Test Methods                              ****/
        /***************************************************/

        [Test]
        [Description("E-17 - an empty method name returns the constructors of every type whose full name ends with the input.")]
        public void EmptyMethodName_ReturnsConstructors()
        {
            // Make sure the geometry oM is loaded in the domain
            new BH.oM.Geometry.Point();

            List<string> keys = BH.Engine.Versioning.Compute.VersioningKey("Geometry.Point", "");

            keys.Should().Contain("BH.oM.Geometry.Point()");
            keys.Should().OnlyContain(x => x.StartsWith("BH.oM.Geometry.Point("));
        }

        /***************************************************/

        [Test]
        [Description("E-18 - every overload is returned. Uses Versioning_Engine itself instead of Geometry_Engine (not referenced by this project).")]
        public void MethodName_ReturnsAllOverloads()
        {
            List<string> keys = BH.Engine.Versioning.Compute.VersioningKey("Versioning.Compute", "VersioningKey");

            keys.Should().BeEquivalentTo(new[]
            {
                "BH.Engine.Versioning.Compute.VersioningKey(System.String, System.String)",
                "BH.Engine.Versioning.Compute.VersioningKey(MongoDB.Bson.BsonDocument)",
            });
        }

        /***************************************************/
    }
}

