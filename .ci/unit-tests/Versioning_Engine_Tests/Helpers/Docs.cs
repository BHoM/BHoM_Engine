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

using FluentAssertions;
using MongoDB.Bson;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace BH.Tests.Engine.Versioning.Helpers
{
    [Description("Builders for the BsonDocuments handled by the versioning engine (test plan §2.3 helpers 1-3).")]
    public static class Docs
    {
        /***************************************************/
        /**** Generic documents                         ****/
        /***************************************************/

        [Description("Parses a json string into a BsonDocument.")]
        public static BsonDocument Doc(string json)
        {
            return BsonDocument.Parse(json);
        }


        /***************************************************/
        /**** System.Type documents                     ****/
        /***************************************************/

        [Description("Creates a serialised System.Type document: { _t: \"System.Type\", Name, GenericArguments? }.")]
        public static BsonDocument TypeDoc(string name, params BsonDocument[] genericArguments)
        {
            BsonDocument doc = new BsonDocument
            {
                { "_t", "System.Type" },
                { "Name", name }
            };

            if (genericArguments != null && genericArguments.Length > 0)
                doc["GenericArguments"] = new BsonArray(genericArguments);

            return doc;
        }


        /***************************************************/
        /**** System.Reflection.MethodBase documents    ****/
        /***************************************************/

        [Description("Creates a serialised MethodBase document. Types are written as text, e.g. \"System.Collections.Generic.List<BH.oM.Geometry.Point>\"; " +
            "a non-generic name may include its assembly (\"BH.oM.Geometry.Line, Geometry_oM\"), as in legacy files. " +
            "The declaring type is always a json System.Type document, as written by the Serialiser_Engine in both formats. " +
            "isLegacy: parameter types are json System.Type documents (generics become GenericArguments), as written before the new serialisation; " +
            "otherwise they are kept as text (Type.ToText(true)), as written by the new serialisation.")]
        public static BsonDocument Method(bool isLegacy, string declaringType, string methodName, params string[] parameterTypes)
        {
            IEnumerable<string> parameters = isLegacy ? parameterTypes.Select(x => TypeDocFromText(x).ToJson()) : parameterTypes;

            return new BsonDocument
            {
                { "_t", "System.Reflection.MethodBase" },
                { "TypeName", TypeDoc(declaringType).ToJson() },
                { "MethodName", methodName },
                { "Parameters", new BsonArray(parameters) }
            };
        }

        /***************************************************/

        [Description("Converts a type written as text with '<' and '>' generics (no arrays) into a json System.Type document. " +
            "E.g. \"A.Dict<A.B, A.List<A.C>>\" becomes { Name: \"A.Dict`2\", GenericArguments: [{ Name: \"A.B\" }, { Name: \"A.List`1\", GenericArguments: [{ Name: \"A.C\" }] }] }.")]
        public static BsonDocument TypeDocFromText(string text)
        {
            text = text.Trim();
            int start = text.IndexOf('<');
            if (start < 0)
                return TypeDoc(text);

            string name = text.Substring(0, start);
            string inner = text.Substring(start + 1, text.LastIndexOf('>') - start - 1);

            // Split the generic arguments on the top-level commas only
            List<string> arguments = new List<string>();
            int depth = 0;
            int last = 0;
            for (int i = 0; i < inner.Length; i++)
            {
                if (inner[i] == '<')
                    depth++;
                else if (inner[i] == '>')
                    depth--;
                else if (inner[i] == ',' && depth == 0)
                {
                    arguments.Add(inner.Substring(last, i - last));
                    last = i + 1;
                }
            }
            arguments.Add(inner.Substring(last));

            return TypeDoc($"{name}`{arguments.Count}", arguments.Select(x => TypeDocFromText(x)).ToArray());
        }

        /***************************************************/

        [Description("Asserts that Modify.Upgrade did not upgrade the input: the result is null, or equal to the input. " +
            "Both are accepted because an object with nothing to upgrade currently comes back as an equal copy instead of null (#29, pinned by F-11 only), " +
            "so tests about something else keep passing once #29 is fixed.")]
        public static void ShouldBeNotUpgraded(this BsonDocument result, BsonDocument input)
        {
            if (result != null)
                result.Equals(input).Should().BeTrue("the document should not be upgraded (null, or an equal copy until #29 is fixed)");
        }

        /***************************************************/
    }
}

