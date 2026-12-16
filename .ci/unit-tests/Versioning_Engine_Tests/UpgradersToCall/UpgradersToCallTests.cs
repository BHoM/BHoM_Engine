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
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using static BH.Tests.Engine.Versioning.Helpers.TestEnvironment;

namespace BH.Tests.Engine.Versioning.UpgradersToCall
{
    [Category(Categories.Unit)]
    [NonParallelizable]
    [Description("Test plan §B - Query.UpgradersToCall. Expectations are computed relative to the current BHoM version.")]
    public class UpgradersToCallTests
    {
        /***************************************************/
        /**** Setup                                     ****/
        /***************************************************/

        [SetUp]
        [Description("Empties the UpgradersToCall cache, since errors are only recorded the first time a version is computed, and clears the recorded events.")]
        public void SetUp()
        {
            // Errors are only recorded the first time a version is computed, so start each test from an empty cache
            GlobalState.ResetUpgradersToCall();
            Events.Clear();
        }

        /***************************************************/

        [TearDown]
        [Description("Empties the UpgradersToCall cache again, so that other tests start from a cache without these results.")]
        public void TearDown()
        {
            GlobalState.ResetUpgradersToCall();
        }


        /***************************************************/
        /**** Past source versions                      ****/
        /***************************************************/

        // Sources are hard-coded past versions, which never change. Only the tail of the
        // sequence (up to the current version) moves, and the AllVersionsFrom oracle covers it.

        [Test]
        [Description("B-02 - a source in the middle of a major starts at its own minor, finishes that major (up to x.3), then continues from the next major.")]
        public void MidMajorStart_StartsAtSourceMinor()
        {
            List<string> result = BH.Engine.Versioning.Query.UpgradersToCall("8.2");

            result.Should().StartWith(new[] { "8.2", "8.3", "9.0" });
            result.Should().Equal(AllVersionsFrom(8, 2));
        }

        /***************************************************/

        [Test]
        [Description("B-03 - the oldest version that can be upgraded goes through every upgrader up to the current version.")]
        public void OldestSupportedVersion_ContainsEveryVersionUpToCurrent()
        {
            List<string> result = BH.Engine.Versioning.Query.UpgradersToCall("3.3");

            result.First().Should().Be("3.3");
            result.Should().Equal(AllVersionsFrom(3, 3));
        }

        /***************************************************/

        [Test]
        [Description("B-05 - the upgrader of the source version itself is part of the sequence, since it upgrades documents saved with that version.")]
        public void SourceIsInclusive()
        {
            List<string> result = BH.Engine.Versioning.Query.UpgradersToCall("9.3");

            result.First().Should().Be("9.3");
            result.Should().Equal(AllVersionsFrom(9, 3));
        }

        /***************************************************/

        [Test]
        [Description("B-08 - a minor above 3, which no BHoM version has, gets nothing from its own major; the sequence starts at the next major.")]
        public void MinorAboveThreeOnOldMajor_SkipsToNextMajor()
        {
            List<string> result = BH.Engine.Versioning.Query.UpgradersToCall("8.5");

            result.Should().NotContain(x => x.StartsWith("8."));
            result.First().Should().Be("9.0");
            result.Should().Equal(AllVersionsFrom(9, 0));
        }


        /***************************************************/
        /**** Sources relative to the current version   ****/
        /***************************************************/

        // Sources and expectations are computed from the current version, never hard-coded,
        // so these tests keep checking what their name says when the BHoM version moves on.

        [Test]
        [Description("B-01 - the only case where both the start (source minor) and the end (current minor) apply to the same major. " +
            "When the current version is X.0, the source is the current version and this is the same check as B-04.")]
        public void SourceInCurrentMajor_ListsMinorsUpToCurrent()
        {
            List<string> result = BH.Engine.Versioning.Query.UpgradersToCall($"{CurrentMajor}.0");

            result.Should().Equal(Minors(CurrentMajor, 0, CurrentMinor));
        }

        /***************************************************/

        [Test]
        [Description("B-16 - crossing from the previous major into the current one.")]
        public void SourceInPreviousMajor_ListsItsMinorsThenCurrentMajor()
        {
            List<string> result = BH.Engine.Versioning.Query.UpgradersToCall($"{CurrentMajor - 1}.0");

            result.Should().Equal(Minors(CurrentMajor - 1, 0, 3).Concat(Minors(CurrentMajor, 0, CurrentMinor)));
        }

        /***************************************************/

        [Test]
        [Description("B-04 - by design, the current version upgrader is re-applied (alpha builds). A document saved with the current version gets exactly one upgrader: that of the current version.")]
        public void SourceIsCurrent_ReturnsCurrentOnly()
        {
            BH.Engine.Versioning.Query.UpgradersToCall(CurrentVersion).Should().Equal(CurrentVersion);
        }

        /***************************************************/

        [Test]
        [Description("B-06 - a document saved by a newer major than the current one gets no upgrader.")]
        public void FutureMajor_ReturnsEmpty()
        {
            BH.Engine.Versioning.Query.UpgradersToCall($"{CurrentMajor + 1}.0").Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("B-07 - a document saved by a newer minor of the current major gets no upgrader.")]
        public void FutureMinorOfCurrentMajor_ReturnsEmpty()
        {
            BH.Engine.Versioning.Query.UpgradersToCall($"{CurrentMajor}.{CurrentMinor + 1}").Should().BeEmpty();
        }


        /***************************************************/
        /**** Invalid versions (suspected defects §4-3) ****/
        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("B-09 - current behaviour: an error is recorded and the sequence starts at 0.0. " +
            "Unversioned documents therefore record an error and go through every upgrader.")]
        public void EmptyVersion_RecordsErrorAndStartsAtZero()
        {
            List<string> result = BH.Engine.Versioning.Query.UpgradersToCall("");

            Events.Errors().Should().ContainSingle(x => x.Message.Contains("Version provided doesn't fit the format <Major>.<Minor>"));
            result.Should().StartWith(new[] { "0.0", "0.1", "0.2", "0.3", "1.0" });
            result.Should().Equal(AllVersionsFrom(0, 0));
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("B-10 - current behaviour: a three-part version is rejected like an empty one.")]
        public void ThreePartVersion_RecordsErrorAndStartsAtZero()
        {
            List<string> result = BH.Engine.Versioning.Query.UpgradersToCall("9.3.1");

            Events.Errors().Should().ContainSingle(x => x.Message.Contains("Version provided doesn't fit the format <Major>.<Minor>"));
            result.Should().Equal(AllVersionsFrom(0, 0));
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("B-11 - current behaviour: non-numeric parts are silently parsed as 0, no error recorded.")]
        public void NonNumericVersion_SilentlyTreatedAsZero()
        {
            List<string> result = BH.Engine.Versioning.Query.UpgradersToCall("abc.def");

            Events.Errors().Should().BeEmpty();
            result.Should().Equal(AllVersionsFrom(0, 0));
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("B-12 - current behaviour: a non-numeric minor is silently parsed as 0, no error recorded.")]
        public void PartiallyNumericVersion_SilentlyTreatedAsMinorZero()
        {
            List<string> result = BH.Engine.Versioning.Query.UpgradersToCall("9.x");

            Events.Errors().Should().BeEmpty();
            result.Should().Equal(AllVersionsFrom(9, 0));
        }

        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("B-13 - current behaviour: null is used as a dictionary key and throws.")]
        public void NullVersion_Throws()
        {
            Action act = () => BH.Engine.Versioning.Query.UpgradersToCall(null);
            act.Should().Throw<ArgumentNullException>();
        }


        /***************************************************/
        /**** Caching                                   ****/
        /***************************************************/

        [Test]
        [Category(Categories.KnownIssue)]
        [Description("B-14 - current behaviour: the cached list is returned by reference, so a caller mutating it affects later callers.")]
        public void Caching_ReturnsSharedMutableInstance()
        {
            List<string> first = BH.Engine.Versioning.Query.UpgradersToCall("5.0");
            List<string> second = BH.Engine.Versioning.Query.UpgradersToCall("5.0");
            second.Should().BeSameAs(first);

            first.Add("mutated");
            BH.Engine.Versioning.Query.UpgradersToCall("5.0").Should().Contain("mutated");
        }

        /***************************************************/

        [Test]
        [Description("B-17 - errors are only recorded the first time an invalid version is computed.")]
        public void Caching_InvalidVersionErrorRecordedOnce()
        {
            BH.Engine.Versioning.Query.UpgradersToCall("");
            Events.Clear();
            BH.Engine.Versioning.Query.UpgradersToCall("");
            Events.Errors().Should().BeEmpty();
        }

        /***************************************************/

        [Test]
        [Description("B-15 - for every valid source version, the sequence is non-empty, has no duplicates, and only contains minors 0 to 3 (the only minors BHoM releases).")]
        public void AllSequences_OnlyContainMinorsZeroToThree()
        {
            foreach (string source in AllVersionsFrom(3, 0))
            {
                List<string> result = BH.Engine.Versioning.Query.UpgradersToCall(source);
                result.Should().NotBeEmpty($"{source} is not a future version");
                result.Should().OnlyContain(x => System.Text.RegularExpressions.Regex.IsMatch(x, @"^\d+\.[0-3]$"), $"sequence from {source}");
                result.Should().OnlyHaveUniqueItems();
            }
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        // Reference oracle: every version M.m (m in 0..3) between the source and the current version, both inclusive.
        // Written as a filter rather than a loop so it does not mirror the implementation.
        private static IEnumerable<string> AllVersionsFrom(int major, int minor)
        {
            return Enumerable.Range(0, CurrentMajor + 1)
                .SelectMany(x => Enumerable.Range(0, 4).Select(m => new int[] { x, m }))
                .Where(x => x[0] < CurrentMajor || (x[0] == CurrentMajor && x[1] <= CurrentMinor))
                .Where(x => x[0] > major || (x[0] == major && x[1] >= minor))
                .Select(x => $"{x[0]}.{x[1]}");
        }

        /***************************************************/

        // Every version M.m with m between the given minors, both inclusive.
        private static IEnumerable<string> Minors(int major, int firstMinor, int lastMinor)
        {
            return Enumerable.Range(firstMinor, lastMinor - firstMinor + 1).Select(m => $"{major}.{m}");
        }

        /***************************************************/
    }
}

