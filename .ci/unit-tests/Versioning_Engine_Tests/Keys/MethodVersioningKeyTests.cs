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
using BH.oM.Base;
using BH.Tests.Engine.Versioning.Helpers;
using FluentAssertions;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace BH.Tests.Engine.Versioning.Keys
{
    [Category(Categories.Unit)]
    [Description("Test plan §E-12 to E-15 - Query.VersioningKey(MethodBase).")]
    public class MethodVersioningKeyTests
    {
        /***************************************************/
        /**** Test Methods                              ****/
        /***************************************************/

        [Test]
        [Description("E-12 - the key computed from a live MethodBase for a static method is \"Type.Method(Parameter)\", with full type names.")]
        public void StaticMethod()
        {
            MethodBase method = typeof(Math).GetMethod("Abs", new Type[] { typeof(double) });
            method.VersioningKey().Should().Be("System.Math.Abs(System.Double)");
        }

        /***************************************************/

        [Test]
        [Description("E-13 - the key computed from a live constructor is \"Type()\", without \".ctor\", matching the document key of E-04.")]
        public void Constructor()
        {
            MethodBase ctor = typeof(BH.oM.Geometry.Point).GetConstructor(Type.EmptyTypes);
            ctor.VersioningKey().Should().Be("BH.oM.Geometry.Point()");
        }

        /***************************************************/

        [Test]
        [Description("E-19b - several parameters are separated by ', '.")]
        public void SeveralParameters()
        {
            MethodBase method = typeof(KeyTestMethods).GetMethod(nameof(KeyTestMethods.Plain));
            method.VersioningKey().Should().Be($"{typeof(KeyTestMethods).FullName}.Plain(System.Double, System.String, System.Collections.Generic.List<BH.oM.Geometry.Point>)");
        }

        /***************************************************/

        [Test]
        [Description("E-14a - an unconstrained generic parameter is rendered as System.Object.")]
        public void GenericParameter_Unconstrained()
        {
            MethodBase method = typeof(KeyTestMethods).GetMethod(nameof(KeyTestMethods.Generic));
            method.VersioningKey().Should().Be($"{typeof(KeyTestMethods).FullName}.Generic(System.Collections.Generic.List<System.Object>)");
        }

        /***************************************************/

        [Test]
        [Description("E-14b - a constrained generic parameter is rendered as its first constraint.")]
        public void GenericParameter_Constrained()
        {
            MethodBase method = typeof(KeyTestMethods).GetMethod(nameof(KeyTestMethods.Constrained));
            method.VersioningKey().Should().Be($"{typeof(KeyTestMethods).FullName}.Constrained(System.Collections.Generic.List<BH.oM.Base.IBHoMObject>)");
        }

        /***************************************************/

        [Test]
        [Description("E-15 - the key of a null method is an empty string rather than an error.")]
        public void NullMethod_ReturnsEmpty()
        {
            MethodBase method = null;
            method.VersioningKey().Should().Be("");
        }

        /***************************************************/
    }


    /***************************************************/
    /**** Methods used as test input                ****/
    /***************************************************/

    [Description("Methods whose MethodBase is used as input by the method versioning key tests.")]
    public static class KeyTestMethods
    {
        [Description("A non-generic method with a double, a string and a list of a BHoM type.")]
        public static void Plain(double a, string b, List<BH.oM.Geometry.Point> c) { }

        [Description("A generic method with an unconstrained type parameter.")]
        public static void Generic<T>(List<T> items) { }

        [Description("A generic method whose type parameter is constrained to IBHoMObject.")]
        public static void Constrained<T>(List<T> items) where T : IBHoMObject { }
    }
}

