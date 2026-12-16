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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Converter = BH.Engine.Versioning.Objects.Converter;

namespace BH.Tests.Engine.Versioning.Concurrency
{
    [Category(Categories.Integration)]
    [NonParallelizable]
    [Description("Test plan §Q - concurrency and caching. Races are non-deterministic: Q-02 to Q-04 are stress tests that warn (not fail) when a race is observed, " +
        "so they never make the suite flaky; Q-01 and Q-05 are deterministic.")]
    public class ConcurrencyTests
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
        /**** Deterministic                             ****/
        /***************************************************/

        [Test]
        [Description("Q-01 - upgrading dataset objects in parallel gives the same results as sequentially (ToNewVersion locks around the upgrade loop).")]
        public void ToNewVersion_ParallelEqualsSequential()
        {
            TestEnvironment.RequireDatasets();
            string file = Path.Combine(TestEnvironment.DatasetsFolder, "6.0", "Objects.json");
            if (!File.Exists(file))
                Assert.Inconclusive("No 6.0 objects dataset.");

            List<BsonDocument> docs = File.ReadAllLines(file).Where(x => !string.IsNullOrWhiteSpace(x)).Take(1000).Select(x => BsonDocument.Parse(x)).ToList();

            List<string> sequential = docs.Select(x => BH.Engine.Versioning.Convert.ToNewVersion(x)?.ToJson()).ToList();

            string[] parallel = new string[docs.Count];
            Parallel.For(0, docs.Count, new ParallelOptions { MaxDegreeOfParallelism = 8 }, i => parallel[i] = BH.Engine.Versioning.Convert.ToNewVersion(docs[i])?.ToJson());

            parallel.Should().Equal(sequential);
        }

        /***************************************************/

        [TestCase("DatasetToNewPaths", "m_DatasetToNewPaths")]
        [TestCase("DatasetToOldPaths", "m_DatasetToOldPaths")]
        [TestCase("DatasetToMessageForDeleted", "m_DatasetToMessageForDeleted")]
        [Category(Categories.KnownIssue)]
        [Description("Q-05 - current behaviour: each dataset query returns its cached dictionary itself, and that dictionary is writable, " +
            "so any caller could change the global dataset upgrades. The test does not modify anything: it only checks that the instance returned is the cache and is not read-only. " +
            "Expected: a read-only view of the cache (O-04, which checks that repeated calls return the same instance, still holds) or a copy (O-04 then has to change).")]
        public void DatasetDictionary_ReturnsWritableCache(string query, string cacheField)
        {
            object returned = typeof(BH.Engine.Versioning.Query).GetMethod(query).Invoke(null, null);

            returned.Should().BeSameAs(GlobalState.DatasetCache(cacheField), "the caller receives the cached instance itself");
            ((System.Collections.IDictionary)returned).IsReadOnly.Should().BeFalse("the cached instance can be written to by any caller");
        }


        /***************************************************/
        /**** Stress tests (warn on race)               ****/
        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("Q-02 - Query.Converter called concurrently for an uncached version: the cache is an unsynchronised Dictionary, so callers may throw or get different instances. The test runs 20 rounds of 16 simultaneous first calls and warns (rather than fails) when a call throws; different instances are not checked.")]
        public void Converter_ConcurrentFirstCalls()
        {
            List<string> races = new List<string>();
            for (int round = 0; round < 20; round++)
            {
                GlobalState.ResetConverters();
                ConcurrentBag<Converter> converters = new ConcurrentBag<Converter>();
                ConcurrentBag<Exception> exceptions = new ConcurrentBag<Exception>();

                RunTogether(16, i =>
                {
                    try { converters.Add(BH.Engine.Versioning.Query.Converter((i % 4) == 0 ? "5.0" : $"{5 + i % 3}.{i % 4}")); }
                    catch (Exception e) { exceptions.Add(e); }
                });

                if (exceptions.Any())
                    races.Add($"round {round}: {exceptions.First().GetType().Name}");
            }

            GlobalState.ResetConverters();
            if (races.Count > 0)
                Assert.Warn("Concurrent Query.Converter calls failed:\n" + string.Join("\n", races));
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("Q-03 - UpgradersToCall called concurrently for many new versions: unsynchronised static dictionary. The test runs 20 rounds of 16 simultaneous first calls on different versions and warns (rather than fails) when a call throws or returns a sequence that does not run from its source to the current version.")]
        public void UpgradersToCall_ConcurrentFirstCalls()
        {
            List<string> races = new List<string>();
            for (int round = 0; round < 20; round++)
            {
                GlobalState.ResetUpgradersToCall();
                ConcurrentBag<Exception> exceptions = new ConcurrentBag<Exception>();
                ConcurrentBag<string> wrong = new ConcurrentBag<string>();

                RunTogether(16, i =>
                {
                    string version = $"{3 + i % 7}.{i % 4}";
                    try
                    {
                        List<string> result = BH.Engine.Versioning.Query.UpgradersToCall(version);
                        if (result.FirstOrDefault() != version || result.Last() != TestEnvironment.CurrentVersion)
                            wrong.Add(version);
                    }
                    catch (Exception e) { exceptions.Add(e); }
                });

                if (exceptions.Any() || wrong.Any())
                    races.Add($"round {round}: {exceptions.Count} exceptions, {wrong.Count} wrong sequences");
            }

            GlobalState.ResetUpgradersToCall();
            if (races.Count > 0)
                Assert.Warn("Concurrent UpgradersToCall calls failed:\n" + string.Join("\n", races));
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("Q-04 - first concurrent calls to the dataset queries: the cache fields are assigned before being filled, so early callers may see partial dictionaries. The test runs 20 rounds of 8 simultaneous first calls to DatasetToNewPaths and warns (rather than fails) when a call throws or sees fewer entries than the complete dictionary.")]
        public void DatasetQueries_ConcurrentFirstCalls()
        {
            int full = BH.Engine.Versioning.Query.DatasetToNewPaths().Count;

            List<string> races = new List<string>();
            for (int round = 0; round < 20; round++)
            {
                GlobalState.ResetDatasetCaches();
                ConcurrentBag<int> counts = new ConcurrentBag<int>();
                ConcurrentBag<Exception> exceptions = new ConcurrentBag<Exception>();

                RunTogether(8, i =>
                {
                    try { counts.Add(BH.Engine.Versioning.Query.DatasetToNewPaths().Count); }
                    catch (Exception e) { exceptions.Add(e); }
                });

                if (exceptions.Any() || counts.Any(x => x != full))
                    races.Add($"round {round}: {exceptions.Count} exceptions, counts seen {string.Join(",", counts.Distinct())} instead of {full}");
            }

            GlobalState.ResetDatasetCaches();
            if (races.Count > 0)
                Assert.Warn("Concurrent dataset queries returned partial results:\n" + string.Join("\n", races));
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        // Starts all the actions at the same time to maximise the chance of a race.
        private static void RunTogether(int count, Action<int> action)
        {
            using (Barrier barrier = new Barrier(count))
            {
                Task[] tasks = Enumerable.Range(0, count)
                    .Select(i => Task.Factory.StartNew(() => { barrier.SignalAndWait(); action(i); }, TaskCreationOptions.LongRunning))
                    .ToArray();
                Task.WaitAll(tasks);
            }
        }

        /***************************************************/
    }
}

