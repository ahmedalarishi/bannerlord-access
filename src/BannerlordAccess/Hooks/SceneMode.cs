using System;
using BannerlordAccess.Services;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The game's mark of a scene, written into the log (round 146): the mode the game has
    /// the scene in, at the scene's start and at every change. What a line says is decided
    /// by Services/SceneModeLine. A part of the scene's behavior, which hands it the game's
    /// word of a change.
    ///
    /// Read from the game's code, v1.5.7: Mission.SetMissionMode changes the mode and tells
    /// every mission behavior through OnMissionModeChange, with the mode before and its own
    /// word that the change is made as at a start. It tells nobody when the mode stays the
    /// same, or when the mission is over. A mode that was set before this behavior joined
    /// the scene is read when the scene begins here.
    ///
    /// Nothing follows the mode yet. The fight mode of the input plan is to follow it
    /// (docs/INPUT-SYSTEM.md, stage five), and these lines say first what there is to follow.
    /// </summary>
    internal sealed class SceneMode
    {
        private readonly Func<Mission> _mission;
        private readonly LogService _log;
        private readonly LogOnce _once;
        private readonly SceneModeLine _line = new SceneModeLine();

        /// <param name="mission">The scene's mission, as the behavior has it at the moment of asking.</param>
        /// <param name="log">The mod's log.</param>
        /// <param name="once">The scene's failures, each written once: the behavior's own.</param>
        internal SceneMode(Func<Mission> mission, LogService log, LogOnce once)
        {
            _mission = mission ?? throw new ArgumentNullException(nameof(mission));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _once = once ?? throw new ArgumentNullException(nameof(once));
        }

        /// <summary>
        /// The scene's mode as it is at this moment goes into the log, unless the last line
        /// named it. Called as the scene begins, and whenever the game says the mode changed.
        /// </summary>
        /// <param name="atStart">The game's own word with a change: it is made as at the scene's start.</param>
        internal void Witness(bool atStart = false)
        {
            try
            {
                Mission mission = _mission();
                if (mission == null)
                {
                    return;
                }

                string? line = _line.For(mission.Mode.ToString(), mission.SceneName, atStart);
                if (line != null)
                {
                    _log.Info(line);
                }
            }
            catch (Exception exception)
            {
                _once.Error("The scene's mode could not be read for the log.", exception);
            }
        }
    }
}
