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

using BH.Tests.Engine.Versioning.Helpers;
using FluentAssertions;
using MongoDB.Bson;
using NUnit.Framework;
using System;
using System.IO;
using System.Linq;
using Converter = BH.Engine.Versioning.Objects.Converter;

namespace BH.Tests.Engine.Versioning.Converters
{
    [Category(Categories.Unit)]
    [Description("Test plan §C (unit rows) - loading of a single upgrade file, through the private Query.LoadUpgrades used by Query.Converter for each file.")]
    public class ConverterLoadingTests
    {
        /***************************************************/
        /**** Setup                                     ****/
        /***************************************************/

        [SetUp]
        [Description("Creates an empty temporary folder for the upgrade files written by each test.")]
        public void SetUp()
        {
            m_Folder = new TempFolder();
        }

        /***************************************************/

        [TearDown]
        [Description("Deletes the temporary folder.")]
        public void TearDown()
        {
            m_Folder.Dispose();
        }


        /***************************************************/
        /**** Sections                                  ****/
        /***************************************************/

        [Test]
        [Description("C-02a - Type and Namespace sections are both merged into ToNewType; every section reaches its dictionary.")]
        public void AllSections_Loaded()
        {
            Converter converter = Load(@"{
                Type: { ToNew: { 'A.Old': 'A.New' }, ToOld: { 'A.New': 'A.Old' } },
                Namespace: { ToNew: { 'N.Old': 'N.New' } },
                Method: { ToNew: { 'A.Q.Foo()': { _t: 'System.Reflection.MethodBase', TypeName: 'x', MethodName: 'Bar', Parameters: [] } } },
                Property: { ToNew: { 'A.Old.P': 'A.Old.Q' } },
                MessageForDeleted: { 'A.Dead': 'gone' },
                MessageForNoUpgrade: { 'A.Hard': 'manual' }
            }");

            converter.ToNewType.Should().BeEquivalentTo(new[] { Kvp("A.Old", "A.New"), Kvp("N.Old", "N.New") });
            converter.ToNewMethod["A.Q.Foo()"]["MethodName"].AsString.Should().Be("Bar");
            converter.ToNewProperty["A.Old.P"].Should().Be("A.Old.Q");
            converter.MessageForDeleted["A.Dead"].Should().Be("gone");
            converter.MessageForNoUpgrade["A.Hard"].Should().Be("manual");
        }

        /***************************************************/

        [Test]
        [Description("C-18 - when Type and Namespace both define a key, the section read last (Namespace) wins.")]
        public void TypeAndNamespaceSameKey_NamespaceWins()
        {
            Converter converter = Load("{ Type: { ToNew: { 'A.X': 'FromType' } }, Namespace: { ToNew: { 'A.X': 'FromNamespace' } } }");
            converter.ToNewType["A.X"].Should().Be("FromNamespace");
        }

        /***************************************************/

        [Test]
        [Description("C-11a - an upgrade file with only a Type section loads, and the dictionaries of the missing sections are empty rather than null.")]
        public void MissingSections_OtherDictionariesEmpty()
        {
            Converter converter = Load("{ Type: { ToNew: { 'A.Old': 'A.New' } } }");

            converter.ToNewType.Should().HaveCount(1);
            converter.ToNewMethod.Should().BeEmpty();
            converter.ToNewProperty.Should().BeEmpty();
            converter.MessageForDeleted.Should().BeEmpty();
            converter.MessageForNoUpgrade.Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("C-11b - an empty file content loads nothing.")]
        public void EmptyDocument_NothingLoaded()
        {
            Converter converter = Load("{ }");
            converter.ToNewType.Should().BeEmpty();
            converter.ToNewMethod.Should().BeEmpty();
        }

        /***************************************************/

        [TestCase("Type")]
        [TestCase("Namespace")]
        [TestCase("Property")]
        [TestCase("MessageForDeleted")]
        [TestCase("MessageForNoUpgrade")]
        [Description("C-19 - a null section is ignored.")]
        public void NullSection_Ignored(string section)
        {
            Action act = () => Load($"{{ {section}: null }}");
            act.Should().NotThrow();
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("C-13 - current behaviour: a null Method section throws, because LoadMethodUpgrades lacks the null check the other sections have.")]
        public void NullMethodSection_Throws()
        {
            Action act = () => Load("{ Method: null }");
            act.Should().Throw<NullReferenceException>();
        }


        /***************************************************/
        /**** Malformed files                           ****/
        /***************************************************/

        [Test]
        [Description("C-12a - an invalid json file is skipped without exception.")]
        public void InvalidJson_Skipped()
        {
            Converter converter = new Converter();
            string file = m_Folder.WriteFile("v99.json", "{ Type: { ToNew: ");

            Action act = () => GlobalState.LoadUpgradesFile(converter, file);

            act.Should().NotThrow();
            converter.ToNewType.Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("C-12b - a missing file is skipped without exception.")]
        public void MissingFile_Skipped()
        {
            Converter converter = new Converter();
            Action act = () => GlobalState.LoadUpgradesFile(converter, Path.Combine(m_Folder.Path, "nothere.json"));

            act.Should().NotThrow();
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("C-14 - current behaviour: a non-string value in a rename section throws an InvalidCastException that propagates to Query.Converter.")]
        public void NonStringValue_Throws()
        {
            Action act = () => Load("{ Type: { ToNew: { 'A.Old': 1 } } }");
            act.Should().Throw<InvalidCastException>();
        }


        /***************************************************/
        /**** Several files                             ****/
        /***************************************************/

        [Test]
        [Description("C-15 - when two files of the same version define the same key, the file read last wins (order of Directory.GetFiles).")]
        public void SameKeyInTwoFiles_LastFileWins()
        {
            string first = m_Folder.WriteFile(Path.Combine("BHoMUpgrades", "v99.json"), "{ Type: { ToNew: { 'A.X': 'First', 'A.OnlyFirst': 'F' } } }");
            string second = m_Folder.WriteFile(Path.Combine("Other_Toolkit", "v99.json"), "{ Type: { ToNew: { 'A.X': 'Second', 'A.OnlySecond': 'S' } } }");

            Converter converter = new Converter();
            GlobalState.LoadUpgradesFile(converter, first);
            GlobalState.LoadUpgradesFile(converter, second);

            converter.ToNewType["A.X"].Should().Be("Second");
            converter.ToNewType.Keys.Should().Contain(new[] { "A.OnlyFirst", "A.OnlySecond" });
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("C-16a - the file pattern used by Query.Converter ('*' + version without the dot + '.json') matches files of other versions: " +
            "'0.0' matches v100.json and '1.0' would match a future v110.json.")]
        public void FilePattern_MatchesOtherVersions()
        {
            foreach (string name in new[] { "v00.json", "v10.json", "v100.json", "v110.json" })
                m_Folder.WriteFile(name, "{}");

            Matches("0.0").Should().BeEquivalentTo("v00.json", "v100.json");
            Matches("1.0").Should().BeEquivalentTo("v10.json", "v110.json");
            Matches("10.0").Should().BeEquivalentTo("v100.json");
        }

        /***************************************************/

        [Test]
        [Description("C-17a - Query.Converter searches the sub-folders of the upgrades folder.")]
        public void FilePattern_SearchesSubFolders()
        {
            m_Folder.WriteFile(Path.Combine("A", "B", "v99.json"), "{}");
            Directory.GetFiles(m_Folder.Path, "*99.json", SearchOption.AllDirectories).Should().HaveCount(1);
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private Converter Load(string json)
        {
            Converter converter = new Converter();
            GlobalState.LoadUpgradesFile(converter, m_Folder.WriteFile("v99.json", BsonDocument.Parse(json).ToJson()));
            return converter;
        }

        /***************************************************/

        // Same search as Query.Converter
        private string[] Matches(string version)
        {
            return Directory.GetFiles(m_Folder.Path, $"*{version.Replace(".", "")}.json", SearchOption.AllDirectories).Select(x => Path.GetFileName(x)).ToArray();
        }

        /***************************************************/

        private static System.Collections.Generic.KeyValuePair<string, string> Kvp(string key, string value)
        {
            return new System.Collections.Generic.KeyValuePair<string, string>(key, value);
        }


        /***************************************************/
        /**** Private Fields                            ****/
        /***************************************************/

        private TempFolder m_Folder;

        /***************************************************/
    }
}

