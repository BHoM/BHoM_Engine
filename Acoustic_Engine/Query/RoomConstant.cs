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
    public static partial class Query
    {
        /***************************************************/
        /**** Public  Methods                           ****/
        /***************************************************/

        [Description("Calculates the room constant from the Sabine reverberation time and the volume and area of the room. Returns infinity if the reverberation time is close to zero.")]
        [Input("room", "The room to calculate the room constant for.")]
        [Input("sabineTime", "The Sabine reverberation time of the room.", typeof(Time))]
        [Output("roomConstant", "The room constant, expressed as an equivalent absorption area.", typeof(Area))]
        public static double RoomConstant(this Room room, double sabineTime)
        {
            if (sabineTime < 0.01) { return Double.PositiveInfinity; }

            double volume = room.Volume;
            double roomAbsorbtion = (Constants.SabineTimeCoefficient * volume / sabineTime) - (4.0 * 2.6 * volume / 1000);  // It would be good to clarify all those constants
            double avgAbsorbtionCoeff = roomAbsorbtion / room.Area;
            return roomAbsorbtion / (1 - avgAbsorbtionCoeff);
        }

        /***************************************************/
    }
}








