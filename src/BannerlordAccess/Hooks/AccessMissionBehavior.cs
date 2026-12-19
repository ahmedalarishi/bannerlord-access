using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The mod's presence inside every mission, attached from SubModule.OnMissionBehaviorInitialize
    /// (no Harmony needed). It does little of its own: it takes the game's events, the frame and
    /// the keys, and hands each to the part of the scene whose job it is, in the order the scene
    /// needs (round 135). The parts: SceneNavigation, the navigator and the arrival; SceneSounds,
    /// the path beacon, the sweep and pulses; SceneCamera; SceneOrders, the order bar; SceneInteraction,
    /// what the view comes to rest on, F, the ring of things within reach and the seats;
    /// ScenePlayerBody, the fall, the horse, the weapons and items and the stance;
    /// SceneAttackTiming, the attack timing log; and SceneMode, the game's mark of the scene
    /// for the log and for the combat mode. What else needs the scene, the combat and focus
    /// patches and the order overlay, asks the game for this behavior and gets the parts'
    /// answers through it. Keys and focus speech idle while a narration context (escape menu,
    /// dialogs) is up.
    ///
    /// The keys of a scene are read by their table, Input/SceneHotkeys, which asks for what
    /// they mean here through ISceneKeyActions (round 135). A new key or a moved one is the
    /// owner's to decide: .claude/rules/input.md.
    /// </summary>
    public sealed class AccessMissionBehavior : MissionBehavior, ISceneKeyActions
    {
        private readonly Func<bool> _narrationContextActive;
        private readonly NarrationCoordinator? _coordinator;
        private readonly KeyPressTiming _keyPressTiming;

        /// <summary>The failures of this scene, each written once: the next scene writes its own.</summary>
        private readonly LogOnce _once;

        /// <summary>The keys of this scene, and what each asks for (round 135).</summary>
        private readonly SceneHotkeys _keys;

        /// <summary>The attack timing log, idle unless settings.txt asks for it (round 102).</summary>
        private readonly SceneAttackTiming _attackTimingLog;

        /// <summary>The camera: the arrows, the level view, the facing, the view key's answer and the start in first person.</summary>
        private readonly SceneCamera _camera;

        /// <summary>The order bar: the order panel in words, the formations commanded, and F1 to F9 without orders.</summary>
        private readonly SceneOrders _orders;

        /// <summary>The navigation: the navigator, the arrival, the hint of its keys and the horse's turn.</summary>
        private readonly SceneNavigation _navigation;

        /// <summary>The path beacon, the sweep and pulses, fed from the game each frame.</summary>
        private readonly SceneSounds _sounds;

        /// <summary>What the player can interact with: the focus, F, the ring of things within reach, the seats.</summary>
        private readonly SceneInteraction _interaction;

        /// <summary>The player's own body: the fall, the horse, the weapons and items, the stance, the seated walk.</summary>
        private readonly ScenePlayerBody _body;

        /// <summary>The mode the game has the scene in: for the log (round 146), and for the combat mode (round 148).</summary>
        private readonly SceneMode _mode;

        /// <param name="coordinator">The narration of the game's screens: while one of them has the keys, the scene's keys rest.</param>
        /// <param name="keyPressTiming">The timing of the mod's work in a frame a key went down; one for the whole game.</param>
        /// <param name="clock">The mod's one clock.</param>
        /// <param name="keyboard">The keyboard itself, for the key the game binds to its order panel.</param>
        /// <param name="keys">The keyboard, asked by the catalog's actions: the scene's key table asks it.</param>
        /// <param name="combatMode">The combat mode, one for the game; it was told that this scene begins.</param>
        /// <param name="logAttackTiming">True writes a line into the log for each attack of an enemy near the player (settings.txt, LogAttackTiming).</param>
        /// <param name="beacon">The path beacon, or none.</param>
        /// <param name="firstPersonStart">The session's rule for starting in first person; it was told that this scene begins.</param>
        /// <param name="startInFirstPerson">The option StartInFirstPerson, as it is now.</param>
        /// <param name="arrowTurn">How far and how fast Left and Right turn the player: the options' two rows, read at every press.</param>
        /// <param name="sweep">The sweep of what is around the player, or none.</param>
        /// <param name="pulses">Pulses, or none.</param>
        /// <param name="forOneTalk">The scene is there for one talk only (SceneKind): the hint of the scene's keys is not said.</param>
        internal AccessMissionBehavior(
            IScreenReaderService screenReader, LogService log, NarrationCoordinator? coordinator, KeyPressTiming keyPressTiming, IClock clock,
            IInputSource keyboard, KeyReader keys, IGameKeyBindings gameKeys, CombatMode combatMode,
            bool logAttackTiming = false,
            PathBeacon? beacon = null, FirstPersonStart? firstPersonStart = null, Func<bool>? startInFirstPerson = null,
            ArrowTurn? arrowTurn = null, SurroundSweep? sweep = null, Pulses? pulses = null, bool forOneTalk = false)
        {
            _coordinator = coordinator;
            _keyPressTiming = keyPressTiming ?? throw new ArgumentNullException(nameof(keyPressTiming));
            _keys = new SceneHotkeys(keys, this, arrowTurn ?? new ArrowTurn());
            _once = new LogOnce(log);
            _attackTimingLog = new SceneAttackTiming(() => Mission, log, _once, logAttackTiming);
            _camera = new SceneCamera(() => Mission, screenReader, log, _once, firstPersonStart, startInFirstPerson);
            _narrationContextActive = () => _coordinator?.HasFocusedNavigation == true;
            _orders = new SceneOrders(() => Mission, screenReader, keyboard, gameKeys, log, _coordinator, _narrationContextActive);
            _navigation = new SceneNavigation(
                () => Mission, screenReader, log, clock, _coordinator, _camera, _narrationContextActive, forOneTalk, keys.Bindings);
            _sounds = new SceneSounds(() => Mission, log, clock, _narrationContextActive, _navigation, beacon, sweep, pulses);
            _interaction = new SceneInteraction(screenReader, log, _once, clock, _narrationContextActive, _navigation);
            _body = new ScenePlayerBody(() => Mission, screenReader, log, _once, _narrationContextActive, _keys);
            _mode = new SceneMode(() => Mission, combatMode, log, _once);
        }

        /// <summary>The path key's turn of a ridden horse in this scene; the combat patch holds it on every frame.</summary>
        internal RiderSteering Steering => _navigation.Steering;

        /// <summary>Set as the scene ends: from then on this behavior hands nothing to the game's patches.</summary>
        private bool _removed;

        /// <summary>
        /// The order panel described live, for the catalog's order overlay (Ctrl plus O):
        /// the order bar's answer. The catalog asks the game's scene for this behavior (round 132).
        /// </summary>
        internal OrderPanel? ReadOrderPanel() => _orders.ReadOrderPanel();

        /// <summary>
        /// The focus prefix's read on the F press: the interaction's live choice, consumed, or
        /// null. The prefix finds this behavior through the game's scene (round 132); once the
        /// scene is over, there is no choice.
        /// </summary>
        internal NearbyInteractable? TakeChoiceForInteractKey(bool seated)
        {
            return _removed ? null : _interaction.TakeChoiceForInteractKey(seated);
        }

        public override MissionBehaviorType BehaviorType => MissionBehaviorType.Other;

        public override void OnBehaviorInitialize()
        {
            base.OnBehaviorInitialize();
            Begin(lateInitialization: false);
        }

        /// <summary>
        /// The scene begins, in OnBehaviorInitialize, or in the first frame where the game
        /// skipped that: the navigator is made, and the game's item and order events are
        /// subscribed, once. The mode the scene has by then goes into the log.
        /// </summary>
        private MissionNavigator Begin(bool lateInitialization)
        {
            _mode.Witness();
            MissionNavigator navigator = _navigation.EnsureNavigator(lateInitialization);
            _body.SubscribeItemEvents();
            _orders.SubscribeOrderEvents();
            return navigator;
        }

        public override void OnMissionTick(float dt)
        {
            base.OnMissionTick(dt);
            try
            {
                // OnBehaviorInitialize is skipped for behaviors added outside the
                // expected phase; recover visibly rather than staying silent.
                MissionNavigator navigator = _navigation.Navigator ?? Begin(lateInitialization: true);
                _interaction.EnsureRing();
                if (Agent.Main == null || !Agent.Main.IsActive())
                {
                    _mode.Follow(keysAreLive: _body.WasHere && !_narrationContextActive());
                    _sounds.Silence();
                    _orders.Forget();
                    _body.AnnounceDeadKeyPresses();
                    return;
                }

                _mode.Follow(keysAreLive: !_narrationContextActive());
                _camera.StartInFirstPersonIfAsked();
                _attackTimingLog.ObserveAttacksNearby(Agent.Main);
                _navigation.AnnounceKeyHintOnce(dt, navigator);
                _body.AnnouncePendingStance();
                _camera.AnnouncePendingView();
                _body.AnnounceWeaponInHand(Agent.Main, dt);
                _navigation.AnnounceHorseTurn();
                _orders.Tick();
                if (!_narrationContextActive())
                {
                    long keysStarted = _keyPressTiming.Start();
                    _keys.Tick(dt);
                    _keyPressTiming.Finish(keysStarted, "in a scene");
                    _body.AnnounceSeatedMovement(Agent.Main);
                }

                _navigation.CheckArrival(dt, navigator);
                _sounds.Tick(navigator);
            }
            catch (Exception exception)
            {
                // This runs every frame.
                _once.Error("Mission navigation tick failed (further failures suppressed).", exception);
            }
        }

        /// <summary>
        /// The game changed the scene's mode: a fight begins or ends, a conversation, a
        /// deployment. The mode it has now goes into the log (round 146), and to the combat
        /// mode (round 148).
        /// </summary>
        public override void OnMissionModeChange(MissionMode oldMissionMode, bool atStart)
        {
            base.OnMissionModeChange(oldMissionMode, atStart);
            _mode.Changed(atStart);
        }

        public override void OnMeleeHit(Agent attacker, Agent victim, bool isCanceled, AttackCollisionData collisionData)
        {
            base.OnMeleeHit(attacker, victim, isCanceled, collisionData);
            _attackTimingLog.OnMeleeHit(attacker, victim, isCanceled, collisionData);
        }

        public override void OnFocusGained(Agent agent, IFocusable focusableObject, bool isInteractable)
        {
            base.OnFocusGained(agent, focusableObject, isInteractable);
            _interaction.OnFocusGained(agent, focusableObject, isInteractable);
        }

        public override void OnAgentRemoved(
            Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
        {
            base.OnAgentRemoved(affectedAgent, affectorAgent, agentState, blow);
            _body.OnAgentRemoved(affectedAgent, affectorAgent, agentState, blow);
        }

        public override void OnFocusLost(Agent agent, IFocusable focusableObject)
        {
            base.OnFocusLost(agent, focusableObject);
            _interaction.OnFocusLost(agent, focusableObject);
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
            _interaction.AnnounceObjectUse(userAgent, usedObject, starting: true);
        }

        public override void OnObjectStoppedBeingUsed(Agent userAgent, UsableMissionObject usedObject)
        {
            base.OnObjectStoppedBeingUsed(userAgent, usedObject);
            _interaction.AnnounceObjectUse(userAgent, usedObject, starting: false);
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
            _body.AnnounceMountChange(agent, mounted: true);
        }

        public override void OnAgentDismount(Agent agent)
        {
            base.OnAgentDismount(agent);
            _body.AnnounceMountChange(agent, mounted: false);
        }

        public override void OnRemoveBehavior()
        {
            _removed = true;
            _mode.End();
            _body.UnsubscribeItemEvents();
            _orders.Unsubscribe();
            Steering.Reset();
            _sounds.End();
            base.OnRemoveBehavior();
        }

        public override void OnAgentControllerSetToPlayer(Agent agent)
        {
            base.OnAgentControllerSetToPlayer(agent);
            _body.OnAgentControllerSetToPlayer(agent);
        }

        // ---- what the keys of this scene ask for, through their table, SceneHotkeys ----

        void ISceneKeyActions.NextTarget()
        {
            _navigation.Navigator?.CycleNext();
        }

        void ISceneKeyActions.PreviousTarget()
        {
            _navigation.Navigator?.CyclePrevious();
        }

        void ISceneKeyActions.NextCategory()
        {
            _navigation.Navigator?.CycleCategoryNext();
        }

        void ISceneKeyActions.PreviousCategory()
        {
            _navigation.Navigator?.CycleCategoryPrevious();
        }

        void ISceneKeyActions.TurnToPath()
        {
            _navigation.Navigator?.TurnToPath();
        }

        void ISceneKeyActions.ToggleBeacon()
        {
            _sounds.ToggleBeacon();
        }

        void ISceneKeyActions.TurnToTarget()
        {
            _navigation.Navigator?.TurnToTarget();
        }

        void ISceneKeyActions.RepeatTarget()
        {
            _navigation.Navigator?.AnnounceCurrent();
        }

        void ISceneKeyActions.ToggleTracking()
        {
            _navigation.Navigator?.ToggleTracking(beaconOn: _sounds.BeaconIsOn);
        }

        void ISceneKeyActions.SelectTracked()
        {
            _navigation.Navigator?.SelectTracked();
        }

        void ISceneKeyActions.BracketListUsed()
        {
            if (_navigation.Navigator != null)
            {
                _interaction.NoteBracketListUsed(_navigation.Navigator);
            }
        }

        void ISceneKeyActions.Sweep(bool enemiesOnly)
        {
            _sounds.Sweep(enemiesOnly);
        }

        void ISceneKeyActions.PickUp()
        {
            _body.PickUpNearestItem();
        }

        void ISceneKeyActions.ReadEquipment()
        {
            _body.AnnounceEquipment();
        }

        void ISceneKeyActions.WieldNextWeapon()
        {
            _body.WieldNextWeapon();
        }

        void ISceneKeyActions.NextInteractable()
        {
            _interaction.AnnounceRingStep(next: true);
        }

        void ISceneKeyActions.PreviousInteractable()
        {
            _interaction.AnnounceRingStep(next: false);
        }

        void ISceneKeyActions.ToggleCombatMode()
        {
            _mode.ToggleCombatMode();
        }

        /// <summary>
        /// F, the game's interact key: feedback where it otherwise fails silently, with
        /// nothing focused or a thing the game refuses.
        /// </summary>
        void ISceneKeyActions.InteractKey()
        {
            _interaction.AnnounceInteractKey();
        }

        void ISceneKeyActions.WeaponModeKey()
        {
            _body.WeaponModeKey();
        }

        void ISceneKeyActions.DropKey()
        {
            _body.DropKey();
        }

        void ISceneKeyActions.StanceKey()
        {
            _body.StanceKey();
        }

        void ISceneKeyActions.ViewKey()
        {
            _camera.ViewKey();
        }

        void ISceneKeyActions.OrderKey()
        {
            _orders.OrderKey();
        }

        void ISceneKeyActions.Look(float bearingDelta, float tiltDelta, bool sayPitch)
        {
            _camera.ApplyLook(bearingDelta, tiltDelta, sayPitch);
        }

        void ISceneKeyActions.LevelView()
        {
            _camera.LevelView();
        }

        void ISceneKeyActions.SayYouAreDown()
        {
            _body.SayYouAreDown();
        }
    }
}
