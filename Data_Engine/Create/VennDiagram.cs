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
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace BH.Engine.Data
{
    public static partial class Create
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Creates a VennDiagram by comparing two sets, sorting the items into those that are only in the first set, those that are only in the second set and those that are in both.")]
        [Input("set1", "The first set of items to compare.")]
        [Input("set2", "The second set of items to compare.")]
        [Input("comparer", "The comparer used to decide whether two items are equal.")]
        [Output("diagram", "The created VennDiagram.")]
        public static VennDiagram<T> VennDiagram<T>(IEnumerable<T> set1, IEnumerable<T> set2, IEqualityComparer<T> comparer) //where T : BH.oM.Base.IBHoMObject
        {
            VennDiagram<T> diagram = new VennDiagram<T>();

            foreach (T a in set1)
            {
                bool found = false;
                foreach (T b in set2)
                {
                    //Check if object exists
                    if (comparer.Equals(a, b))
                    {
                        diagram.Intersection.Add(new Tuple<T,T>(a, b));
                        found = true;
                        break;
                    }
                }
                if (!found)
                    diagram.OnlySet1.Add(a);
            }

            diagram.OnlySet2 = set2.Except(diagram.Intersection.Select(x => x.Item2)).ToList();

            return diagram;
        }

        /***************************************************/
    }
}








