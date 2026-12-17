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

using BH.oM.Base.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using BH.oM.Quantities.Attributes;

namespace BH.Engine.Reflection
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Return the custom description of the output of a C# method.")]
        [Input("method", "The method to get the output description of.")]
        [Output("description", "The description of the output of the method.")]
        public static string OutputDescription(this MethodBase method)
        {
            if (method == null)
                return "";

            OutputAttribute attribute = method.GetCustomAttribute<OutputAttribute>();
            ClassificationAttribute classification = attribute?.Classification;

            string desc = "";

            if (attribute != null && !string.IsNullOrWhiteSpace(attribute.Description))
                desc = attribute.Description + Environment.NewLine;

            desc += method.OutputType().Description(classification);

            return desc;
        }

        /***************************************************/
    }
}








