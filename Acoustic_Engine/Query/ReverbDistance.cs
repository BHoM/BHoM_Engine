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
using BH.oM.Quantities.Attributes;
using System;
using System.ComponentModel;

namespace BH.Engine.Acoustic
{
    public static  partial class Query
    {
        /***************************************************/
        /**** Public  Methods                           ****/
        /***************************************************/

        [Description("Calculates the reverberation distance of a room from its volume and reverberation time, using an approximation of Sabine's reverberation formula.")]
        [Input("room", "The room to calculate the reverberation distance for.")]
        [Input("revTime", "The reverberation time of the room.", typeof(Time))]
        [Output("reverbDistance", "The reverberation distance of the room.", typeof(Length))]
        public static double ReverbDistance(this Room room, double revTime)
        {
            if(room == null)
            {
                BH.Engine.Base.Compute.RecordError("Cannot query the reverb distance for a null room.");
                return 0;
            }

            double q = 0.0032; // directivity factor of the source
            return Math.Sqrt(q * room.Volume / revTime); // using approximated Sabine's reverberation formula
        }

        /***************************************************/
    }
}








