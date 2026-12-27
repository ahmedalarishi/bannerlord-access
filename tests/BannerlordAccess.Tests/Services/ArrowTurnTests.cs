using System;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// How far one press of Left or Right turns the player in a scene, and how fast they
    /// turn while the key is held (round 111): a setting for each, and a third of what is
    /// chosen with Shift, for fine work. Until a player chooses, fifteen degrees a press and
    /// a half turn in a second (the owner's word in round 174).
    /// </summary>
    public class ArrowTurnTests
    {
        private static float Degrees(float radians) => radians * 180f / (float)Math.PI;

        [Fact]
        public void UntilAPlayerChooses_ItTurnsFifteenDegreesAPress_AndAHalfTurnInASecond()
        {
            var turn = new ArrowTurn();

            Assert.Equal(15f, Degrees(turn.StepRadians), 3);
            Assert.Equal(180f, Degrees(turn.RateRadiansPerSecond), 3);
            Assert.Equal(5f, Degrees(turn.FineStepRadians), 3);
            Assert.Equal(60f, Degrees(turn.FineRateRadiansPerSecond), 3);
        }

        [Fact]
        public void TheChosenDegreesAreTakenUp_AndTheFineTurnIsAThirdOfThem()
        {
            var turn = new ArrowTurn();

            turn.Use(stepDegrees: "30", rateDegrees: "120");

            Assert.Equal(30f, Degrees(turn.StepRadians), 3);
            Assert.Equal(120f, Degrees(turn.RateRadiansPerSecond), 3);
            Assert.Equal(10f, Degrees(turn.FineStepRadians), 3);
            Assert.Equal(40f, Degrees(turn.FineRateRadiansPerSecond), 3);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("fast")]
        [InlineData("0")]
        [InlineData("-15")]
        public void WhatIsNoNumberOfDegrees_LeavesTheDefault(string? text)
        {
            var turn = new ArrowTurn();

            turn.Use(text, text);

            Assert.Equal(15f, Degrees(turn.StepRadians), 3);
            Assert.Equal(180f, Degrees(turn.RateRadiansPerSecond), 3);
        }

        [Fact]
        public void EachOfTheTwoIsTakenByItself()
        {
            var turn = new ArrowTurn();

            turn.Use(stepDegrees: "5", rateDegrees: "nonsense");

            Assert.Equal(5f, Degrees(turn.StepRadians), 3);
            Assert.Equal(180f, Degrees(turn.RateRadiansPerSecond), 3);
        }
    }
}
