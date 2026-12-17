using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.Screens;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The game's mark of a scene, its mode: written into the log at the scene's start and at
    /// every change (round 146), and handed to the combat mode at every change and in every
    /// frame (round 148).
    /// What a line of the log says is decided by Services/SceneModeLine, and what follows the
    /// mark by Services/CombatMode. A part of the scene's behavior, which hands it the frame,
    /// the game's word of a change, and the key of the combat mode.
    ///
    /// Read from the game's code, v1.5.7: Mission.SetMissionMode changes the mode and tells
    /// every mission behavior through OnMissionModeChange, with the mode before and its own
    /// word that the change is made as at a start. It tells nobody when the mode stays the
    /// same, or when the mission is over. A mode that was set before this behavior joined
    /// the scene is read when the scene begins here. The mode can change twice inside one
    /// frame: at the end of an arena's round ArenaPracticeFightMissionController sets StartUp
    /// and begins the talk with the arena's master in one go.
    /// </summary>
    internal sealed class SceneMode
    {
        private readonly Func<Mission> _mission;
        private readonly CombatMode _combatMode;
        private readonly LogService _log;
        private readonly LogOnce _once;
        private readonly SceneModeLine _line = new SceneModeLine();

        /// <param name="mission">The scene's mission, as the behavior has it at the moment of asking.</param>
        /// <param name="combatMode">The combat mode, one for the game; it was told that this scene begins.</param>
        /// <param name="log">The mod's log.</param>
        /// <param name="once">The scene's failures, each written once: the behavior's own.</param>
        internal SceneMode(Func<Mission> mission, CombatMode combatMode, LogService log, LogOnce once)
        {
            _mission = mission ?? throw new ArgumentNullException(nameof(mission));
            _combatMode = combatMode ?? throw new ArgumentNullException(nameof(combatMode));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _once = once ?? throw new ArgumentNullException(nameof(once));
        }

        /// <summary>The game's photo mode, in which its own keys H and B act (MissionScreen, v1.5.7). The scene goes on ticking under it.</summary>
        private static bool InPhotoMode => ScreenManager.TopScreen is MissionScreen screen && screen.IsPhotoModeEnabled;

        /// <summary>One frame of the scene, before its keys are read: the combat mode follows the mark as it is now.</summary>
        /// <param name="keysAreLive">The scene has the keys in this frame, standing or down: what changed is said now.</param>
        internal void Follow(bool keysAreLive)
        {
            try
            {
                Mission mission = _mission();
                if (mission != null)
                {
                    _combatMode.Follow((SceneMark)(int)mission.Mode, InPhotoMode, keysAreLive);
                }
            }
            catch (Exception exception)
            {
                // This runs every frame. The mode stays as it was, and its key still switches it.
                _once.Error("The combat mode could not follow the scene's mark (further failures suppressed).", exception);
            }
        }

        /// <summary>The game says the scene's mode changed: for the log, and for the combat mode, which would miss a change that no frame shows.</summary>
        /// <param name="atStart">The game's own word with a change: it is made as at the scene's start.</param>
        internal void Changed(bool atStart)
        {
            Witness(atStart);
            try
            {
                Mission mission = _mission();
                if (mission != null)
                {
                    _combatMode.MarkChanged((SceneMark)(int)mission.Mode);
                }
            }
            catch (Exception exception)
            {
                _once.Error("The combat mode could not take the change of the scene's mark (further failures suppressed).", exception);
            }
        }

        /// <summary>The player's key for the combat mode.</summary>
        internal void ToggleCombatMode() => _combatMode.Toggle();

        /// <summary>The scene ends, and the combat mode with it.</summary>
        internal void End() => _combatMode.EndScene();

        /// <summary>
        /// The scene's mode as it is at this moment goes into the log, unless the last line
        /// named it.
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
