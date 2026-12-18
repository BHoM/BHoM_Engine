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
using System.ComponentModel;
using System.IO;

namespace BH.Tests.Engine.Versioning.Helpers
{
    [Description("A new empty folder under the system temp folder, deleted when disposed (test plan §2.3 helper 7).")]
    public class TempFolder : IDisposable
    {
        /***************************************************/
        /**** Constructor                               ****/
        /***************************************************/

        [Description("Creates a new, empty folder with a unique name under %TEMP%\\BHoM_VersioningTests.")]
        public TempFolder()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "BHoM_VersioningTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }


        /***************************************************/
        /**** Properties                                ****/
        /***************************************************/

        [Description("Full path of the folder.")]
        public string Path { get; }


        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Writes a text file relative to the folder, creating sub-folders as needed, and returns its full path.")]
        public string WriteFile(string relativePath, string content)
        {
            string file = System.IO.Path.Combine(Path, relativePath);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file));
            File.WriteAllText(file, content);
            return file;
        }

        /***************************************************/

        [Description("Deletes the folder and its content. A failure is ignored: assemblies loaded from the folder stay locked until the process ends.")]
        public void Dispose()
        {
            // Loaded assemblies stay locked until the process ends, so deleting may fail: it is only a temp folder.
            try
            {
                Directory.Delete(Path, true);
            }
            catch
            {
            }
        }

        /***************************************************/
    }
}

