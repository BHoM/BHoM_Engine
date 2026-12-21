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

using BH.oM.Structure.Elements;
using NUnit.Framework;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BH.Tests.Engine.Base.Compute
{
    public class RunExtensionMethodTests
    {
        /***************************************************/
        /**** Set up                                    ****/
        /***************************************************/

        [OneTimeSetUp]
        [Description("Makes sure the assembly of the test helper methods is loaded before the tests are run.")]
        public void LoadTestHelper()
        {
            // The helper methods are only called via RunExtensionMethod, so make sure their assembly is loaded and known to the BHoM
            Assert.IsNotNull(typeof(BH.Engine.TestHelper.Compute).Assembly);
        }


        /***************************************************/
        /**** Single argument                           ****/
        /***************************************************/

        [Test]
        [Description("Tests that RunExtensionMethod, with only the main object, dispatches to the method matching the concrete type of the object.")]
        public void SingleArgumentConcreteType()
        {
            object result = BH.Engine.Base.Compute.RunExtensionMethod(new Bar(), HelperName);
            Assert.AreEqual(BarHelperKey, result);
        }

        [Test]
        [Description("Tests that RunExtensionMethod, with only the main object, dispatches to the method matching an interface implemented by the object.")]
        public void SingleArgumentInterface()
        {
            object result = BH.Engine.Base.Compute.RunExtensionMethod(new Panel(), HelperName);
            Assert.AreEqual(Element2DHelperKey, result);
        }

        [Test]
        [Description("Tests that RunExtensionMethod, with only the main object, runs a method with further optional parameters, using their default values.")]
        public void SingleArgumentDefaultValues()
        {
            object result = BH.Engine.Base.Compute.RunExtensionMethod(new Bar(), HelperName + "WithDefaults");
            Assert.AreEqual("1|default|null", result);
        }

        [Test]
        [Description("Tests that a method returning void gives true as result.")]
        public void SingleArgumentVoid()
        {
            object result;
            Assert.IsTrue(BH.Engine.Base.Compute.TryRunExtensionMethod(new Bar(), HelperName + "Void", out result));
            Assert.AreEqual(true, result);
        }

        [Test]
        [Description("Tests that a method that does not exist is not found, also when asked for repeatedly.")]
        public void SingleArgumentMissingMethod()
        {
            for (int i = 0; i < 3; i++)
            {
                object result;
                Assert.IsFalse(BH.Engine.Base.Compute.TryRunExtensionMethod(new Bar(), HelperName + "DoesNotExist", out result));
                Assert.IsNull(result);
            }
        }

        [Test]
        [Description("Tests that a method only existing for another type is not found for an object of a type it does not apply to.")]
        public void SingleArgumentNotApplicableType()
        {
            object result;
            Assert.IsFalse(BH.Engine.Base.Compute.TryRunExtensionMethod(new Node(), HelperName, out result));
            Assert.IsNull(result);
        }

        [Test]
        [Description("Tests that no method is run for a null main object.")]
        public void SingleArgumentNullObject()
        {
            object result;
            Assert.IsFalse(BH.Engine.Base.Compute.TryRunExtensionMethod(null, HelperName, out result));
            Assert.IsNull(result);
        }


        /***************************************************/
        /**** Multiple arguments                        ****/
        /***************************************************/

        [Test]
        [Description("Tests that the default values of the parameters not provided are used, when only some of the additional arguments are provided.")]
        public void MultipleArgumentsSomeDefaultValues()
        {
            object result = BH.Engine.Base.Compute.RunExtensionMethod(new Bar(), HelperName + "WithDefaults", new object[] { 5 });
            Assert.AreEqual("5|default|null", result);
        }

        [Test]
        [Description("Tests that the provided arguments are used over the default values when all arguments are provided.")]
        public void MultipleArgumentsNoDefaultValues()
        {
            object result = BH.Engine.Base.Compute.RunExtensionMethod(new Bar(), HelperName + "WithDefaults", new object[] { 5, "provided", "object" });
            Assert.AreEqual("5|provided|object", result);
        }

        [Test]
        [Description("Tests that a null argument provided is passed on as null, rather than replaced by the default value.")]
        public void MultipleArgumentsNullArgument()
        {
            object result = BH.Engine.Base.Compute.RunExtensionMethod(new Bar(), HelperName + "WithDefaults", new object[] { 5, null });
            Assert.AreEqual("5||null", result);
        }

        [Test]
        [Description("Tests that an empty array of additional arguments gives the same result as only providing the main object.")]
        public void MultipleArgumentsEmptyArray()
        {
            object result = BH.Engine.Base.Compute.RunExtensionMethod(new Bar(), HelperName + "WithDefaults", new object[0]);
            Assert.AreEqual("1|default|null", result);
        }

        [Test]
        [Description("Tests that a value type returned by the method is returned as expected.")]
        public void MultipleArgumentsValueType()
        {
            object result = BH.Engine.Base.Compute.RunExtensionMethod(new Bar(), HelperName + "ValueType", new object[] { 21 });
            Assert.AreEqual(42, result);
        }

        [Test]
        [Description("Tests that arguments of the wrong type do not lead to a method being found, also when asked for repeatedly, and do not affect the lookup with the right type.")]
        public void MultipleArgumentsWrongType()
        {
            for (int i = 0; i < 3; i++)
            {
                object result;
                Assert.IsFalse(BH.Engine.Base.Compute.TryRunExtensionMethod(new Bar(), HelperName + "ValueType", new object[] { "not an int" }, out result));
                Assert.IsNull(result);
                Assert.AreEqual(i * 2, BH.Engine.Base.Compute.RunExtensionMethod(new Bar(), HelperName + "ValueType", new object[] { i }));
            }
        }

        [Test]
        [Description("Tests that providing more arguments than the method takes does not lead to a method being found.")]
        public void MultipleArgumentsTooMany()
        {
            object result;
            Assert.IsFalse(BH.Engine.Base.Compute.TryRunExtensionMethod(new Bar(), HelperName + "ValueType", new object[] { 1, 2 }, out result));
            Assert.IsNull(result);
        }


        /***************************************************/
        /**** Default values of value types             ****/
        /***************************************************/

        [Test]
        [Description("Tests that the default values of structs, enums and nullables are filled in when only the main object is provided.")]
        public void StructDefaultValuesSingleArgument()
        {
            object result = BH.Engine.Base.Compute.RunExtensionMethod(new Bar(), HelperName + "StructDefaults");
            Assert.AreEqual($"2|{default(TimeSpan)}|Utc|7", result);
        }

        [Test]
        [Description("Tests that the default values of structs, enums and nullables are filled in when only some of the additional arguments are provided.")]
        public void StructDefaultValuesMultipleArguments()
        {
            object result = BH.Engine.Base.Compute.RunExtensionMethod(new Bar(), HelperName + "StructDefaults", new object[] { 5 });
            Assert.AreEqual($"5|{default(TimeSpan)}|Utc|7", result);
        }


        /***************************************************/
        /**** Other method signatures                   ****/
        /***************************************************/

        [Test]
        [Description("Tests that a method returning void and taking additional arguments gives true as result.")]
        public void MultipleArgumentsVoid()
        {
            object result;
            Assert.IsTrue(BH.Engine.Base.Compute.TryRunExtensionMethod(new Bar(), HelperName + "Void", new object[] { 1 }, out result));
            Assert.AreEqual(true, result);
        }

        [Test]
        [Description("Tests that a generic method is run with the generic type set from the type of a List argument, with and without its default value.")]
        public void MultipleArgumentsGeneric()
        {
            Assert.AreEqual("Panel|2", BH.Engine.Base.Compute.RunExtensionMethod(new Bar(), HelperName + "Generic", new object[] { new List<Panel> { new Panel() } }));
            Assert.AreEqual("Panel|5", BH.Engine.Base.Compute.RunExtensionMethod(new Bar(), HelperName + "Generic", new object[] { new List<Panel> { new Panel() }, 5 }));
        }


        /***************************************************/
        /**** Stress tests                              ****/
        /***************************************************/

        [Test]
        [Description("Calls RunExtensionMethod from many threads at once, with a mix of types, numbers of arguments, default values and methods not found, starting from empty caches for those methods. " +
                     "Checks every single result against the expected one, to make sure the caching gives the correct results under concurrency.")]
        public void ParallelMixedCalls()
        {
            List<Tuple<Func<object>, object>> cases = MixedCases(Guid.NewGuid().ToString("N"));

            ConcurrentBag<string> failures = new ConcurrentBag<string>();
            Parallel.For(0, 20000, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount) }, i =>
            {
                int index = i % cases.Count;
                object result = cases[index].Item1();
                if (!Equals(result, cases[index].Item2))
                    failures.Add($"Case {index}: expected '{cases[index].Item2}', got '{result}'.");
            });

            Assert.IsEmpty(failures.Distinct(), string.Join("\n", failures.Distinct().Take(20)));
        }

        /***************************************************/

        [Test]
        [Description("Calls RunExtensionMethodAsync many times at once, on methods returning a Task, with a mix of types, numbers of arguments, default values and methods not found, and checks every result against the expected one.")]
        public void ParallelMixedCallsAsync()
        {
            Bar bar = new Bar();
            Panel panel = new Panel();
            string asyncName = HelperName + "Async";
            string missing = HelperName + "DoesNotExistAsync";

            List<Task<object>> tasks = new List<Task<object>>();
            List<object> expected = new List<object>();
            for (int i = 0; i < 2000; i++)
            {
                switch (i % 5)
                {
                    case 0:
                        tasks.Add(BH.Engine.Base.Compute.RunExtensionMethodAsync(bar, asyncName));
                        expected.Add(BarHelperKey.Replace(HelperName, asyncName));
                        break;
                    case 1:
                        tasks.Add(BH.Engine.Base.Compute.RunExtensionMethodAsync(panel, asyncName));
                        expected.Add(Element2DHelperKey.Replace(HelperName, asyncName));
                        break;
                    case 2:
                        tasks.Add(BH.Engine.Base.Compute.RunExtensionMethodAsync(bar, asyncName, new object[] { i }));
                        expected.Add(i * 3);
                        break;
                    case 3:
                        tasks.Add(BH.Engine.Base.Compute.RunExtensionMethodAsync(bar, asyncName, new object[] { i, 2 }));
                        expected.Add(i * 2);
                        break;
                    default:
                        tasks.Add(BH.Engine.Base.Compute.RunExtensionMethodAsync(bar, missing));
                        expected.Add(null);
                        break;
                }
            }

            object[] results = Task.WhenAll(tasks).GetAwaiter().GetResult();

            for (int i = 0; i < results.Length; i++)
                Assert.AreEqual(expected[i], results[i], $"Unexpected result for call {i}.");
        }

        /***************************************************/

        [Test]
        [Description("Runs the existing ExtensionMethodToCallHelper cases, that test which overload is picked for multiple arguments, from many threads at once.")]
        public void ParallelOverloadResolution()
        {
            Bar bar = new Bar();
            Panel panel = new Panel();
            double dbl = 123;
            string prefix = "BH.Engine.TestHelper.Compute.ExtensionMethodToCallHelper";

            List<Tuple<Func<string>, string>> cases = new List<Tuple<Func<string>, string>>
            {
                Tuple.Create<Func<string>, string>(() => BH.Engine.TestHelper.Compute.IExtensionMethodToCallHelper(bar, dbl, dbl, dbl), prefix + "(BH.oM.Structure.Elements.Bar, System.Double, System.Double, System.Double)"),
                Tuple.Create<Func<string>, string>(() => BH.Engine.TestHelper.Compute.IExtensionMethodToCallHelper(bar, bar, dbl, dbl), prefix + "(BH.oM.Structure.Elements.Bar, BH.oM.Structure.Elements.Bar, System.Double, System.Double)"),
                Tuple.Create<Func<string>, string>(() => BH.Engine.TestHelper.Compute.IExtensionMethodToCallHelper(bar, bar, bar, dbl), prefix + "(BH.oM.Structure.Elements.Bar, System.Object, System.Object, System.Object)"),
                Tuple.Create<Func<string>, string>(() => BH.Engine.TestHelper.Compute.IExtensionMethodToCallHelper(bar, bar, panel, dbl), prefix + "(BH.oM.Structure.Elements.Bar, System.Object, BH.oM.Structure.Elements.Panel, System.Object)"),
                Tuple.Create<Func<string>, string>(() => BH.Engine.TestHelper.Compute.IExtensionMethodToCallHelper(panel, dbl, dbl, dbl), prefix + "(BH.oM.Dimensional.IElement2D, System.Double, System.Double, System.Double)"),
                Tuple.Create<Func<string>, string>(() => BH.Engine.TestHelper.Compute.IExtensionMethodToCallHelper(bar, null, panel, null), prefix + "(BH.oM.Structure.Elements.Bar, System.Object, BH.oM.Structure.Elements.Panel, System.Object)"),
                Tuple.Create<Func<string>, string>(() => BH.Engine.TestHelper.Compute.IExtensionMethodToCallHelper(panel, panel, panel, dbl), null),
                Tuple.Create<Func<string>, string>(() => BH.Engine.TestHelper.Compute.IExtensionMethodToCallHelper(bar, dbl, null, null), null),
            };

            ConcurrentBag<string> failures = new ConcurrentBag<string>();
            Parallel.For(0, 10000, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount) }, i =>
            {
                int index = i % cases.Count;
                string result = cases[index].Item1();
                if (result != cases[index].Item2)
                    failures.Add($"Case {index}: expected '{cases[index].Item2}', got '{result}'.");
            });

            Assert.IsEmpty(failures.Distinct(), string.Join("\n", failures.Distinct().Take(20)));
        }


        /***************************************************/
        /**** Private helpers                           ****/
        /***************************************************/

        private static List<Tuple<Func<object>, object>> MixedCases(string uniqueName)
        {
            Bar bar = new Bar();
            Panel panel = new Panel();
            Node node = new Node();
            string missing = HelperName + "DoesNotExist" + uniqueName;

            return new List<Tuple<Func<object>, object>>
            {
                // Single argument, found
                Tuple.Create<Func<object>, object>(() => BH.Engine.Base.Compute.RunExtensionMethod(bar, HelperName), BarHelperKey),
                Tuple.Create<Func<object>, object>(() => BH.Engine.Base.Compute.RunExtensionMethod(panel, HelperName), Element2DHelperKey),
                Tuple.Create<Func<object>, object>(() => BH.Engine.Base.Compute.RunExtensionMethod(new Bar(), HelperName + "WithDefaults"), "1|default|null"),
                Tuple.Create<Func<object>, object>(() => RunWithTry(bar, HelperName + "Void", null), true),

                // Single argument, not found
                Tuple.Create<Func<object>, object>(() => BH.Engine.Base.Compute.RunExtensionMethod(node, HelperName), null),
                Tuple.Create<Func<object>, object>(() => BH.Engine.Base.Compute.RunExtensionMethod(bar, missing), null),

                // Multiple arguments, found, with and without default values
                Tuple.Create<Func<object>, object>(() => BH.Engine.Base.Compute.RunExtensionMethod(bar, HelperName + "WithDefaults", new object[] { 7 }), "7|default|null"),
                Tuple.Create<Func<object>, object>(() => BH.Engine.Base.Compute.RunExtensionMethod(bar, HelperName + "WithDefaults", new object[] { 8, "x" }), "8|x|null"),
                Tuple.Create<Func<object>, object>(() => BH.Engine.Base.Compute.RunExtensionMethod(bar, HelperName + "WithDefaults", new object[] { 9, "y", "z" }), "9|y|z"),
                Tuple.Create<Func<object>, object>(() => BH.Engine.Base.Compute.RunExtensionMethod(bar, HelperName + "WithDefaults", new object[] { 10, null }), "10||null"),
                Tuple.Create<Func<object>, object>(() => BH.Engine.Base.Compute.RunExtensionMethod(bar, HelperName + "ValueType", new object[] { 4 }), 8),

                // Multiple arguments, not found
                Tuple.Create<Func<object>, object>(() => BH.Engine.Base.Compute.RunExtensionMethod(bar, HelperName + "ValueType", new object[] { "wrong type" }), null),
                Tuple.Create<Func<object>, object>(() => BH.Engine.Base.Compute.RunExtensionMethod(bar, missing, new object[] { 1, 2 }), null),
                Tuple.Create<Func<object>, object>(() => BH.Engine.Base.Compute.RunExtensionMethod(panel, HelperName + "WithDefaults", new object[] { 1 }), null),
            };
        }

        /***************************************************/

        private static object RunWithTry(object obj, string methodName, object[] parameters)
        {
            object result;
            bool found = parameters == null ? BH.Engine.Base.Compute.TryRunExtensionMethod(obj, methodName, out result) : BH.Engine.Base.Compute.TryRunExtensionMethod(obj, methodName, parameters, out result);
            return found ? result : null;
        }


        /***************************************************/
        /**** Private fields                            ****/
        /***************************************************/

        private const string HelperName = nameof(BH.Engine.TestHelper.Compute.RunExtensionMethodHelper);

        private const string BarHelperKey = "BH.Engine.TestHelper.Compute.RunExtensionMethodHelper(BH.oM.Structure.Elements.Bar)";

        private const string Element2DHelperKey = "BH.Engine.TestHelper.Compute.RunExtensionMethodHelper(BH.oM.Dimensional.IElement2D)";

        /***************************************************/
    }
}

