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

using BH.Engine.Base;
using BH.Engine.Reflection;
using BH.Engine.Serialiser;
using BH.Tests.Engine.Versioning.Helpers;
using FluentAssertions;
using MongoDB.Bson;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace BH.Tests.Engine.Versioning.Keys
{
    [Category(Categories.Unit)]
    [Description("Test plan §E-16a to E-16c - the key computed from a serialised method must equal the key computed from the method itself, " +
        "otherwise PreviousVersion keys would not match the keys of deserialised documents.")]
    public class KeySymmetryTests
    {
        /***************************************************/
        /**** Test Methods                              ****/
        /***************************************************/

        [Test]
        [Description("E-16c - guard: the sample must be large and include generic methods and constructors to be meaningful.")]
        public void Sample_IsRepresentative()
        {
            List<MethodBase> sample = SampleMethods();
            sample.Should().HaveCountGreaterThan(200);
            sample.Should().Contain(x => x.IsGenericMethodDefinition);
            sample.Should().Contain(x => x.IsConstructor);
            sample.Should().Contain(x => x.GetParameters().Any(p => p.ParameterType.IsGenericType));
        }

        /***************************************************/

        [Test]
        [NonParallelizable]
        [Description("E-16a - legacy format, as produced by the Serialiser_Engine. For every method of the sample, the key computed from its serialised document equals the key computed from the MethodBase itself; " +
            "otherwise method upgrades written from the code would never match saved documents. " +
            "The Serialiser_Engine is switched to its legacy format for the duration of the test, whatever its default; " +
            "the test is inconclusive once that switch has been removed and the legacy format can no longer be written.")]
        public void SerialisedMethodKey_MatchesMethodKey_LegacyFormat()
        {
            if (!GlobalState.HasLegacySerialisationSwitch)
                Assert.Inconclusive("The Serialiser_Engine no longer has the legacy serialisation switch, so it cannot write legacy method documents any more.");

            CheckSymmetry(true);
        }

        /***************************************************/

        [Test]
        [NonParallelizable]
        [Description("E-16b - new format, as produced by the Serialiser_Engine: parameters written as text (Type.ToText(true)) and types without assembly information. " +
            "For every method of the sample, the key computed from its serialised document equals the key computed from the MethodBase itself. " +
            "The Serialiser_Engine is switched to its new format for the duration of the test, whatever its default.")]
        public void SerialisedMethodKey_MatchesMethodKey_NewFormat()
        {
            CheckSymmetry(false);
        }

        /***************************************************/

        [Test]
        [NonParallelizable]
        [Description("E-22 - guard for the hand-built method documents used across the suite (Docs.Method). For every method of the sample, " +
            "the document built by Docs.Method and the one written by the real Serialiser_Engine in the same format have their parameters in the same format " +
            "(json in legacy, text in the new format) and give the same versioning key; in the new format, the parameter texts are identical. " +
            "Without this guard, the tests reading hand-built documents could keep passing on a format that no real file has. " +
            "Methods with a parameter that is an array of a generic type are skipped, as Docs.TypeDocFromText cannot express them. " +
            "As the built document has the requested format, this also confirms that the serialisation switch used by E-16a and E-16b takes effect.")]
        public void HandBuiltMethodDocument_MatchesSerialiser([Values] bool isLegacy)
        {
            if (isLegacy && !GlobalState.HasLegacySerialisationSwitch)
                Assert.Inconclusive("The Serialiser_Engine no longer has the legacy serialisation switch, so it cannot write legacy method documents any more.");

            List<string> differences = new List<string>();
            int compared = 0;

            using (GlobalState.UseLegacySerialisation(isLegacy))
            {
                foreach (MethodBase method in SampleMethods())
                {
                    // The text written by the new serialiser for each parameter, which is also the input Docs.Method expects
                    string[] parameterTypes = method.ParametersWithConstraints().Select(x => x.ParameterType.ToText(true)).ToArray();
                    if (parameterTypes.Any(x => x.Contains(">[")))
                        continue;

                    BsonDocument real = BH.Engine.Serialiser.Convert.ToBson(method);
                    BsonDocument built = Docs.Method(isLegacy, method.DeclaringType.FullName, method.Name, parameterTypes);
                    string name = $"{method.DeclaringType.FullName}.{method.Name}";
                    compared++;

                    BsonArray realParameters = real["Parameters"].AsBsonArray;
                    BsonArray builtParameters = built["Parameters"].AsBsonArray;
                    if (realParameters.Count != builtParameters.Count)
                    {
                        differences.Add($"{name}: {realParameters.Count} parameters written, {builtParameters.Count} built");
                        continue;
                    }

                    for (int i = 0; i < realParameters.Count; i++)
                    {
                        string written = realParameters[i].AsString;
                        string hand = builtParameters[i].AsString;
                        if (IsJson(written) != IsJson(hand))
                            differences.Add($"{name}, parameter {i}: written as {(IsJson(written) ? "json" : "text")}, built as {(IsJson(hand) ? "json" : "text")}");
                        else if (!isLegacy && written != hand)
                            differences.Add($"{name}, parameter {i}: written \"{written}\", built \"{hand}\"");
                    }

                    string realKey = BH.Engine.Versioning.Compute.VersioningKey(real);
                    string builtKey = BH.Engine.Versioning.Compute.VersioningKey(built);
                    if (realKey != builtKey)
                        differences.Add($"{name}: key of the written document \"{realKey}\", of the built one \"{builtKey}\"");
                }
            }

            compared.Should().BeGreaterThan(200, "the guard is only meaningful on a large sample");
            differences.Should().BeEmpty();
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        // Serialises every method of the sample with the real Serialiser_Engine in the requested format and compares the keys.
        // That the switch takes effect is checked by E-22, which compares the written parameter format with the requested one.
        private static void CheckSymmetry(bool isLegacy)
        {
            List<string> mismatches = new List<string>();

            using (GlobalState.UseLegacySerialisation(isLegacy))
            {
                foreach (MethodBase method in SampleMethods())
                {
                    BsonDocument doc = BH.Engine.Serialiser.Convert.ToBson(method);

                    string expected = BH.Engine.Versioning.Query.VersioningKey(method);
                    string actual = BH.Engine.Versioning.Compute.VersioningKey(doc);
                    if (actual != expected)
                        mismatches.Add($"{expected}  <>  {actual}");
                }
            }

            mismatches.Should().BeEmpty();
        }

        /***************************************************/

        private static bool IsJson(string parameter)
        {
            return parameter.TrimStart().StartsWith("{");
        }

        /***************************************************/

        // Public methods and constructors of the engine assemblies referenced by this project,
        // plus the public constructors of the geometry oM. Covers generic methods, nested generics, arrays, enums and ref-free signatures.
        private static List<MethodBase> SampleMethods()
        {
            Assembly[] engines = new Assembly[]
            {
                typeof(BH.Engine.Base.Query).Assembly,
                typeof(BH.Engine.Reflection.Query).Assembly,
                typeof(BH.Engine.Serialiser.Convert).Assembly,
                typeof(BH.Engine.Versioning.Query).Assembly,
            };

            IEnumerable<MethodBase> methods = engines
                .SelectMany(x => x.GetExportedTypes())
                .Where(x => !x.IsGenericTypeDefinition)
                .SelectMany(x => x.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                .Where(x => !x.IsSpecialName && !x.GetParameters().Any(p => p.ParameterType.IsByRef || p.ParameterType.IsPointer));

            IEnumerable<MethodBase> constructors = typeof(BH.oM.Geometry.Point).Assembly.GetExportedTypes()
                .Where(x => !x.IsAbstract && !x.IsGenericTypeDefinition)
                .SelectMany(x => x.GetConstructors(BindingFlags.Public | BindingFlags.Instance));

            return methods.Concat(constructors).ToList();
        }

        /***************************************************/
    }
}

