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

namespace BH.Engine.Acoustic
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public  Methods                           ****/
        /***************************************************/

        [Description("Gets the direct rays between speakers and receivers, excluding any rays obstructed by the panels.")]
        [Input("receivers", "The receivers the rays end at.")]
        [Input("speakers", "The speakers the rays start from.")]
        [Input("panels", "The panels that could be obstructing the rays. No rays are excluded if not provided.")]
        [Output("rays", "The unobstructed direct rays between the speakers and receivers.")]
        public static List<Ray> DirectRays(this List<Receiver> receivers, List<Speaker> speakers, List<Panel> panels = null)
        {
            List<Ray> rays = new List<Ray>();
            for (int i = 0; i < speakers.Count; i++)
                for (int j = 0; j < receivers.Count; j++)
                    rays.Add(Create.Ray(speakers[i], receivers[i]));
            return rays.FilterVisibleRays(panels);
        }

        /***************************************************/
    }
}








