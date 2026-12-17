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
using BH.oM.Base.Attributes;
using BH.oM.Data.Collections;

namespace BH.Engine.Data
{
    public static partial class Modify
    {

        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Removes all links from one node to another from a Graph, optionally in both directions.")]
        [Input("graph", "The graph to remove the links from.")]
        [Input("from", "The node the links start from.")]
        [Input("to", "The node the links end at.")]
        [Input("bothDirection", "If true, links in the opposite direction are removed as well.")]
        public static void RemoveLink<T>(this Graph<T> graph, GraphNode<T> from, GraphNode<T> to, bool bothDirection = false)
        {
            graph.Links.RemoveAll(x => x.StartNode == from && x.EndNode == to);

            if (bothDirection)
                graph.Links.RemoveAll(x => x.StartNode == to && x.EndNode == from);
        }

        /***************************************************/

        [Description("Removes a link from a Graph.")]
        [Input("graph", "The graph to remove the link from.")]
        [Input("link", "The link to remove.")]
        public static void RemoveLink<T>(this Graph<T> graph, GraphLink<T> link)
        {
            graph.Links.Remove(link);
        }

        /***************************************************/
    }
}








