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
using BH.oM.Quantities.Attributes;

namespace BH.Engine.Acoustic
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public  Methods                           ****/
        /***************************************************/

        [Description("Calculates the time constant corresponding to a reverberation time.")]
        [Input("revTime", "The reverberation time to calculate the time constant for.", typeof(Time))]
        [Output("timeConstant", "The time constant corresponding to the reverberation time.", typeof(Time))]
        public static double TimeConstant(double revTime)
        {
            return revTime / Constants.SabineConstant;
        }
        
        /***************************************************/

        [Description("Calculates the time constant corresponding to an RT60 reverberation time result.")]
        [Input("revTime", "The RT60 result to calculate the time constant for.")]
        [Output("timeConstant", "The time constant corresponding to the reverberation time.", typeof(Time))]
        public static double TimeConstant(this RT60 revTime)
        {
            if(revTime == null)
            {
                BH.Engine.Base.Compute.RecordError("Cannot query the time constant for a null rev time.");
                return 0;
            }

            return revTime.Value / Constants.SabineConstant;
        }

        /***************************************************/
    }
}








