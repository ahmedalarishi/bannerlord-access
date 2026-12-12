using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Audio
{
    /// <summary>Which way a cue's pitch moves: the plan's code for height.</summary>
    internal enum CueGlide
    {
        Falling = -1,
        Level = 0,
        Rising = 1,
    }

    /// <summary>
    /// A place as a cue says it: where the device puts the sound, and which version of the
    /// cue plays. Made by <see cref="Placement.Place"/>.
    /// </summary>
    internal readonly struct PlacedCue
    {
        public PlacedCue(SoundPlacement sound, int darkness, CueGlide glide, int lowering, float periodSeconds, float rearness, float meters)
        {
            IsValid = true;
            Sound = sound;
            Darkness = darkness;
            Glide = glide;
            Lowering = lowering;
            PeriodSeconds = periodSeconds;
            Rearness = rearness;
            Meters = meters;
        }

        /// <summary>False for a place that is no place (a position that is not a number). Such a cue is not played.</summary>
        public bool IsValid { get; }

        /// <summary>For the device: the direction at one meter, and the volume.</summary>
        public SoundPlacement Sound { get; }

        /// <summary>Which version of the cue: 0 as made, up to the coding's last step, the darkest.</summary>
        public int Darkness { get; }

        /// <summary>Which glide the cue plays with.</summary>
        public CueGlide Glide { get; }

        /// <summary>Which pitch the cue plays at: 0 as made (near), up to the coding's last step, the lowest (far).</summary>
        public int Lowering { get; }

        /// <summary>For a cue that repeats: the time from one repeat to the next.</summary>
        public float PeriodSeconds { get; }

        /// <summary>How far behind the place lies: 0 ahead and at the sides, 1 straight behind.</summary>
        public float Rearness { get; }

        /// <summary>The distance to the place.</summary>
        public float Meters { get; }
    }

    /// <summary>
    /// Turns a place into what a cue says about it, one code per dimension (round 102, step
    /// 1b of the sound engine; the codes are listed on <see cref="CueCoding"/>). Pure: no
    /// device, no game, and no memory taken per call.
    ///
    /// The place is given from the listener, in meters: to the right, up, and ahead. The
    /// engine turns world positions into that; nothing here knows the world.
    /// </summary>
    internal static class Placement
    {
        private const float Nowhere = 1e-4f;

        /// <summary>
        /// What a cue at this place sounds like. <paramref name="gain"/> is the caller's own
        /// volume for the cue, which the distance then lowers.
        /// </summary>
        public static PlacedCue Place(float right, float up, float ahead, CueCoding coding, float gain = 1f)
        {
            float squared = right * right + up * up + ahead * ahead;
            if (float.IsNaN(squared) || float.IsInfinity(squared))
            {
                return default;
            }

            float meters = (float)Math.Sqrt(squared);
            float flat = (float)Math.Sqrt(right * right + ahead * ahead);

            // A place on the listener itself has no direction: it is said as ahead and level.
            SoundPlacement sound = meters < Nowhere
                ? new SoundPlacement(0f, 0f, 1f, gain * DistanceGain(meters, coding))
                : new SoundPlacement(right / meters, up / meters, ahead / meters, gain * DistanceGain(meters, coding));

            // Behind is judged on the ground plan only, so a place high above and behind is
            // as dark as one level and behind: height has its own code. Only the half behind
            // the listener darkens, growing evenly from the side line to straight behind
            // (the rule the players of darkvision-wotr tuned by ear).
            float rearness = flat < Nowhere ? 0f : Math.Max(0f, -ahead / flat);
            int darkness = (int)Math.Round(rearness * (Math.Max(1, coding.DarknessSteps) - 1), MidpointRounding.AwayFromZero);

            // Near or far in a single cue: the farther, the lower, each doubling of the
            // distance by the same step.
            int lowering = (int)Math.Round(Farness(meters, coding) * (Math.Max(1, coding.PitchSteps) - 1), MidpointRounding.AwayFromZero);

            return new PlacedCue(sound, darkness, GlideFor(up, flat, coding), lowering, PeriodAt(meters, coding), rearness, meters);
        }

        private static CueGlide GlideFor(float up, float flat, CueCoding coding)
        {
            if (Math.Abs(up) <= coding.LevelBandMeters)
            {
                return CueGlide.Level;
            }

            double degrees = Math.Atan2(Math.Abs(up), flat) * 180.0 / Math.PI;
            if (degrees <= coding.LevelBandDegrees)
            {
                return CueGlide.Level;
            }

            return up > 0 ? CueGlide.Rising : CueGlide.Falling;
        }

        /// <summary>How far along the way from near (0) to far (1) a distance lies, each doubling counting the same.</summary>
        private static double Farness(float meters, CueCoding coding)
        {
            if (meters <= coding.NearMeters || coding.FarMeters <= coding.NearMeters)
            {
                return 0;
            }

            if (meters >= coding.FarMeters)
            {
                return 1;
            }

            return Math.Log(meters / coding.NearMeters) / Math.Log(coding.FarMeters / coding.NearMeters);
        }

        /// <summary>
        /// For a cue that repeats: the time from one repeat to the next at a distance, in
        /// seconds. The nearer, the faster, each doubling of the distance by the same step.
        /// </summary>
        public static float PeriodAt(float meters, CueCoding coding)
        {
            return (float)(coding.NearPeriodSeconds * Math.Pow(coding.FarPeriodSeconds / coding.NearPeriodSeconds, Farness(meters, coding)));
        }

        private static float DistanceGain(float meters, CueCoding coding)
        {
            return (float)Math.Pow(coding.FarGain, Farness(meters, coding));
        }
    }
}
