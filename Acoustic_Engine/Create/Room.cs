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
using BH.oM.Geometry;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace BH.Engine.Acoustic
{
    public static partial class Create
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Creates an acoustic Room from its area, its volume and a set of sample points. A Receiver is created at each of the points.")]
        [Input("points", "Positions of the sample points in the room. A Receiver is created at each of them.")]
        [InputFromProperty("area")]
        [InputFromProperty("volume")]
        [Output("room", "The created acoustic Room.")]
        public static Room Room(List<Point> points, double area, double volume)
        {
            return new Room()
            {
                Area = area,
                Volume = volume,
                Samples = points.Select(x => Create.Receiver(x)).ToList()
            };
        }

        /***************************************************/

        [Description("Creates an acoustic Room from its area, its volume and the receivers used as samples.")]
        [InputFromProperty("receivers", "Samples")]
        [InputFromProperty("area")]
        [InputFromProperty("volume")]
        [Output("room", "The created acoustic Room.")]
        public static Room Room(List<Receiver> receivers, double area, double volume)
        {
            return new Room()
            {
                Area = area,
                Volume = volume,
                Samples = receivers
            };
        }

        /***************************************************/
    }
}








