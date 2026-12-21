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
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BH.oM.Base;
using BH.oM.Base.Attributes;
using System.ComponentModel;

namespace BH.Engine.Base
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Tries to get the fragment of a given type from a fragment set. Returns true if the fragment was found.")]
        [Input("fragmentSet", "The set of fragments to search.")]
        [Input("fragmentType", "The type of fragment to find. Needs to be a type of IFragment.")]
        [Input("fragment", "The fragment that was found. Null if the set does not contain a fragment of the given type.")]
        [Output("success", "True if a fragment of the given type was found.")]
        public static bool TryGetValue(this FragmentSet fragmentSet, Type fragmentType, out IFragment fragment)
        {
            if (fragmentType == null)
                throw new ArgumentNullException($"Passed fragment type is null.");

            if (!typeof(IFragment).IsAssignableFrom(fragmentType))
                throw new ArgumentException($"Passed type {fragmentType} is not an IFragment.");

            if (fragmentSet != null && fragmentSet.Contains(fragmentType))
            {
                fragment = fragmentSet[fragmentType];
                return true;
            }

            fragment = default(IFragment);
            return false;
        }
    }
}







