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
using BH.oM.Spatial.ShapeProfiles;
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace BH.Engine.Spatial
{
    public static partial class Create
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Creates a I-shaped profile based on input dimensions. Method generates edge curves based on the inputs.")]
        [InputFromProperty("height")]
        [InputFromProperty("width")]
        [InputFromProperty("webThickness")]
        [InputFromProperty("flangeThickness")]
        [InputFromProperty("rootRadius")]
        [InputFromProperty("toeRadius")]
        [Output("I", "The created ISectionProfile.")]
        public static ISectionProfile ISectionProfile(double height, double width, double webThickness, double flangeThickness, double rootRadius, double toeRadius)
        {
            if (!AreFinite(height, width, webThickness, flangeThickness, rootRadius, toeRadius))
                return null;

            if (!ArePositive(height, width, webThickness, flangeThickness) || !AreNonNegative(rootRadius, toeRadius))
                return null;

            if (height < flangeThickness * 2 + rootRadius * 2 || height <= flangeThickness * 2)
            {
                InvalidRatioError(nameof(height), $"{nameof(flangeThickness)} and {nameof(rootRadius)}");
                return null;
            }

            if (width < webThickness + rootRadius * 2 + toeRadius * 2)
            {
                InvalidRatioError(nameof(width), $"{nameof(webThickness)}, {nameof(rootRadius)} and {nameof(toeRadius)}");
                return null;
            }

            if (toeRadius > flangeThickness)
            {
                InvalidRatioError(nameof(toeRadius), nameof(flangeThickness));
                return null;
            }

            List<ICurve> curves = IProfileCurves(flangeThickness, width, flangeThickness, width, webThickness, height - 2 * flangeThickness, rootRadius, toeRadius, 0);
            return new ISectionProfile(height, width, webThickness, flangeThickness, rootRadius, toeRadius, curves);
        }

        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static List<ICurve> IProfileCurves(double tft, double tfw, double bft, double bfw, double wt, double wd, double r1, double r2, double weldSize)
        {
            //Built with the mid height at the origin. Only profiles with differing flanges need to compute the centre of area.
            double yb = -(bft + wd + tft) / 2;  //Bottom
            double yt = yb + bft + wd + tft;    //Top
            double ybf = yb + bft;              //Top of bottom flange
            double ytf = yt - tft;              //Underside of top flange
            double bx = bfw / 2;
            double tx = tfw / 2;
            double wx = wt / 2;

            List<ProfileCorner> corners = new List<ProfileCorner>(16) { new ProfileCorner(-bx, yb, 0), new ProfileCorner(bx, yb, 0), new ProfileCorner(bx, ybf, r2) };

            if (weldSize > 0)
            {
                //Welds as chamfers in the corners between web and flanges
                double wl = weldSize * Math.Sqrt(2);
                corners.Add(new ProfileCorner(wx + wl, ybf, 0));
                corners.Add(new ProfileCorner(wx, ybf + wl, 0));
                corners.Add(new ProfileCorner(wx, ytf - wl, 0));
                corners.Add(new ProfileCorner(wx + wl, ytf, 0));
                corners.Add(new ProfileCorner(tx, ytf, r2));
                corners.Add(new ProfileCorner(tx, yt, 0));
                corners.Add(new ProfileCorner(-tx, yt, 0));
                corners.Add(new ProfileCorner(-tx, ytf, r2));
                corners.Add(new ProfileCorner(-wx - wl, ytf, 0));
                corners.Add(new ProfileCorner(-wx, ytf - wl, 0));
                corners.Add(new ProfileCorner(-wx, ybf + wl, 0));
                corners.Add(new ProfileCorner(-wx - wl, ybf, 0));
            }
            else
            {
                corners.Add(new ProfileCorner(wx, ybf, r1));
                corners.Add(new ProfileCorner(wx, ytf, r1));
                corners.Add(new ProfileCorner(tx, ytf, r2));
                corners.Add(new ProfileCorner(tx, yt, 0));
                corners.Add(new ProfileCorner(-tx, yt, 0));
                corners.Add(new ProfileCorner(-tx, ytf, r2));
                corners.Add(new ProfileCorner(-wx, ytf, r1));
                corners.Add(new ProfileCorner(-wx, ybf, r1));
            }

            corners.Add(new ProfileCorner(-bx, ybf, r2));

            return ProfileCurves(tft != bft || tfw != bfw, corners);
        }

        /***************************************************/

    }
}







