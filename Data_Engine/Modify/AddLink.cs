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

        [Description("Adds a link between two nodes to a Graph, optionally in both directions.")]
        [Input("graph", "The graph to add the link to.")]
        [Input("from", "The node the link starts from.")]
        [Input("to", "The node the link ends at.")]
        [Input("weight", "The weight of the link, i.e. the cost of travelling along it.")]
        [Input("bothDirection", "If true, a link in the opposite direction is added as well.")]
        public static void AddLink<T>(this Graph<T> graph, GraphNode<T> from, GraphNode<T> to, double weight = 1, bool bothDirection = false)
        {
            graph.Links.Add(new GraphLink<T> { StartNode = from, EndNode = to, Weight = weight });
            if (bothDirection)
                graph.Links.Add(new GraphLink<T> { StartNode = to, EndNode = from, Weight = weight });
        }

        /***************************************************/

        [Description("Adds an existing link to a Graph.")]
        [Input("graph", "The graph to add the link to.")]
        [Input("link", "The link to add.")]
        public static void AddLink<T>(this Graph<T> graph, GraphLink<T> link)
        {
            graph.Links.Add(link);
        }

        /***************************************************/
    }
}








