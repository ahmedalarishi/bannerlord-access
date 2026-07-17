using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.Screens;
using TaleWorlds.ScreenSystem;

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
            EnsureNavigator(lateInitialization: false);
        }

        public override void OnMissionTick(float dt)
        {
            base.OnMissionTick(dt);
            try
            {
                // OnBehaviorInitialize is skipped for behaviors added outside the
                // expected phase; recover visibly rather than staying silent.
                MissionNavigator navigator = _navigator ?? EnsureNavigator(lateInitialization: true);
                if (Agent.Main == null || !Agent.Main.IsActive())
                {
                    return;
                }

                AnnounceKeyHintOnce(dt, navigator);
                if (!_narrationContextActive())
                {
                    PollNavigationKeys(navigator);
                }

                _arrivalTimer += dt;
                if (_arrivalTimer >= ArrivalCheckIntervalSeconds)
                {
                    _arrivalTimer = 0f;
                    navigator.Tick();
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
                string? text = DescribeFocusable(focusableObject);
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

        private MissionNavigator EnsureNavigator(bool lateInitialization)
        {
            if (_navigator != null)
            {
                return _navigator;
            }

            _navigator = new MissionNavigator(
                _screenReader,
                ReadPlayerState,
                new IMissionNavTargetSource[] { new TrainingFieldNavTargetSource(_log) },
                _log,
                ApplyFacing);
            if (lateInitialization)
            {
                _log.Warn("Mission navigator initialized late: OnBehaviorInitialize was skipped "
                    + "(behavior added outside the init phase).");
            }
            else
            {
                _log.Info("Mission navigator ready.");
            }

            return _navigator;
        }

        private static void PollNavigationKeys(MissionNavigator navigator)
        {
            if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.CloseBraces))
            {
                navigator.CycleNext();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.OpenBraces))
            {
                navigator.CyclePrevious();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.M))
            {
                navigator.AnnounceCurrent();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.N))
            {
                navigator.TurnToTarget();
            }
        }

        private void AnnounceKeyHintOnce(float dt, MissionNavigator navigator)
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

            if (navigator.HasTargets)
            {
                _hintDone = true;
                _screenReader.Announce(
                    "Navigation available. Right bracket, next target. Left bracket, previous. "
                    + "M, repeat bearing. N, face target.",
                    AnnouncementPriority.High);
            }
        }

        private static string? DescribeFocusable(IFocusable focusable)
        {
            string? text = focusable.GetDescriptionText(default)?.ToString();
            if (!string.IsNullOrWhiteSpace(text))
            {
                return text;
            }

            // Weapon and item pickups return null from GetDescriptionText
            // (decompile-verified); the item name lives on the spawned weapon.
            if (focusable is SpawnedItemEntity spawnedItem)
            {
                string? itemName = spawnedItem.WeaponCopy.Item?.Name?.ToString();
                if (!string.IsNullOrWhiteSpace(itemName))
                {
                    return itemName;
                }
            }

            if (focusable is UsableMissionObject usable)
            {
                string? description = usable.DescriptionMessage?.ToString();
                return string.IsNullOrWhiteSpace(description) ? usable.ActionMessage?.ToString() : description;
            }

            return null;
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
                // The camera drives the player's facing, not Agent.LookDirection — the
                // look input overwrites LookDirection every frame, while MissionScreen
                // rebuilds its camera from CameraBearing each tick and mouse input is
                // additive into it (decompile-verified). Steer the camera, converting
                // direction to bearing exactly the way the game itself does.
                if (ScreenManager.TopScreen is MissionScreen missionScreen)
                {
                    missionScreen.CameraBearing = new Vec3(x, y, 0f).RotationZ;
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
