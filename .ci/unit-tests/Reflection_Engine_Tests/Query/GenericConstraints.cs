/*
 * This file is part of the Buildings and Habitats object Model (BHoM)
 * Copyright (c) 2015 - 2026, the respective contributors. All rights reserved.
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

using BH.Engine.Reflection;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace BH.Tests.Engine.Reflection.Query
{
    public class GenericConstraintTests
    {
        /***************************************************/
        /**** Tests: GenericTypeConstraint              ****/
        /***************************************************/

        [TestCase(nameof(Samples.Unconstrained))]
        [TestCase(nameof(Samples.Struct))]
        [TestCase(nameof(Samples.StructAndInterface))]
        [TestCase(nameof(Samples.Unmanaged))]
        [TestCase(nameof(Samples.ClassAndNew))]
        [TestCase(nameof(Samples.SelfReferencing))]
        [Description("The type returned for the generic parameter must satisfy its constraints, which means the generic method can be made from it.")]
        public void GenericTypeConstraintSatisfiesConstraints(string methodName)
        {
            MethodInfo method = Method(methodName);
            Type[] types = method.GetGenericArguments().Select(x => x.GenericTypeConstraint()).ToArray();

            Assert.DoesNotThrow(() => method.MakeGenericMethod(types));
        }

        /***************************************************/

        [Test]
        [Description("An unconstrained generic parameter resolves to object.")]
        public void GenericTypeConstraintUnconstrainedIsObject()
        {
            Assert.AreEqual(typeof(object), Parameter(nameof(Samples.Unconstrained)).GenericTypeConstraint());
        }

        /***************************************************/

        [Test]
        [Description("A generic parameter constrained to struct resolves to a value type.")]
        public void GenericTypeConstraintStructIsValueType()
        {
            Assert.IsTrue(Parameter(nameof(Samples.Struct)).GenericTypeConstraint().IsValueType);
        }

        /***************************************************/

        [Test]
        [Description("Constraint that refers to the parameter itself (T : IComparable<T>): the parameter is replaced by object in the returned type.")]
        public void GenericTypeConstraintSelfReferencingUsesObject()
        {
            Assert.AreEqual(typeof(IComparable<object>), Parameter(nameof(Samples.SelfReferencing)).GenericTypeConstraint());
        }

        /***************************************************/

        [Test]
        [Description("Constraint that is itself another generic parameter: resolved through that parameter's own constraint.")]
        public void GenericTypeConstraintOtherParameterIsResolved()
        {
            Type constraint = null;
            Assert.DoesNotThrow(() => constraint = Parameter(nameof(Samples.ConstrainedToParameter)).GenericTypeConstraint());
            Assert.AreEqual(typeof(object), constraint);
        }

        /***************************************************/

        [Test]
        [Description("Constraint that is a generic type built on the parameter itself, nested in another generic type.")]
        public void GenericTypeConstraintNestedSelfReferenceIsResolved()
        {
            Type constraint = null;
            Assert.DoesNotThrow(() => constraint = Parameter(nameof(Samples.NestedSelfReferencing)).GenericTypeConstraint());
            Assert.AreEqual(typeof(Samples.IContainer<List<object>>), constraint);
        }

        /***************************************************/
        /**** Tests: MakeFromGeneric                    ****/
        /***************************************************/

        [TestCase(nameof(Samples.Unconstrained))]
        [TestCase(nameof(Samples.Struct))]
        [TestCase(nameof(Samples.StructAndInterface))]
        [TestCase(nameof(Samples.Unmanaged))]
        [TestCase(nameof(Samples.ClassAndNew))]
        [TestCase(nameof(Samples.SelfReferencing))]
        [Description("The type made from the generic parameter must satisfy its constraints, which means the generic method can be made from it.")]
        public void MakeFromGenericTypeSatisfiesConstraints(string methodName)
        {
            MethodInfo method = Method(methodName);
            Type[] types = method.GetGenericArguments().Select(x => x.MakeFromGeneric()).ToArray();

            Assert.DoesNotThrow(() => method.MakeGenericMethod(types));
        }

        /***************************************************/

        [Test]
        [Description("For a generic parameter, MakeFromGeneric must return the same type as GenericTypeConstraint.")]
        public void MakeFromGenericTypeAgreesWithGenericTypeConstraint()
        {
            foreach (string name in new string[] { nameof(Samples.Unconstrained), nameof(Samples.Struct), nameof(Samples.StructAndInterface), nameof(Samples.Unmanaged), nameof(Samples.ClassAndNew), nameof(Samples.SelfReferencing) })
            {
                Type parameter = Parameter(name);
                Assert.AreEqual(parameter.GenericTypeConstraint(), parameter.MakeFromGeneric(), name);
            }
        }

        /***************************************************/

        [Test]
        [Description("A constructed generic type built on a generic parameter (List<T>) has its parameter replaced by object.")]
        public void MakeFromGenericTypeConstructedType()
        {
            Type listOfT = typeof(Samples).GetMethod(nameof(Samples.ListOfParameter)).ReturnType;
            Assert.AreEqual(typeof(List<object>), listOfT.MakeFromGeneric());
        }

        /***************************************************/

        [Test]
        [Description("A type that is not generic is returned unchanged.")]
        public void MakeFromGenericTypeNonGenericIsUnchanged()
        {
            Assert.AreEqual(typeof(string), typeof(string).MakeFromGeneric());
        }

        /***************************************************/
        /**** Tests: method level                       ****/
        /***************************************************/

        [TestCase(nameof(Samples.Struct))]
        [TestCase(nameof(Samples.StructAndInterface))]
        [TestCase(nameof(Samples.Unmanaged))]
        [TestCase(nameof(Samples.ClassAndNew))]
        [TestCase(nameof(Samples.SelfReferencing))]
        [Description("ParametersWithConstraints must not throw, and must return parameters that are not generic any more.")]
        public void ParametersWithConstraintsAreConcrete(string methodName)
        {
            ParameterInfo[] parameters = null;
            Assert.DoesNotThrow(() => parameters = Method(methodName).ParametersWithConstraints());
            Assert.IsTrue(parameters.All(x => !x.ParameterType.ContainsGenericParameters));
        }

        /***************************************************/

        [Test]
        [Description("Constraints that no type found can satisfy: the parameters of the generic method are returned and nothing is thrown.")]
        public void ParametersWithConstraintsUnsatisfiableFallsBackToGenericMethod()
        {
            ParameterInfo[] parameters = null;
            Assert.DoesNotThrow(() => parameters = Method(nameof(Samples.Unsatisfiable)).ParametersWithConstraints());
            Assert.AreEqual(1, parameters.Length);
            Assert.IsTrue(parameters[0].ParameterType.IsGenericParameter);
        }

        /***************************************************/

        [Test]
        [Description("MakeFromGeneric on a generic method with satisfiable constraints returns a method that is no longer generic.")]
        public void MakeFromGenericMethodConcrete()
        {
            MethodInfo made = Method(nameof(Samples.Struct)).MakeFromGeneric();
            Assert.IsFalse(made.ContainsGenericParameters);
        }

        /***************************************************/

        [Test]
        [Description("Constraints that no type found can satisfy: the generic method is returned unchanged and nothing is thrown.")]
        public void MakeFromGenericMethodUnsatisfiableIsUnchanged()
        {
            MethodInfo method = Method(nameof(Samples.Unsatisfiable));
            MethodInfo made = null;
            Assert.DoesNotThrow(() => made = method.MakeFromGeneric());
            Assert.AreEqual(method, made);
        }

        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static MethodInfo Method(string name)
        {
            return typeof(Samples).GetMethod(name);
        }

        /***************************************************/

        // The generic parameter that is the first generic argument of the method
        private static Type Parameter(string methodName)
        {
            return Method(methodName).GetGenericArguments()[0];
        }

        /***************************************************/
        /**** Sample methods                            ****/
        /***************************************************/

        public static class Samples
        {
            public interface IContainer<X> { }
            public class Base { }
            public interface IMarker { }

            [Description("Generic parameter with no constraint at all.")]
            public static void Unconstrained<T>(T value) { }

            [Description("Generic parameter constrained to be a value type.")]
            public static void Struct<T>(T value) where T : struct { }

            [Description("Generic parameter constrained to be a value type that also implements an interface built on itself.")]
            public static void StructAndInterface<T>(T value) where T : struct, IComparable<T> { }

            [Description("Generic parameter constrained to be an unmanaged type.")]
            public static void Unmanaged<T>(T value) where T : unmanaged { }

            [Description("Generic parameter constrained to be a reference type with a public parameterless constructor.")]
            public static void ClassAndNew<T>(T value) where T : class, new() { }

            [Description("Generic parameter constrained to an interface built on the parameter itself (T : IComparable<T>).")]
            public static void SelfReferencing<T>(T value) where T : IComparable<T> { }

            [Description("Generic parameter constrained to a generic type that is built on the parameter itself, nested in another generic type (T : IContainer<List<T>>).")]
            public static void NestedSelfReferencing<T>(T value) where T : IContainer<List<T>> { }

            [Description("Generic parameter constrained to be another generic parameter of the same method (T : U).")]
            public static void ConstrainedToParameter<T, U>(T value, U other) where T : U { }

            [Description("Unconstrained generic method that returns a constructed generic type built on its parameter (List<T>).")]
            public static List<T> ListOfParameter<T>(T value) { return null; }

            [Description("Generic parameter constrained to a base class and an interface that no type found can satisfy together, since no class derived from Base implements IMarker.")]
            public static void Unsatisfiable<T>(T value) where T : Base, IMarker { }
        }

        /***************************************************/
    }
}

