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

using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using BH.oM.Acoustic;
using BH.oM.Base.Attributes;

namespace BH.Engine.Acoustic
{
    public static partial class Modify
    {
        /***************************************************/
        /**** Public  Methods                           ****/
        /***************************************************/

        [Description("Filters a list of rays, keeping only the ones that are not obstructed by the panels. All rays are returned if no panels are provided.")]
        [Input("rays", "The rays to filter.")]
        [Input("panels", "The panels that could be obstructing the rays.")]
        [Output("rays", "The rays that are not obstructed by any of the panels.")]
        public static List<Ray> FilterVisibleRays(this List<Ray> rays, List<Panel> panels)
        {
            if (panels == null) { return rays; }
            return rays.Where(ray => !ray.IsObstructed(panels)).ToList();
        }

        /***************************************************/
    }
}








