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

using BH.oM.Base;
using BH.oM.Base.Attributes;
using BH.oM.Geometry;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace BH.Engine.Base
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Gets the geometry representing the object, by finding and running the Geometry method matching its type, in any of the loaded BHoM engines.\n" +
                     "This is the method generally used by the UIs to visualise BHoM objects.\n" +
                     "CustomObjects return the geometry found in their CustomData. Returns null if no Geometry method is found for the type of the object.")]
        [Input("obj", "The BHoMObject to get the geometry from.")]
        [Output("geometry", "The geometry representing the object, or null if none could be found.")]
        public static IGeometry IGeometry(this IBHoMObject obj)
        {
            if (obj == null)
                return null;

            return Geometry(obj as dynamic);
        }

        /***************************************************/

        [Description("Gets the geometry held in the CustomData of a CustomObject: any value that is a geometry, a BHoMObject with geometry, or a collection of those.\n" +
                     "Returns that geometry if exactly one is found, otherwise a CompositeGeometry of all of them (empty if none are found).")]
        [Input("obj", "The CustomObject to get the geometry from.")]
        [Output("geometry", "The single geometry found in the CustomData, or a CompositeGeometry of all the geometries found.")]
        public static IGeometry Geometry(this CustomObject obj)
        {
            if(obj == null)
            {
                BH.Engine.Base.Compute.RecordError("Cannot query the geometry of a null custom object.");
                return null;
            }

            List<IGeometry> geometries = new List<IGeometry>();

            foreach (object item in obj.CustomData.Values)
            {
                IGeometry geometry = item.Geometry();
                if (geometry != null)
                    geometries.Add(geometry);
            }

            if (geometries.Count == 1)
                return geometries[0];

            return new CompositeGeometry { Elements = geometries };
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        [Description("Gets the geometry of any object found in the CustomData of a CustomObject: geometry is returned as is, BHoMObjects through IGeometry, and collections as a CompositeGeometry of the geometry of their items.\n" +
                     "Returns null for any other object, and for collections without any geometry.")]
        [Input("obj", "The object to get the geometry from.")]
        [Output("geometry", "The geometry of the object, or null if it has none.")]
        private static IGeometry Geometry(this object obj)
        {
            if (obj is IGeometry)
                return obj as IGeometry;
            else if (obj is IBHoMObject)
                return ((IBHoMObject)obj).IGeometry();
            else if (obj is IEnumerable)
            {
                List<IGeometry> geometries = new List<IGeometry>();
                foreach (object item in (IEnumerable)obj)
                {
                    IGeometry geometry = item.Geometry();
                    if (geometry != null)
                        geometries.Add(geometry);
                }
                if (geometries.Count() > 0)
                    return new CompositeGeometry { Elements = geometries };
                else
                    return null;
            }
            else
                return null;   
        }

        /***************************************************/

        [Description("Fallback for IGeometry, for BHoMObjects without a more specific Geometry method in this class: finds and runs the Geometry extension method matching the type of the object, in any of the loaded BHoM engines.\n" +
                     "Returns null if no such method is found, or if its result is not a geometry.")]
        [Input("obj", "The BHoMObject to get the geometry from.")]
        [Output("geometry", "The result of the Geometry method found for the object, or null.")]
        private static IGeometry Geometry(this IBHoMObject obj)
        {
            if (Compute.TryRunExtensionMethod(obj, "Geometry", out object result))
                return result as IGeometry;
            else
                return null;
        }

        /***************************************************/
    }
}








