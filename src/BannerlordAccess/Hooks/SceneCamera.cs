using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.Screens;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The camera of a scene: the arrows' turn and tilt with the pitch they say, the level
    /// view, the facing that the navigator turns the player to, the answer to the game's
    /// view key, and the start in first person when the options ask for it. A part of the
    /// scene's behavior, which hands it the keys and the frame; cut from it whole in round
    /// 135.
    /// </summary>
    internal sealed class SceneCamera
    {
        // The game's own camera pitch limits (decompile: MissionScreen clamps to these).
        private const float MinElevationRadians = -1.3659099f;
        private const float MaxElevationRadians = 1.1219974f;

        // CameraElevation's setter is private (CameraBearing's is public);
        // reach it via reflection, with an honest failure log if it ever vanishes.
        private static readonly System.Reflection.MethodInfo? ElevationSetter =
            typeof(MissionScreen).GetProperty(nameof(MissionScreen.CameraElevation))?.SetMethod;

        private readonly Func<Mission> _mission;
        private readonly IScreenReaderService _screenReader;
        private readonly LogService _log;
        private readonly LogOnce _once;
        private bool _viewAnnouncePending;
        private readonly FirstPersonStart? _firstPersonStart;
        private readonly Func<bool>? _startInFirstPerson;

        /// <param name="mission">The scene's mission, as the behavior has it at the moment of asking.</param>
        /// <param name="screenReader">The one way to speech.</param>
        /// <param name="log">The mod's log.</param>
        /// <param name="once">The scene's failures, each written once: the behavior's own.</param>
        /// <param name="firstPersonStart">The session's rule for starting in first person; it was told that this scene begins.</param>
        /// <param name="startInFirstPerson">The option StartInFirstPerson, as it is now.</param>
        internal SceneCamera(
            Func<Mission> mission, IScreenReaderService screenReader, LogService log, LogOnce once,
            FirstPersonStart? firstPersonStart, Func<bool>? startInFirstPerson)
        {
            _mission = mission ?? throw new ArgumentNullException(nameof(mission));
            _screenReader = screenReader ?? throw new ArgumentNullException(nameof(screenReader));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _once = once ?? throw new ArgumentNullException(nameof(once));
            _firstPersonStart = firstPersonStart;
            _startInFirstPerson = startInFirstPerson;
        }

        private Mission Mission => _mission();

        /// <summary>
        /// The option to start in first person (round 110, off by default). The game has
        /// no such option and begins every launch in third person; its view key switches
        /// until the game closes. The mod switches once, at the start of the session's
        /// first scene, at a moment the game's own key would act too: not during a
        /// battle's deployment, not in a cut scene, not while the camera is locked
        /// (MissionScreen.CanToggleCamera and LockCameraMovement, decompiled v1.5.7), and
        /// with the scene itself on top. A conversation is left alone as well: the game
        /// sets the view itself for one and puts the old one back afterwards
        /// (ConversationMissionLogic). The switch is the game's own public setter, the
        /// one its key uses, and it is said the way R's is: "First person view.", read
        /// from the game a tick later.
        /// </summary>
        internal void StartInFirstPersonIfAsked()
        {
            FirstPersonStart? start = _firstPersonStart;
            Mission? mission = Mission;
            if (start == null || !start.IsWaiting || mission == null)
            {
                return;
            }

            bool viewCanChange = mission.Mode != MissionMode.Deployment
                && mission.Mode != MissionMode.CutScene
                && mission.Mode != MissionMode.Conversation
                && ScreenManager.TopScreen is MissionScreen screen
                && !screen.LockCameraMovement;
            if (!start.ShouldSwitchNow(_startInFirstPerson?.Invoke() == true, viewCanChange))
            {
                return;
            }

            if (mission.CameraIsFirstPerson)
            {
                _log.Info("The scene is in first person already; nothing to switch (StartInFirstPerson).");
                return;
            }

            mission.CameraIsFirstPerson = true;
            _viewAnnouncePending = true;
            _log.Info("Switched to first person at the start of the session's first scene (StartInFirstPerson in settings.txt).");
        }

        /// <summary>R: the view is read next tick.</summary>
        internal void ViewKey()
        {
            _viewAnnouncePending = true; // the view is read a tick later: the screen switches it in its own tick
        }

        internal void ApplyLook(float bearingDelta, float tiltDelta, bool announcePitch)
        {
            try
            {
                if (!(ScreenManager.TopScreen is MissionScreen missionScreen))
                {
                    return;
                }

                if (bearingDelta != 0f)
                {
                    missionScreen.CameraBearing += bearingDelta;
                }

                if (tiltDelta != 0f)
                {
                    float target = MathClamp(
                        missionScreen.CameraElevation + tiltDelta, MinElevationRadians, MaxElevationRadians);
                    SetElevation(missionScreen, target);
                }

                if (announcePitch)
                {
                    _screenReader.Announce(
                        DescribePitch(missionScreen.CameraElevation), AnnouncementPriority.Interrupt);
                }
            }
            catch (Exception exception)
            {
                _once.Error("Camera look control failed (further failures suppressed).", exception);
            }
        }

        internal void LevelView()
        {
            try
            {
                if (!(ScreenManager.TopScreen is MissionScreen missionScreen))
                {
                    return;
                }

                SetElevation(missionScreen, 0f);
                _screenReader.Announce("View leveled.", AnnouncementPriority.Interrupt);
            }
            catch (Exception exception)
            {
                _once.Error("Camera look control failed (further failures suppressed).", exception);
            }
        }

        /// <summary>
        /// The camera key's answer (round 109): which view the player is in now, read from
        /// the game a tick after the press. It is the truth also where the game did not
        /// switch (it refuses in some moments): the line then names the view that stayed.
        /// </summary>
        internal void AnnouncePendingView()
        {
            if (!_viewAnnouncePending)
            {
                return;
            }

            _viewAnnouncePending = false;
            Mission? mission = Mission;
            if (mission == null)
            {
                return;
            }

            _screenReader.Announce(CameraViewWords.Describe(mission.CameraIsFirstPerson), AnnouncementPriority.Normal);
        }

        private void SetElevation(MissionScreen missionScreen, float value)
        {
            if (ElevationSetter == null)
            {
                _once.Error("CameraElevation setter not found; vertical look control unavailable.");

                return;
            }

            ElevationSetter.Invoke(missionScreen, new object[] { value });
        }

        private static string DescribePitch(float elevationRadians)
        {
            int degrees = (int)Math.Round(Math.Abs(elevationRadians) * 180.0 / Math.PI);
            if (degrees == 0)
            {
                return "Level.";
            }

            string unit = degrees == 1 ? "degree" : "degrees";
            return elevationRadians > 0f ? $"Up {degrees} {unit}." : $"Down {degrees} {unit}.";
        }

        internal static float MathClamp(float value, float min, float max)
        {
            return value < min ? min : (value > max ? max : value);
        }

        internal void ApplyFacing(float x, float y, float pitchRadians)
        {
            try
            {
                // The camera drives the player's facing, not Agent.LookDirection — the
                // look input overwrites LookDirection every frame, while MissionScreen
                // rebuilds its camera from CameraBearing each tick and mouse input is
                // additive into it (decompile-verified). Steer the camera, converting
                // direction to bearing exactly the way the game itself does, and pitch
                // it at the target so the focus raycast lands (items, elevated marks).
                if (ScreenManager.TopScreen is MissionScreen missionScreen)
                {
                    missionScreen.CameraBearing = new Vec3(x, y, 0f).RotationZ;
                    SetElevation(missionScreen, MathClamp(pitchRadians, MinElevationRadians, MaxElevationRadians));
                }
                else
                {
                    _log.Warn("Turn assist: top screen is not a MissionScreen; facing unchanged.");
                }
            }
            catch (Exception exception)
            {
                _log.Error("Turn assist failed.", exception);
            }
        }
    }
}
