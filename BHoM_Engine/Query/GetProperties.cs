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
using System.Reflection;
using System.Xml.Linq;
using BH.oM.Base;
using BH.oM.Base.Attributes;
using BH.oM.Base.Reflection;

namespace BH.Engine.Base
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Extract the list of properties found in a custom object.")]
        [Input("obj", "Custom object to extract the properties from.")]
        [Output("properties", "list of properties found on the object.")]
        public static List<Property> GetProperties(this CustomObject obj)
        {
            List<Property> properties = obj.CustomData.Select(x => new Property
            {
                Name = x.Key,
                Type = x.Value != null ? x.Value.GetType() : null
            }).ToList();

            List<string> keys = obj.CustomData.Keys.ToList();
            if (!keys.Contains("Name"))
                properties.Add(new Property { Name = "Name", Type = typeof(string) });
            if (!keys.Contains("Fragments"))
                properties.Add(new Property { Name = "Fragments", Type = typeof(FragmentSet) });
            if (!keys.Contains("Tags"))
                properties.Add(new Property { Name = "Tags", Type = typeof(HashSet<string>) });
            if (!keys.Contains("BHoM_Guid"))
                properties.Add(new Property { Name = "BHoM_Guid", Type = typeof(Guid) });

            return properties;
        }

        /***************************************************/
    }
}








