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

using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using BH.oM.Base.Attributes;

namespace BH.Engine.Data
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Gets the paths of all files in a folder and its subfolders down to a given depth. The files are grouped by the depth they were found at.")]
        [Input("directory", "The path of the folder to search.")]
        [Input("searchKey", "The pattern the file names need to match. Supports the wildcards * and ?.")]
        [Input("depth", "The number of folder levels to search. A value of 1 only includes files directly in the folder.")]
        [Output("files", "The paths of the files found, grouped by folder level.")]
        public static Dictionary<int, List<string>> FolderContent(string directory, string searchKey = "*", int depth = 1)
        {
            Dictionary<int, List<string>> tree = new Dictionary<int, List<string>>();

            List<string> toVisit = new List<string> { directory };
            for (int i = 0; i < depth; i++)
            {
                tree.Add(i, new List<string>());
                List<string> nextStop = new List<string>();
                foreach (string dir in toVisit)
                {
                    tree[i].AddRange(System.IO.Directory.GetFiles(dir, searchKey).ToList());
                    nextStop.AddRange(System.IO.Directory.GetDirectories(dir).ToList());
                }
                toVisit = nextStop;
            }
            return tree;
        }

        /***************************************************/
    }
}








