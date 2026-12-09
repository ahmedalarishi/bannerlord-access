using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Audio;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.Screens;
using TaleWorlds.MountAndBlade.ViewModelCollection.Order;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The mod's presence inside every mission, attached from SubModule.OnMissionBehaviorInitialize
    /// (no Harmony needed). It reads the keys of a scene and hands each to the piece that acts
    /// on it: the mission navigator (the bracket keys step through the targets, M turns onto
    /// the path, Comma turns to the target, Period says it again), the path beacon, the sweep,
    /// the arrow turn and the order panel. It also watches for arrival, and speaks what the
    /// player's view comes to rest on, from the game's own OnFocusGained event and in the
    /// game's own interaction prompt (round 92). Keys and focus speech idle while a narration
    /// context (escape menu, dialogs) is up.
    ///
    /// The keys of a scene have no table of their own yet. Players find them at the end of
    /// PLAYING.md, and docs/KEYS.md says what the game itself does with each key. A new key
    /// or a moved one is the owner's to decide: .claude/rules/input.md.
    /// </summary>
    public sealed class AccessMissionBehavior : MissionBehavior
    {
        private const float ArrivalCheckIntervalSeconds = 0.5f;
        private const float HintWindowSeconds = 5f;
        // Left and Right: how far and how fast is the player's choice since round 111
        // (Services/ArrowTurn; fifteen degrees a press and sixty a second until then).
        private const float TiltStepRadians = 0.0872665f;      // 5 degrees per press
        private const float FineTiltStepRadians = 0.0174533f;  // Shift: 1 degree

        // Holding an arrow keeps turning after the initial step (user request round 6).
        private const float HoldDelaySeconds = 0.35f;
        private const float TiltRatePerSecond = 0.3490659f;      // 20 deg/s held
        private const float FineTiltRatePerSecond = 0.0872665f;  // Shift held: 5 deg/s

        private const float PickupReachMeters = 3f;

        // The SandBox chair's standing point (ChairUsePoint : AnimationPoint), matched by
        // name so the mod keeps zero SandBox references.
        private const string ChairUsePointTypeName = "ChairUsePoint";
        private const float SeatReachMeters = 2.5f;
        private static readonly TimeSpan FocusRepeatWindow = TimeSpan.FromSeconds(1.5);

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
        private bool _objectUseFailureLogged;
        private bool _cameraFailureLogged;
        private bool _itemEventsSubscribed;
        private Agent? _wieldSubscribedAgent;
        private IFocusable? _focusedObject;
        private bool _focusedInteractable;
        private IFocusable? _recentFocusA;
        private DateTime _recentFocusAAt;
        private IFocusable? _recentFocusB;
        private DateTime _recentFocusBAt;
        private bool _stanceAnnouncePending;
        private bool _viewAnnouncePending;
        private bool _orderEventsSubscribed;
        private OrderController? _subscribedOrderController;
        private bool _formationAnnouncePending;
        private readonly BannerlordAccess.Input.HoldRepeatTracker _leftArrow = new BannerlordAccess.Input.HoldRepeatTracker(HoldDelaySeconds);
        private readonly BannerlordAccess.Input.HoldRepeatTracker _rightArrow = new BannerlordAccess.Input.HoldRepeatTracker(HoldDelaySeconds);
        private readonly BannerlordAccess.Input.HoldRepeatTracker _upArrow = new BannerlordAccess.Input.HoldRepeatTracker(HoldDelaySeconds);
        private readonly BannerlordAccess.Input.HoldRepeatTracker _downArrow = new BannerlordAccess.Input.HoldRepeatTracker(HoldDelaySeconds);
        private bool _verticalHoldActive;
        private readonly StandUpGrace _standUpGrace = new StandUpGrace();
        private readonly SeatedMoveNotice _seatedMoveNotice = new SeatedMoveNotice();
        private readonly WeaponModeNotice _weaponMode = new WeaponModeNotice();
        private NearbyInteractableRing? _ring;
        private Func<bool, NearbyInteractable?>? _choiceProvider;
        private IFocusable? _handoffFocusable;
        private string? _interactExplanation;
        private bool _mountFailureLogged;
        private bool _ringFailureLogged;

        // The combat study's measuring instrument (round 102). Null unless settings.txt asks for it.
        private readonly AttackTimingTracker? _attackTiming;
        private readonly MBList<Agent> _nearAgents = new MBList<Agent>();
        private readonly HashSet<int> _attackersSeen = new HashSet<int>();
        private readonly Func<int, string> _describeAttacker;
        private bool _attackTimingFailureLogged;

        // The path beacon (round 108): one for the whole game, handed to each mission.
        private readonly PathBeacon? _beacon;
        private readonly Func<BeaconPoint?> _readBeaconCourse;
        private readonly CostMeter _courseCost = new CostMeter();
        private DateTime _courseCostLoggedAt = DateTime.UtcNow;
        private static readonly TimeSpan CourseCostLogEvery = TimeSpan.FromMinutes(1);

        // The sweep (round 111): one for the whole game, handed to each mission.
        private readonly SurroundSweep? _sweep;
        private readonly Func<SweepScene?> _readEverythingAround;
        private readonly Func<SweepScene?> _readEnemiesAround;
        private readonly Func<string, SweepSighting?> _readSweepThing;

        /// <param name="logAttackTiming">True writes a line into the log for each attack of an enemy near the player (settings.txt, LogAttackTiming).</param>
        /// <param name="beacon">The path beacon, or none.</param>
        /// <param name="firstPersonStart">The session's rule for starting in first person; it was told that this scene begins.</param>
        /// <param name="startInFirstPerson">The option StartInFirstPerson, as it is now.</param>
        /// <param name="arrowTurn">How far and how fast Left and Right turn the player: the options' two rows, read at every press.</param>
        /// <param name="sweep">The sweep of what is around the player, or none.</param>
        internal AccessMissionBehavior(
            IScreenReaderService screenReader, LogService log, Func<bool> narrationContextActive, bool logAttackTiming = false,
            PathBeacon? beacon = null, FirstPersonStart? firstPersonStart = null, Func<bool>? startInFirstPerson = null,
            ArrowTurn? arrowTurn = null, SurroundSweep? sweep = null)
        {
            _sweep = sweep;
            _readEverythingAround = () => ReadSweepScene(null);
            _readEnemiesAround = () => ReadSweepScene(NavTargetCategories.Hostile);
            _readSweepThing = ReadSweepThing;
            _arrowTurn = arrowTurn ?? new ArrowTurn();
            _orderPanel = new OrderPanelNarrator(
                screenReader, log, () => SubModule.Coordinator?.TryGetOverlayViewModel(KnownScreens.OrdersOverlayName) as MissionOrderVM);
            _screenReader = screenReader;
            _log = log;
            _narrationContextActive = narrationContextActive;
            _attackTiming = logAttackTiming ? new AttackTimingTracker() : null;
            _describeAttacker = DescribeAttacker;
            _beacon = beacon;
            _readBeaconCourse = ReadBeaconCourse;
            _firstPersonStart = firstPersonStart;
            _startInFirstPerson = startInFirstPerson;
        }

        private readonly ArrowTurn _arrowTurn;

        /// <summary>The battle order panel in words (round 111): the cards, the sets, open and closed, an order's own line.</summary>
        private readonly OrderPanelNarrator _orderPanel;
        private readonly FirstPersonStart? _firstPersonStart;
        private readonly Func<bool>? _startInFirstPerson;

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
        private void StartInFirstPersonIfAsked()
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
                EnsureRing();
                if (Agent.Main == null || !Agent.Main.IsActive())
                {
                    _beacon?.Silence();
                    _sweep?.Stop();
                    _orderPanel.Forget();
                    AnnounceDeadKeyPresses();
                    return;
                }

                StartInFirstPersonIfAsked();
                ObserveAttacksNearby(Agent.Main);
                AnnounceKeyHintOnce(dt, navigator);
                AnnouncePendingStance();
                AnnouncePendingView();
                AnnounceWeaponModeChange(Agent.Main);
                AnnounceHorseTurn();
                EnsureOrderControllerSubscription();
                if (_orderPanel.Tick(Mission))
                {
                    _formationAnnouncePending = false; // "Orders open" has just said who is selected
                }

                AnnouncePendingFormations();
                if (!_narrationContextActive())
                {
                    long keysStarted = KeyPressTiming.Start();
                    PollNavigationKeys(navigator, dt);
                    KeyPressTiming.Finish(keysStarted, "in a scene", _log);
                    AnnounceSeatedMovement(Agent.Main);
                }

                _arrivalTimer += dt;
                if (_arrivalTimer >= ArrivalCheckIntervalSeconds)
                {
                    _arrivalTimer = 0f;
                    navigator.Tick();
                }

                // The sweep before the beacon: on the frame a sweep begins, it has the
                // stage already when the beacon asks whether it may sound.
                TickSweep();
                TickBeacon(navigator);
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

        /// <summary>
        /// The path beacon's frame (round 108). It sounds only with a target chosen, the
        /// keys in the scene's hands and no conversation under way; a paused game does not
        /// come here at all (the mission does not tick while the engine is paused), so it
        /// is silent then by itself. The pose is read every frame; the course is read
        /// when the beacon asks for it.
        /// </summary>
        private void TickBeacon(MissionNavigator navigator)
        {
            PathBeacon? beacon = _beacon;
            if (beacon == null || !beacon.IsOn)
            {
                return;
            }

            // On from the settings: the sound output is opened here, where it is first needed.
            beacon.EnsureOutput();

            // It leads to the tracked target and to nothing else (round 109).
            string? target = navigator.TrackedId;
            NavPlayerState? pose = target == null ? null : ReadPlayerState();
            if (pose == null || _narrationContextActive() || Mission?.Mode == MissionMode.Conversation)
            {
                beacon.Silence();
                return;
            }

            NavPlayerState player = pose.Value;
            beacon.Tick(target!, player.X, player.Y, player.Z, player.HeadingX, player.HeadingY, _readBeaconCourse);

            if (DateTime.UtcNow - _courseCostLoggedAt >= CourseCostLogEvery)
            {
                LogCourseCost();
            }
        }

        /// <summary>
        /// The sweep's frame (round 111, step 3 of the sound engine). A sweep plays with
        /// the keys in the scene's hands and no conversation under way; anything else
        /// ends it without a word. A paused game does not come here at all, and a sweep
        /// that was under way then drops itself when the game comes back.
        /// </summary>
        private void TickSweep()
        {
            SurroundSweep? sweep = _sweep;
            if (sweep == null || !sweep.IsRunning)
            {
                return;
            }

            if (_narrationContextActive() || Mission?.Mode == MissionMode.Conversation)
            {
                sweep.Stop();
                return;
            }

            sweep.Tick();
        }

        /// <summary>
        /// What is around the player, for a sweep that begins, as the navigator reads it
        /// now: everything, or the things of one category. With nothing to offer the
        /// navigator has said why.
        /// </summary>
        private SweepScene? ReadSweepScene(string? category)
        {
            MissionNavigator? navigator = _navigator;
            if (navigator == null || !navigator.TryReadSurroundings(category, out NavSurroundings around))
            {
                return null;
            }

            var things = new List<SweepThing>(around.Things.Count);
            foreach (NavTarget thing in around.Things)
            {
                things.Add(ForTheSweep(thing));
            }

            return new SweepScene(category, ListenerOf(around.Player), things);
        }

        /// <summary>A target as the sweep takes it: which one it is, what kind, and where.</summary>
        private static SweepThing ForTheSweep(NavTarget target)
        {
            return new SweepThing(target.Id, SweepKind.Of(target.Category), target.X, target.Y, target.Z);
        }

        /// <summary>One thing of a sweep as it stands at the moment its sound is due, or null when it has left.</summary>
        private SweepSighting? ReadSweepThing(string id)
        {
            MissionNavigator? navigator = _navigator;
            if (navigator == null || !navigator.TryReadThing(id, out NavPlayerState player, out NavTarget thing))
            {
                return null;
            }

            return new SweepSighting(ListenerOf(player), ForTheSweep(thing));
        }

        /// <summary>The player as the mod's sounds hear for them: where they stand, and where their movement goes (a rider's horse).</summary>
        private static ListenerPose ListenerOf(in NavPlayerState player)
        {
            return new ListenerPose(player.X, player.Y, player.Z, player.HeadingX, player.HeadingY);
        }

        /// <summary>
        /// Where the next stretch of the path leads, for the beacon: the navigator's
        /// course, read live. Nothing to point at once the target is reached, or gone.
        /// What the read costs is measured, for the log.
        /// </summary>
        private BeaconPoint? ReadBeaconCourse()
        {
            long started = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                MissionNavigator? navigator = _navigator;
                if (navigator == null || !navigator.TryReadCourse(out NavCourse course) || course.Arrived)
                {
                    return null;
                }

                return new BeaconPoint(course.X, course.Y, course.Z, course.IsLastStretch);
            }
            finally
            {
                _courseCost.Add(System.Diagnostics.Stopwatch.GetTimestamp() - started);
            }
        }

        /// <summary>What the beacon's reads of the course cost since the last line: the numbers the plan asks for.</summary>
        private void LogCourseCost()
        {
            _courseCostLoggedAt = DateTime.UtcNow;
            string? summary = _courseCost.TakeSummary("Path beacon course reads in the last minute or less");
            if (summary != null)
            {
                _log.Debug(summary);
            }
        }

        /// <summary>
        /// The game reports every melee blow here, whatever it met. A blow that met the
        /// player closes that attacker's line in the timing log.
        /// </summary>
        public override void OnMeleeHit(Agent attacker, Agent victim, bool isCanceled, AttackCollisionData collisionData)
        {
            base.OnMeleeHit(attacker, victim, isCanceled, collisionData);
            if (_attackTiming == null || attacker == null || victim == null || !victim.IsMainAgent)
            {
                return;
            }

            try
            {
                string? line = _attackTiming.OnContact(attacker.Index, ContactWord(collisionData.CollisionResult, isCanceled), Mission.CurrentTime);
                if (line != null)
                {
                    _log.Info(line);
                }
            }
            catch (Exception exception)
            {
                LogAttackTimingFailure(exception);
            }
        }

        /// <summary>
        /// The timing log's look at the enemies around the player, every frame while the
        /// log is on. An attack is read the way the game's own block assistance reads it
        /// (SandBox's auto-block model, v1.5.7): the stage and the direction of the
        /// action on channel 1.
        /// </summary>
        private void ObserveAttacksNearby(Agent player)
        {
            if (_attackTiming == null)
            {
                return;
            }

            try
            {
                const float reachMeters = 7f;
                float now = Mission.CurrentTime;
                Vec3 here = player.Position;
                _attackersSeen.Clear();
                foreach (Agent agent in Mission.GetNearbyAgents(here.AsVec2, reachMeters, _nearAgents))
                {
                    if (!agent.IsHuman || !agent.IsActive() || agent == player || !agent.IsEnemyOf(player))
                    {
                        continue;
                    }

                    _attackersSeen.Add(agent.Index);
                    Agent.ActionStage stage = agent.GetCurrentActionStage(1);
                    AttackPhase phase = stage == Agent.ActionStage.AttackRelease
                        ? AttackPhase.Swing
                        : stage == Agent.ActionStage.AttackReady || stage == Agent.ActionStage.AttackQuickReady ? AttackPhase.WindUp : AttackPhase.None;
                    string direction = phase == AttackPhase.None ? string.Empty : DirectionWord(agent.GetCurrentActionDirection(1));

                    // The game's own measure of whether this attack is meant for the player,
                    // from the very vectors its block assistance takes.
                    AttackThreat threat = default;
                    AttackTarget target = AttackTarget.Unknown;
                    if (phase != AttackPhase.None)
                    {
                        Vec3 toEnemy = agent.Position - here, look = player.LookDirection, enemyLook = agent.LookDirection;
                        threat = AttackThreat.Measure(toEnemy.x, toEnemy.y, toEnemy.z, look.x, look.y, look.z, enemyLook.x, enemyLook.y, enemyLook.z);

                        // Whom the game's own steering of this fighter is after right now.
                        Agent? aimedAt = agent.GetTargetAgent();
                        target = aimedAt == null ? AttackTarget.Nobody : aimedAt == player ? AttackTarget.You : AttackTarget.SomeoneElse;
                    }

                    string? line = _attackTiming.Observe(agent.Index, phase, direction, agent.Position.Distance(here), now, _describeAttacker, threat, target);
                    if (line != null)
                    {
                        _log.Info(line);
                    }
                }

                _attackTiming.KeepOnly(_attackersSeen);
            }
            catch (Exception exception)
            {
                LogAttackTimingFailure(exception);
            }
        }

        /// <summary>Who an attacker is and what they hold, for the timing log. Asked once for each attack.</summary>
        private string DescribeAttacker(int index)
        {
            foreach (Agent agent in _nearAgents)
            {
                if (agent.Index == index)
                {
                    WeaponComponentData? weapon = agent.WieldedWeapon.CurrentUsageItem;
                    return agent.Name + (agent.HasMount ? ", mounted, " : ", ") + (weapon == null ? "no weapon" : CamelCase.Split(weapon.WeaponClass.ToString()));
                }
            }

            return "someone";
        }

        /// <summary>The game's own names for an attack's direction: they are the attacker's, and the log does not reinterpret them.</summary>
        private static string DirectionWord(Agent.UsageDirection direction)
        {
            switch (direction)
            {
                case Agent.UsageDirection.AttackUp:
                    return "AttackUp";
                case Agent.UsageDirection.AttackDown:
                    return "AttackDown";
                case Agent.UsageDirection.AttackLeft:
                    return "AttackLeft";
                case Agent.UsageDirection.AttackRight:
                    return "AttackRight";
                default:
                    return "no direction";
            }
        }

        private static string ContactWord(CombatCollisionResult result, bool isCanceled)
        {
            if (isCanceled)
            {
                return "canceled blow";
            }

            switch (result)
            {
                case CombatCollisionResult.StrikeAgent:
                    return "hit on you";
                case CombatCollisionResult.Blocked:
                    return "block";
                case CombatCollisionResult.Parried:
                    return "parry";
                case CombatCollisionResult.ChamberBlocked:
                    return "chamber block";
                default:
                    return "contact (" + result + ")";
            }
        }

        private void LogAttackTimingFailure(Exception exception)
        {
            if (!_attackTimingFailureLogged)
            {
                _attackTimingFailureLogged = true; // log once; this runs every frame
                _log.Error("The attack timing log failed (further failures suppressed).", exception);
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

                _focusedObject = focusableObject;
                _focusedInteractable = isInteractable;

                if (_handoffFocusable != null && ReferenceEquals(focusableObject, _handoffFocusable))
                {
                    // The ring's choice handed to the game's own F: spoken when chosen.
                    _handoffFocusable = null;
                    RememberAnnouncedFocus(focusableObject);
                    return;
                }

                // A screen owns the keys (the pause menu; a conversation opening on this
                // very person, which the field log read as "Game Host" right after the
                // conversation's first line): the scene's focus is not spoken. The focus
                // itself is still tracked for F.
                if (_narrationContextActive() || Mission.Current?.Mode == MissionMode.Conversation)
                {
                    return;
                }

                // A focus that flaps between two things every frame (a door and a person
                // behind it, a chair and its occupant — the field log showed twenty
                // alternations in one second) would flood speech: a thing announced
                // within the last moment stays quiet.
                if (WasAnnouncedRecently(focusableObject))
                {
                    return;
                }

                // The game's own prompt (round 92): what it is and what F does — "Game
                // Host, Talk", "Chair, Sit", "Bodkin Arrows, 23 of 30, Fill" — with the
                // mod's ", busy" for a person the talk rule refuses right now and ", not
                // available" for a thing the game offers nothing on.
                string? text = ComposeFocusLine(focusableObject, isInteractable);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    RememberAnnouncedFocus(focusableObject);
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

        /// <summary>
        /// Half the width of the body that walks, the horse's for a rider, as the game
        /// passes it when it asks for a person's path (StandingPoint, UsableMachine; v1.5.7).
        /// </summary>
        private static float WalkingBodyRadius()
        {
            Agent? player = Agent.Main;
            return (player?.MountAgent ?? player)?.Monster.BodyCapsuleRadius ?? 0f;
        }

        private MissionNavigator EnsureNavigator(bool lateInitialization)
        {
            if (_navigator != null)
            {
                return _navigator;
            }

            var paths = new ScenePathSource(() => Mission?.Scene);
            _navigator = new MissionNavigator(
                _screenReader,
                ReadPlayerState,
                new IMissionNavTargetSource[]
                {
                    new TrainingFieldNavTargetSource(_log),
                    new PassageNavTargetSource(_log),
                    new ChairNavTargetSource(_log),
                    new ItemNavTargetSource(_log),
                    new CharacterNavTargetSource(_log),
                    new MountNavTargetSource(),
                    new QuestMarkerNavTargetSource(
                        () => SubModule.Coordinator?.TryGetCompanionViewModel(
                            BannerlordAccess.Narration.KnownScreens.NameMarkerCompanion),
                        _log),
                },
                _log,
                ApplyFacing,
                paths,
                steerMount: RiderSteering.Begin,
                measureWay: new PathWidthNote(paths, WalkingBodyRadius, _log).Write);
            if (Mission != null && !_itemEventsSubscribed)
            {
                _itemEventsSubscribed = true;
                Mission.OnItemPickUp += HandleItemPickUp;
                Mission.OnItemDrop += HandleItemDrop;
            }

            if (!_orderEventsSubscribed)
            {
                // Static events on the order VMs: every order execution and every order-set
                // opening in this mission narrates itself. Unsubscribed on removal — a
                // leaked static handler would outlive the mission.
                _orderEventsSubscribed = true;
                OrderItemVM.OnExecuteOrder += HandleOrderExecuted;
                KnownScreens.DescribeOrderPanel = () => _orderPanel.Describe(Mission);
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

        public override void OnAgentRemoved(
            Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
        {
            base.OnAgentRemoved(affectedAgent, affectorAgent, agentState, blow);
            try
            {
                bool isPlayer = affectedAgent != null
                    && (affectedAgent.IsMainAgent || ReferenceEquals(affectedAgent, _wieldSubscribedAgent));
                if (!isPlayer)
                {
                    return;
                }

                // Only two of the game's states are a fall. Routed is the state of a
                // character the game itself takes out, as an arena's practice fight does
                // at the start of every round (round 129): nothing is said then.
                PlayerRemoval removal = agentState == AgentState.Killed
                    ? PlayerRemoval.Killed
                    : agentState == AgentState.Unconscious ? PlayerRemoval.Unconscious : PlayerRemoval.NoFall;
                string? by = affectorAgent != null && !ReferenceEquals(affectorAgent, affectedAgent)
                    ? affectorAgent.Name
                    : null;
                string? line = PlayerFallWords.Line(removal, by);
                _log.Debug($"Player agent removed: state {agentState}{(line == null ? ", no fall, nothing said" : string.Empty)}.");
                if (line != null)
                {
                    _screenReader.Announce(line, AnnouncementPriority.Interrupt);
                }
            }
            catch (Exception exception)
            {
                if (!_tickFailureLogged)
                {
                    _tickFailureLogged = true;
                    _log.Error("Death narration failed (further failures suppressed).", exception);
                }
            }
        }

        public override void OnFocusLost(Agent agent, IFocusable focusableObject)
        {
            base.OnFocusLost(agent, focusableObject);
            if (agent == Agent.Main && ReferenceEquals(_focusedObject, focusableObject))
            {
                _focusedObject = null;
                _focusedInteractable = false;
            }
        }

        /// <summary>
        /// The player started using a scene object. Chairs get spoken feedback: the sighted
        /// player sees the sit-down animation. A tavern board game starts only after the
        /// player, already seated at the board, talks the host into a game (the host's
        /// seated dialog, BoardGameCampaignBehavior, decompile-verified v1.5.7); a lord who
        /// agreed to play starts once both seats are fully taken (MissionBoardGameLogic).
        /// Other usables already narrate through their own channels — item pickups via the
        /// item events, doors via the scene that follows, racks via the training
        /// objectives. Every use is Debug-logged so an unnamed object can be identified
        /// from the field log.
        /// </summary>
        public override void OnObjectUsed(Agent userAgent, UsableMissionObject usedObject)
        {
            base.OnObjectUsed(userAgent, usedObject);
            AnnounceObjectUse(userAgent, usedObject, starting: true);
        }

        public override void OnObjectStoppedBeingUsed(Agent userAgent, UsableMissionObject usedObject)
        {
            base.OnObjectStoppedBeingUsed(userAgent, usedObject);
            AnnounceObjectUse(userAgent, usedObject, starting: false);
        }

        private void AnnounceObjectUse(Agent? userAgent, UsableMissionObject? usedObject, bool starting)
        {
            try
            {
                if (userAgent == null || usedObject == null || userAgent != Agent.Main)
                {
                    return;
                }

                string kind = usedObject.GetType().Name;
                _log.Debug($"Object {(starting ? "used" : "released")}: {kind}.");
                if (!starting)
                {
                    // The press that released it is still this frame's F: the mod's own
                    // F paths yield for a moment (round 87, the re-sit).
                    _standUpGrace.Note(Mission.Current?.CurrentTime ?? 0f);

                    // The nearby list's "Get Up" entry was this very object: a choice left
                    // on it must not answer a later F with "no longer in reach".
                    _ring?.Forget(NearbyInteractable.CurrentUseId);
                }

                if (kind == ChairUsePointTypeName)
                {
                    _screenReader.Announce(starting ? "Sitting." : "Standing up.", AnnouncementPriority.Normal);
                }
            }
            catch (Exception exception)
            {
                if (!_objectUseFailureLogged)
                {
                    _objectUseFailureLogged = true;
                    _log.Error("Object-use narration failed (further failures suppressed).", exception);
                }
            }
        }

        /// <summary>
        /// Mounting and dismounting, spoken (round 95): the sighted player sees the
        /// animation, and the game says nothing. Mission.OnAgentMount and OnAgentDismount
        /// carry the rider (decompile-verified v1.5.7); being thrown off reads the same
        /// "Dismounted.".
        /// </summary>
        public override void OnAgentMount(Agent agent)
        {
            base.OnAgentMount(agent);
            AnnounceMountChange(agent, mounted: true);
        }

        public override void OnAgentDismount(Agent agent)
        {
            base.OnAgentDismount(agent);
            AnnounceMountChange(agent, mounted: false);
        }

        private void AnnounceMountChange(Agent? agent, bool mounted)
        {
            try
            {
                if (agent == null || !agent.IsMainAgent)
                {
                    return;
                }

                string? mount = mounted ? agent.MountAgent?.Name : null;
                string line = !mounted ? "Dismounted."
                    : string.IsNullOrWhiteSpace(mount) ? "Mounted." : $"Mounted {mount}.";
                _log.Debug($"Player {(mounted ? "mounted" : "dismounted")}: {mount ?? "no name"}.");
                _screenReader.Announce(line, AnnouncementPriority.Normal);
            }
            catch (Exception exception)
            {
                if (!_mountFailureLogged)
                {
                    _mountFailureLogged = true;
                    _log.Error("Mount narration failed (further failures suppressed).", exception);
                }
            }
        }

        public override void OnRemoveBehavior()
        {
            if (_itemEventsSubscribed && Mission != null)
            {
                _itemEventsSubscribed = false;
                Mission.OnItemPickUp -= HandleItemPickUp;
                Mission.OnItemDrop -= HandleItemDrop;
            }

            if (_orderEventsSubscribed)
            {
                _orderEventsSubscribed = false;
                OrderItemVM.OnExecuteOrder -= HandleOrderExecuted;
                KnownScreens.DescribeOrderPanel = null;
            }

            if (_subscribedOrderController != null)
            {
                _subscribedOrderController.OnSelectedFormationsChanged -= HandleFormationsChanged;
                _subscribedOrderController = null;
            }

            if (_choiceProvider != null
                && ReferenceEquals(HarmonyPatches.InteractionFocusPatches.ChoiceProvider, _choiceProvider))
            {
                HarmonyPatches.InteractionFocusPatches.ChoiceProvider = null;
            }

            RiderSteering.Reset();
            _beacon?.Silence();
            _sweep?.Stop();
            LogCourseCost();
            UnsubscribeWieldChanges();
            base.OnRemoveBehavior();
        }

        /// <summary>
        /// Feedback when the player, having fallen, still presses action keys. Formation
        /// orders and the arrows keep working (the game allows commanding after death);
        /// only the personal-action keys answer this way. Gated on having HAD a live
        /// agent, so mission loading never claims the player is down.
        /// </summary>
        private void AnnounceDeadKeyPresses()
        {
            if (_wieldSubscribedAgent == null || _narrationContextActive())
            {
                return;
            }

            bool actionKeyPressed = TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.CloseBraces)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.OpenBraces)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.M)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Comma)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Period)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Equals)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Slash)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.P)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.B)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Q)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.G)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.X)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.U);
            if (actionKeyPressed)
            {
                _screenReader.Announce("You are down. The battle continues.", AnnouncementPriority.Normal);
            }
        }

        /// <summary>
        /// An order was executed. Said by the order panel's narrator in the game's own
        /// words, which name the formations (round 111; "Ordered: X." until then).
        /// </summary>
        private void HandleOrderExecuted(OrderItemVM order)
        {
            _orderPanel.OnOrderExecuted(order);
        }

        private void HandleFormationsChanged()
        {
            _formationAnnouncePending = true; // read the selection next tick, after it settles
        }

        private void EnsureOrderControllerSubscription()
        {
            if (_subscribedOrderController != null)
            {
                return;
            }

            OrderController? controller = Mission?.PlayerTeam?.PlayerOrderController;
            if (controller != null)
            {
                _subscribedOrderController = controller;
                controller.OnSelectedFormationsChanged += HandleFormationsChanged;
                _log.Debug("Player order controller subscribed for formation narration.");
            }
        }

        private void AnnouncePendingFormations()
        {
            if (!_formationAnnouncePending)
            {
                return;
            }

            _formationAnnouncePending = false;
            if (_narrationContextActive())
            {
                // A screen owns the keyboard, so the order bar is not what the player is
                // looking at. The Order of Battle rewrites the order controller's selection
                // as a side effect of its OWN hero selection (decompile v1.4.8:
                // OrderOfBattleVM.SelectHeroItem -> DeselectAllFormations -> the deployment
                // handler's clearFormationSelection delegate), which fired this readout
                // 6 ms after our "Gudra, selected" and cut it off (field round 69). The
                // screen's rows narrate that state; readouts resume once it closes.
                _log.Debug("Formation readout suppressed: a screen owns the keyboard.");
                return;
            }

            OrderController? controller = _subscribedOrderController;
            if (controller == null)
            {
                return;
            }

            var parts = new List<string>();
            foreach (Formation? formation in controller.SelectedFormations)
            {
                if (formation == null)
                {
                    continue;
                }

                parts.Add($"{CamelCase.Split(formation.FormationIndex.ToString())} {formation.CountOfUnits}");
            }

            _screenReader.Announce(
                parts.Count == 0 ? "No formation selected." : $"Commanding: {string.Join(", ", parts)}.",
                AnnouncementPriority.Interrupt);
        }

        public override void OnAgentControllerSetToPlayer(Agent agent)
        {
            base.OnAgentControllerSetToPlayer(agent);
            try
            {
                UnsubscribeWieldChanges();
                _weaponMode.Forget(); // another body's weapon is not the last one's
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
                _log.Debug($"Wield change: {(string.IsNullOrWhiteSpace(name) ? "hands empty" : name)}.");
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
                _log.Debug($"Item event: {verb} {(string.IsNullOrWhiteSpace(name) ? "unnamed item" : name)}.");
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

        private void PollNavigationKeys(MissionNavigator navigator, float dt)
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

                NoteBracketListUsed(navigator);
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

                NoteBracketListUsed(navigator);
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.M))
            {
                if (controlHeld)
                {
                    // Ctrl plus M: the path beacon's switch (round 108). M is no key of
                    // the game's in a mission, with or without Ctrl.
                    _beacon?.Toggle(tracking: navigator.TrackedId != null);
                }
                else
                {
                    // User design (dynamic navigation): M snaps onto the walkable PATH —
                    // the next navmesh corner, the direction to actually walk. The straight
                    // line to the target lives on Comma (M's former role), so the player
                    // can follow the route or diverge at will — guide, don't handhold.
                    navigator.TurnToPath();
                    NoteBracketListUsed(navigator);
                }
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Comma))
            {
                navigator.TurnToTarget();
                NoteBracketListUsed(navigator);
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Period))
            {
                navigator.AnnounceCurrent();
                NoteBracketListUsed(navigator);
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Equals))
            {
                // The tracking key (round 109). The user asked for Backspace, which is the
                // game's own "view orders" key in every mission with battle orders
                // (MissionOrderHotkeyCategory, game key 68, read by GauntletOrderUIHandler):
                // it would have opened the order menu at every press in a battle. Equals is
                // the key beside it and is bound by nothing in the game (v1.5.7: every
                // hotkey category and every raw key read in the decompiled assemblies).
                if (shiftHeld)
                {
                    navigator.SelectTracked();
                }
                else
                {
                    navigator.ToggleTracking(beaconOn: _beacon?.IsOn == true);
                }

                NoteBracketListUsed(navigator);
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Slash))
            {
                // The sweep (round 111, step 3 of the sound engine): what is around the
                // player, as sound. Everything, or with Shift the enemies only (round 121,
                // the owner's word, for now). Slash is bound by nothing in the game
                // (v1.5.7: every hotkey category and every raw key read in the decompiled
                // assemblies); the mod's own use of it, panel focus, needs a screen that
                // has the keys, and this is polled only while none has.
                _sweep?.Start(shiftHeld ? _readEnemiesAround : _readEverythingAround, _readSweepThing);
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.P))
            {
                PickUpNearestItem();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Q))
            {
                AnnounceEquipment();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.B))
            {
                WieldNextWeapon();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Apostrophe))
            {
                AnnounceRingStep(next: true);
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.SemiColon))
            {
                AnnounceRingStep(next: false);
            }

            AnnounceSilentGameKeys();
            HandleLookKeys(dt, shiftHeld, controlHeld);
        }

        /// <summary>
        /// Keyboard look: an arrow press turns one fixed step; holding it keeps turning at
        /// a steady rate (Shift = fine steps and rate); Ctrl+arrow levels the view. Pitch
        /// is announced on vertical presses and once more when a vertical hold ends.
        /// </summary>
        private void HandleLookKeys(float dt, bool shiftHeld, bool controlHeld)
        {
            var left = _leftArrow.Update(TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.Left), dt);
            var right = _rightArrow.Update(TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.Right), dt);
            var up = _upArrow.Update(TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.Up), dt);
            var down = _downArrow.Update(TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.Down), dt);

            if (controlHeld)
            {
                if (left.PressedEdge || right.PressedEdge || up.PressedEdge || down.PressedEdge)
                {
                    LevelView();
                }

                return;
            }

            float turnStep = shiftHeld ? _arrowTurn.FineStepRadians : _arrowTurn.StepRadians;
            float tiltStep = shiftHeld ? FineTiltStepRadians : TiltStepRadians;
            float turnRate = shiftHeld ? _arrowTurn.FineRateRadiansPerSecond : _arrowTurn.RateRadiansPerSecond;
            float tiltRate = shiftHeld ? FineTiltRatePerSecond : TiltRatePerSecond;

            // The game's bearing DECREASES turning right: MissionScreen applies mouse-right
            // as a negative bearing delta (num10 = (0f - mouseX) * sensitivity) and
            // RotationZ = atan2(-x, y) puts east at -90 (both decompile-verified v1.4.8).
            // The original signs here were mirrored — right arrow physically turned LEFT —
            // and it stayed hidden because the spoken left/right words agreed with the
            // arrows, keeping every follow-the-degrees loop self-consistent. In the
            // game, steering by path degrees exposed it against the real world.
            float bearingDelta = 0f;
            if (right.PressedEdge)
            {
                bearingDelta -= turnStep;
            }

            if (left.PressedEdge)
            {
                bearingDelta += turnStep;
            }

            bearingDelta += (left.ContinuousSeconds - right.ContinuousSeconds) * turnRate;

            float tiltDelta = 0f;
            if (up.PressedEdge)
            {
                tiltDelta += tiltStep;
            }

            if (down.PressedEdge)
            {
                tiltDelta -= tiltStep;
            }

            tiltDelta += (up.ContinuousSeconds - down.ContinuousSeconds) * tiltRate;

            if (up.ContinuousSeconds > 0f || down.ContinuousSeconds > 0f)
            {
                _verticalHoldActive = true;
            }

            bool announcePitch = up.PressedEdge || down.PressedEdge;
            if ((up.Released || down.Released) && _verticalHoldActive)
            {
                _verticalHoldActive = false;
                announcePitch = true; // final pitch after a continuous hold
            }

            if (bearingDelta != 0f || tiltDelta != 0f || announcePitch)
            {
                ApplyLook(bearingDelta, tiltDelta, announcePitch);
            }
        }

        private void ApplyLook(float bearingDelta, float tiltDelta, bool announcePitch)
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
                if (!_cameraFailureLogged)
                {
                    _cameraFailureLogged = true;
                    _log.Error("Camera look control failed (further failures suppressed).", exception);
                }
            }
        }

        private void LevelView()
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
                if (!_cameraFailureLogged)
                {
                    _cameraFailureLogged = true;
                    _log.Error("Camera look control failed (further failures suppressed).", exception);
                }
            }
        }

        /// <summary>
        /// The game's own equip path (the tutorial's EquipWeaponsToPlayer uses the same
        /// call): pick up the nearest ground item within reach. Success announces itself
        /// through the Mission.OnItemPickUp event.
        /// </summary>
        private void PickUpNearestItem()
        {
            try
            {
                Agent? agent = Agent.Main;
                if (agent == null || !agent.IsActive() || Mission?.Scene == null)
                {
                    return;
                }

                Vec3 playerPosition = agent.Position;
                var entities = new List<GameEntity>();
                Mission.Scene.GetEntities(ref entities);
                SpawnedItemEntity? nearest = null;
                double nearestSquared = PickupReachMeters * PickupReachMeters;
                foreach (GameEntity entity in entities)
                {
                    SpawnedItemEntity? item = entity.GetFirstScriptOfType<SpawnedItemEntity>();
                    if (item == null)
                    {
                        continue;
                    }

                    var origin = entity.GetGlobalFrame().origin;
                    double dx = origin.x - playerPosition.x;
                    double dy = origin.y - playerPosition.y;
                    double dz = origin.z - playerPosition.z;
                    double distanceSquared = dx * dx + dy * dy + dz * dz;
                    if (distanceSquared <= nearestSquared)
                    {
                        nearestSquared = distanceSquared;
                        nearest = item;
                    }
                }

                if (nearest == null)
                {
                    _screenReader.Announce("Nothing in reach.", AnnouncementPriority.Interrupt);
                    return;
                }

                _log.Debug($"Pickup key: taking {nearest.WeaponCopy.Item?.Name?.ToString() ?? "unnamed item"}.");
                agent.OnItemPickup(nearest, EquipmentIndex.None, out _);
            }
            catch (Exception exception)
            {
                if (!_pickupFailureLogged)
                {
                    _pickupFailureLogged = true;
                    _log.Error("Pickup key failed (further failures suppressed).", exception);
                }

                _screenReader.Announce("Pickup failed.", AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>
        /// Draw the next carried weapon (B) — the game's own scroll-wheel cycle. Needed
        /// because Numpad 1-4 belong to NVDA's review commands on a screen-reader setup.
        /// The wield-change event announces the result.
        /// </summary>
        private void WieldNextWeapon()
        {
            try
            {
                Agent? agent = Agent.Main;
                if (agent == null || !agent.IsActive())
                {
                    return;
                }

                bool anyWeaponCarried = false;
                for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot <= EquipmentIndex.Weapon3; slot++)
                {
                    if (!agent.Equipment[slot].IsEmpty)
                    {
                        anyWeaponCarried = true;
                        break;
                    }
                }

                if (!anyWeaponCarried)
                {
                    _screenReader.Announce("No weapons carried.", AnnouncementPriority.Interrupt);
                    return;
                }

                agent.WieldNextWeapon(Agent.HandIndex.MainHand);
            }
            catch (Exception exception)
            {
                if (!_pickupFailureLogged)
                {
                    _pickupFailureLogged = true;
                    _log.Error("Wield key failed (further failures suppressed).", exception);
                }
            }
        }

        /// <summary>
        /// A movement key pressed while seated (round 94, the user's ask): the game locks
        /// a seated player in place and says nothing. The movement input is the game's
        /// own (Agent.MovementInputVector, set from the bound movement keys every tick by
        /// MissionMainAgentController; decompile-verified v1.5.7), with the default W A S
        /// D keys as a second witness.
        /// </summary>
        private void AnnounceSeatedMovement(Agent player)
        {
            // A rider is not seated in this sense: the horse moves on those keys.
            bool seated = player.MountAgent == null
                && (player.IsSitting() || player.CurrentlyUsedGameObject?.GetType().Name == ChairUsePointTypeName);
            bool movementInput = player.MovementInputVector.IsNonZero()
                || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.W)
                || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.A)
                || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.S)
                || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.D);
            if (_seatedMoveNotice.ShouldSpeak(seated, movementInput))
            {
                _screenReader.Announce(SeatedMoveNotice.Line, AnnouncementPriority.Normal);
            }
        }

        /// <summary>
        /// A weapon's mode (round 96). X switches the weapon in hand to its other way of
        /// being used, and so does a short press of U (the game's ToggleWeaponMode and
        /// EquipmentSwitch keys: MissionMainAgentController raises ToggleAlternativeWeapon
        /// on X, and the weapon wheel's view requests the same on a U released within 0.3
        /// seconds; decompile-verified v1.5.7). The engine then moves the weapon's
        /// CurrentUsageIndex and shows a change of grip, with no text anywhere. Looked at
        /// every tick, the change is spoken when it happens, whatever caused it, as the
        /// new usage's class name: the "Class" line of the game's own item tooltip
        /// (str_inventory_weapon), so a long sword reads "Two Handed Sword mode." and a
        /// javelin "One Handed Polearm mode.".
        /// </summary>
        private void AnnounceWeaponModeChange(Agent player)
        {
            MissionWeapon weapon = player.WieldedWeapon;
            bool hasWeapon = !weapon.IsEmpty;
            string? line = _weaponMode.Observe(
                hasWeapon,
                (int)player.GetPrimaryWieldedItemIndex(),
                hasWeapon ? weapon.Item : null,
                hasWeapon ? weapon.CurrentUsageIndex : 0,
                () => DescribeWeaponMode(weapon));
            if (line != null)
            {
                _log.Debug($"Weapon mode changed: {weapon.Item?.Name} is now usage {weapon.CurrentUsageIndex} of {weapon.WeaponsCount}.");
                _screenReader.Announce(line, AnnouncementPriority.Normal);
            }
        }

        private static string? DescribeWeaponMode(MissionWeapon weapon)
        {
            WeaponComponentData? usage = weapon.CurrentUsageItem;
            return usage == null
                ? null
                : GameTexts.FindText("str_inventory_weapon", usage.WeaponClass.ToString())?.ToString();
        }

        /// <summary>
        /// Feedback for native keys that otherwise fail silently: F with nothing focused,
        /// the mode keys X and U with empty hands or a weapon that has one mode only, G
        /// with empty hands, and stance/camera toggles (state read next tick, after the
        /// game's controller has applied the change).
        /// </summary>
        private void AnnounceSilentGameKeys()
        {
            if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F))
            {
                AnnounceInteractKey();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.X)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.U))
            {
                // With another mode to go to, the change itself speaks (AnnounceWeaponModeChange).
                Agent? player = Agent.Main;
                if (player != null)
                {
                    MissionWeapon weapon = player.WieldedWeapon;
                    bool hasWeapon = !weapon.IsEmpty;
                    string? line = WeaponModeNotice.OnKeyPressed(hasWeapon, hasWeapon ? weapon.WeaponsCount : 0);
                    if (line != null)
                    {
                        _screenReader.Announce(line, AnnouncementPriority.Normal);
                    }
                }
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.G))
            {
                if (Agent.Main != null && Agent.Main.WieldedWeapon.IsEmpty)
                {
                    _screenReader.Announce("Nothing to drop.", AnnouncementPriority.Normal);
                }
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Z)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.CapsLock))
            {
                _stanceAnnouncePending = true; // state settles after the controller's tick
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.R))
            {
                _viewAnnouncePending = true; // the view is read a tick later: the screen switches it in its own tick
            }
            else if (AnyOrderKeyPressed()
                && SubModule.Coordinator?.HasLiveOverlayNamed("Orders") != true)
            {
                // No order UI in this mission (training field, town walks): label the
                // dead keys honestly. In battles the order system narrates itself.
                _screenReader.Announce("No battle orders here.", AnnouncementPriority.Normal);
            }
        }

        private static bool AnyOrderKeyPressed()
        {
            return TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F1)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F2)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F3)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F4)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F5)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F6)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F7)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F8)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F9);
        }

        /// <summary>
        /// The camera key's answer (round 109): which view the player is in now, read from
        /// the game a tick after the press. It is the truth also where the game did not
        /// switch (it refuses in some moments): the line then names the view that stayed.
        /// </summary>
        private void AnnouncePendingView()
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

        private void AnnouncePendingStance()
        {
            if (!_stanceAnnouncePending)
            {
                return;
            }

            _stanceAnnouncePending = false;
            Agent? agent = Agent.Main;
            if (agent == null || !agent.IsActive())
            {
                return;
            }

            string stance = agent.CrouchMode ? "Crouching" : "Standing";
            string pace = agent.WalkMode ? "walking" : "running";
            _screenReader.Announce($"{stance}, {pace}.", AnnouncementPriority.Normal);
        }

        /// <summary>
        /// On-demand readout of hands AND carried slots (Q). Sheathed weapons are invisible
        /// to a blind player otherwise — and the training field actively confiscates
        /// weapons outside rack trainings, so "Carrying nothing" is real information.
        /// </summary>
        private void AnnounceEquipment()
        {
            try
            {
                Agent? agent = Agent.Main;
                if (agent == null || !agent.IsActive())
                {
                    return;
                }

                MissionWeapon main = agent.WieldedWeapon;
                MissionWeapon offhand = agent.WieldedOffhandWeapon;
                var carried = new List<string>();
                for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot <= EquipmentIndex.Weapon3; slot++)
                {
                    string? slotName = agent.Equipment[slot].IsEmpty
                        ? null
                        : agent.Equipment[slot].Item?.Name?.ToString();
                    if (!string.IsNullOrWhiteSpace(slotName))
                    {
                        carried.Add(slotName!);
                    }
                }

                // Wielded items also occupy slots; list them once, under "wielding".
                if (!main.IsEmpty)
                {
                    carried.Remove(main.Item?.Name?.ToString() ?? string.Empty);
                }

                if (!offhand.IsEmpty)
                {
                    carried.Remove(offhand.Item?.Name?.ToString() ?? string.Empty);
                }

                string mainText = main.IsEmpty
                    ? "Hands empty"
                    : $"Wielding {main.Item?.Name?.ToString() ?? "weapon"}";
                if (!main.IsEmpty && main.Amount > 1)
                {
                    mainText += $", {main.Amount} remaining";
                }

                string offhandText = offhand.IsEmpty
                    ? string.Empty
                    : $" Offhand: {offhand.Item?.Name?.ToString() ?? "item"}.";
                string carriedText = carried.Count > 0
                    ? $" Carrying: {string.Join(", ", carried)}."
                    : (main.IsEmpty && offhand.IsEmpty ? " Carrying nothing." : string.Empty);
                _screenReader.Announce($"{mainText}.{offhandText}{carriedText}", AnnouncementPriority.Interrupt);
            }
            catch (Exception exception)
            {
                if (!_pickupFailureLogged)
                {
                    _pickupFailureLogged = true;
                    _log.Error("Equipment readout failed (further failures suppressed).", exception);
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
                _log.Debug("Nav probe: no targets found within the hint window "
                    + $"(context gate {(_narrationContextActive() ? "closed" : "open")}).");
                return;
            }

            if (navigator.HasTargets)
            {
                _hintDone = true;
                _screenReader.Announce(
                    "Navigation available. Brackets cycle targets. Shift brackets, categories. "
                    + "M snaps you onto the walking path. Comma faces the target directly. "
                    + "Period repeats the directions. Slash plays what is around you, Shift Slash only enemies. Arrows turn the view. "
                    + "P picks up. B wields next weapon. Q reads equipment.",
                    AnnouncementPriority.High);
            }
        }

        /// <summary>
        /// The focus line (round 92): the game's own prompt for the focusable, name first,
        /// with the mod's seat and door names where they say more (SceneObjectIdentity),
        /// and the mod's note — ", busy" for a person the talk rule refuses right now
        /// (TalkRule.ReadsBusy; a mount's prompt carries its own reason), ", not
        /// available" for a thing the game offers no action on. Where the game shows no
        /// prompt at all, the thing's own name.
        /// </summary>
        private string? ComposeFocusLine(IFocusable focusable, bool isInteractable)
        {
            Agent? player = Agent.Main;
            if (player == null)
            {
                return null;
            }

            FocusPromptReader.TryRead(player, focusable, isInteractable, _log, out string? identity, out string? action);
            string? interactKey = FocusPromptReader.InteractKeyIcon(_log);
            string? note;
            if (focusable is Agent agent)
            {
                note = !agent.IsMount && TalkRule.ReadsBusy(JudgeTalk(agent, out _)) ? AgentActivityWords.Busy : null;
            }
            else
            {
                note = !isInteractable && !FocusPromptComposer.OffersAction(action, interactKey)
                    ? FocusPromptComposer.NotAvailable
                    : null;
            }

            return FocusPromptComposer.Compose(FocusIdentity(focusable, player, identity), null, action, interactKey, note);
        }

        /// <summary>The line after F did nothing on a thing: what it is and the game's reason, else "not available".</summary>
        private void AnnounceRefusal(IFocusable focusable)
        {
            Agent? player = Agent.Main;
            if (player == null)
            {
                return;
            }

            FocusPromptReader.TryRead(player, focusable, isInteractable: false, _log, out string? identity, out string? action);
            string? line = FocusPromptComposer.Refusal(
                FocusIdentity(focusable, player, identity) ?? "That", action, FocusPromptReader.InteractKeyIcon(_log));
            _screenReader.Announce(line ?? FocusPromptComposer.NotAvailable, AnnouncementPriority.Normal);
        }

        /// <summary>What a focusable is called: the mod's seat or door name, else the game's prompt, else its own name.</summary>
        private string? FocusIdentity(IFocusable focusable, Agent player, string? promptIdentity)
        {
            UsableMachine? machine = SceneObjectIdentity.MachineOf(focusable);
            return (machine == null ? null : SceneObjectIdentity.Describe(machine, player, _log))
                ?? promptIdentity
                ?? FocusPromptReader.OwnName(focusable, player);
        }

        /// <summary>
        /// F, the game's interact key, made audible where the game stays silent (round
        /// 79, from the field log: silent presses at the game host, the
        /// tavern keeper and the board game seat). A focused person: the game's own
        /// talk verdict, explained when it refuses — too far, busy from behind, or
        /// unavailable — and nothing when the conversation is about to start. No focus,
        /// or a seat focused as a whole (the game does nothing with that focus): sit on
        /// the nearest usable seat within reach through the game's own use path, the
        /// way the P key picks up without aiming. A mount or a thing the game refuses
        /// reads its name with the game's own reason from the prompt ("Quiver is empty",
        /// "Riding Skill Not Adequate To Mount"), else "not available" (round 92);
        /// nothing at all reads "Nothing to interact."
        /// </summary>
        private void AnnounceInteractKey()
        {
            Agent? player = Agent.Main;
            if (player != null && player.IsUsingGameObject)
            {
                // The game's own F: standing up — or, from a chair with a person in
                // focus (the crosshair's, or the ring's choice handed over by the focus
                // prefix), talking from the seat (round 89). A lapsed choice and a talk
                // the game refuses are explained; the stand-up speaks for itself.
                AnnounceSeatedInteractKey(player);
                return;
            }

            // Before the stand-up grace: a seated F whose ring choice had lapsed stands the
            // player up in the game's own tick, ahead of this one — the explanation still
            // belongs to this press, not the next. A choice F cannot act on right now
            // ("Stop to dismount.") is explained the same way.
            if (_interactExplanation != null)
            {
                string explanation = _interactExplanation;
                _interactExplanation = null;
                _screenReader.Announce(explanation, AnnouncementPriority.Normal);
                return;
            }

            if (_standUpGrace.Blocks(Mission.Current?.CurrentTime ?? 0f))
            {
                return; // this very press stood the player up (round 87, the re-sit)
            }

            if (_focusedObject is Agent focusedAgent)
            {
                if (focusedAgent.IsMount || !focusedAgent.IsActive())
                {
                    // A mount or a body: the game mounts, searches or drags when it can;
                    // otherwise the prompt's own reason ("Riding Skill Not Adequate To
                    // Mount"), else "not available". The talk rule is not theirs.
                    if (!_focusedInteractable)
                    {
                        AnnounceRefusal(focusedAgent);
                    }

                    return;
                }

                string? refusal = ExplainTalkRefusal(focusedAgent);
                if (refusal != null)
                {
                    _screenReader.Announce(refusal, AnnouncementPriority.Normal);
                }

                return;
            }

            if (_focusedObject == null || _focusedObject is UsableMachine)
            {
                if (!TrySitOnNearbySeat(out string? outcome))
                {
                    _screenReader.Announce("Nothing to interact.", AnnouncementPriority.Normal);
                }
                else if (outcome != null)
                {
                    _screenReader.Announce(outcome, AnnouncementPriority.Normal);
                }

                return;
            }

            if (!_focusedInteractable)
            {
                AnnounceRefusal(_focusedObject);
            }
        }

        /// <summary>
        /// F while seated (round 89). The game stands the player up unless the seat lets
        /// them talk and a person is in focus; then F talks from the seat — the tavern
        /// board game's host offers a game only to a seated player. A ring choice that left
        /// reach is explained; a person the game will not talk to right now gets the same
        /// explanation as standing (a conversation already starting is left alone).
        /// </summary>
        private void AnnounceSeatedInteractKey(Agent player)
        {
            if (_interactExplanation != null)
            {
                string explanation = _interactExplanation;
                _interactExplanation = null;
                _screenReader.Announce(explanation, AnnouncementPriority.Normal);
                return;
            }

            if (Mission.Current?.Mode == MissionMode.Conversation
                || !HarmonyPatches.InteractionFocusPatches.SeatAllowsTalking(player)
                || !(_focusedObject is Agent focusedAgent))
            {
                return;
            }

            string? refusal = ExplainTalkRefusal(focusedAgent);
            if (refusal != null)
            {
                _screenReader.Announce(refusal, AnnouncementPriority.Normal);
            }
        }

        /// <summary>
        /// The nearby-interactables ring (round 87, user design): Apostrophe steps to
        /// the next thing F could act on, SemiColon to the previous — people within
        /// talking distance, seats and doors within reach, nearest first, re-gathered
        /// live. The choice is handed to the game's own F handler by the focus prefix
        /// (InteractionFocusPatches), so the game sits, talks or uses through its own
        /// code; a choice that has left reach lapses and F says so instead.
        /// </summary>
        private void EnsureRing()
        {
            if (_ring != null)
            {
                return;
            }

            _ring = new NearbyInteractableRing(GatherNearbyInteractables, ReadPlayerState);
            _choiceProvider = TakeChoiceForInteractKey;
            HarmonyPatches.InteractionFocusPatches.ChoiceProvider = _choiceProvider;
        }

        private IReadOnlyList<NearbyInteractable> GatherNearbyInteractables()
        {
            try
            {
                Agent? player = Agent.Main;
                Mission? mission = Mission.Current;
                if (player == null || !player.IsActive() || mission?.Scene == null)
                {
                    return Array.Empty<NearbyInteractable>();
                }

                float elevation = ScreenManager.TopScreen is MissionScreen screen ? screen.CameraElevation : 0f;
                return NearbyInteractableSource.Gather(player, mission, elevation, _log);
            }
            catch (Exception exception)
            {
                if (!_ringFailureLogged)
                {
                    _ringFailureLogged = true;
                    _log.Error("Gathering nearby interactables failed (further failures suppressed).", exception);
                }

                return Array.Empty<NearbyInteractable>();
            }
        }

        private void AnnounceRingStep(bool next)
        {
            if (_ring == null)
            {
                return;
            }

            string line = next ? _ring.Next() : _ring.Previous();
            _screenReader.Announce(line, AnnouncementPriority.Interrupt);
        }

        /// <summary>
        /// The focus prefix's read on the F press: the live choice, consumed, or null —
        /// a choice that has since left reach, or one F cannot act on right now, leaves
        /// its explanation for this press. Seated, only a person or the seat itself is
        /// handed over (the game talks from a chair, or stands the player up); any other
        /// choice stays standing and the press is the game's own stand-up (rounds 89
        /// and 95).
        /// </summary>
        private NearbyInteractable? TakeChoiceForInteractKey(bool seated)
        {
            if (_ring == null)
            {
                return null;
            }

            // Round 94 (the user's design): F acts on the latest choice from either list.
            // The ring decides (TakeForInteractKey, tested); the bracket target is only
            // read when that list spoke last.
            bool fromBrackets = !_ring.HasChoice && _ring.TargetClaims;
            NearbyInteractable? choice = _ring.TakeForInteractKey(
                seated, fromBrackets ? _navigator?.SelectedTarget : null, out string? explanation);
            if (explanation != null)
            {
                _interactExplanation = explanation;
            }

            if (choice == null)
            {
                return null;
            }

            _handoffFocusable = choice.Focusable as IFocusable;
            _log.Debug($"F acts on the {(fromBrackets ? "bracket target" : "chosen interactable")}: "
                + $"{choice.Name} ({choice.Meters:F1} m).");
            return choice;
        }

        /// <summary>
        /// The bracket list was just used (a target chosen, read, or turned to): it speaks
        /// last, so its target is what F acts on once within reach, and an older Apostrophe
        /// choice is dropped (round 94; the field log had F answer "Ransom Broker is no
        /// longer in reach" after a bracket walk to the Game Host).
        /// </summary>
        private void NoteBracketListUsed(MissionNavigator navigator)
        {
            if (navigator.HasSelection)
            {
                _ring?.YieldToTarget();
            }
        }

        private TalkVerdict JudgeTalk(Agent other, out float meters)
        {
            meters = 0f;
            Agent? player = Agent.Main;
            if (player == null)
            {
                return TalkVerdict.Unavailable;
            }

            float elevation = ScreenManager.TopScreen is MissionScreen screen ? screen.CameraElevation : 0f;
            return AgentStatusReader.Judge(player, other, elevation, out meters);
        }

        /// <summary>Null when the game will talk; otherwise the reason, in the game's own terms.</summary>
        private string? ExplainTalkRefusal(Agent other)
        {
            try
            {
                TalkVerdict verdict = JudgeTalk(other, out float meters);
                string name = string.IsNullOrWhiteSpace(other.Name) ? "This person" : other.Name;
                switch (verdict)
                {
                    case TalkVerdict.Possible:
                        return null;
                    case TalkVerdict.TooFar:
                        return AgentActivityWords.TooFar(name, meters);
                    case TalkVerdict.BusyFromBehind:
                        return AgentActivityWords.BusyFromBehind(name, AgentStatusReader.DescribeStatus(other, _log));
                    default:
                        return AgentActivityWords.Unavailable(name);
                }
            }
            catch (Exception exception)
            {
                _log.Error("Judging a talk refusal failed.", exception);
                return null;
            }
        }

        /// <summary>
        /// Sit without aiming: the nearest seat within reach whose standing point the
        /// game itself would let the player use right now (the vacancy, reach and height
        /// checks of UsableMachine.GetValidVacantReachableStandingPointForAgent, then
        /// the interaction component's own gates), started through the same
        /// HandleStartUsingAction the F key runs. Selected navigation targets come
        /// first, so F after "Reached Board game seat" takes that seat. "Sitting."
        /// follows from the object-use event once the player is down. Returns false
        /// when no seat is near at all; an outcome text explains a near seat that
        /// cannot be taken.
        /// </summary>
        private bool TrySitOnNearbySeat(out string? outcome)
        {
            outcome = null;
            Agent? player = Agent.Main;
            Mission? mission = Mission.Current;
            if (player == null || mission?.Scene == null)
            {
                return false;
            }

            if (player.IsUsingGameObject)
            {
                return false; // the game's own F handles standing up
            }

            if (!mission.IsMainAgentObjectInteractionEnabled || !player.IsAbleToUseMachine())
            {
                return false;
            }

            var entities = new List<GameEntity>();
            mission.Scene.GetEntities(ref entities);
            UsableMissionObject? bestPoint = null;
            float bestScore = float.MaxValue;
            string? bestName = null;
            bool seatNear = false;
            bool seatTaken = false;
            NavTarget? selected = _navigator?.SelectedTarget;
            foreach (GameEntity entity in entities)
            {
                UsableMachine? machine = entity.GetFirstScriptOfType<UsableMachine>();
                if (machine == null || !SceneObjectIdentity.IsChair(machine))
                {
                    continue;
                }

                Vec3 origin = entity.GetGlobalFrame().origin;
                float distance = origin.Distance(player.Position);
                if (distance > SeatReachMeters)
                {
                    continue;
                }

                seatNear = true;
                WeakGameEntity pointEntity = machine.GetValidVacantReachableStandingPointForAgent(player);
                if (!pointEntity.IsValid)
                {
                    seatTaken |= HasSeatedUser(machine);
                    continue;
                }

                UsableMissionObject? point = pointEntity.GetFirstScriptOfType<UsableMissionObject>();
                if (point == null || !player.ObjectHasVacantPosition(point) || !player.CanUseObject(point))
                {
                    continue;
                }

                // The selected navigation target's seat wins over a merely nearer one.
                bool isSelected = selected != null
                    && selected.Category == NavTargetCategories.Objects
                    && Math.Abs(selected.X - origin.x) < 0.5f && Math.Abs(selected.Y - origin.y) < 0.5f;
                float score = isSelected ? -1f : distance;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestPoint = point;
                    bestName = machine.GetDescriptionText(default, player)?.ToString() ?? SceneObjectWords.DefaultSeat;
                }
            }

            if (bestPoint == null)
            {
                if (!seatNear)
                {
                    return false;
                }

                outcome = seatTaken ? "The seat is taken." : "The seat is out of reach. Step closer.";
                return true;
            }

            player.HandleStartUsingAction(bestPoint, -1);
            _log.Debug($"Sitting via F on {bestName} at {Math.Sqrt(Math.Max(0f, bestScore)):F1} m.");
            return true;
        }

        private static bool HasSeatedUser(UsableMachine machine)
        {
            foreach (StandingPoint point in machine.StandingPoints)
            {
                if (point.HasUser)
                {
                    return true;
                }
            }

            return false;
        }

        private bool WasAnnouncedRecently(IFocusable focusable)
        {
            DateTime now = DateTime.UtcNow;
            return (ReferenceEquals(_recentFocusA, focusable) && (now - _recentFocusAAt) < FocusRepeatWindow)
                || (ReferenceEquals(_recentFocusB, focusable) && (now - _recentFocusBAt) < FocusRepeatWindow);
        }

        private void RememberAnnouncedFocus(IFocusable focusable)
        {
            // Two slots: a flapping focus alternates between exactly two things.
            _recentFocusB = _recentFocusA;
            _recentFocusBAt = _recentFocusAAt;
            _recentFocusA = focusable;
            _recentFocusAAt = DateTime.UtcNow;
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

            // Where the movement goes (round 108): on a horse, where the horse heads. The
            // view does not have to follow a horse; on foot the look is the heading.
            float headingX = float.NaN;
            float headingY = float.NaN;
            Agent? mount = agent.MountAgent;
            if (mount != null)
            {
                Vec2 heading = mount.GetMovementDirection();
                headingX = heading.x;
                headingY = heading.y;
            }

            return new NavPlayerState(position.x, position.y, position.z, look.x, look.y, eye.z, aimPitch, headingX, headingY);
        }

        /// <summary>What the path key's turn of the ridden horse has to say when it ends ("Horse on course."): round 107.</summary>
        private void AnnounceHorseTurn()
        {
            // The horse faces where the path leads: the view is put there too (round 108).
            // In first person the game carries the view along with a turning horse, so the
            // view the path key had put on the path has left it by now.
            if (RiderSteering.TakeViewDirection(out float towardX, out float towardY))
            {
                Agent? rider = Agent.Main;
                if (rider != null)
                {
                    Vec3 look = rider.LookDirection;
                    double off = NavBearingComposer.SignedAngleDegrees(look.x, look.y, towardX, towardY);
                    _log.Debug($"After the horse's turn the view was {off:F0} degrees off the path; it is put on it.");
                }

                ApplyFacing(towardX, towardY, 0f);
            }

            string? say = RiderSteering.TakeSpeech();
            if (say != null)
            {
                _screenReader.Announce(say, AnnouncementPriority.Normal);
            }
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
