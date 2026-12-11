using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The player's own body in a scene: a fall, and the keys of the body pressed after it;
    /// the horse mounted and left (round 95); the weapon in hand, its mode (round 96) and the
    /// next one drawn; items picked up, dropped and taken from the ground; the stance; what
    /// is carried; and a walk tried while seated. A part of the scene's behavior, which hands
    /// it the game's events, the frame and the keys; cut from it whole in round 135.
    /// </summary>
    internal sealed class ScenePlayerBody
    {
        private const float PickupReachMeters = 3f;

        private readonly Func<Mission> _mission;
        private readonly IScreenReaderService _screenReader;
        private readonly LogService _log;
        private readonly LogOnce _once;
        private readonly Func<bool> _narrationContextActive;
        private readonly SceneHotkeys _keys;

        private bool _itemEventsSubscribed;
        private Agent? _wieldSubscribedAgent;
        private bool _stanceAnnouncePending;
        private readonly SeatedMoveNotice _seatedMoveNotice = new SeatedMoveNotice();
        private readonly WeaponModeNotice _weaponMode = new WeaponModeNotice();

        /// <param name="mission">The scene's mission, as the behavior has it at the moment of asking.</param>
        /// <param name="screenReader">The one way to speech.</param>
        /// <param name="log">The mod's log.</param>
        /// <param name="once">The scene's failures, each written once: the behavior's own.</param>
        /// <param name="narrationContextActive">True while one of the game's screens has the keys.</param>
        /// <param name="keys">The scene's key table: it hears the body's keys after a fall, and the walking keys while seated.</param>
        internal ScenePlayerBody(
            Func<Mission> mission, IScreenReaderService screenReader, LogService log, LogOnce once, Func<bool> narrationContextActive,
            SceneHotkeys keys)
        {
            _mission = mission ?? throw new ArgumentNullException(nameof(mission));
            _screenReader = screenReader ?? throw new ArgumentNullException(nameof(screenReader));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _once = once ?? throw new ArgumentNullException(nameof(once));
            _narrationContextActive = narrationContextActive ?? throw new ArgumentNullException(nameof(narrationContextActive));
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
        }

        private Mission Mission => _mission();

        internal void OnAgentRemoved(
            Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
        {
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

        internal void AnnounceMountChange(Agent? agent, bool mounted)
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

        internal void OnAgentControllerSetToPlayer(Agent agent)
        {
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

        internal void UnsubscribeWieldChanges()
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
        internal void SubscribeItemEvents()
        {
            if (Mission != null && !_itemEventsSubscribed)
            {
                _itemEventsSubscribed = true;
                Mission.OnItemPickUp += HandleItemPickUp;
                Mission.OnItemDrop += HandleItemDrop;
            }
        }

        /// <summary>The scene ends: the game's item events are left.</summary>
        internal void UnsubscribeItemEvents()
        {
            if (_itemEventsSubscribed && Mission != null)
            {
                _itemEventsSubscribed = false;
                Mission.OnItemPickUp -= HandleItemPickUp;
                Mission.OnItemDrop -= HandleItemDrop;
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

        /// <summary>
        /// Feedback when the player, having fallen, still presses action keys. Formation
        /// orders and the arrows keep working (the game allows commanding after death);
        /// only the personal-action keys answer this way. Gated on having HAD a live
        /// agent, so mission loading never claims the player is down.
        /// </summary>
        internal void AnnounceDeadKeyPresses()
        {
            if (_wieldSubscribedAgent == null || _narrationContextActive())
            {
                return;
            }

            _keys.TickWhileDown();
        }

        internal void AnnouncePendingStance()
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
        internal void AnnounceWeaponModeChange(Agent player)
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
        /// A movement key pressed while seated (round 94, the user's ask): the game locks
        /// a seated player in place and says nothing. The movement input is the game's
        /// own (Agent.MovementInputVector, set from the bound movement keys every tick by
        /// MissionMainAgentController; decompile-verified v1.5.7), with the default W A S
        /// D keys as a second witness.
        /// </summary>
        internal void AnnounceSeatedMovement(Agent player)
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

        /// <summary>X or U with empty hands, or with a weapon that has one mode only.</summary>
        internal void WeaponModeKey()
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
        internal void DropKey()
        {
            if (Agent.Main != null && Agent.Main.WieldedWeapon.IsEmpty)
            {
                _screenReader.Announce("Nothing to drop.", AnnouncementPriority.Normal);
            }
        }

        /// <summary>Z or CapsLock: the stance is read next tick, after the game's controller has applied the change.</summary>
        internal void StanceKey()
        {
            _stanceAnnouncePending = true; // state settles after the controller's tick
        }

        internal void SayYouAreDown()
        {
            _screenReader.Announce("You are down. The battle continues.", AnnouncementPriority.Normal);
        }

        /// <summary>
        /// The game's own equip path (the tutorial's EquipWeaponsToPlayer uses the same
        /// call): pick up the nearest ground item within reach. Success announces itself
        /// through the Mission.OnItemPickUp event.
        /// </summary>
        internal void PickUpNearestItem()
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
        internal void WieldNextWeapon()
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
        /// On-demand readout of hands AND carried slots (Q). Sheathed weapons are invisible
        /// to a blind player otherwise — and the training field actively confiscates
        /// weapons outside rack trainings, so "Carrying nothing" is real information.
        /// </summary>
        internal void AnnounceEquipment()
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
