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
using System.Collections.Generic;
using System.ComponentModel;

namespace BH.Engine.Data
{
    public static partial class Modify
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Adds an item to a PriorityQueue, placing it according to its priority.")]
        [Input("queue", "The queue to add the item to.")]
        [Input("item", "The item to add.")]
        public static void Add<T>(this PriorityQueue<T> queue, T item) where T : IComparable<T>
        {
            List<T> data = queue.Data;
            data.Add(item);
            int ci = data.Count - 1; // child index; start at end
            while (ci > 0)
            {
                int pi = (ci - 1) / 2; // parent index
                if (data[ci].CompareTo(data[pi]) >= 0) break; // child item is larger than (or equal) parent so we're done
                T tmp = data[ci]; data[ci] = data[pi]; data[pi] = tmp;
                ci = pi;
            }
        }

        /***************************************/

        [Description("Adds a piece of data to the cell of a PointMatrix that contains the given position.")]
        [Input("matrix", "The matrix to add the data to.")]
        [Input("position", "The position of the data.")]
        [Input("data", "The data to add.")]
        public static void Add<T>(this PointMatrix<T> matrix, Point position, T data = default(T))
        {
            Dictionary<DiscretePoint, List<LocalData<T>>> cells = matrix.Data;

            DiscretePoint key = Create.DiscretePoint(position, matrix.CellSize);
            if (!cells.ContainsKey(key))
                cells[key] = new List<LocalData<T>>();
            cells[key].Add(new LocalData<T> { Position = position, Data = data });
        }

        /***************************************/
    }
}








