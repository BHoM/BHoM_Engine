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

using BH.oM.Acoustic;
using BH.oM.Base.Attributes;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace BH.Engine.Acoustic
{
    public static partial class Modify
    {
        /***************************************************/
        /**** Public  Methods                           ****/
        /***************************************************/

        [Description("Filters a list of rays by the speakers they start from, the receivers they end at and the panels they bounce off. Filters that are not provided are ignored.")]
        [Input("rays", "The rays to filter.")]
        [Input("sourceFilter", "Ids of the speakers to keep the rays from. Rays from all speakers are kept if not provided.")]
        [Input("targetFilter", "Ids of the receivers to keep the rays to. Rays to all receivers are kept if not provided.")]
        [Input("panelFilter", "Ids of the panels to keep the rays for. Rays that bounce off at least one of the panels are kept. All rays are kept if not provided.")]
        [Output("rays", "The rays that match all of the provided filters.")]
        public static List<Ray> FilterRays(this List<Ray> rays, List<int> sourceFilter = null, List<int> targetFilter = null, List<int> panelFilter = null)
        {
            if (sourceFilter != null) { rays = rays.FindAll(ray => sourceFilter.Contains(ray.SpeakerID)); }
            if (targetFilter != null) { rays = rays.FindAll(ray => targetFilter.Contains(ray.ReceiverID)); }
            if (panelFilter  != null) { rays = rays.Where(r => r.PanelsID.Any(x => panelFilter.Contains(x))).ToList(); }
            return rays;
        }

        /***************************************************/
    }
}








