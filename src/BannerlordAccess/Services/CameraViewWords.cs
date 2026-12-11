using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Which view the game's camera key left the player in (round 109).
    ///
    /// The game has two views in a scene, first person and third person, and R switches
    /// between them (CombatHotKeyCategory, game key 27 "CameraToggle"). Which one is on
    /// is Mission.CameraIsFirstPerson, backed by a static field that starts false: every
    /// start of the game begins in third person, and a switch holds until the game is
    /// closed (decompiled v1.5.7). A sighted player sees which view they are in. Until
    /// this round the mod said "Camera switched." at the press, which did not say it;
    /// none of the session logs read for this round had a press of R in it, so those
    /// sessions were played in third person throughout.
    ///
    /// It matters for a player who goes by ear: the game hears from the camera
    /// (MissionScreen sets the sound listener to the camera's frame), which in third
    /// person sits a few steps behind the character, and in first person at the
    /// character's head, where the mod's own sounds are placed from.
    /// </summary>
    public static class CameraViewWords
    {
        public const string FirstPerson = "First person view.";
        public const string ThirdPerson = "Third person view.";

        public static string Describe(bool firstPerson) => firstPerson ? FirstPerson : ThirdPerson;

        /// <summary>Ctrl plus an arrow: the view put level again.</summary>
        public const string Leveled = "View leveled.";

        /// <summary>
        /// The view's tilt after Up or Down, in whole degrees: "Up 10 degrees.", "Down 1
        /// degree.", and "Level." where it rounds to none. The number is how a player aims a
        /// shot at a distance. Round 135 moved it here from the scene's code, as it was.
        /// </summary>
        /// <param name="elevationRadians">The camera's elevation, as the game holds it: above zero looks up.</param>
        public static string Pitch(float elevationRadians)
        {
            int degrees = (int)Math.Round(Math.Abs(elevationRadians) * 180.0 / Math.PI);
            if (degrees == 0)
            {
                return "Level.";
            }

            string unit = degrees == 1 ? "degree" : "degrees";
            return elevationRadians > 0f ? $"Up {degrees} {unit}." : $"Down {degrees} {unit}.";
        }
    }
}
