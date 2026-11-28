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
    }
}
