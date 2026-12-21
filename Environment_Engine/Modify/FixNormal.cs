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

using BH.oM.Environment.Elements;

using BH.oM.Geometry;
using BH.Engine.Geometry;
using BH.Engine.Base;
using BH.oM.Base.Attributes;

namespace BH.Engine.Environment
{
    public static partial class Modify
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Flips the panels of each space where needed, so that their normals point away from the space. Only panels that have the space as their first connected space are considered.")]
        [Input("panelsAsSpaces", "The panels to fix the normals of, grouped by the space they enclose.")]
        [Output("panelsAsSpaces", "Copies of the panels with corrected normals, grouped by space.")]
        public static List<List<Panel>> FixNormal(this List<List<Panel>> panelsAsSpaces)
        {
            List<List<Panel>> clones = new List<List<Panel>>(panelsAsSpaces.Select(x => x.Select(y => y.DeepClone<Panel>()).ToList()).ToList());
            List<List<Panel>> returnPanels = new List<List<Panel>>();

            foreach(List<Panel> space in clones)
            {
                returnPanels.Add(new List<Panel>());
                foreach(Panel p in space)
                    returnPanels.Last().Add(p.ShallowClone());
            }

            foreach(List<Panel> space in returnPanels)
            {
                string connectedSpaceName = space.ConnectedSpaceName();
                foreach(Panel p in space)
                {
                    if(p.ConnectedSpaces.Count > 0 && p.ConnectedSpaces[0] == connectedSpaceName)
                    {
                        if(!p.NormalAwayFromSpace(space))
                            p.ExternalEdges = p.Polyline().Flip().ToEdges();
                    }
                }
            }

            return returnPanels;
        }
    }
}








