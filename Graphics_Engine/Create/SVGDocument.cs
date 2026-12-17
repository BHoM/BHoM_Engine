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
using BH.oM.Geometry;
using BH.oM.Graphics;
using System.Collections.Generic;
using System.ComponentModel;

namespace BH.Engine.Graphics
{
    public static partial class Create
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Creates an SVGDocument from a list of SVGObjects, with the canvas set to the bounds of the objects.")]
        [InputFromProperty("svgObjects", "SVGObjects")]
        [Output("svgDocument", "The created SVGDocument.")]
        public static SVGDocument SVGDocument(this List<SVGObject> svgObjects)
        {
            return new SVGDocument { SVGObjects = svgObjects, Canvas = Query.Bounds(svgObjects) };
        }

        /***************************************************/

        [Description("Creates an SVGDocument from a list of SVGObjects and a bounding box defining the canvas.")]
        [InputFromProperty("svgObjects", "SVGObjects")]
        [InputFromProperty("canvas")]
        [Output("svgDocument", "The created SVGDocument.")]
        public static SVGDocument SVGDocument(List<SVGObject> svgObjects, BoundingBox canvas)
        {
            return new SVGDocument { SVGObjects = svgObjects, Canvas = canvas };
        }

        /***************************************************/
    }
}








