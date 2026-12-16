namespace BannerlordAccess.Services
{
    /// <summary>
    /// The log's line for the game's mark of a scene (round 146): the mode the game has
    /// the scene in, at the scene's start and at every change, in the game's own names.
    ///
    /// What it is for: the fight mode of the input plan is to follow that mark
    /// (docs/INPUT-SYSTEM.md, stage five). The game's code shows where each mode is set.
    /// Which of them a player meets in a battle, an arena's round, a brawl, a hideout and
    /// a tournament, and in which order, is read from the logs of real sessions.
    ///
    /// One of these lives as long as its scene. Pure: the hook reads the game and writes
    /// the line (Hooks/SceneMode).
    /// </summary>
    internal sealed class SceneModeLine
    {
        private string? _last;

        /// <summary>The line for the scene's mode as it is now, or null while it is the one the last line named.</summary>
        /// <param name="mode">The game's name for the mode. None: nothing is written, and what was said last stays.</param>
        /// <param name="scene">The game's name for the scene. It stands in a scene's first line only.</param>
        /// <param name="atStart">The game's own word with a change: it is made as at the scene's start.</param>
        public string? For(string? mode, string? scene = null, bool atStart = false)
        {
            if (string.IsNullOrEmpty(mode) || mode == _last)
            {
                return null;
            }

            string? before = _last;
            _last = mode;
            if (before == null)
            {
                return string.IsNullOrWhiteSpace(scene) ? $"Scene mode: {mode}." : $"Scene mode: {mode}. The scene is {scene}.";
            }

            return atStart
                ? $"Scene mode: {mode}, after {before}, set as at the scene's start."
                : $"Scene mode: {mode}, after {before}.";
        }
    }
}
