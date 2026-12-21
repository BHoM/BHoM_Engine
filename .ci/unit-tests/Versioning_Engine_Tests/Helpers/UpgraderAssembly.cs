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

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;

namespace BH.Tests.Engine.Versioning.Helpers
{
    [Description("Compiles C# source into a uniquely named assembly in a folder, to test Compute.LoadVersioningAssemblies with custom upgrader classes (test plan §3.D).")]
    public static class UpgraderAssembly
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Compiles the source (the using directives for System, System.Collections.Generic and BH.oM.Versioning are added) into <folder>/<unique name>.dll and returns the dll path. " +
            "Each call gets a unique assembly name, since BHoM only loads one assembly per name.")]
        public static string Compile(string folder, string source)
        {
            string name = "VersioningTestUpgraders_" + Guid.NewGuid().ToString("N");
            string code = "using System;\nusing System.Collections.Generic;\nusing BH.oM.Versioning;\n\n" + source;

            CSharpCompilation compilation = CSharpCompilation.Create(
                name,
                new[] { CSharpSyntaxTree.ParseText(code) },
                References(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

            string path = Path.Combine(folder, name + ".dll");
            using (FileStream stream = File.Create(path))
            {
                Microsoft.CodeAnalysis.Emit.EmitResult result = compilation.Emit(stream);
                if (!result.Success)
                    throw new InvalidOperationException("Failed to compile the test upgrader:\n" + string.Join("\n", result.Diagnostics.Where(x => x.Severity == DiagnosticSeverity.Error)));
            }

            return path;
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static List<MetadataReference> References()
        {
            if (m_References != null)
                return m_References;

            // .NET (Visual Studio, Test configuration): the runtime lists its assemblies.
            List<string> paths = ((AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string) ?? "")
                .Split(Path.PathSeparator)
                .Where(x => !string.IsNullOrEmpty(x))
                .ToList();

            // .NET Framework (BHoMBot): no such list, so use the loaded assemblies and the netstandard facade the BHoM assemblies need.
            if (paths.Count == 0)
            {
                paths = AppDomain.CurrentDomain.GetAssemblies()
                    .Where(x => !x.IsDynamic && !string.IsNullOrEmpty(x.Location))
                    .GroupBy(x => x.GetName().Name)
                    .Select(x => x.First().Location)
                    .ToList();

                string netStandard = Path.Combine(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory(), "netstandard.dll");
                if (File.Exists(netStandard))
                    paths.Add(netStandard);
            }

            paths.Add(typeof(BH.oM.Versioning.UpgraderAttribute).Assembly.Location);
            paths.Add(typeof(BH.oM.Base.IObject).Assembly.Location);

            m_References = paths.Distinct(StringComparer.OrdinalIgnoreCase).Select(x => (MetadataReference)MetadataReference.CreateFromFile(x)).ToList();
            return m_References;
        }


        /***************************************************/
        /**** Private Fields                            ****/
        /***************************************************/

        private static List<MetadataReference> m_References = null;

        /***************************************************/
    }
}

