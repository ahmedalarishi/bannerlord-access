using System;
using System.Globalization;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// How far one press of Left or Right turns the player in a scene, and how fast they
    /// turn while the key is held (round 111, the user's ask; two rows of the options
    /// screen). The numbers were constants of the mission behavior until then: fifteen
    /// degrees a press and sixty degrees a second, with a third of each while Shift is
    /// held for fine work. The third stays the rule for whatever is chosen.
    ///
    /// One of these lives as long as the game runs. The options store hands it a change
    /// at once, and the mission behavior reads it at every press, so a change on the
    /// options screen holds from the next press on.
    ///
    /// Up and Down (the tilt) are not part of it: the user asked for left and right.
    /// </summary>
    internal sealed class ArrowTurn
    {
        /// <summary>The values as the options table stores them: whole degrees, as text.</summary>
        public const string DefaultStepDegrees = "15";

        /// <summary>A half turn in a second: the owner's word (round 174).</summary>
        public const string DefaultRateDegrees = "180";

        /// <summary>With Shift held: this share of the step and of the rate.</summary>
        public const float FineShare = 1f / 3f;

        public ArrowTurn()
        {
            StepRadians = Radians(DefaultStepDegrees, 0f);
            RateRadiansPerSecond = Radians(DefaultRateDegrees, 0f);
        }

        /// <summary>One press.</summary>
        public float StepRadians { get; private set; }

        /// <summary>Held, per second.</summary>
        public float RateRadiansPerSecond { get; private set; }

        public float FineStepRadians => StepRadians * FineShare;

        public float FineRateRadiansPerSecond => RateRadiansPerSecond * FineShare;

        /// <summary>
        /// Takes up the chosen degrees. A text that is no number above zero leaves the
        /// default for that one; each of the two is taken by itself.
        /// </summary>
        public void Use(string? stepDegrees, string? rateDegrees)
        {
            StepRadians = Radians(stepDegrees, Radians(DefaultStepDegrees, 0f));
            RateRadiansPerSecond = Radians(rateDegrees, Radians(DefaultRateDegrees, 0f));
        }

        private static float Radians(string? degrees, float otherwise)
        {
            return int.TryParse(degrees, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) && value > 0
                ? (float)(value * Math.PI / 180.0)
                : otherwise;
        }
    }
}
