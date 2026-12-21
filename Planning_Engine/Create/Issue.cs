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
using System.Reflection;
using BH.oM.Base.Attributes;
using BH.oM.Planning;

namespace BH.Engine.Planning
{
    public static partial class Create
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Creates an Issue from its repository, number, title and labels. The url is generated from the repository name and issue number.")]
        [InputFromProperty("repoName")]
        [InputFromProperty("number")]
        [InputFromProperty("title")]
        [InputFromProperty("labels")]
        [Output("issue", "The created Issue.")]
        public static Issue Issue(string repoName, int number, string title = "", List<string> labels = null)
        {
            return new Issue
            {
                RepoName = repoName,
                Number = number,
                Title = title,
                Labels = (labels == null) ? new List<string>() : labels,
                Url = @"https://github.com/BuroHappoldEngineering/" + repoName + "/issues/" + number
            };
        }

        /***************************************************/

        [Description("Creates an Issue from its repository, number, title, labels, milestone, creator and assignees. The url is generated from the repository name and issue number.")]
        [InputFromProperty("repoName")]
        [InputFromProperty("number")]
        [InputFromProperty("title")]
        [InputFromProperty("labels")]
        [InputFromProperty("milestone", "MilestoneName")]
        [InputFromProperty("creator")]
        [InputFromProperty("assignees")]
        [Output("issue", "The created Issue.")]
        public static Issue Issue(string repoName, int number, string title = "", List<string> labels = null, string milestone = "", string creator = "", List<string> assignees = null)
        {
            return new Issue
            {
                RepoName = repoName,
                Number = number,
                Title = title,
                Labels = (labels == null) ? new List<string>() : labels,
                MilestoneName = milestone,
                Creator = creator,
                Assignees = (assignees == null) ? new List<string>() : assignees,
                Url = @"https://github.com/BuroHappoldEngineering/" + repoName + "/issues/" + number
            };
        }

        /***************************************************/
    }
}








