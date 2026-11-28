using System;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// How far one press of Left or Right turns the player in a scene, and how fast they
    /// turn while the key is held (round 111, the user's ask: a setting for how fast
    /// the arrow keys turn, left and right). Until
    /// this round both were fixed: fifteen degrees a press, sixty degrees a second held,
    /// and a third of each with Shift for fine work. The third stays the rule.
    /// </summary>
    public class ArrowTurnTests
    {
        private static float Degrees(float radians) => radians * 180f / (float)Math.PI;

        [Fact]
        public void UntilAPlayerChooses_ItTurnsAsItAlwaysDid()
        {
            var turn = new ArrowTurn();

            Assert.Equal(15f, Degrees(turn.StepRadians), 3);
            Assert.Equal(60f, Degrees(turn.RateRadiansPerSecond), 3);
            Assert.Equal(5f, Degrees(turn.FineStepRadians), 3);
            Assert.Equal(20f, Degrees(turn.FineRateRadiansPerSecond), 3);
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
            Assert.Equal(60f, Degrees(turn.RateRadiansPerSecond), 3);
        }

        [Fact]
        public void EachOfTheTwoIsTakenByItself()
        {
            var turn = new ArrowTurn();

            turn.Use(stepDegrees: "5", rateDegrees: "nonsense");

            Assert.Equal(5f, Degrees(turn.StepRadians), 3);
            Assert.Equal(60f, Degrees(turn.RateRadiansPerSecond), 3);
        }
    }
}
