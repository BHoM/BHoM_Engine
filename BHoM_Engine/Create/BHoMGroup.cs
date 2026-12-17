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
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using System;
using System.ComponentModel;
using System.Reflection;

namespace BH.Engine.Base
{
    public static partial class Create
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Creates a BHoMGroup from a collection of elements. If downCast is true and all elements are of the same type, the group will be of that type rather than the type of the collection.")]
        [Input("elements", "The elements to add to the group.")]
        [Input("downCast", "If true, the type of the elements is used as the type of the group when all elements are of the same type.")]
        [Input("name", "The name of the group.")]
        [Output("group", "The created BHoMGroup.")]
        public static IBHoMGroup BHoMGroup<T>(IEnumerable<T> elements, bool downCast = true, string name = "") where T : IBHoMObject
        {
            if (downCast)
            {
                List<T> elementList = elements.ToList();

                if (elementList.Count > 0)
                {
                    Type type = elementList[0].GetType();

                    if (type != typeof(T)) //if type is same as T no downcasting using reflection needed
                    {
                        bool sameType = true;

                        for (int i = 1; i < elementList.Count; i++)
                        {
                            if (elementList[i].GetType() != type)
                            {
                                sameType = false;
                                break;
                            }
                        }

                        if (sameType)
                            return BHoMGroup(elements, type, name);
                    }
                }
            }

            return new BHoMGroup<T>
            {
                Elements = elements.ToList(),
                Name = name
            };
        
        }

        /***************************************************/

        [Description("Creates a BHoMGroup of a specific element type from a collection of elements.")]
        [Input("elements", "The elements to add to the group. All elements need to be of the given type.")]
        [Input("type", "The type of elements the group contains.")]
        [Input("name", "The name of the group.")]
        [Output("group", "The created BHoMGroup.")]
        public static IBHoMGroup BHoMGroup<T>(IEnumerable<T> elements, Type type, string name = "") where T: IBHoMObject
        {

            var groupType = typeof(BHoMGroup<>).MakeGenericType(new Type[] { type });
            IBHoMGroup group = Activator.CreateInstance(groupType) as IBHoMGroup;

            PropertyInfo info = groupType.GetProperty("Elements");
            IList list = info.GetValue(group) as IList;

            foreach (IBHoMObject obj in elements)
            {
                list.Add(obj);
            }

            group.Name = name;

            return group;
        }

        /***************************************************/
    }
}








