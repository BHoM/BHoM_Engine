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
using BH.oM.Data;
using BH.oM.Data.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace BH.Engine.Data
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Gets the nodes of a Graph that are directly linked to the given node, considering outgoing links, incoming links or both.")]
        [Input("graph", "The graph containing the node.")]
        [Input("node", "The node to find the neighbours of.")]
        [Input("graphLinkDirection", "The direction of the links to consider.")]
        [Output("neighbours", "The nodes directly linked to the given node.")]
        public static List<GraphNode<T>> Neighbours<T>(this Graph<T> graph, GraphNode<T> node,GraphLinkDirection graphLinkDirection = GraphLinkDirection.Outgoing)
        {
            List<GraphNode<T>> neighbours = new List<GraphNode<T>>();
            switch (graphLinkDirection)
            {
                case GraphLinkDirection.Both:
                    neighbours.AddRange(graph.Links.Where(x => x.StartNode == node).Select(x => x.EndNode).ToList());
                    neighbours.AddRange(graph.Links.Where(x => x.EndNode == node).Select(x => x.StartNode).ToList());
                    break;
                case GraphLinkDirection.Incoming:
                    neighbours.AddRange(graph.Links.Where(x => x.EndNode == node).Select(x => x.StartNode).ToList());
                    break;
                case GraphLinkDirection.Outgoing:
                    neighbours.AddRange(graph.Links.Where(x => x.StartNode == node).Select(x => x.EndNode).ToList());
                    break;
            }
            return neighbours.Distinct().ToList();
        }
        /***************************************************/
    }
}








