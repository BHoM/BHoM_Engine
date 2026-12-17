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

using System;
using System.ComponentModel;
using System.Reflection;
using BH.oM.Base.Attributes;

namespace BH.Engine.Reflection
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods - Interfaces               ****/
        /***************************************************/

        [Description("Checks whether an item, such as a method or type, should be exposed in the user interface.")]
        [Input("obj", "The item to check, such as a method, type or delegate.")]
        [Output("isExposed", "True if the item should be exposed in the user interface.")]
        public static bool IIsExposed(this object obj)
        {
            if (obj == null)
                return false;
            else
                return IsExposed(obj as dynamic);
        }


        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Checks whether a method should be exposed in the user interface, i.e. that it is implemented and not deprecated.")]
        [Input("method", "The method to check.")]
        [Output("isExposed", "True if the method should be exposed in the user interface.")]
        public static bool IsExposed(this MethodBase method)
        {
            if (method == null)
                return false;

            return !method.IsNotImplemented() && !method.IsDeprecated();
        }

        /***************************************************/

        [Description("Checks whether a type should be exposed in the user interface, i.e. that it is implemented and not deprecated.")]
        [Input("type", "The type to check.")]
        [Output("isExposed", "True if the type should be exposed in the user interface.")]
        public static bool IsExposed(this Type type)
        {
            if (type == null)
                return false;

            return !type.IsNotImplemented() && !type.IsDeprecated();
        }

        /***************************************************/

        [Description("Checks whether a delegate should be exposed in the user interface, which is the case for all delegates that are not null.")]
        [Input("@delegate", "The delegate to check.")]
        [Output("isExposed", "True if the delegate should be exposed in the user interface.")]
        public static bool IsExposed(this Delegate @delegate)
        {
            return @delegate != null;
        }


        /***************************************************/
        /**** Private Methods - Fallback case           ****/
        /***************************************************/

        private static bool IsExposed(this object obj)
        {
            return true;
        }

        /***************************************************/
    }
}








