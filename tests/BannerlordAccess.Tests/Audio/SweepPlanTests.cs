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
    /// A sweep plays things one at a time, because two like sounds at once merge into one
    /// in the middle (what the two mods studied in round 99 found by ear). The order is a
    /// second sign of where a thing is, beside where its sound comes from:
    ///  - first what is ahead of the listener and beside them, from left to right;
    ///  - then, after a pause, what is behind them, from left to right again.
    /// Behind begins where the spoken directions begin to say "behind you", as it does
    /// for the path beacon. Only a few are played; the line afterwards says how many
    /// there were.
    ///
    /// Since round 121 a sweep can be of everything around the player. Then each kind
    /// (<see cref="SweepKind"/>) keeps places for its nearest, so that a room full of
    /// chairs does not hide the one enemy in it, and the line counts the kinds.
    /// </summary>
    public class SweepPlanTests
    {
        private static readonly ListenerPose HeadingNorth = new ListenerPose(0f, 0f, 0f, 0f, 1f);

        /// <summary>A thing by its bearing: degrees clockwise from where the listener heads, and its distance.</summary>
        private static SweepThing At(string id, double degrees, double meters) => At(SweepKind.Neutral, id, degrees, meters);

        private static SweepThing At(SweepKind kind, string id, double degrees, double meters)
        {
            double radians = degrees * Math.PI / 180.0;
            return new SweepThing(id, kind, (float)(Math.Sin(radians) * meters), (float)(Math.Cos(radians) * meters), 0f);
        }

        /// <summary>So many things of one kind, side by side ahead, the first at this distance and each a meter farther.</summary>
        private static IEnumerable<SweepThing> Some(SweepKind kind, int count, double nearest)
        {
            return Enumerable.Range(0, count).Select(i => At(kind, $"{kind.Words(1)} {i}", -60 + 5 * i, nearest + i));
        }

        /// <summary>A sweep of one category.</summary>
        private static SweepPlan Plan(params SweepThing[] things) => SweepPlan.Make(new SweepScene("Neutral", HeadingNorth, things));

        /// <summary>A sweep of everything around the listener.</summary>
        private static SweepPlan PlanAll(params SweepThing[] things) => SweepPlan.Make(new SweepScene(null, HeadingNorth, things));

        /// <summary>How many of a kind a plan plays.</summary>
        private static int Played(SweepPlan plan, SweepKind kind)
        {
            return plan.Ahead.Concat(plan.Behind).Count(id => id.StartsWith(kind.Words(1), StringComparison.Ordinal));
        }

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
                new SweepThing("north of them", SweepKind.Thing, 5f, 11f, 0f),  // to the left of someone heading east
                new SweepThing("south of them", SweepKind.Thing, 5f, -1f, 0f),  // to the right
                new SweepThing("west of them", SweepKind.Thing, -1f, 5f, 0f),   // behind
            };

            SweepPlan plan = SweepPlan.Make(new SweepScene("Objects", headingEast, things));

            Assert.Equal(new[] { "north of them", "south of them" }, plan.Ahead);
            Assert.Equal(new[] { "west of them" }, plan.Behind);
        }

        [Fact]
        public void AThingOnTheListenersOwnSpot_IsNotBehind_AndIsInTheMiddle()
        {
            SweepPlan plan = Plan(At("right", 60, 5), new SweepThing("here", SweepKind.Neutral, 0f, 0f, 0f), At("left", -60, 5));

            Assert.Equal(new[] { "left", "here", "right" }, plan.Ahead);
        }

        [Fact]
        public void AThingAboveOrBelowIsOrderedByWhereItIsOnTheGround()
        {
            var up = new SweepThing("upstairs on the left", SweepKind.Neutral, -4f, 4f, 6f);

            SweepPlan plan = Plan(At("right", 45, 5), up);

            Assert.Equal(new[] { "upstairs on the left", "right" }, plan.Ahead);
        }

        [Fact]
        public void AThingThatIsNoPlace_IsLeftOut_AndNotCounted()
        {
            SweepPlan plan = Plan(At("real", 10, 5), new SweepThing("nowhere", SweepKind.Neutral, float.NaN, 0f, 0f));

            Assert.Equal(new[] { "real" }, plan.Ahead);
            Assert.Equal(1, plan.Total);
        }

        [Fact]
        public void WithAHeadingThatIsNoDirection_ThereIsNothingToPlay()
        {
            var nowhere = new ListenerPose(0f, 0f, 0f, 0f, 0f);

            SweepPlan plan = SweepPlan.Make(new SweepScene("Neutral", nowhere, new[] { new SweepThing("a", SweepKind.Neutral, 1f, 1f, 0f) }));

            Assert.Equal(0, plan.Count);
        }

        [Fact]
        public void TheSameSceneGivesTheSameOrderEveryTime_EvenForThingsOnOneSpot()
        {
            var twins = new[] { new SweepThing("b", SweepKind.Thing, 3f, 3f, 0f), new SweepThing("a", SweepKind.Thing, 3f, 3f, 0f) };

            Assert.Equal(new[] { "a", "b" }, SweepPlan.Make(new SweepScene("Items", HeadingNorth, twins)).Ahead);
            Assert.Equal(new[] { "a", "b" }, SweepPlan.Make(new SweepScene("Items", HeadingNorth, twins.Reverse().ToArray())).Ahead);
        }

        // ---- everything around the listener (round 121) ----------------------------------------------

        [Fact]
        public void EachKindKeepsThreePlacesForItsNearest_AndTheOthersGoToWhateverIsNearest()
        {
            // A tavern: fourteen seats close by, five people farther off, two enemies at the door.
            SweepPlan plan = PlanAll(
                Some(SweepKind.Thing, 14, nearest: 2)
                    .Concat(Some(SweepKind.Neutral, 5, nearest: 20))
                    .Concat(Some(SweepKind.Hostile, 2, nearest: 40))
                    .ToArray());

            Assert.Equal(SweepPlan.MostThings, plan.Count);
            Assert.Equal(21, plan.Total);
            Assert.Equal(3, SweepPlan.KeptForEachKind);
            Assert.Equal(2, Played(plan, SweepKind.Hostile)); // both of them, the farthest of all
            Assert.Equal(3, Played(plan, SweepKind.Neutral)); // their three places
            Assert.Equal(7, Played(plan, SweepKind.Thing));   // three places, and the four left over
            Assert.Contains("neutral 2", plan.Ahead);         // the nearest of their kind, not any three
            Assert.DoesNotContain("neutral 3", plan.Ahead);
            Assert.Contains("thing 6", plan.Ahead);
            Assert.DoesNotContain("thing 7", plan.Ahead);
        }

        [Fact]
        public void EveryKindCanHaveItsPlacesAtOnce()
        {
            Assert.True(SweepKind.All.Count * SweepPlan.KeptForEachKind <= SweepPlan.MostThings);
        }

        [Fact]
        public void AKindByItselfGetsAllThePlaces()
        {
            SweepPlan plan = PlanAll(Some(SweepKind.Hostile, 20, nearest: 5).ToArray());

            Assert.Equal(12, Played(plan, SweepKind.Hostile));
            Assert.Contains("hostile 11", plan.Ahead);
            Assert.DoesNotContain("hostile 12", plan.Ahead);
        }

        [Fact]
        public void TheKindsAreMixedInOneOrder_FromLeftToRight()
        {
            SweepPlan plan = PlanAll(
                At(SweepKind.Thing, "door", 50, 6), At(SweepKind.Hostile, "looter", -50, 6), At(SweepKind.Neutral, "guard", 0, 6),
                At(SweepKind.Friendly, "companion", 160, 3));

            Assert.Equal(new[] { "looter", "guard", "door" }, plan.Ahead);
            Assert.Equal(new[] { "companion" }, plan.Behind);
        }

        [Fact]
        public void AThingOnAPersonsOwnSpot_IsTheirs_AndIsNotPlayedOrCountedBesideThem()
        {
            // The marker over someone with a quest stands where they stand.
            SweepPlan plan = PlanAll(
                At(SweepKind.Neutral, "headman", 20, 6),
                At(SweepKind.Thing, "the marker over the headman", 20, 6),
                At(SweepKind.Thing, "the seat under the headman", 20, 6.4),
                At(SweepKind.Thing, "the door beside the headman", 20, 7));

            Assert.Equal(new[] { "headman", "the door beside the headman" }, plan.Ahead);
            Assert.Equal("1 neutral, 1 thing.", plan.Line);
        }

        [Fact]
        public void TwoPeopleOnOneSpot_AreTwoPeople_AndTwoThingsTwoThings()
        {
            SweepPlan plan = PlanAll(
                At(SweepKind.Neutral, "one", 0, 6), At(SweepKind.Friendly, "other", 0, 6),
                At(SweepKind.Thing, "sword", 40, 6), At(SweepKind.Thing, "shield", 40, 6));

            Assert.Equal(4, plan.Count);
        }

        [Fact]
        public void APersonOneFloorUp_DoesNotHideTheThingBelowThem()
        {
            SweepPlan plan = PlanAll(
                new SweepThing("person upstairs", SweepKind.Neutral, 3f, 3f, 4f),
                new SweepThing("door", SweepKind.Thing, 3f, 3f, 0f));

            Assert.Equal(2, plan.Count);
        }

        // ---- the line said after the sounds ---------------------------------------------------------

        [Fact]
        public void AfterASweepOfEverything_TheLineCountsWhatWasPlayed_KindByKind()
        {
            Assert.Equal(
                "1 hostile, 2 friendly, 3 neutral, 2 things.",
                PlanAll(
                    Some(SweepKind.Thing, 2, nearest: 3)
                        .Concat(Some(SweepKind.Neutral, 3, nearest: 10))
                        .Concat(Some(SweepKind.Friendly, 2, nearest: 20))
                        .Concat(Some(SweepKind.Hostile, 1, nearest: 30))
                        .ToArray()).Line);
            Assert.Equal("1 thing.", PlanAll(At(SweepKind.Thing, "door", 0, 5)).Line);
        }

        [Fact]
        public void AndHowManyOfThemAreBehind()
        {
            SweepThing ahead = At(SweepKind.Neutral, "a", 10, 5);
            SweepThing behind = At(SweepKind.Hostile, "b", 170, 5);
            SweepThing alsoBehind = At(SweepKind.Thing, "c", -170, 5);

            Assert.Equal("1 hostile, 1 neutral. 1 of them behind you.", PlanAll(ahead, behind).Line);
            Assert.Equal("1 hostile, 1 neutral, 1 thing. 2 of them behind you.", PlanAll(ahead, behind, alsoBehind).Line);
            Assert.Equal("1 hostile, 1 thing, both behind you.", PlanAll(behind, alsoBehind).Line);
            Assert.Equal("1 hostile, behind you.", PlanAll(behind).Line);
        }

        [Fact]
        public void AndOfHowManyTheyAre_WhenNotAllWerePlayed()
        {
            SweepThing[] seats = Some(SweepKind.Thing, 20, nearest: 3).ToArray();
            SweepThing enemy = At(SweepKind.Hostile, "enemy", 175, 50);

            Assert.Equal("12 things. 12 of 20 targets.", PlanAll(seats).Line);
            Assert.Equal("1 hostile, 11 things. 12 of 21 targets, 1 of them behind you.", PlanAll(seats.Append(enemy).ToArray()).Line);
        }

        [Fact]
        public void WithNothingAroundAtAll_TheLineSaysThat()
        {
            Assert.Equal("No targets.", PlanAll().Line);
        }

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
