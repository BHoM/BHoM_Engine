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
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BH.oM.Base.Attributes;
using BH.oM.Structure.Results;

namespace BH.Engine.Results
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Finds the bar forces with the largest absolute value for each of the force and moment components. Returns one BarForce per component, in the order FX, FY, FZ, MX, MY, MZ.")]
        [Input("forces", "The bar forces to search.")]
        [Output("forces", "The bar forces with the largest absolute value for each component.")]
        public static List<BarForce> AbsoluteMaxForces(this IEnumerable<BarForce> forces)
        {

            List<BarForce> maxForces = new List<BarForce>();
            maxForces.Add(forces.MaxBy(x => Math.Abs(x.FX)));
            maxForces.Add(forces.MaxBy(x => Math.Abs(x.FY)));
            maxForces.Add(forces.MaxBy(x => Math.Abs(x.FZ)));
            maxForces.Add(forces.MaxBy(x => Math.Abs(x.MX)));
            maxForces.Add(forces.MaxBy(x => Math.Abs(x.MY)));
            maxForces.Add(forces.MaxBy(x => Math.Abs(x.MZ)));

            return maxForces;
        }

        /***************************************************/

        [Description("Calculates the absolute maximum envelope of the bar forces for each result case.")]
        [Input("forces", "The bar forces to create the envelopes from.")]
        [Output("envelopes", "One BarForce per result case, containing the absolute maximum of each component.")]
        public static List<BarForce> AbsoluteMaxEnvelopeByCase(this IEnumerable<BarForce> forces)
        {
            return forces.GroupByCase().Select(x => x.AbsoluteMaxEnvelope(false, true)).ToList();
        }

        /***************************************************/

        [Description("Calculates the absolute maximum envelope of the bar forces for each object.")]
        [Input("forces", "The bar forces to create the envelopes from.")]
        [Output("envelopes", "One BarForce per object, containing the absolute maximum of each component.")]
        public static List<BarForce> AbsoluteMaxEnvelopeByObject(this IEnumerable<BarForce> forces)
        {
            return forces.GroupByObjectId().Select(x => x.AbsoluteMaxEnvelope(true, false)).ToList();
        }

        /***************************************************/

        [Description("Creates a BarForce where each component is the value with the largest magnitude among the provided forces. The sign of each value is kept, and the components may come from different forces.")]
        [Input("forces", "The bar forces to create the envelope from.")]
        [Input("idFromFirst", "If true, the object id of the first force is assigned to the envelope. If false, the id is left empty.")]
        [Input("caseFromFirst", "If true, the result case of the first force is assigned to the envelope. If false, the case is left empty.")]
        [Output("envelope", "The BarForce containing the absolute maximum of each component.")]
        public static BarForce AbsoluteMaxEnvelope(this IEnumerable<BarForce> forces, bool idFromFirst = false, bool caseFromFirst = false)
        {
            return new BarForce(
               idFromFirst ? forces.First().ObjectId : "",
               caseFromFirst ? forces.First().ResultCase : "",
               0,
               0,
               0,
               0,
               forces.AbsoluteMax(x => x.FX),
               forces.AbsoluteMax(x => x.FY),
               forces.AbsoluteMax(x => x.FZ),
               forces.AbsoluteMax(x => x.MX),
               forces.AbsoluteMax(x => x.MY),
               forces.AbsoluteMax(x => x.MZ)
               );
        }

        /***************************************************/

        [Description("Gets the value with the largest magnitude from a collection, using a function to extract a number from each item. The sign of the value is kept.")]
        [Input("source", "The collection of items to search.")]
        [Input("selector", "Function extracting the number to compare from each item.")]
        [Output("absoluteMax", "The value with the largest magnitude, with its sign kept.")]
        public static double AbsoluteMax<T>(this IEnumerable<T> source, Func<T, double> selector)
        {
            if (source == null) throw new ArgumentNullException("source");
            bool first = true;
            double absMax = 0;
            double signedAbsMax = 0;
            foreach (var item in source)
            {
                if (first)
                {
                    signedAbsMax = selector(item);
                    absMax = Math.Abs(signedAbsMax);

                    first = false;
                }
                else
                {
                    double currentVal = selector(item);
                    double currentAbs = Math.Abs(currentVal);
                    if (currentAbs > absMax)
                    {
                        absMax = currentAbs;
                        signedAbsMax = currentVal;
                    }
                }
            }
            if (first) throw new InvalidOperationException("Sequence is empty.");
            return signedAbsMax;
        }

        /***************************************************/
    }
}








