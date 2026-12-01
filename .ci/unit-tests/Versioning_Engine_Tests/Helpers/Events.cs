/*
 * This file is part of the Buildings and Habitats object Model (BHoM)
 * Copyright (c) 2015 - 2026, the respective contributors. All rights reserved.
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

using BH.oM.Base.Debugging;
using BH.oM.Versioning;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace BH.Tests.Engine.Versioning.Helpers
{
    [Description("Access to the events recorded since the last clear (test plan §2.3 helper 5). " +
        "Query.VersioningEvents() reads all session events, so tests should rely on these methods instead.")]
    public static class Events
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        public static void Clear()
        {
            BH.Engine.Base.Compute.ClearCurrentEvents();
        }

        /***************************************************/

        public static List<Event> Current()
        {
            return BH.Engine.Base.Query.CurrentEvents();
        }

        /***************************************************/

        public static List<Event> Errors()
        {
            return Current().Where(x => x.Type == EventType.Error).ToList();
        }

        /***************************************************/

        public static List<Event> Warnings()
        {
            return Current().Where(x => x.Type == EventType.Warning).ToList();
        }

        /***************************************************/

        public static List<VersioningEvent> Versioning()
        {
            return Current().OfType<VersioningEvent>().ToList();
        }

        /***************************************************/
    }
}
