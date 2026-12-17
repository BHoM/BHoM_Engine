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
using BH.oM.Acoustic;
using BH.oM.Base.Attributes;

namespace BH.Engine.Acoustic
{
    public static partial class Create
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Creates a signal to noise ratio result for a receiver and speaker at a given frequency.")]
        [InputFromProperty("value")]
        [InputFromProperty("receiverID")]
        [InputFromProperty("speakerID")]
        [InputFromProperty("frequency")]
        [Output("snRatio", "The created signal to noise ratio result.")]
        public static SnRatio SnRatio(double value, int receiverID, int speakerID, Frequency frequency)
        {
            return new SnRatio()
            {
                Value = value,
                ReceiverID = receiverID,
                SpeakerID = speakerID,
                Frequency = frequency
            };
        }

        /***************************************************/
    }
}








