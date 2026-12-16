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
using BH.oM.Versioning;
using BH.Tests.Engine.Versioning.Helpers;
using FluentAssertions;
using MongoDB.Bson;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Converter = BH.Engine.Versioning.Objects.Converter;

namespace BH.Tests.Engine.Versioning.Integrity
{
    [Category(Categories.Integration)]
    [NonParallelizable]
    [Description("Test plan §S - static checks on the installed upgrade files and custom upgraders, to protect future upgrade authoring. " +
        "Checks that the existing content already violates compare against a list of known violations: a new violation fails the test, " +
        "a known violation that disappeared only produces a warning so the list can be trimmed.")]
    public class UpgradeFileIntegrityTests
    {
        /***************************************************/
        /**** Setup                                     ****/
        /***************************************************/

        [SetUp]
        [Description("Makes each test inconclusive when the BHoM upgrade files are not installed.")]
        public void SetUp()
        {
            TestEnvironment.RequireUpgrades();
        }


        /***************************************************/
        /**** File format                               ****/
        /***************************************************/

        [Test]
        [Description("S-01 - every file parses, and is named v{Major}{Minor}.json with a minor between 0 and 3 (also covers S-20).")]
        public void Files_ParseAndAreWellNamed()
        {
            List<UpgradeFile> files = UpgradeFiles.All();
            files.Should().NotBeEmpty();

            files.Where(x => x.Content == null).Select(x => x.Path).Should().BeEmpty("every upgrade file must be valid json");
            files.Where(x => x.Version == null || x.Minor > 3).Select(x => x.Name).Should().BeEmpty("upgrade files must be named v{Major}{Minor}.json");
            files.Select(x => x.Version).Should().Contain(TestEnvironment.CurrentVersion, "the upgrade file of the current version is generated at post-build");
        }

        /***************************************************/

        [Test]
        [Description("S-02 - every upgrade file only uses section names the engine reads; any other section (e.g. a typo) would be silently ignored.")]
        public void Files_OnlyKnownSections()
        {
            string[] known = new[] { "Namespace", "Type", "Method", "Property", "Dataset", "MessageForDeleted", "MessageForNoUpgrade" };

            List<string> violations = Files()
                .SelectMany(f => f.Content.Names.Where(x => !known.Contains(x)).Select(x => $"{f.Name}: {x}"))
                .ToList();

            violations.Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("S-03 - every value is a string, except the method upgrades.")]
        public void Files_ValuesAreStrings()
        {
            List<string> violations = new List<string>();
            foreach (UpgradeFile file in Files())
            {
                foreach (string section in new[] { "Namespace", "Type", "Property", "Dataset" })
                    foreach (string direction in new[] { "ToNew", "ToOld" })
                        violations.AddRange(file.Entries(section, direction).Where(x => !x.Value.IsString).Select(x => $"{file.Name}: {section}.{direction}[{x.Key}]"));

                foreach (string section in new[] { "MessageForDeleted", "MessageForNoUpgrade" })
                    violations.AddRange(file.Entries(section, null).Where(x => !x.Value.IsString).Select(x => $"{file.Name}: {section}[{x.Key}]"));

                foreach (string section in new[] { "Namespace", "Type", "Method", "Property", "Dataset" })
                    if (file.Content.Contains(section) && !file.Content[section].IsBsonDocument)
                        violations.Add($"{file.Name}: {section} is not a document (a null Method section crashes the loader, see C-13)");
            }

            violations.Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("S-04 - every method upgrade is a serialised MethodBase.")]
        public void MethodValues_AreMethodDocuments()
        {
            List<string> violations = Files()
                .SelectMany(f => f.Entries("Method").Where(x => !IsMethodDocument(x.Value)).Select(x => $"{f.Name}: {x.Key}"))
                .ToList();

            violations.Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("S-13 - current behaviour (#20): 10 method keys of the upgrade files are malformed. Rule: method keys are well formed: 'Type[.Name](params)', balanced '<>', ', ' separators, " +
            "CLR type names (System.String, not System.string). A malformed key can never match a method, so the entry is dead. " +
            "The malformed keys are listed in the test: a new one fails it, and so does a listed one that is fixed. Expected: no malformed key, and an empty list.")]
        public void MethodKeys_WellFormed()
        {
            Regex shape = new Regex(@"^[\w\.`+]+\(.*\)$");
            Regex keyword = new Regex(@"\bSystem\.(string|int|double|bool|object|float|long)\b");

            List<string> violations = Files()
                .SelectMany(f => f.Entries("Method").Keys
                    .Where(k => !shape.IsMatch(k) || k.Count(c => c == '<') != k.Count(c => c == '>') || Regex.IsMatch(k, @",\S") || keyword.IsMatch(k))
                    .Select(k => $"{f.Name}: {k}"))
                .ToList();

            CheckAgainstKnown(violations, KnownMalformedMethodKeys);
        }

        /***************************************************/

        [Test]
        [Description("S-14 - property keys are FullTypeName.PropertyName.")]
        public void PropertyKeys_WellFormed()
        {
            List<string> violations = Files()
                .SelectMany(f => f.StringEntries("Property").Keys.Where(k => k.Split('.').Length < 2).Select(k => $"{f.Name}: {k}"))
                .ToList();

            violations.Should().BeEmpty();
        }


        /***************************************************/
        /**** Consistency within a file                 ****/
        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("S-07 - current behaviour (#13): 5 keys are both upgraded and deleted (or marked as no-upgrade) in the same file. Rule: no key is both. " +
            "The keys are listed in the test: a new one fails it, and so does a listed one that is fixed. Expected: no such key, and an empty list.")]
        public void Keys_NotBothUpgradedAndDeleted()
        {
            List<string> violations = new List<string>();
            foreach (UpgradeFile file in Files())
            {
                HashSet<string> deleted = new HashSet<string>(file.Entries("MessageForDeleted", null).Keys.Concat(file.Entries("MessageForNoUpgrade", null).Keys));
                IEnumerable<string> upgraded = file.Entries("Type").Keys
                    .Concat(file.Entries("Namespace").Keys)
                    .Concat(file.Entries("Method").Keys)
                    .Concat(file.Entries("Property").Keys);

                violations.AddRange(upgraded.Where(x => deleted.Contains(x)).Select(x => $"{file.Name}: {x}"));
            }

            CheckAgainstKnown(violations, KnownUpgradedAndDeleted);
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("S-08 - current behaviour (#13): 1 type rename maps to itself. Rule: no type or namespace rename maps to itself (X -> X), which is a dead entry. Chains are checked by S-09. " +
            "The self-mapping is listed in the test: a new one fails it, and so does the listed one once fixed. Expected: no self-mapping, and an empty list.")]
        public void TypeRenames_NoSelfMapping()
        {
            List<string> violations = Files()
                .SelectMany(f => TypeRenames(f).Where(x => x.Key == x.Value).Select(x => $"{f.Name}: {x.Key} -> itself"))
                .ToList();

            CheckAgainstKnown(violations, KnownSelfMappings);
        }

        /***************************************************/

        [Test]
        [Description("S-09 - no type or namespace rename leads to a name that the same version renames again (chain). " +
            "The check runs on the converter the engine builds for each version, which merges the upgrade files of every toolkit for that version, " +
            "and uses the engine's own lookup, so a target matched by another key exactly or through a namespace prefix is caught. " +
            "A converter applies one rename per name per pass (F-12), so a chain stops halfway, and continues every time the current version is re-applied (B-04). " +
            "A rename into its own sub-namespace (S-21) is a special case. Self-mappings are left to S-08. " +
            "Targets that make the engine throw (nested multi-argument generics, #6, pinned by J-07) cannot be checked for chains: the known ones are listed in the test, and a new one fails it.")]
        public void TypeRenames_NoChainWithinVersion()
        {
            List<string> violations = new List<string>();
            List<string> unreadable = new List<string>();
            int checkedCount = 0;
            foreach (UpgradeFile file in Files().GroupBy(x => x.Version).Select(g => g.First()))
            {
                Converter converter = BH.Engine.Versioning.Query.Converter(file.Version);
                if (converter == null)
                    continue;

                // Renames only, so that a target that is deleted in the same version does not throw (that case is checked by S-07)
                Converter renames = new Converter { ToNewType = converter.ToNewType };
                foreach (KeyValuePair<string, string> kvp in converter.ToNewType.Where(x => x.Key != x.Value))
                {
                    checkedCount++;
                    BsonDocument again;
                    try
                    {
                        again = BH.Engine.Versioning.Modify.Upgrade(Docs.TypeDoc(kvp.Value), renames);
                    }
                    catch (Exception e)
                    {
                        unreadable.Add($"{file.Version}: {kvp.Key} -> {kvp.Value} ({e.GetType().Name})");
                        continue;
                    }

                    if (again != null)
                        violations.Add($"{file.Version}: {kvp.Key} -> {kvp.Value} -> {again["Name"].AsString}");
                }
            }

            TestContext.WriteLine("Chains:\n" + string.Join("\n", violations));
            TestContext.WriteLine("Targets the engine cannot read:\n" + string.Join("\n", unreadable));

            checkedCount.Should().BeGreaterThan(300, "the check is only meaningful if it ran on the installed upgrade files (338 type and namespace renames when written)");
            unreadable.Except(KnownUnreadableTargets).Should().BeEmpty("a rename target that makes the engine throw cannot be checked for chains, and fails every later upgrade of that name (#6)");
            violations.Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("S-21 - no type or namespace is renamed into its own sub-namespace (A.Old -> A.Old.Sub): " +
            "such a rename is not idempotent and would be applied again every time the current version is re-applied (defect #17). " +
            "S-09 also catches it, as a chain; this test names the case explicitly.")]
        public void TypeRenames_NotIntoOwnSubNamespace()
        {
            List<string> violations = Files()
                .SelectMany(f => TypeRenames(f).Where(x => x.Value.StartsWith(x.Key + ".")).Select(x => $"{f.Name}: {x.Key} -> {x.Value}"))
                .ToList();

            violations.Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("S-15a - dataset renames contain no chain or cycle within a file.")]
        public void DatasetRenames_NoChain()
        {
            List<string> violations = new List<string>();
            foreach (UpgradeFile file in Files())
            {
                Dictionary<string, string> datasets = file.StringEntries("Dataset");
                violations.AddRange(datasets.Where(x => datasets.ContainsKey(x.Value)).Select(x => $"{file.Name}: {x.Key} -> {x.Value}"));
            }

            violations.Should().BeEmpty();
        }


        /***************************************************/
        /**** Consistency with custom upgraders         ****/
        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("S-10 - current behaviour (#13): 9 property renames are on types that have a custom upgrader in the same version. Rule: no such property rename, as it is never applied (K-10). " +
            "The renames are listed in the test: a new one fails it, and so does a listed one that is fixed. Expected: no such rename, and an empty list.")]
        public void PropertyRenames_NotOnTypesWithCustomUpgrader()
        {
            List<string> violations = new List<string>();
            foreach (UpgradeFile file in Files())
            {
                Dictionary<string, CustomVersioningMethod> customs = CustomUpgrades(file.Version);
                violations.AddRange(file.Entries("Property").Keys
                    .Where(k => customs.ContainsKey(k.Substring(0, k.LastIndexOf('.'))))
                    .Select(k => $"{file.Name}: {k}"));
            }

            CheckAgainstKnown(violations, KnownDeadPropertyRenames);
        }

        /***************************************************/

        [Test]
        [Description("S-11 - a type rename on a type with a custom upgrader in the same version is ignored for objects (L-08) but still used for System.Type documents. " +
            "Warning only: such a rename is legitimate, as System.Type documents (method parameters, type properties) need it, so there is nothing to fix in the files. " +
            "The serialiser, however, resolves an object's type through this rename first, so the custom upgrader only runs if the object's properties do not fit the renamed type (#26; " +
            "for FramingElement, renamed to an interface, FromJson throws, P-13). The warning lists new cases so their authors know the rename will not apply to objects in the versioning engine.")]
        public void TypeRenames_OnTypesWithCustomUpgrader_Warning()
        {
            List<string> violations = new List<string>();
            foreach (UpgradeFile file in Files())
            {
                Dictionary<string, CustomVersioningMethod> customs = CustomUpgrades(file.Version);
                violations.AddRange(file.Entries("Type").Keys.Where(k => customs.ContainsKey(k)).Select(k => $"{file.Name}: {k}"));
            }

            List<string> added = violations.Except(KnownTypeRenamesWithCustomUpgrader).ToList();
            if (added.Count > 0)
                Assert.Warn("Type renames on types with a custom upgrader in the same version (only applied to System.Type documents):\n" + string.Join("\n", added));
        }

        /***************************************************/

        [Test]
        [Description("S-16 - one [Upgrader] class per version, for every version that has upgrade files, and no target registered twice in a version (also covers S-17).")]
        public void UpgraderClasses_OnePerVersionAndUniqueTargets()
        {
            Assembly upgraders = UpgradersAssembly();
            List<(Type Type, UpgraderAttribute Attribute)> classes = upgraders.GetTypes()
                .Select(x => (Type: x, Attribute: x.GetCustomAttribute<UpgraderAttribute>()))
                .Where(x => x.Attribute != null)
                .ToList();

            List<string> versions = classes.Select(x => $"{x.Attribute.MajorVersion}.{x.Attribute.MinorVersion}").ToList();
            versions.Should().OnlyHaveUniqueItems("a version must have a single [Upgrader] class");
            versions.Should().Contain(Files().Select(x => x.Version).Distinct(), "every upgrade file of BHoMUpgrades has an [Upgrader] class of the same version");

            List<string> duplicates = new List<string>();
            foreach (var c in classes)
            {
                duplicates.AddRange(c.Type.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .SelectMany(m => m.GetCustomAttributes<VersioningTargetAttribute>())
                    .GroupBy(x => x.Target)
                    .Where(g => g.Count() > 1)
                    .Select(g => $"{c.Type.Name}: {g.Key}"));
            }

            duplicates.Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("S-18 - custom upgraders should return null for a null input instead of throwing. " +
            "Warning only: Modify.Upgrade never passes null (it always passes document.ToDictionary()), so this is defensive coding rather than a failure.")]
        public void CustomUpgraders_HandleNullInput_Warning()
        {
            List<string> violations = new List<string>();
            foreach (KeyValuePair<string, Dictionary<string, CustomVersioningMethod>> version in GlobalState.CustomUpgrades.Where(x => !x.Key.StartsWith("91.")))
            {
                foreach (KeyValuePair<string, CustomVersioningMethod> upgrader in version.Value)
                {
                    try
                    {
                        if (upgrader.Value(null) != null)
                            violations.Add($"{version.Key} {upgrader.Key} ({upgrader.Value.Method.Name}): returns a value");
                    }
                    catch (Exception e)
                    {
                        violations.Add($"{version.Key} {upgrader.Key} ({upgrader.Value.Method.Name}): {e.GetType().Name}");
                    }
                }
            }

            violations.Should().NotBeEmpty("the check must have run on the installed upgraders (empty would mean they all became null-safe: turn this into a hard check)");
            Assert.Warn($"{violations.Count} custom upgraders do not handle a null input:\n" + string.Join("\n", violations));
        }


        /***************************************************/
        /**** Known violations                          ****/
        /***************************************************/

        private static readonly string[] KnownMalformedMethodKeys = new[]
        {
            "v32.json: BH.Engine.Robot.Query.ToDictionaryDistinctCheck(System.Object>, System.Func<BH.Engine.Robot.T, System.String>)",
            "v33.json: BH.Engine.Environment.Query.ResultsByResultType(System.Collections.Generic.List<BH.oM.Environment.Results.SimulationResult>, BH.oM.Environment.Results.ProfileResultType",
            "v33.json: BH.Engine.Environment.Query.ResultsByTypeUnitResultType(System.Collections.Generic.List<BH.oM.Environment.Results.SimulationResult>, BH.oM.Environment.Results.SimulationResultType, BH.oM.Environment.Results.ProfileResultUnit, BH.oM.Environment.Results.ProfileResultType",
            "v33.json: BH.Engine.Environment.Query.ResultsByType(System.Collections.Generic.List<BH.oM.Environment.Results.SimulationResult>, BH.oM.Environment.Results.SimulationResultType",
            "v33.json: BH.Engine.Environment.Query.ResultsByTypeUnit(System.Collections.Generic.List<BH.oM.Environment.Results.SimulationResult>, BH.oM.Environment.Results.SimulationResultType, BH.oM.Environment.Results.ProfileResultUnit",
            "v33.json: BH.Engine.Environment.Query.ResultsByUnit(System.Collections.Generic.List<BH.oM.Environment.Results.SimulationResult>, BH.oM.Environment.Results.ProfileResultUnit",
            "v40.json: BH.Adapter.TAS.TasTBDAdapter(System.string, BH.oM.Adapters.TAS.Settings.TASSettings",
            "v40.json: BH.Adapter.TAS.TasTSDAdapter(System.string, BH.oM.Adapters.TAS.TSDResultType, BH.oM.Environment.Results.SimulationResultType, BH.oM.Environment.Results.ProfileResultUnit, BH.oM.Environment.Results.ProfileResultType, System.Int32, System.Int32, BH.oM.Adapters.TAS.Settings.TASSettings",
            "v42.json: BH.Engine.CFD.Create.CFXSettings(System.Boolean, BH.oM.CFD.CFX.FluidModelSettings, BH.oM.CFD.CFX.InitialisationSettings, BH.oM.CFD.CFX.SolverSettings, BH.oM.CFD.CFX.OutputSettings, System.Collections.Generic.List<System.String>",
            "v43.json: BH.Engine.Geometry.Create.PlanarSurface(System.Collections.Generic.List<BH.oM.Geometry.ICurve)",
        };

        private static readonly string[] KnownUpgradedAndDeleted = new[]
        {
            "v40.json: BH.oM.Adapters.Revit.Generic.RevitFilePreview",
            "v43.json: BH.Engine.Adapters.Revit.Create.RevitPullConfig(BH.oM.Adapters.Revit.Enums.Discipline, System.Boolean, BH.oM.Adapters.Revit.PullGeometryConfig, BH.oM.Adapters.Revit.PullRepresentationConfig, System.Boolean)",
            "v63.json: BH.Engine.Python.Compute.InstallBasePythonEnvironment(System.Boolean)",
            "v92.json: BH.Revit.oM.Tagging.ModelData",
            "v92.json: BH.Revit.oM.Tagging.MEPModelData",
        };

        private static readonly string[] KnownSelfMappings = new[]
        {
            "v51.json: BH.oM.LifeCycleAssessment.LifeCycleAssessmentScope -> itself",
        };

        // Rename targets with a generic argument that is itself a generic with several arguments: the engine cannot read them (#6)
        private static readonly string[] KnownUnreadableTargets = new[]
        {
            "8.2: BH.oM.LifeCycleAssessment.ILifeCycleAssessmentPhaseData -> BH.oM.LifeCycleAssessment.Interfaces.ILifeCycleAssessmentModuleData`1[[System.Collections.Generic.IDictionary`2[[BH.oM.LifeCycleAssessment.Module],[System.Double]]]] (ArgumentOutOfRangeException)",
        };

        private static readonly string[] KnownDeadPropertyRenames = new[]
        {
            "v40.json: BH.oM.MEP.Elements.CableTray.StartNode",
            "v40.json: BH.oM.MEP.Elements.CableTray.EndNode",
            "v40.json: BH.oM.MEP.Elements.Duct.StartNode",
            "v40.json: BH.oM.MEP.Elements.Duct.EndNode",
            "v40.json: BH.oM.MEP.Elements.Pipe.StartNode",
            "v40.json: BH.oM.MEP.Elements.Pipe.EndNode",
            "v40.json: BH.oM.MEP.Elements.WireSegment.StartNode",
            "v40.json: BH.oM.MEP.Elements.WireSegment.EndNode",
            "v70.json: BH.oM.LadybugTools.SimulationResult.Identifier",
        };

        private static readonly string[] KnownTypeRenamesWithCustomUpgrader = new[]
        {
            "v33.json: BH.oM.Structure.Elements.FramingElement",
            "v33.json: BH.oM.Structure.FramingProperties.ConstantFramingElementProperty",
            "v40.json: BH.oM.MEP.Elements.CableTray",
            "v40.json: BH.oM.MEP.Elements.Duct",
            "v40.json: BH.oM.MEP.Elements.Pipe",
            "v40.json: BH.oM.MEP.SectionProperties.DuctSectionProperty",
            "v40.json: BH.oM.MEP.SectionProperties.PipeSectionProperty",
            "v40.json: BH.oM.MEP.SectionProperties.WireSectionProperty",
            "v40.json: BH.oM.MEP.Elements.WireSegment",
            "v40.json: BH.oM.Diffing.DiffConfig",
            "v42.json: BH.oM.Adapters.RAM.UniformLoadSet",
            "v60.json: BH.oM.Adapters.Revit.RevitMaterialTakeOff",
            "v70.json: BH.oM.LadybugTools.OpaqueMaterial",
            "v70.json: BH.oM.LadybugTools.OpaqueVegetationMaterial",
            "v70.json: BH.oM.LadybugTools.ILadybugToolsMaterial",
            "v81.json: BH.Revit.oM.UI.SelectFromListViewSettings",
        };


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        [Description("KnownIssue check: the violations found must be exactly the known ones. A new violation fails the test, " +
            "and so does a known one that is no longer found (it was fixed: remove it from the list, and remove the KnownIssue category once the list is empty).")]
        private static void CheckAgainstKnown(List<string> violations, string[] known)
        {
            violations.Except(known).Should().BeEmpty("these violations are new (the known ones are listed in the test)");
            known.Except(violations).Should().BeEmpty("these known violations are fixed: remove them from the known list");
        }

        /***************************************************/

        private static List<UpgradeFile> Files()
        {
            return UpgradeFiles.All().Where(x => x.Content != null && x.Version != null).ToList();
        }

        /***************************************************/

        private static Dictionary<string, string> TypeRenames(UpgradeFile file)
        {
            Dictionary<string, string> result = file.StringEntries("Type");
            foreach (KeyValuePair<string, string> kvp in file.StringEntries("Namespace"))
                result[kvp.Key] = kvp.Value;
            return result;
        }

        /***************************************************/

        private static bool IsMethodDocument(BsonValue value)
        {
            BsonDocument doc = value as BsonDocument;
            return doc != null
                && doc.Contains("_t") && doc["_t"] == "System.Reflection.MethodBase"
                && doc.Contains("TypeName") && doc["TypeName"].IsString
                && doc.Contains("MethodName") && doc["MethodName"].IsString
                && doc.Contains("Parameters") && doc["Parameters"].IsBsonArray;
        }

        /***************************************************/

        private static Dictionary<string, CustomVersioningMethod> CustomUpgrades(string version)
        {
            return GlobalState.CustomUpgrades.TryGetValue(version, out Dictionary<string, CustomVersioningMethod> result) ? result : new Dictionary<string, CustomVersioningMethod>();
        }

        /***************************************************/

        private static Assembly UpgradersAssembly()
        {
            Assembly assembly = GlobalState.CustomUpgrades.Where(x => !x.Key.StartsWith("91."))
                .SelectMany(x => x.Value.Values)
                .Select(x => x.Method.DeclaringType.Assembly)
                .FirstOrDefault(x => x.GetName().Name == "BHoMUpgrades");

            if (assembly == null)
                Assert.Inconclusive("BHoMUpgrades.dll is not loaded.");

            return assembly;
        }

        /***************************************************/
    }
}

