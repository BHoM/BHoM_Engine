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
using BH.oM.Base;
using BH.oM.Base.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.IO;

namespace BH.Engine.Versioning
{
    public static partial class Modify
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Adds the current BHoM version to a BSON document.")]
        [Input("document", "The BSON document to add the version to.")]
        public static void AddVersion(this BsonDocument document)
        {
            if (document != null)
                document["_bhomVersion"] = Base.Query.BHoMVersion();
        }

        /***************************************************/

        [Description("Writes the current BHoM version to the document being created by a BSON writer.")]
        [Input("writer", "The BSON writer to write the version with.")]
        public static void AddVersion(this IBsonWriter writer)
        {
            if (writer != null)
            {
                writer.WriteName("_bhomVersion");
                writer.WriteString(Base.Query.BHoMVersion());
            }
        }

        /***************************************************/
    }
}






