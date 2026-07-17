using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// Our presence inside every mission, attached from SubModule.OnMissionBehaviorInitialize
    /// (no Harmony needed). Hosts the mission navigator (bracket keys cycle targets, M repeats
    /// the bearing, N snaps facing — bare keys, verified unbound in missions), throttled
    /// arrival detection, and narration of focused interactables via the game's own
    /// OnFocusGained event. Keys idle while a narration context (escape menu, dialogs) is up.
    /// </summary>
    public sealed class AccessMissionBehavior : MissionBehavior
    {
        private const float ArrivalCheckIntervalSeconds = 0.5f;
        private const float HintWindowSeconds = 5f;

        private readonly IScreenReaderService _screenReader;
        private readonly LogService _log;
        private readonly Func<bool> _narrationContextActive;

        private MissionNavigator? _navigator;
        private float _arrivalTimer;
        private float _hintElapsed;
        private bool _hintDone;
        private bool _tickFailureLogged;
        private bool _focusFailureLogged;

        public AccessMissionBehavior(
            IScreenReaderService screenReader, LogService log, Func<bool> narrationContextActive)
        {
            _screenReader = screenReader;
            _log = log;
            _narrationContextActive = narrationContextActive;
        }

        public override MissionBehaviorType BehaviorType => MissionBehaviorType.Other;

        public override void OnBehaviorInitialize()
        {
            base.OnBehaviorInitialize();
            _navigator = new MissionNavigator(
                _screenReader,
                ReadPlayerState,
                new IMissionNavTargetSource[] { new TrainingFieldNavTargetSource(_log) },
                _log,
                ApplyFacing);
            _log.Info("Mission navigator ready.");
        }

        public override void OnMissionTick(float dt)
        {
            base.OnMissionTick(dt);
            try
            {
                if (_navigator == null || Agent.Main == null || !Agent.Main.IsActive())
                {
                    return;
                }

                AnnounceKeyHintOnce(dt);
                if (!_narrationContextActive())
                {
                    PollNavigationKeys();
                }

                _arrivalTimer += dt;
                if (_arrivalTimer >= ArrivalCheckIntervalSeconds)
                {
                    _arrivalTimer = 0f;
                    _navigator.Tick();
                }
            }
            catch (Exception exception)
            {
                if (!_tickFailureLogged)
                {
                    _tickFailureLogged = true; // log once; this runs every frame
                    _log.Error("Mission navigation tick failed (further failures suppressed).", exception);
                }
            }
        }

        public override void OnFocusGained(Agent agent, IFocusable focusableObject, bool isInteractable)
        {
            base.OnFocusGained(agent, focusableObject, isInteractable);
            try
            {
                if (agent != Agent.Main || focusableObject == null)
                {
                    return;
                }

                // The game's own "you are looking at an interactable" moment.
                string? text = focusableObject.GetDescriptionText(default)?.ToString();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    _screenReader.Announce(text!, AnnouncementPriority.Normal);
                }
            }
            catch (Exception exception)
            {
                if (!_focusFailureLogged)
                {
                    _focusFailureLogged = true; // some focusables may reject a default entity argument
                    _log.Error("Focus narration failed (further failures suppressed).", exception);
                }
            }
        }

        private void PollNavigationKeys()
        {
            if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.CloseBraces))
            {
                _navigator!.CycleNext();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.OpenBraces))
            {
                _navigator!.CyclePrevious();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.M))
            {
                _navigator!.AnnounceCurrent();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.N))
            {
                _navigator!.TurnToTarget();
            }
        }

        private void AnnounceKeyHintOnce(float dt)
        {
            if (_hintDone)
            {
                return;
            }

            // Scene objects can finish initializing slightly after the player spawns;
            // probe for a short window, then stay silent in missions without targets.
            _hintElapsed += dt;
            if (_hintElapsed > HintWindowSeconds)
            {
                _hintDone = true;
                return;
            }

            if (_navigator!.HasTargets)
            {
                _hintDone = true;
                _screenReader.Announce(
                    "Navigation available. Right bracket, next target. Left bracket, previous. "
                    + "M, repeat bearing. N, face target.",
                    AnnouncementPriority.High);
            }
        }

        private static NavPlayerState? ReadPlayerState()
        {
            Agent? agent = Agent.Main;
            if (agent == null || !agent.IsActive())
            {
                return null;
            }

            Vec3 position = agent.Position;
            Vec3 look = agent.LookDirection;
            return new NavPlayerState(position.x, position.y, position.z, look.x, look.y);
        }

        private void ApplyFacing(float x, float y)
        {
            try
            {
                Agent? agent = Agent.Main;
                if (agent == null || !agent.IsActive())
                {
                    return;
                }

                // Keep the current vertical component; only rotate on the ground plane.
                float z = agent.LookDirection.z;
                float length = (float)Math.Sqrt((double)x * x + (double)y * y + (double)z * z);
                if (length < 0.001f)
                {
                    return;
                }

                agent.LookDirection = new Vec3(x / length, y / length, z / length);
            }
            catch (Exception exception)
            {
                _log.Error("Turn assist failed.", exception);
            }
        }
    }
}
