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
using BH.oM.Base.Attributes;

namespace BH.Engine.Reflection
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Groups objects by their type. If goDeep is true, the objects found in their properties are included as well.")]
        [Input("objects", "The objects to group.")]
        [Input("goDeep", "If true, the objects found in the properties of the objects are included as well.")]
        [Output("objects", "The objects grouped by type.")]
        public static Dictionary<Type, List<object>> ObjectsByType(this IEnumerable<object> objects, bool goDeep = false)
        {
            if (objects == null)
                return new Dictionary<Type, List<object>>();

            if (!goDeep)
                return objects.GroupBy(x => x.GetType()).ToDictionary(x => x.Key, x => x.ToList());
            else
            {
                return objects.SelectMany(x => x.PropertyObjects(true)).Concat(objects).Distinct()
                                .GroupBy(x => x.GetType()).ToDictionary(x => x.Key, x => x.ToList());
            }
        }


    }
}








