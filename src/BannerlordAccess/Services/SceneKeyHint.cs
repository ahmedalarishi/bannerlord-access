using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The line a scene with navigation targets begins with, once: that navigation is there, and
    /// the scene's keys in short sentences. And when it is said: once the player can use the
    /// keys. A key that moves changes the line too, and the manual's part on moving through a
    /// scene, which names the same keys.
    /// </summary>
    public sealed class SceneKeyHint
    {
        public const string Line =
            "Navigation available. Brackets cycle targets. Shift brackets, categories. "
            + "M snaps you onto the walking path. Comma faces the target directly. "
            + "Period repeats the directions. Slash plays what is around you, Shift Slash only enemies. Arrows turn the view. "
            + "P picks up. B wields next weapon. Q reads equipment.";

        /// <summary>A talk that a scene begins with comes up a frame after the player stands there (round 149, from a log).</summary>
        private const float QuietSeconds = 0.5f;

        /// <summary>Things of a scene can be made a little after the player stands there; a scene that has no target by then has none.</summary>
        private const float WindowSeconds = 5f;

        private readonly LogService _log;

        /// <summary>For how long the player could have used the keys in one go; null while a screen is in front.</summary>
        private float? _quietFor;
        private bool _done;

        /// <param name="log">The mod's log.</param>
        /// <param name="forOneTalk">The scene is there for one talk only (SceneKind): nobody walks in it, and the line is not said.</param>
        public SceneKeyHint(LogService log, bool forOneTalk)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _done = forOneTalk;
        }

        /// <summary>Asked in every frame in which the player stands in the scene.</summary>
        /// <param name="dt">How long the frame took, in seconds.</param>
        /// <param name="screenInFront">True while a screen has the keys, such as a talk.</param>
        /// <param name="hasTargets">Whether the scene has anything to walk to; asked once the line could be said.</param>
        /// <returns>True in the one frame in which the line is to be said.</returns>
        public bool IsDue(float dt, bool screenInFront, Func<bool> hasTargets)
        {
            if (_done)
            {
                return false;
            }

            // The first frame counts for nothing: the load can be in its length.
            _quietFor = screenInFront ? null : (_quietFor + dt) ?? 0f;
            if (_quietFor == null || _quietFor < QuietSeconds)
            {
                return false;
            }

            if (hasTargets())
            {
                _done = true;
                return true;
            }

            if (_quietFor > WindowSeconds)
            {
                _done = true;
                _log.Debug($"The line about the scene's keys is not said: no targets in {WindowSeconds:0} seconds.");
            }

            return false;
        }
    }
}
