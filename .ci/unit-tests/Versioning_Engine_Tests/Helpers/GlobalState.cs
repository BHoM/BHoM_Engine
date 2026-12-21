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

using BH.Engine.Versioning.Objects;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;

namespace BH.Tests.Engine.Versioning.Helpers
{
    [Description("Reflection access to the internal static caches of the versioning engine (test plan §2.3 helpers 6 and 7). " +
        "Tests using these must be [NonParallelizable].")]
    public static class GlobalState
    {
        /***************************************************/
        /**** Caches                                    ****/
        /***************************************************/

        public static Dictionary<string, List<string>> UpgradersToCallCache
        {
            get { return (Dictionary<string, List<string>>)GetStaticField(typeof(BH.Engine.Versioning.Query), "m_UpgradersToCall"); }
        }

        /***************************************************/

        public static Dictionary<string, Converter> Converters
        {
            get { return (Dictionary<string, Converter>)GetStaticProperty(typeof(Global), "Converters"); }
        }

        /***************************************************/

        public static Dictionary<string, Dictionary<string, CustomVersioningMethod>> CustomUpgrades
        {
            get { return (Dictionary<string, Dictionary<string, CustomVersioningMethod>>)GetStaticProperty(typeof(Global), "CustomUpgrades"); }
        }


        /***************************************************/
        /**** Reset                                     ****/
        /***************************************************/

        [Description("Empties the engine's cache of UpgradersToCall results, so that the next call computes them again (and records its errors again).")]
        public static void ResetUpgradersToCall()
        {
            UpgradersToCallCache.Clear();
        }

        /***************************************************/

        [Description("Empties the engine's cache of converters, so that the next Query.Converter call loads them again from the upgrade files.")]
        public static void ResetConverters()
        {
            Converters.Clear();
        }

        /***************************************************/

        [Description("Sets the lazily-built dataset path caches back to null so the next query re-reads the upgrade files.")]
        public static void ResetDatasetCaches()
        {
            Type query = typeof(BH.Engine.Versioning.Query);
            SetStaticField(query, "m_DatasetToNewPaths", null);
            SetStaticField(query, "m_DatasetToOldPaths", null);
            SetStaticField(query, "m_DatasetToMessageForDeleted", null);
        }

        /***************************************************/

        [Description("Replaces the dataset upgrade caches read by Query.DatasetToNewPaths / DatasetToOldPaths / DatasetToMessageForDeleted (and so by Library.ValidatePath). " +
            "Disposing the result restores the previous caches.")]
        public static IDisposable InjectDatasetUpgrades(Dictionary<string, string> toNew, Dictionary<string, List<string>> toOld = null, Dictionary<string, string> deleted = null)
        {
            Type query = typeof(BH.Engine.Versioning.Query);
            object oldNew = GetStaticField(query, "m_DatasetToNewPaths");
            object oldOld = GetStaticField(query, "m_DatasetToOldPaths");
            object oldDeleted = GetStaticField(query, "m_DatasetToMessageForDeleted");

            SetStaticField(query, "m_DatasetToNewPaths", toNew ?? new Dictionary<string, string>());
            SetStaticField(query, "m_DatasetToOldPaths", toOld ?? new Dictionary<string, List<string>>());
            SetStaticField(query, "m_DatasetToMessageForDeleted", deleted ?? new Dictionary<string, string>());

            return new Restorer(() =>
            {
                SetStaticField(query, "m_DatasetToNewPaths", oldNew);
                SetStaticField(query, "m_DatasetToOldPaths", oldOld);
                SetStaticField(query, "m_DatasetToMessageForDeleted", oldDeleted);
            });
        }

        /***************************************************/

        [Description("Value of a private static field of the dataset caches, without triggering their initialisation.")]
        public static object DatasetCache(string fieldName)
        {
            return GetStaticField(typeof(BH.Engine.Versioning.Query), fieldName);
        }


        /***************************************************/
        /**** Injection                                 ****/
        /***************************************************/

        [Description("Replaces the cached converter of a version so Query.Converter(version) returns it, without touching the file system. " +
            "Disposing the result restores the previous state.")]
        public static IDisposable InjectConverter(string version, Converter converter)
        {
            Dictionary<string, Converter> converters = Converters;
            bool existed = converters.TryGetValue(version, out Converter previous);
            converters[version] = converter;

            return new Restorer(() =>
            {
                if (existed)
                    converters[version] = previous;
                else
                    converters.Remove(version);
            });
        }

        /***************************************************/

        [Description("Makes Convert.ToNewVersion run only on hand-made converters: every version called when upgrading from the source version " +
            "gets the converter provided for it, or an empty one. Disposing the result restores the previous state.")]
        public static IDisposable InjectConverters(string sourceVersion, Dictionary<string, Converter> converters)
        {
            List<IDisposable> injections = new List<IDisposable>();
            foreach (string version in BH.Engine.Versioning.Query.UpgradersToCall(sourceVersion))
            {
                Converter converter = converters != null && converters.TryGetValue(version, out Converter provided) ? provided : new Converter();
                injections.Add(InjectConverter(version, converter));
            }

            return new Restorer(() =>
            {
                for (int i = injections.Count - 1; i >= 0; i--)
                    injections[i].Dispose();
            });
        }


        /***************************************************/
        /**** Serialisation format                      ****/
        /***************************************************/

        [Description("True while the Serialiser_Engine still has its temporary switch between the legacy and the new json formats " +
            "(Compute.m_UseLegacySerialisation, removed together with the TODO-NewSerialisation blocks).")]
        public static bool HasLegacySerialisationSwitch
        {
            get { return LegacySerialisationField != null; }
        }

        /***************************************************/

        [Description("Makes the Serialiser_Engine write the legacy (true) or the new (false) json format until the result is disposed, " +
            "then restores the previous value. Tests using it must be NonParallelizable since the switch is global. " +
            "Once the switch is removed from the Serialiser_Engine, asking for the new format is a no-op and asking for the legacy one throws.")]
        public static IDisposable UseLegacySerialisation(bool isLegacy)
        {
            FieldInfo field = LegacySerialisationField;
            if (field == null)
            {
                if (isLegacy)
                    throw new InvalidOperationException("The Serialiser_Engine can no longer write the legacy json format: m_UseLegacySerialisation has been removed.");
                return new Restorer(null);
            }

            object previous = field.GetValue(null);
            field.SetValue(null, isLegacy);
            return new Restorer(() => field.SetValue(null, previous));
        }

        /***************************************************/

        private static FieldInfo LegacySerialisationField
        {
            get { return typeof(BH.Engine.Serialiser.Compute).GetField("m_UseLegacySerialisation", BindingFlags.Static | BindingFlags.NonPublic); }
        }


        /***************************************************/
        /**** Private engine methods                    ****/
        /***************************************************/

        [Description("Calls the private Query.LoadUpgrades(converter, file) used by Query.Converter for each matching upgrade file. " +
            "Lets tests load synthetic upgrade files without writing to the BHoM upgrades folder. Exceptions are unwrapped.")]
        public static void LoadUpgradesFile(Converter converter, string file)
        {
            MethodInfo method = typeof(BH.Engine.Versioning.Query).GetMethod("LoadUpgrades", BindingFlags.Static | BindingFlags.NonPublic);
            if (method == null)
                throw new MissingMethodException(typeof(BH.Engine.Versioning.Query).FullName, "LoadUpgrades");

            try
            {
                method.Invoke(null, new object[] { converter, file });
            }
            catch (TargetInvocationException e) when (e.InnerException != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            }
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static object GetStaticField(Type type, string name)
        {
            FieldInfo field = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null)
                throw new MissingFieldException(type.FullName, name);
            return field.GetValue(null);
        }

        /***************************************************/

        private static void SetStaticField(Type type, string name, object value)
        {
            FieldInfo field = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null)
                throw new MissingFieldException(type.FullName, name);
            field.SetValue(null, value);
        }

        /***************************************************/

        private static object GetStaticProperty(Type type, string name)
        {
            PropertyInfo property = type.GetProperty(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (property == null)
                throw new MissingMemberException(type.FullName, name);
            return property.GetValue(null);
        }


        /***************************************************/
        /**** Private Classes                           ****/
        /***************************************************/

        [Description("The scope returned by the methods that change the engine's state (injections, serialisation switch): disposing it restores the previous state.")]
        private class Restorer : IDisposable
        {
            [Description("Keeps the action that restores the previous state (null when there is nothing to restore).")]
            public Restorer(Action restore)
            {
                m_Restore = restore;
            }

            [Description("Runs the restore action once. Further calls do nothing.")]
            public void Dispose()
            {
                m_Restore?.Invoke();
                m_Restore = null;
            }

            private Action m_Restore;
        }

        /***************************************************/
    }
}

