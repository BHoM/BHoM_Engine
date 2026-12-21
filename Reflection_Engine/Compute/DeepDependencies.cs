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

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using BH.oM.Base.Attributes;

namespace BH.Engine.Reflection
{
    public static partial class Compute
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Finds the BHoM methods that a list of methods depend on, directly or indirectly. The result is grouped by the depth at which each method is first used.")]
        [Input("methods", "The methods to find the dependencies of.")]
        [Input("maxDepth", "The maximum number of levels of dependencies to search through.")]
        [Output("dependencies", "The methods depended on, grouped by the depth at which they are first used.")]
        public static List<List<MethodBase>> DeepDependencies(List<MethodBase> methods, int maxDepth = 10)
        {
            if (methods == null)
            {
                methods = new List<MethodBase>();
                Base.Compute.RecordWarning("The input 'methods' is null and was replaced with an empty list.");
            }

            List<MethodBase> current = methods;
            IEnumerable<MethodBase> union = methods;
            List<List<MethodBase>> dependencies = new List<List<MethodBase>>();

            int depth = 0;
            while (current.Count() > 0 && depth < maxDepth)
            {
                IEnumerable<MethodBase> used = current.SelectMany(x => x.UsedMethods(true)).Distinct();
                IEnumerable<MethodBase> newUsed = used.Except(current);

                current = newUsed.Except(union).ToList();
                union = union.Union(used);
                depth++;

                if (current.Count > 0)
                    dependencies.Add(current);
            }

            return dependencies;
        }

        /***************************************************/
    }
}








