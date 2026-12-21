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
using BH.oM.Data.Collections;
using BH.oM.Geometry;
using System;
using System.ComponentModel;

namespace BH.Engine.Data
{
    public static partial class Create
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Creates a DBSCANObject, which wraps an item with the information needed to track it through the DBSCAN clustering algorithm.")]
        [InputFromProperty("cluserItem", "ClusterItem")]
        [InputFromProperty("clusterId")]
        [InputFromProperty("isVisited")]
        [Output("dbscanObject", "The created DBSCANObject.")]
        public static DBSCANObject<T> DBSCANObject<T>(T cluserItem, int clusterId = 0, bool isVisited = false)
        {
            return new DBSCANObject<T> { ClusterItem = cluserItem, ClusterId = clusterId, IsVisited = isVisited };
        }

        /***************************************************/
    }
}








