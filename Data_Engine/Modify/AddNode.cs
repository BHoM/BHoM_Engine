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

        [Description("Adds an existing node to a Graph.")]
        [Input("graph", "The graph to add the node to.")]
        [Input("node", "The node to add.")]
        public static void AddNode<T>(this Graph<T> graph, GraphNode<T> node)
        {
            graph.Nodes.Add(node);
        }

        /***************************************************/

        [Description("Creates a new node from a value and adds it to a Graph. Returns the new node.")]
        [Input("graph", "The graph to add the node to.")]
        [Input("value", "The value of the node to add.")]
        [Output("node", "The node that was added to the graph.")]
        public static GraphNode<T> AddNode<T>(this Graph<T> graph, T value)
        {
            GraphNode<T> newNode = Create.GraphNode<T>(value);
            graph.Nodes.Add(newNode);
            return newNode;
        }

        /***************************************************/
    }
}








