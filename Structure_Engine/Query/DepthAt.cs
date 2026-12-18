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

using System.ComponentModel;
using BH.oM.Geometry;
using BH.oM.Spatial.ShapeProfiles;
using BH.oM.Base.Attributes;
using BH.Engine.Spatial;
using BH.oM.Quantities.Attributes;

namespace BH.Engine.Structure
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Gets the total depth of material in a profile at a given x-coordinate.")]
        [Input("section", "The profile to get the depth of.")]
        [Input("x", "The x-coordinate to get the depth at.", typeof(Length))]
        [Output("depth", "The total depth of material at the given position.", typeof(Length))]
        [NotImplemented]
        public static double DepthAt(this IProfile section, double x)
        {
            if (section.IsNull())
                return 0;

            IntegrationSlice slice = Engine.Geometry.Query.SliceAt(section.Edges, x, 1, oM.Geometry.Plane.YZ);
            //Slice slice = SliceAt(x, 1, Plane.YZ());// new Plane(Point.Origin, Vector.XAxis()));
            return slice.Length;
        }

        /***************************************************/

        [Description("Gets the total depth of material in a profile at a given x-coordinate, together with the positions where the slice crosses the edges of the profile.")]
        [Input("section", "The profile to get the depth of.")]
        [Input("x", "The x-coordinate to get the depth at.", typeof(Length))]
        [Input("range", "The positions where the slice crosses the edges of the profile. Assigned by the method.", typeof(Length))]
        [Output("depth", "The total depth of material at the given position.", typeof(Length))]
        [NotImplemented]
        public static double DepthAt(this IProfile section, double x, ref double[] range)
        {
            if (section.IsNull())
                return 0;

            IntegrationSlice slice = Engine.Geometry.Query.SliceAt(section.Edges, x, 1, oM.Geometry.Plane.YZ);
            //Slice slice = SliceAt(x, 1, Plane.YZ());
            range = slice.Placement;
            return slice.Length;
        }

        /***************************************************/
    }
}








