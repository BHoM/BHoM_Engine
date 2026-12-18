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

using BH.Engine.Versioning;
using BH.oM.Base.Attributes;
using BH.oM.Dimensional;
using BH.oM.Structure.Elements;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using System.Threading.Tasks;

namespace BH.Engine.TestHelper
{
    public static partial class Compute
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Test method only taking the main object, used to test the single argument path of RunExtensionMethod for a concrete type.")]
        [Input("a", "The Bar to run the method for.")]
        [Output("key", "The versioning key of this method, to identify which method was run.")]
        public static string RunExtensionMethodHelper(this Bar a)
        {
            return MethodBase.GetCurrentMethod().VersioningKey();
        }

        /***************************************************/

        [Description("Test method only taking the main object, used to test the single argument path of RunExtensionMethod for an interface.")]
        [Input("a", "The IElement2D to run the method for.")]
        [Output("key", "The versioning key of this method, to identify which method was run.")]
        public static string RunExtensionMethodHelper(this IElement2D a)
        {
            return MethodBase.GetCurrentMethod().VersioningKey();
        }

        /***************************************************/

        [Description("Test method with default values, used to test that the defaults are filled in by RunExtensionMethod, for both the single and the multiple argument paths.")]
        [Input("a", "The Bar to run the method for.")]
        [Input("b", "An integer with a default value.")]
        [Input("c", "A string with a default value.")]
        [Input("d", "An object with a null default value.")]
        [Output("values", "The values of b, c and d, separated by '|', with 'null' for a null d.")]
        public static string RunExtensionMethodHelperWithDefaults(this Bar a, int b = 1, string c = "default", object d = null)
        {
            return $"{b}|{c}|{(d == null ? "null" : d.ToString())}";
        }

        /***************************************************/

        [Description("Test method returning void, used to test that RunExtensionMethod gives true as result for such methods.")]
        [Input("a", "The Bar to run the method for.")]
        public static void RunExtensionMethodHelperVoid(this Bar a)
        {
        }

        /***************************************************/

        [Description("Test method returning void and taking an additional argument, used to test that RunExtensionMethod gives true as result for such methods.")]
        [Input("a", "The Bar to run the method for.")]
        [Input("b", "An integer, not used.")]
        public static void RunExtensionMethodHelperVoid(this Bar a, int b)
        {
        }

        /***************************************************/

        [Description("Generic test method, used to test that RunExtensionMethod runs generic methods with the generic type set from the arguments.")]
        [Input("a", "The Bar to run the method for.")]
        [Input("b", "A list of objects of the generic type.")]
        [Input("c", "An integer with a default value.")]
        [Output("values", "The name of the generic type and the value of c, separated by '|'.")]
        public static string RunExtensionMethodHelperGeneric<T>(this Bar a, List<T> b, int c = 2)
        {
            return $"{typeof(T).Name}|{c}";
        }

        /***************************************************/

        [Description("Test method returning a value type, used to test that RunExtensionMethod returns the boxed result.")]
        [Input("a", "The Bar to run the method for.")]
        [Input("b", "The integer to double.")]
        [Output("result", "Twice the value of b.")]
        public static int RunExtensionMethodHelperValueType(this Bar a, int b)
        {
            return b * 2;
        }

        /***************************************************/

        [Description("Test method with default values of value types, used to test that RunExtensionMethod fills in the defaults of structs, enums and nullables, which reflection does not always report as such.")]
        [Input("a", "The Bar to run the method for.")]
        [Input("b", "An integer with a default value.")]
        [Input("t", "A struct with the default of its type as default value, reported as null by reflection.")]
        [Input("k", "An enum with a default value.")]
        [Input("n", "A nullable integer with a default value.")]
        [Output("values", "The values of b, t, k and n, separated by '|'.")]
        public static string RunExtensionMethodHelperStructDefaults(this Bar a, int b = 2, TimeSpan t = default, DateTimeKind k = DateTimeKind.Utc, int? n = 7)
        {
            return $"{b}|{t}|{k}|{n}";
        }

        /***************************************************/

        [Description("Test method returning a Task, used to test the async versions of RunExtensionMethod, which await the result of the method, for a concrete type.")]
        [Input("a", "The Bar to run the method for.")]
        [Output("key", "A Task giving the versioning key of this method, to identify which method was run.")]
        public static Task<string> RunExtensionMethodHelperAsync(this Bar a)
        {
            return Task.FromResult(MethodBase.GetCurrentMethod().VersioningKey());
        }

        /***************************************************/

        [Description("Test method returning a Task, used to test the async versions of RunExtensionMethod, which await the result of the method, for an interface.")]
        [Input("a", "The IElement2D to run the method for.")]
        [Output("key", "A Task giving the versioning key of this method, to identify which method was run.")]
        public static Task<string> RunExtensionMethodHelperAsync(this IElement2D a)
        {
            return Task.FromResult(MethodBase.GetCurrentMethod().VersioningKey());
        }

        /***************************************************/

        [Description("Asynchronous test method with a default value, used to test the async versions of RunExtensionMethod with multiple arguments.")]
        [Input("a", "The Bar to run the method for.")]
        [Input("b", "The integer to multiply.")]
        [Input("c", "The integer to multiply b by.")]
        [Output("result", "A Task giving the product of b and c.")]
        public static async Task<int> RunExtensionMethodHelperAsync(this Bar a, int b, int c = 3)
        {
            await Task.Yield();
            return b * c;
        }

        /***************************************************/
    }
}

