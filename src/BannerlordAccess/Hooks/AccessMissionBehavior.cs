using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Audio;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.Screens;
using TaleWorlds.MountAndBlade.ViewModelCollection.Order;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The mod's presence inside every mission, attached from SubModule.OnMissionBehaviorInitialize
    /// (no Harmony needed). Its key table reads the keys of a scene, and it hands each to the
    /// piece that acts on it: the mission navigator (the bracket keys step through the targets,
    /// M turns onto the path, Comma turns to the target, Period says it again), the path beacon,
    /// the sweep, the camera and the order panel. It also watches for arrival, and speaks what
    /// the player's view comes to rest on, from the game's own OnFocusGained event and in the
    /// game's own interaction prompt (round 92). Keys and focus speech idle while a narration
    /// context (escape menu, dialogs) is up.
    ///
    /// The keys of a scene are read by their table, Input/SceneHotkeys, which says which key
    /// means what and asks for it here through ISceneKeyActions (round 135). A new key or a
    /// moved one is the owner's to decide: .claude/rules/input.md.
    /// </summary>
    public sealed class AccessMissionBehavior : MissionBehavior, ISceneKeyActions
    {
        private const float PickupReachMeters = 3f;
        private readonly IScreenReaderService _screenReader;
        private readonly LogService _log;
        private readonly Func<bool> _narrationContextActive;
        private readonly NarrationCoordinator? _coordinator;
        private readonly KeyPressTiming _keyPressTiming;
        private bool _itemEventsSubscribed;

        /// <summary>The failures of this scene, each written once: the next scene writes its own.</summary>
        private readonly LogOnce _once;
        private Agent? _wieldSubscribedAgent;
        private bool _stanceAnnouncePending;
        /// <summary>The keys of this scene: which key asks for what (round 135).</summary>
        private readonly SceneHotkeys _keys;
        private readonly SeatedMoveNotice _seatedMoveNotice = new SeatedMoveNotice();
        private readonly WeaponModeNotice _weaponMode = new WeaponModeNotice();
        /// <summary>The attack timing log, idle unless settings.txt asks for it (round 102).</summary>
        private readonly SceneAttackTiming _attackTimingLog;

        /// <summary>The camera: the arrows, the level view, the facing, the view key's answer and the start in first person.</summary>
        private readonly SceneCamera _camera;

        /// <summary>The order bar: the order panel in words, the formations commanded, and F1 to F9 without orders.</summary>
        private readonly SceneOrders _orders;

        /// <summary>The navigation: the navigator, the arrival, the hint of its keys and the horse's turn.</summary>
        private readonly SceneNavigation _navigation;

        /// <summary>The path beacon and the sweep, fed from the game each frame.</summary>
        private readonly SceneSounds _sounds;

        /// <summary>What the player can interact with: the focus, F, the ring of things within reach, the seats.</summary>
        private readonly SceneInteraction _interaction;
        /// <param name="coordinator">The narration of the game's screens: while one of them has the keys, the scene's keys rest.</param>
        /// <param name="keyPressTiming">The timing of the mod's work in a frame a key went down; one for the whole game.</param>
        /// <param name="clock">The mod's one clock.</param>
        /// <param name="input">The keyboard, through the seam: the scene's key table reads it.</param>
        /// <param name="logAttackTiming">True writes a line into the log for each attack of an enemy near the player (settings.txt, LogAttackTiming).</param>
        /// <param name="beacon">The path beacon, or none.</param>
        /// <param name="firstPersonStart">The session's rule for starting in first person; it was told that this scene begins.</param>
        /// <param name="startInFirstPerson">The option StartInFirstPerson, as it is now.</param>
        /// <param name="arrowTurn">How far and how fast Left and Right turn the player: the options' two rows, read at every press.</param>
        /// <param name="sweep">The sweep of what is around the player, or none.</param>
        internal AccessMissionBehavior(
            IScreenReaderService screenReader, LogService log, NarrationCoordinator? coordinator, KeyPressTiming keyPressTiming, IClock clock,
            IInputSource input,
            bool logAttackTiming = false,
            PathBeacon? beacon = null, FirstPersonStart? firstPersonStart = null, Func<bool>? startInFirstPerson = null,
            ArrowTurn? arrowTurn = null, SurroundSweep? sweep = null)
        {
            _coordinator = coordinator;
            _keyPressTiming = keyPressTiming ?? throw new ArgumentNullException(nameof(keyPressTiming));
            _keys = new SceneHotkeys(input, this, arrowTurn ?? new ArrowTurn());
            _screenReader = screenReader;
            _log = log;
            _once = new LogOnce(log);
            _attackTimingLog = new SceneAttackTiming(() => Mission, log, _once, logAttackTiming);
            _camera = new SceneCamera(() => Mission, screenReader, log, _once, firstPersonStart, startInFirstPerson);
            _narrationContextActive = () => _coordinator?.HasFocusedNavigation == true;
            _orders = new SceneOrders(() => Mission, screenReader, log, _coordinator, _narrationContextActive);
            _navigation = new SceneNavigation(() => Mission, screenReader, log, clock, _coordinator, _camera, _narrationContextActive);
            _sounds = new SceneSounds(() => Mission, log, clock, _narrationContextActive, _navigation, beacon, sweep);
            _interaction = new SceneInteraction(screenReader, log, _once, clock, _narrationContextActive, _navigation);
        }

        /// <summary>The path key's turn of a ridden horse in this scene; the combat patch holds it on every frame.</summary>
        internal RiderSteering Steering => _navigation.Steering;

        /// <summary>Set as the scene ends: from then on this behavior hands nothing to the game's patches.</summary>
        private bool _removed;

        /// <summary>
        /// The order panel described live, for the catalog's order overlay (Ctrl plus O):
        /// the order bar's answer. The catalog asks the game's scene for this behavior (round 132).
        /// </summary>
        internal string? DescribeOrderPanel() => _orders.DescribeOrderPanel();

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
        /// subscribed, once.
        /// </summary>
        private MissionNavigator Begin(bool lateInitialization)
        {
            MissionNavigator navigator = _navigation.EnsureNavigator(lateInitialization);
            SubscribeItemEvents();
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
                    _sounds.Silence();
                    _orders.Forget();
                    AnnounceDeadKeyPresses();
                    return;
                }

                _camera.StartInFirstPersonIfAsked();
                _attackTimingLog.ObserveAttacksNearby(Agent.Main);
                _navigation.AnnounceKeyHintOnce(dt, navigator);
                AnnouncePendingStance();
                _camera.AnnouncePendingView();
                AnnounceWeaponModeChange(Agent.Main);
                _navigation.AnnounceHorseTurn();
                _orders.Tick();
                if (!_narrationContextActive())
                {
                    long keysStarted = _keyPressTiming.Start();
                    _keys.Tick(dt);
                    _keyPressTiming.Finish(keysStarted, "in a scene");
                    AnnounceSeatedMovement(Agent.Main);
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
                _once.Error("Death narration failed (further failures suppressed).", exception);
            }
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
                _once.Error("Mount narration failed (further failures suppressed).", exception);
            }
        }

        public override void OnRemoveBehavior()
        {
            _removed = true;
            if (_itemEventsSubscribed && Mission != null)
            {
                _itemEventsSubscribed = false;
                Mission.OnItemPickUp -= HandleItemPickUp;
                Mission.OnItemDrop -= HandleItemDrop;
            }

            _orders.Unsubscribe();

            Steering.Reset();
            _sounds.End();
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

            _keys.TickWhileDown();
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
                _once.Error("Wield narration failed (further failures suppressed).", exception);
            }
        }

        /// <summary>Once, as the scene's navigator is made: the game's item events, which this scene then answers.</summary>
        private void SubscribeItemEvents()
        {
            if (Mission != null && !_itemEventsSubscribed)
            {
                _itemEventsSubscribed = true;
                Mission.OnItemPickUp += HandleItemPickUp;
                Mission.OnItemDrop += HandleItemDrop;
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
                _once.Error("Item event narration failed (further failures suppressed).", exception);
            }
        }

        // ---- what the keys of this scene ask for: the table, SceneHotkeys, says which key means what ----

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
            PickUpNearestItem();
        }

        void ISceneKeyActions.ReadEquipment()
        {
            AnnounceEquipment();
        }

        void ISceneKeyActions.WieldNextWeapon()
        {
            WieldNextWeapon();
        }

        void ISceneKeyActions.NextInteractable()
        {
            _interaction.AnnounceRingStep(next: true);
        }

        void ISceneKeyActions.PreviousInteractable()
        {
            _interaction.AnnounceRingStep(next: false);
        }

        /// <summary>
        /// F, the game's interact key: feedback where it otherwise fails silently, with
        /// nothing focused or a thing the game refuses.
        /// </summary>
        void ISceneKeyActions.InteractKey()
        {
            _interaction.AnnounceInteractKey();
        }

        /// <summary>X or U with empty hands, or with a weapon that has one mode only.</summary>
        void ISceneKeyActions.WeaponModeKey()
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

        /// <summary>G with empty hands.</summary>
        void ISceneKeyActions.DropKey()
        {
            if (Agent.Main != null && Agent.Main.WieldedWeapon.IsEmpty)
            {
                _screenReader.Announce("Nothing to drop.", AnnouncementPriority.Normal);
            }
        }

        /// <summary>Z or CapsLock: the stance is read next tick, after the game's controller has applied the change.</summary>
        void ISceneKeyActions.StanceKey()
        {
            _stanceAnnouncePending = true; // state settles after the controller's tick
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
            _screenReader.Announce("You are down. The battle continues.", AnnouncementPriority.Normal);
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
                _once.Error("Pickup key failed (further failures suppressed).", exception);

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
                _once.Error("Wield key failed (further failures suppressed).", exception);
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
                && (player.IsSitting() || player.CurrentlyUsedGameObject?.GetType().Name == SceneInteraction.ChairUsePointTypeName);
            bool movementInput = player.MovementInputVector.IsNonZero() || _keys.MovementKeysHeld();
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
                _once.Error("Equipment readout failed (further failures suppressed).", exception);
            }
        }
    }
}
