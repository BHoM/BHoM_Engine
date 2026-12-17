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
using BH.oM.Base;
using BH.oM.Base.Attributes;
using Force.DeepCloner;

namespace BH.Engine.Base
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Creates a shallow clone of an object, i.e. a copy that still references the same nested objects as the original.")]
        [Input("obj", "The object to clone.")]
        [Output("clone", "The shallow clone of the object.")]
        public static T ShallowClone<T>(this T obj)
        {
            return (T)CreateShallowClone(obj as dynamic);
        }

        /***************************************************/

        [Description("Creates a shallow clone of a BHoMObject, optionally with a new BHoM_Guid. The CustomData, Tags and Fragments collections are copied, while all other nested objects are shared with the original.")]
        [Input("obj", "The object to clone.")]
        [Input("newGuid", "If true, the clone is given a new BHoM_Guid. If false, the BHoM_Guid of the original is kept.")]
        [Output("clone", "The shallow clone of the object.")]
        public static T ShallowClone<T>(this T obj, bool newGuid = false) where T : IBHoMObject
        {
            return (T)CreateShallowClone(obj, newGuid);
        }

        /***************************************************/
        /**** Private Methods                            ****/
        /***************************************************/

        private static IBHoMObject CreateShallowClone(this IBHoMObject bhomObject, bool newGuid = false)
        {
            IBHoMObject clone = DeepClonerExtensions.ShallowClone(bhomObject);

            if (bhomObject.CustomData != null)
                clone.CustomData = new Dictionary<string, object>(bhomObject.CustomData);
            else
                clone.CustomData = new Dictionary<string, object>();

            if (bhomObject.Tags != null)
                clone.Tags = new HashSet<string>(bhomObject.Tags);
            else
                clone.Tags = new HashSet<string>();

            if (bhomObject.Fragments != null && bhomObject.Fragments.Count > 0)
                clone.Fragments = new FragmentSet(bhomObject.Fragments);
            else
                clone.Fragments = new FragmentSet();

            if (newGuid)
                clone.BHoM_Guid = Guid.NewGuid();

            return clone;
        }

        /***************************************************/

        private static object CreateShallowClone(this object obj)
        {
            return DeepClonerExtensions.ShallowClone(obj);
        }

        /***************************************************/
    }
}








