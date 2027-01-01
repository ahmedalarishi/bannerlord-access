using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.Screens;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// What the player can interact with in a scene: what the view comes to rest on, in the
    /// game's own prompt (round 92); the F key where the game stays silent, with a seat
    /// taken without aiming; the ring of things within reach on Apostrophe and SemiColon,
    /// whose choice the focus patch hands to the game's F; and sitting down and standing
    /// up. A part of the scene's behavior, which hands it the game's events and the keys;
    /// cut from it whole in round 135.
    /// </summary>
    internal sealed class SceneInteraction
    {
        // The SandBox chair's standing point (ChairUsePoint : AnimationPoint), matched by
        // name so the mod keeps zero SandBox references.
        internal const string ChairUsePointTypeName = "ChairUsePoint";

        private const float SeatReachMeters = 2.5f;
        private static readonly TimeSpan FocusRepeatWindow = TimeSpan.FromSeconds(1.5);

        private readonly IScreenReaderService _screenReader;
        private readonly LogService _log;
        private readonly LogOnce _once;
        private readonly IClock _clock;
        private readonly Func<bool> _narrationContextActive;
        private readonly SceneNavigation _navigation;

        private IFocusable? _focusedObject;
        private bool _focusedInteractable;
        private IFocusable? _recentFocusA;
        private DateTime _recentFocusAAt;
        private IFocusable? _recentFocusB;
        private DateTime _recentFocusBAt;
        private readonly StandUpGrace _standUpGrace = new StandUpGrace();
        private NearbyInteractableRing? _ring;
        private IFocusable? _handoffFocusable;
        private string? _interactExplanation;

        /// <param name="screenReader">The one way to speech.</param>
        /// <param name="log">The mod's log.</param>
        /// <param name="once">The scene's failures, each written once: the behavior's own.</param>
        /// <param name="clock">The mod's one clock.</param>
        /// <param name="narrationContextActive">True while one of the game's screens has the keys.</param>
        /// <param name="navigation">The scene's navigation: F acts on its target when the bracket list spoke last.</param>
        internal SceneInteraction(
            IScreenReaderService screenReader, LogService log, LogOnce once, IClock clock, Func<bool> narrationContextActive,
            SceneNavigation navigation)
        {
            _screenReader = screenReader ?? throw new ArgumentNullException(nameof(screenReader));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _once = once ?? throw new ArgumentNullException(nameof(once));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _narrationContextActive = narrationContextActive ?? throw new ArgumentNullException(nameof(narrationContextActive));
            _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
        }

        internal void OnFocusGained(Agent agent, IFocusable focusableObject, bool isInteractable)
        {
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
                // Some focusables may reject a default entity argument.
                _once.Error("Focus narration failed (further failures suppressed).", exception);
            }
        }

        internal void OnFocusLost(Agent agent, IFocusable focusableObject)
        {
            if (agent == Agent.Main && ReferenceEquals(_focusedObject, focusableObject))
            {
                _focusedObject = null;
                _focusedInteractable = false;
            }
        }

        internal void AnnounceObjectUse(Agent? userAgent, UsableMissionObject? usedObject, bool starting)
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
                    _screenReader.Announce(starting ? SceneObjectWords.Sitting : SceneObjectWords.StandingUp, AnnouncementPriority.Normal);
                }
            }
            catch (Exception exception)
            {
                _once.Error("Object-use narration failed (further failures suppressed).", exception);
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
                FocusIdentity(focusable, player, identity) ?? FocusPromptComposer.UnnamedThing, action, FocusPromptReader.InteractKeyIcon(_log));
            _screenReader.Announce(line ?? FocusPromptComposer.NotAvailable, AnnouncementPriority.Normal);
        }

        /// <summary>What a focusable is called: the mod's seat or door name, else the game's prompt, else its own name.</summary>
        private string? FocusIdentity(IFocusable focusable, Agent player, string? promptIdentity)
        {
            UsableMachine? machine = SceneObjectIdentity.MachineOf(focusable);
            return (machine == null ? null : SceneObjectIdentity.Describe(machine, player, _log))
                ?? FocusPromptComposer.Speech(promptIdentity)
                ?? FocusPromptReader.OwnName(focusable, player, _log);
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
        internal void AnnounceInteractKey()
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
            if (SayPendingExplanation())
            {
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

                SayTalkRefusal(focusedAgent);
                return;
            }

            if (_focusedObject == null || _focusedObject is UsableMachine)
            {
                if (!TrySitOnNearbySeat(out string? outcome))
                {
                    _screenReader.Announce(FocusPromptComposer.NothingToInteract, AnnouncementPriority.Normal);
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
            if (SayPendingExplanation())
            {
                return;
            }

            if (Mission.Current?.Mode == MissionMode.Conversation
                || !HarmonyPatches.InteractionFocusPatches.SeatAllowsTalking(player)
                || !(_focusedObject is Agent focusedAgent))
            {
                return;
            }

            SayTalkRefusal(focusedAgent);
        }

        /// <summary>
        /// Says, once, the explanation the focus prefix left for this F press, and whether there
        /// was one: a ring choice that has left reach, or one F cannot act on right now.
        /// </summary>
        private bool SayPendingExplanation()
        {
            if (_interactExplanation == null)
            {
                return false;
            }

            string explanation = _interactExplanation;
            _interactExplanation = null;
            _screenReader.Announce(explanation, AnnouncementPriority.Normal);
            return true;
        }

        /// <summary>Says why the game will not talk to this person right now, where it will not.</summary>
        private void SayTalkRefusal(Agent person)
        {
            string? refusal = ExplainTalkRefusal(person);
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
        internal void EnsureRing()
        {
            if (_ring != null)
            {
                return;
            }

            _ring = new NearbyInteractableRing(GatherNearbyInteractables, SceneNavigation.ReadPlayerState);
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
                _once.Error("Gathering nearby interactables failed (further failures suppressed).", exception);

                return Array.Empty<NearbyInteractable>();
            }
        }

        internal void AnnounceRingStep(bool next)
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
        /// and 95). The behavior asks it for the prefix while the scene lasts.
        /// </summary>
        internal NearbyInteractable? TakeChoiceForInteractKey(bool seated)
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
                seated, fromBrackets ? _navigation.Navigator?.SelectedTarget : null, out string? explanation);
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
        internal void NoteBracketListUsed(MissionNavigator navigator)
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
                string name = AgentActivityWords.Who(other.Name);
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
            NavTarget? selected = _navigation.Navigator?.SelectedTarget;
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

                outcome = seatTaken ? SceneObjectWords.SeatTaken : SceneObjectWords.SeatOutOfReach;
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
            DateTime now = _clock.UtcNow;
            return (ReferenceEquals(_recentFocusA, focusable) && (now - _recentFocusAAt) < FocusRepeatWindow)
                || (ReferenceEquals(_recentFocusB, focusable) && (now - _recentFocusBAt) < FocusRepeatWindow);
        }

        private void RememberAnnouncedFocus(IFocusable focusable)
        {
            // Two slots: a flapping focus alternates between exactly two things.
            _recentFocusB = _recentFocusA;
            _recentFocusBAt = _recentFocusAAt;
            _recentFocusA = focusable;
            _recentFocusAAt = _clock.UtcNow;
        }
    }
}
