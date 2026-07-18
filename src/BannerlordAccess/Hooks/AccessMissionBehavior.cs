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
        private const float TurnStepRadians = 0.2617994f;      // 15 degrees per press
        private const float TiltStepRadians = 0.0872665f;      // 5 degrees per press
        private const float FineTurnStepRadians = 0.0872665f;  // Shift: 5 degrees
        private const float FineTiltStepRadians = 0.0174533f;  // Shift: 1 degree

        // The game's own camera pitch limits (decompile: MissionScreen clamps to these).
        private const float MinElevationRadians = -1.3659099f;
        private const float MaxElevationRadians = 1.1219974f;

        // CameraElevation's setter is private (CameraBearing's is public);
        // reach it via reflection, with an honest failure log if it ever vanishes.
        private static readonly System.Reflection.MethodInfo? ElevationSetter =
            typeof(MissionScreen).GetProperty(nameof(MissionScreen.CameraElevation))?.SetMethod;

        private readonly IScreenReaderService _screenReader;
        private readonly LogService _log;
        private readonly Func<bool> _narrationContextActive;

        private MissionNavigator? _navigator;
        private float _arrivalTimer;
        private float _hintElapsed;
        private bool _hintDone;
        private bool _tickFailureLogged;
        private bool _focusFailureLogged;
        private bool _pickupFailureLogged;
        private bool _cameraFailureLogged;
        private bool _itemEventsSubscribed;
        private Agent? _wieldSubscribedAgent;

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
                new IMissionNavTargetSource[]
                {
                    new TrainingFieldNavTargetSource(_log),
                    new ItemNavTargetSource(_log),
                    new CharacterNavTargetSource(_log),
                },
                _log,
                ApplyFacing);
            if (Mission != null && !_itemEventsSubscribed)
            {
                _itemEventsSubscribed = true;
                Mission.OnItemPickUp += HandleItemPickUp;
                Mission.OnItemDrop += HandleItemDrop;
            }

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

        public override void OnRemoveBehavior()
        {
            if (_itemEventsSubscribed && Mission != null)
            {
                _itemEventsSubscribed = false;
                Mission.OnItemPickUp -= HandleItemPickUp;
                Mission.OnItemDrop -= HandleItemDrop;
            }

            UnsubscribeWieldChanges();
            base.OnRemoveBehavior();
        }

        public override void OnAgentControllerSetToPlayer(Agent agent)
        {
            base.OnAgentControllerSetToPlayer(agent);
            try
            {
                UnsubscribeWieldChanges();
                if (agent != null)
                {
                    _wieldSubscribedAgent = agent;
                    agent.OnMainAgentWieldedItemChange += HandleWieldChange;
                }
            }
            catch (Exception exception)
            {
                _log.Error("Wield-change subscription failed.", exception);
            }
        }

        private void UnsubscribeWieldChanges()
        {
            if (_wieldSubscribedAgent != null)
            {
                _wieldSubscribedAgent.OnMainAgentWieldedItemChange -= HandleWieldChange;
                _wieldSubscribedAgent = null;
            }
        }

        private void HandleWieldChange()
        {
            try
            {
                Agent? agent = Agent.Main;
                if (agent == null || !agent.IsActive())
                {
                    return;
                }

                string? name = agent.WieldedWeapon.Item?.Name?.ToString();
                _screenReader.Announce(
                    string.IsNullOrWhiteSpace(name) ? "Hands empty." : $"Wielding {name}.",
                    AnnouncementPriority.Normal);
            }
            catch (Exception exception)
            {
                if (!_pickupFailureLogged)
                {
                    _pickupFailureLogged = true;
                    _log.Error("Wield narration failed (further failures suppressed).", exception);
                }
            }
        }

        private void HandleItemPickUp(Agent agent, SpawnedItemEntity item)
        {
            AnnounceItemEvent(agent, item, "Picked up");
        }

        private void HandleItemDrop(Agent agent, SpawnedItemEntity item)
        {
            AnnounceItemEvent(agent, item, "Dropped");
        }

        private void AnnounceItemEvent(Agent agent, SpawnedItemEntity? item, string verb)
        {
            try
            {
                if (agent != Agent.Main)
                {
                    return;
                }

                string? name = item?.WeaponCopy.Item?.Name?.ToString();
                _screenReader.Announce(
                    $"{verb} {(string.IsNullOrWhiteSpace(name) ? "item" : name)}.",
                    AnnouncementPriority.Normal);
            }
            catch (Exception exception)
            {
                if (!_pickupFailureLogged)
                {
                    _pickupFailureLogged = true;
                    _log.Error("Item event narration failed (further failures suppressed).", exception);
                }
            }
        }

        private void PollNavigationKeys(MissionNavigator navigator)
        {
            bool shiftHeld = TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.LeftShift)
                || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.RightShift);
            bool controlHeld = TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.LeftControl)
                || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.RightControl);

            if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.CloseBraces))
            {
                if (shiftHeld)
                {
                    navigator.CycleCategoryNext();
                }
                else
                {
                    navigator.CycleNext();
                }
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.OpenBraces))
            {
                if (shiftHeld)
                {
                    navigator.CycleCategoryPrevious();
                }
                else
                {
                    navigator.CyclePrevious();
                }
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.M))
            {
                navigator.AnnounceCurrent();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.N))
            {
                navigator.TurnToTarget();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Left))
            {
                AdjustCamera(controlHeld, bearingDelta: -HorizontalStep(shiftHeld), tiltDelta: 0f);
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Right))
            {
                AdjustCamera(controlHeld, bearingDelta: HorizontalStep(shiftHeld), tiltDelta: 0f);
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Up))
            {
                AdjustCamera(controlHeld, bearingDelta: 0f, tiltDelta: VerticalStep(shiftHeld));
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Down))
            {
                AdjustCamera(controlHeld, bearingDelta: 0f, tiltDelta: -VerticalStep(shiftHeld));
            }
        }

        // Shift+arrow = fine steps for dialing in ranged arcs.
        private static float HorizontalStep(bool fine) => fine ? FineTurnStepRadians : TurnStepRadians;

        private static float VerticalStep(bool fine) => fine ? FineTiltStepRadians : TiltStepRadians;

        /// <summary>
        /// Keyboard look: arrows turn the camera in fixed steps (the player's facing and
        /// movement follow the camera); Ctrl+any arrow levels the view. Vertical changes
        /// announce the pitch so archery arcs are dialable by ear.
        /// </summary>
        private void AdjustCamera(bool snapLevel, float bearingDelta, float tiltDelta)
        {
            try
            {
                if (!(ScreenManager.TopScreen is MissionScreen missionScreen))
                {
                    return;
                }

                if (snapLevel)
                {
                    SetElevation(missionScreen, 0f);
                    _screenReader.Announce("View leveled.", AnnouncementPriority.Interrupt);
                    return;
                }

                if (bearingDelta != 0f)
                {
                    missionScreen.CameraBearing += bearingDelta;
                    return;
                }

                float target = MathClamp(
                    missionScreen.CameraElevation + tiltDelta, MinElevationRadians, MaxElevationRadians);
                SetElevation(missionScreen, target);
                _screenReader.Announce(DescribePitch(missionScreen.CameraElevation), AnnouncementPriority.Interrupt);
            }
            catch (Exception exception)
            {
                if (!_cameraFailureLogged)
                {
                    _cameraFailureLogged = true;
                    _log.Error("Camera look control failed (further failures suppressed).", exception);
                }
            }
        }

        private void SetElevation(MissionScreen missionScreen, float value)
        {
            if (ElevationSetter == null)
            {
                if (!_cameraFailureLogged)
                {
                    _cameraFailureLogged = true;
                    _log.Error("CameraElevation setter not found; vertical look control unavailable.");
                }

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

        private static float MathClamp(float value, float min, float max)
        {
            return value < min ? min : (value > max ? max : value);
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
                    "Navigation available. Brackets cycle targets. Shift brackets, categories. "
                    + "M repeats bearing. N faces target. Arrows turn the view.",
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
            Vec3 eye = agent.GetEyeGlobalPosition();
            // LookDirection is unit-length; its z is the sine of the aim pitch.
            float clampedZ = MathClamp(look.z, -1f, 1f);
            float aimPitch = (float)Math.Asin(clampedZ);
            return new NavPlayerState(position.x, position.y, position.z, look.x, look.y, eye.z, aimPitch);
        }

        private void ApplyFacing(float x, float y, float pitchRadians)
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
