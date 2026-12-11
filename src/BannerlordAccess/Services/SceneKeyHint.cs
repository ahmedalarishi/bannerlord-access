namespace BannerlordAccess.Services
{
    /// <summary>
    /// The line a scene with navigation targets begins with, once: that navigation is
    /// there, and the scene's keys in short sentences. Round 135 moved it here from the
    /// scene's code, as it was. A key that moves changes it too, and the manual's part on
    /// moving through a scene, which names the same keys.
    /// </summary>
    public static class SceneKeyHint
    {
        public const string Line =
            "Navigation available. Brackets cycle targets. Shift brackets, categories. "
            + "M snaps you onto the walking path. Comma faces the target directly. "
            + "Period repeats the directions. Slash plays what is around you, Shift Slash only enemies. Arrows turn the view. "
            + "P picks up. B wields next weapon. Q reads equipment.";
    }
}
