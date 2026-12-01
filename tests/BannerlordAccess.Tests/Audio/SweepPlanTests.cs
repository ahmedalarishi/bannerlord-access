using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The order of a sweep (round 111, step 3 of the sound engine: "what is around you").
    /// A sweep plays the things of one kind one at a time, because two like sounds at
    /// once merge into one in the middle (what the two mods studied in round 99 found by
    /// ear). The order is a second sign of where a thing is, beside where its sound
    /// comes from:
    ///  - first what is ahead of the listener and beside them, from left to right;
    ///  - then, after a pause, what is behind them, from left to right again.
    /// Behind begins where the spoken directions begin to say "behind you", as it does
    /// for the path beacon. Only the nearest few are played; the line afterwards says
    /// how many there were.
    /// </summary>
    public class SweepPlanTests
    {
        private static readonly ListenerPose HeadingNorth = new ListenerPose(0f, 0f, 0f, 0f, 1f);

        /// <summary>A thing by its bearing: degrees clockwise from where the listener heads, and its distance.</summary>
        private static SweepThing At(string id, double degrees, double meters, ListenerPose? listener = null)
        {
            ListenerPose pose = listener ?? HeadingNorth;
            double heading = Math.Atan2(pose.HeadingX, pose.HeadingY);
            double radians = heading + degrees * Math.PI / 180.0;
            return new SweepThing(id, pose.X + (float)(Math.Sin(radians) * meters), pose.Y + (float)(Math.Cos(radians) * meters), pose.Z);
        }

        private static SweepPlan Plan(params SweepThing[] things) => SweepPlan.Make(new SweepScene("Neutral", HeadingNorth, things));

        [Fact]
        public void ThingsArePlayedFromLeftToRight_WhateverOrderTheyCameIn()
        {
            SweepPlan plan = Plan(At("right", 75, 6), At("ahead", 0, 6), At("left", -80, 6));

            Assert.Equal(new[] { "left", "ahead", "right" }, plan.Ahead);
            Assert.Empty(plan.Behind);
            Assert.Equal(3, plan.Count);
            Assert.Equal(3, plan.Total);
        }

        [Fact]
        public void WhatIsBehindComesLast_FromLeftToRightAgain()
        {
            SweepPlan plan = Plan(
                At("behind right", 150, 6), At("ahead right", 40, 6), At("behind left", -150, 6), At("ahead left", -40, 6), At("behind", 180, 6));

            Assert.Equal(new[] { "ahead left", "ahead right" }, plan.Ahead);
            Assert.Equal(new[] { "behind left", "behind", "behind right" }, plan.Behind);
        }

        [Fact]
        public void BehindBeginsWhereTheSpokenDirectionsSayBehindYou()
        {
            SweepPlan plan = Plan(
                At("just beside", NavBearingComposer.SideMaxDegrees - 1, 6),
                At("just behind", NavBearingComposer.SideMaxDegrees + 1, 6),
                At("just beside on the left", -(NavBearingComposer.SideMaxDegrees - 1), 6),
                At("just behind on the left", -(NavBearingComposer.SideMaxDegrees + 1), 6));

            Assert.Equal(new[] { "just beside on the left", "just beside" }, plan.Ahead);
            Assert.Equal(new[] { "just behind on the left", "just behind" }, plan.Behind);
        }

        [Fact]
        public void LeftToRightIsHowFarToTheSideAThingIs_SoStraightLeftComesBeforeLeftAndALittleBehind()
        {
            // What the ears get is how far to one side a sound is. Straight to the left
            // is the leftmost a sound can be; a thing a little behind that line is less
            // far to the side, as one a little ahead of it is.
            SweepPlan plan = Plan(At("left and a little behind", -110, 6), At("straight left", -90, 6), At("left and a little ahead", -60, 6));

            Assert.Equal("straight left", plan.Ahead[0]);
        }

        [Fact]
        public void OfTwoThingsEquallyFarToTheSide_TheNearerComesFirst()
        {
            SweepPlan plan = Plan(At("far", 30, 20), At("near", 30, 4));

            Assert.Equal(new[] { "near", "far" }, plan.Ahead);
        }

        [Fact]
        public void TwoThingsInAlmostOneDirection_CountAsEquallyFarToTheSide_AndTheNearerComesFirst()
        {
            // People in a doorway: a hundredth of a degree must not decide who is played first.
            SweepPlan plan = Plan(At("far, a hair to the left", 29.99, 20), At("near", 30, 4));

            Assert.Equal(new[] { "near", "far, a hair to the left" }, plan.Ahead);
        }

        [Fact]
        public void OnlyTheNearestTwelveArePlayed_AndThePlanKnowsHowManyThereWere()
        {
            // Twenty things in a row ahead, the nearer the further to the right.
            SweepThing[] things = Enumerable.Range(0, 20).Select(i => At("t" + i, 80 - 8 * i, 5 + 2 * i)).ToArray();

            SweepPlan plan = Plan(things);

            Assert.Equal(SweepPlan.MostThings, plan.Count);
            Assert.Equal(12, SweepPlan.MostThings);
            Assert.Equal(20, plan.Total);
            Assert.All(plan.Ahead.Concat(plan.Behind), id => Assert.True(int.Parse(id.Substring(1)) < 12, id + " is not among the nearest twelve"));

            // And those twelve from left to right: the farthest of them is the leftmost.
            Assert.Equal("t11", plan.Ahead[0]);
        }

        [Fact]
        public void TheListenersHeadingCounts_NotTheWorldsNorth()
        {
            var headingEast = new ListenerPose(5f, 5f, 0f, 1f, 0f);
            var things = new[]
            {
                new SweepThing("north of them", 5f, 11f, 0f),  // to the left of someone heading east
                new SweepThing("south of them", 5f, -1f, 0f),  // to the right
                new SweepThing("west of them", -1f, 5f, 0f),   // behind
            };

            SweepPlan plan = SweepPlan.Make(new SweepScene("Objects", headingEast, things));

            Assert.Equal(new[] { "north of them", "south of them" }, plan.Ahead);
            Assert.Equal(new[] { "west of them" }, plan.Behind);
        }

        [Fact]
        public void AThingOnTheListenersOwnSpot_IsNotBehind_AndIsInTheMiddle()
        {
            SweepPlan plan = Plan(At("right", 60, 5), new SweepThing("here", 0f, 0f, 0f), At("left", -60, 5));

            Assert.Equal(new[] { "left", "here", "right" }, plan.Ahead);
        }

        [Fact]
        public void AThingAboveOrBelowIsOrderedByWhereItIsOnTheGround()
        {
            var up = new SweepThing("upstairs on the left", -4f, 4f, 6f);

            SweepPlan plan = Plan(At("right", 45, 5), up);

            Assert.Equal(new[] { "upstairs on the left", "right" }, plan.Ahead);
        }

        [Fact]
        public void AThingThatIsNoPlace_IsLeftOut_AndNotCounted()
        {
            SweepPlan plan = Plan(At("real", 10, 5), new SweepThing("nowhere", float.NaN, 0f, 0f));

            Assert.Equal(new[] { "real" }, plan.Ahead);
            Assert.Equal(1, plan.Total);
        }

        [Fact]
        public void WithAHeadingThatIsNoDirection_ThereIsNothingToPlay()
        {
            var nowhere = new ListenerPose(0f, 0f, 0f, 0f, 0f);

            SweepPlan plan = SweepPlan.Make(new SweepScene("Neutral", nowhere, new[] { new SweepThing("a", 1f, 1f, 0f) }));

            Assert.Equal(0, plan.Count);
        }

        [Fact]
        public void TheSameSceneGivesTheSameOrderEveryTime_EvenForThingsOnOneSpot()
        {
            var twins = new[] { new SweepThing("b", 3f, 3f, 0f), new SweepThing("a", 3f, 3f, 0f) };

            Assert.Equal(new[] { "a", "b" }, SweepPlan.Make(new SweepScene("Items", HeadingNorth, twins)).Ahead);
            Assert.Equal(new[] { "a", "b" }, SweepPlan.Make(new SweepScene("Items", HeadingNorth, twins.Reverse().ToArray())).Ahead);
        }

        // ---- the line said after the sounds ---------------------------------------------------------

        [Fact]
        public void TheLineNamesTheKindAndTheCount_InTheWordsOfTheCategoryLine()
        {
            Assert.Equal("Neutral: 3 targets.", Plan(At("a", -40, 5), At("b", 0, 5), At("c", 40, 5)).Line);
            Assert.Equal("Neutral: 1 target.", Plan(At("a", 10, 5)).Line);
        }

        [Fact]
        public void TheLineSaysHowManyAreBehind_WhenAnyAre()
        {
            Assert.Equal(
                "Neutral: 5 targets, 2 of them behind you.",
                Plan(At("a", -40, 5), At("b", 0, 5), At("c", 40, 5), At("d", 150, 5), At("e", -170, 5)).Line);
            Assert.Equal("Neutral: 2 targets, 1 of them behind you.", Plan(At("a", 0, 5), At("b", 180, 5)).Line);
        }

        [Fact]
        public void TheLineSaysSo_WhenAllOfThemAreBehind()
        {
            Assert.Equal("Neutral: 2 targets, both behind you.", Plan(At("a", 150, 5), At("b", -150, 5)).Line);
            Assert.Equal("Neutral: 3 targets, all behind you.", Plan(At("a", 150, 5), At("b", -150, 5), At("c", 180, 5)).Line);
            Assert.Equal("Neutral: 1 target, behind you.", Plan(At("a", 170, 5)).Line);
        }

        [Fact]
        public void TheLineSaysWhenOnlyTheNearestWerePlayed()
        {
            var things = new List<SweepThing>();
            for (int i = 0; i < 23; i++)
            {
                things.Add(At("t" + i, i < 4 ? 160 : -60 + 5 * i, 3 + i)); // the four nearest are behind
            }

            SweepPlan plan = Plan(things.ToArray());

            Assert.Equal("Neutral: the nearest 12 of 23 targets, 4 of them behind you.", plan.Line);
        }

        [Fact]
        public void WithNothingToPlay_TheLineSaysNone()
        {
            Assert.Equal("Neutral: no targets.", Plan().Line);
        }
    }
}
