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
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Reflection;
using BH.oM.Base.Attributes;

namespace BH.Engine.Reflection
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Checks whether a method is marked as not implemented. Returns true if the method is null.")]
        [Input("method", "The method to check.")]
        [Output("isNotImplemented", "True if the method is marked as not implemented.")]
        public static bool IsNotImplemented(this MethodBase method)
        {
            if (method == null)
                return true;

            NotImplementedAttribute attribute = method.GetCustomAttribute<NotImplementedAttribute>();
            return (attribute != null);
        }


        /***************************************************/

        [Description("Checks whether a type is marked as not implemented. Returns true if the type is null.")]
        [Input("type", "The type to check.")]
        [Output("isNotImplemented", "True if the type is marked as not implemented.")]
        public static bool IsNotImplemented(this Type type) 
        {
            if (type == null)
                return true;

            NotImplementedAttribute attribute = type.GetCustomAttribute<NotImplementedAttribute>();
            return (attribute != null);
        }


        /***************************************************/



    }
}








