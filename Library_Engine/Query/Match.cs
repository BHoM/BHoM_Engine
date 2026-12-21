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
using BH.oM.Base;
using BH.Engine.Reflection;
using BH.oM.Base.Attributes;

namespace BH.Engine.Library
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Gets the first object with a given name from a library, optionally ignoring white space and casing.")]
        [Input("libraryName", "The name of the library to search.")]
        [Input("objectName", "The name of the object to find.")]
        [Input("removeWhiteSpace", "If true, white space is ignored when comparing names.")]
        [Input("ignoreCase", "If true, casing is ignored when comparing names.")]
        [Output("object", "The first object with a matching name. Null if no match is found.")]
        public static IBHoMObject Match(string libraryName, string objectName, bool removeWhiteSpace = true, bool ignoreCase = true)
        {
            objectName = removeWhiteSpace ? objectName.Replace(" ", "") : objectName;
            objectName = ignoreCase ? objectName.ToLower() : objectName;

            Func<IBHoMObject, bool> conditionalMatch = delegate (IBHoMObject x)
            {
                string name = x.Name;
                name = removeWhiteSpace ? name.Replace(" ", "") : name;
                name = ignoreCase ? name.ToLower() : name;
                return name == objectName;
            };

            return Library(libraryName).Where(conditionalMatch).FirstOrDefault();
        }

        /***************************************************/

        [Description("Gets all objects from a library where the given property matches the given value.")]
        [Input("libraryName", "The name of the library to search.")]
        [Input("propertyName", "The name of the property to compare.")]
        [Input("value", "The text representation of the value the property needs to have.")]
        [Output("objects", "The objects with a matching property value.")]
        public static List<IBHoMObject> Match(string libraryName, string propertyName, string value)
        {
            return Library(libraryName).StringMatch(propertyName, value);
        }
    }
}








