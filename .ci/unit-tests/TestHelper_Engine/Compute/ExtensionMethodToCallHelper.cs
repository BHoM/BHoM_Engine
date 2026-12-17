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
using BH.oM.Dimensional;
using BH.oM.Structure.Elements;
using System.ComponentModel;
using System.Reflection;

namespace BH.Engine.TestHelper
{
    public static partial class Compute
    {
        [Description("Test helper returning its own versioning key. Overload for a Bar followed by three numbers, used to verify which overload an extension method call resolves to.")]
        public static string ExtensionMethodToCallHelper(this Bar a, double b, double c, double d)
        {
            return MethodBase.GetCurrentMethod().VersioningKey();
        }

        [Description("Test helper returning its own versioning key. Overload for two Bars followed by two numbers, used to verify which overload an extension method call resolves to.")]
        public static string ExtensionMethodToCallHelper(this Bar a, Bar b, double c, double d)
        {
            return MethodBase.GetCurrentMethod().VersioningKey();
        }

        [Description("Test helper returning its own versioning key. Overload for a Bar and an object followed by two numbers, used to verify which overload an extension method call resolves to.")]
        public static string ExtensionMethodToCallHelper(this Bar a, object b, double c, double d)
        {
            return MethodBase.GetCurrentMethod().VersioningKey();
        }

        [Description("Test helper returning its own versioning key. Overload for a Bar followed by three objects, used to verify which overload an extension method call resolves to.")]
        public static string ExtensionMethodToCallHelper(this Bar a, object b, object c, object d)
        {
            return MethodBase.GetCurrentMethod().VersioningKey();
        }

        [Description("Test helper returning its own versioning key. Overload for a Bar with a Panel as third argument, used to verify which overload an extension method call resolves to.")]
        public static string ExtensionMethodToCallHelper(this Bar a, object b, Panel c, object d)
        {
            return MethodBase.GetCurrentMethod().VersioningKey();
        }

        [Description("Test helper returning its own versioning key. Overload for an IElement2D followed by three numbers, used to verify which overload an extension method call resolves to.")]
        public static string ExtensionMethodToCallHelper(this IElement2D a, double b, double c, double d)
        {
            return MethodBase.GetCurrentMethod().VersioningKey();
        }

        [Description("Test helper returning its own versioning key. Overload without any parameters, used to verify that it is not picked up by extension method calls.")]
        public static string ExtensionMethodToCallHelper()
        {
            return MethodBase.GetCurrentMethod().VersioningKey();
        }

        [Description("Test helper that dispatches to the matching ExtensionMethodToCallHelper overload based on the runtime types of the arguments. Records an error and returns null if no overload is found.")]
        public static string IExtensionMethodToCallHelper(this object a, object b, object c, object d)
        {
            object result;
            if (!BH.Engine.Base.Compute.TryRunExtensionMethod(a, nameof(ExtensionMethodToCallHelper), new object[] { b, c, d }, out result))
            {
                BH.Engine.Base.Compute.RecordError("Extension method not found.");
                return null;
            }
            else
                return (string)result;
        }
    }
}



