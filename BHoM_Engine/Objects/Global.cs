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

using BH.Engine.Base.Objects;
using BH.oM.Base;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace BH.Engine.Base
{
    internal static class Global
    {
        /***************************************************/
        /****     Internal properties - collections     ****/
        /***************************************************/

        internal static ConcurrentDictionary<string, Assembly> BHoMAssemblies { get; set; } = new ConcurrentDictionary<string, Assembly>();

        internal static ConcurrentDictionary<string, Assembly> AllAssemblies { get; set; } = new ConcurrentDictionary<string, Assembly>();

        internal static ConcurrentBag<Type> BHoMTypeList { get; set; } = new ConcurrentBag<Type>();

        internal static ConcurrentBag<Type> AdapterTypeList { get; set; } = new ConcurrentBag<Type>();

        internal static ConcurrentBag<Type> AllTypeList { get; set; } = new ConcurrentBag<Type>();

        internal static ConcurrentBag<Type> InterfaceList { get; set; } = new ConcurrentBag<Type>();

        internal static ConcurrentBag<Type> EngineTypeList { get; set; } = new ConcurrentBag<Type>();

        internal static ConcurrentDictionary<string, List<Type>> BHoMTypeDictionary { get; set; } = new ConcurrentDictionary<string, List<Type>>();

        internal static ConcurrentBag<MethodInfo> BHoMMethodList { get; set; } = new ConcurrentBag<MethodInfo>();

        internal static ConcurrentBag<MethodBase> AllMethodList { get; set; } = new ConcurrentBag<MethodBase>();

        internal static ConcurrentBag<MethodBase> ExternalMethodList { get; set; } = new ConcurrentBag<MethodBase>();

        internal static ConcurrentDictionary<string, List<string>> ExtractionIssues { get; } = new ConcurrentDictionary<string, List<string>>();

        internal static IAssemblyResolver AssemblyResolver { get; set; } = null;


        /***************************************************/
        /****  Internal properties - extension methods  ****/
        /***************************************************/

        // Caches of the extension method lookups (null value = no method found). Entries without a method are cleared when a BHoM engine assembly is loaded.

        internal static ConcurrentDictionary<ExtensionMethodKey, MethodInfo> ExtensionMethodsToCall { get; } = new ConcurrentDictionary<ExtensionMethodKey, MethodInfo>();

        internal static ConcurrentDictionary<ExtensionMethodKey, Func<object, object[], object>> CompiledExtensionMethods { get; } = new ConcurrentDictionary<ExtensionMethodKey, Func<object, object[], object>>();

        internal static ConcurrentDictionary<SingleArgumentKey, Func<object, object>> CompiledSingleArgumentExtensionMethods { get; } = new ConcurrentDictionary<SingleArgumentKey, Func<object, object>>();


        /***************************************************/
        /****        Internal properties - locks        ****/
        /***************************************************/

        internal static object AssemblyReflectionLock { get; } = new object();

        internal static object DebugLogLock { get; } = new object();

        internal static Regex OmNamespacePattern { get; }

        internal static Regex EngineNamespacePattern { get; }

        internal static Regex AdapterNamespacePattern { get; }


        /***************************************************/
        /****            Static constructor             ****/
        /***************************************************/

        static Global()
        {
            BH.Engine.Base.Compute.RecordNote($"Engine Global initialising at {DateTime.UtcNow}");

            OmNamespacePattern = new Regex(@"^BH\.(\w+\.)?oM\.");
            EngineNamespacePattern = new Regex(@"^BH\.(\w+\.)?Engine\.");
            AdapterNamespacePattern = new Regex(@"^BH\.Adapter");

            // Subscribe to the assembly load event.
            AppDomain.CurrentDomain.AssemblyLoad += ReflectAssemblyOnLoad;

            // Dedicated assembly resolution mechanism to minimise issues related with dependency incompatibility
            AppDomain.CurrentDomain.AssemblyResolve += ResolveBHoMAssembly;

            // Reflect the assemblies that have already been loaded.
            ExtractLoadedAssemblies();

            Compute.RecordNote($"Engine Global initialised at {DateTime.UtcNow}");
        }


        /***************************************************/
        /****              Private methods              ****/
        /***************************************************/

        private static void ReflectAssemblyOnLoad(object sender, AssemblyLoadEventArgs args)
        {
            Compute.ExtractAssembly(args?.LoadedAssembly);

            // Done after the extraction, so the methods of the new assembly are known when the lookups are made again
            ClearNotFoundExtensionMethods(args?.LoadedAssembly);
        }

        /***************************************************/

        private static void ClearNotFoundExtensionMethods(Assembly assembly)
        {
            try
            {
                // A method not found before might be in a newly loaded engine assembly: forget those lookups so they are made again. Methods found are kept
                if (assembly != null && !assembly.IsDynamic && assembly.IsEngineAssembly())
                {
                    ClearNotFound(ExtensionMethodsToCall);
                    ClearNotFound(CompiledExtensionMethods);
                    ClearNotFound(CompiledSingleArgumentExtensionMethods);
                }
            }
            catch (Exception)
            {
                // A failure here must never get in the way of the loading of an assembly
            }
        }

        /***************************************************/

        private static void ClearNotFound<TKey, TValue>(ConcurrentDictionary<TKey, TValue> cache) where TValue : class
        {
            // An entry is only removed if it still has no value at the time of removal, so entries filled in by other threads in the meantime are kept
            foreach (KeyValuePair<TKey, TValue> entry in cache)
            {
                if (entry.Value == null)
                    ((ICollection<KeyValuePair<TKey, TValue>>)cache).Remove(entry);
            }
        }

        /***************************************************/

        private static Assembly ResolveBHoMAssembly(object sender, ResolveEventArgs args)
        {
            if (string.IsNullOrEmpty(args.Name))
                return null;

            string asmName = new AssemblyName(args.Name).Name;
            if (asmName.EndsWith(".resources"))  //ignore resource files
                return null;

            Assembly callingAssembly = Assembly.GetCallingAssembly();
            string callingAssemblyLocation = callingAssembly?.Location;

            if(string.IsNullOrEmpty(callingAssemblyLocation)) 
                return null;

            string assemblyLocation = Path.GetDirectoryName(callingAssemblyLocation);

            // Check whether the issue was requsted by a dll in the BHoMFolder
            // If it was, try loading the assembly from BHoM folder
            if (assemblyLocation == Query.BHoMFolder())
            {
                string assemblyPath = Path.Combine(Query.BHoMFolder(), $"{asmName}.dll");
                if (File.Exists(assemblyPath))
                    return Assembly.LoadFrom(assemblyPath);

            }

            return null;
        }

        /***************************************************/

        public static void ExtractLoadedAssemblies()
        {
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();

            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                Compute.ExtractAssembly(asm);

            stopwatch.Stop();
            Compute.RecordNote($"Time to extract all assemblies from current domain: {stopwatch.Elapsed.TotalMilliseconds / 1000} s.");
        }

        /***************************************************/
    }
}






