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

using BH.oM.Base.Attributes;
using BH.oM.Planning;
using System;
using System.ComponentModel;

namespace BH.Engine.Planning
{
    public static partial class Create
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Creates a Milestone from its name, due date and state.")]
        [InputFromProperty("name")]
        [InputFromProperty("dueOn")]
        [InputFromProperty("state")]
        [Output("milestone", "The created Milestone.")]
        public static Milestone Milestone(string name, DateTimeOffset dueOn, ItemState state)
        {
            return new Milestone
            {
                Name = name,
                DueOn = dueOn,
                State = state
            };
        }

        /***************************************************/

        [Description("Creates a Milestone from its name, description, state and the year, month and day it is due. The due time is set to the end of that day.")]
        [InputFromProperty("name")]
        [Input("year", "The year the milestone is due.")]
        [Input("month", "The month the milestone is due, from 1 to 12.")]
        [Input("day", "The day of the month the milestone is due.")]
        [InputFromProperty("description")]
        [InputFromProperty("state")]
        [Output("milestone", "The created Milestone.")]
        public static Milestone Milestone(string name, int year, int month, int day, string description = "", ItemState state = ItemState.Open)
        {
            DateTimeOffset dueOn = new DateTimeOffset(year, month, day, 23, 59, 59, TimeSpan.Zero);

            return new Milestone
            {
                Name = name,
                DueOn = dueOn,
                Description = description,
                State = state
            };

        }

        /***************************************************/

    }
}








