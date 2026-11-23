using System;
using System.Collections.Generic;
using BannerlordAccess.Services;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The campaign seam for keyboard travel. Destinations come from Settlement.All
    /// (towns, castles, villages), and travel issues exactly the call the game's own
    /// settlement click makes: NavigationHelper.GetInteractionDataForMainParty followed
    /// by SetMoveGoToSettlement (decompile-verified from SettlementVisual.OnMapClick).
    /// Everything re-queries live and returns safe defaults without a campaign.
    /// </summary>
    public sealed class MapTravelAdapter : IMapTravelProvider
    {
        private readonly LogService _log;

        /// <summary>Quest heroes already logged as positionless (round 89: one hero filled the log every bracket press).</summary>
        private readonly HashSet<string> _positionlessLogged = new HashSet<string>();

        public MapTravelAdapter(LogService log)
        {
            _log = log;
        }

        public MapPartyState? ReadParty()
        {
            try
            {
                if (Campaign.Current == null || MobileParty.MainParty == null)
                {
                    return null;
                }

                MobileParty party = MobileParty.MainParty;
                string modeName = Campaign.Current.TimeControlMode.ToString();
                bool paused = CampaignStatusComposer.IsPausedMode(modeName);
                bool locked = Campaign.Current.TimeControlModeLock;
                bool forced = CampaignStatusComposer.IsForcedTimeMode(modeName);
                return new MapPartyState(party.Position.X, party.Position.Y, party.Speed, paused, locked, forced);
            }
            catch (Exception exception)
            {
                _log.Error("Reading main party state failed.", exception);
                return null;
            }
        }

        private const string PartyIdPrefix = "party:";
        private const string QuestIdPrefix = "quest:";
        private const string HeroIdPrefix = "hero:";

        public void CollectDestinations(List<MapDestination> into)
        {
            if (Campaign.Current == null)
            {
                return;
            }

            foreach (Settlement settlement in Settlement.All)
            {
                if (settlement == null)
                {
                    continue;
                }

                string? category = Categorize(settlement);
                if (category == null)
                {
                    continue;
                }

                string? name = settlement.Name?.ToString();
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                var gate = settlement.GatePosition;
                into.Add(new MapDestination(
                    settlement.StringId, name!, gate.X, gate.Y, category,
                    note: DescribeAvailableQuests(settlement)));
            }

            // Visible mobile parties (raiders, lords, caravans): IsVisible is the game's
            // own spotting state, so this offers exactly what a sighted player sees.
            foreach (MobileParty party in Campaign.Current.MobileParties)
            {
                if (party == null || party == MobileParty.MainParty || !party.IsActive || !party.IsVisible)
                {
                    continue;
                }

                string? name = party.Name?.ToString();
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                into.Add(new MapDestination(
                    PartyIdPrefix + party.StringId,
                    name!,
                    party.Position.X, party.Position.Y,
                    MapDestinationCategories.Parties));
            }

            // Guarded separately: a quest-system hiccup must not take the towns with it.
            try
            {
                CollectQuestTargets(into);
            }
            catch (Exception exception)
            {
                _log.Error("Collecting quest targets failed.", exception);
            }
        }

        /// <summary>
        /// Tracked quest objectives from the game's own QuestManager.TrackedObjects
        /// (public, verified v1.4.7) — the keyboard equivalent of the quest markers a
        /// sighted player sees on the map. The quest journal's tracking toggle (Space)
        /// drives QuestBase.IsTrackEnabled, so untracked quests drop out here too.
        /// </summary>
        private void CollectQuestTargets(List<MapDestination> into)
        {
            var trackedObjects = Campaign.Current?.QuestManager?.TrackedObjects;
            if (trackedObjects == null)
            {
                return;
            }

            foreach (KeyValuePair<ITrackableCampaignObject, List<QuestBase>> pair in trackedObjects)
            {
                ITrackableCampaignObject target = pair.Key;
                if (target == null)
                {
                    continue;
                }

                QuestBase? quest = FirstTrackedQuest(pair.Value);
                if (quest == null)
                {
                    continue;
                }

                string? name;
                string? innerId;
                float x, y;
                if (target is Settlement settlement)
                {
                    innerId = settlement.StringId;
                    var gate = settlement.GatePosition;
                    x = gate.X;
                    y = gate.Y;
                    name = settlement.Name?.ToString();
                }
                else if (target is MobileParty party)
                {
                    if (party == MobileParty.MainParty || !party.IsActive)
                    {
                        continue;
                    }

                    innerId = PartyIdPrefix + party.StringId;
                    x = party.Position.X;
                    y = party.Position.Y;
                    name = party.Name?.ToString();
                }
                else if (target is Hero hero)
                {
                    if (hero.PartyBelongedTo == MobileParty.MainParty)
                    {
                        continue; // the quest giver traveling with you is not a destination
                    }

                    // The game's own resolution (settlement gate, party, or captor) —
                    // and its own Invalid marker for a hero who is nowhere on the map
                    // right now. NaN coordinates from Invalid spoke as "north, about
                    // -2147483648 days away" in the field (round 59); the sighted map
                    // shows no marker for such heroes either, so they are skipped.
                    CampaignVec2 position = hero.GetCampaignPosition();
                    if (!position.IsValid())
                    {
                        if (_positionlessLogged.Add(hero.StringId))
                        {
                            _log.Debug($"Quest target hero '{hero.Name}' has no map position; skipped (logged once).");
                        }

                        continue;
                    }

                    innerId = HeroIdPrefix + hero.StringId;
                    x = position.X;
                    y = position.Y;
                    name = hero.Name?.ToString();
                }
                else
                {
                    _log.Debug($"Quest target type not yet travelable: {target.GetType().FullName}.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(name))
                {
                    name = target.GetName()?.ToString();
                }

                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                into.Add(new MapDestination(
                    QuestIdPrefix + innerId,
                    name!,
                    x, y,
                    MapDestinationCategories.QuestTargets,
                    quest.Title?.ToString()));
            }
        }

        /// <summary>
        /// The map's question-mark marker, spoken: the same
        /// IssueManager.GetNumOfAvailableIssuesInSettlement count that puts the
        /// available-issue icon on the sighted settlement nameplate
        /// (SettlementNameplateEventsVM.RefreshQuestCounts, decompile-verified v1.4.8).
        /// </summary>
        private string? DescribeAvailableQuests(Settlement settlement)
        {
            try
            {
                var issues = Campaign.Current?.IssueManager;
                if (issues == null)
                {
                    return null;
                }

                int available = issues.GetNumOfAvailableIssuesInSettlement(settlement);
                // GetNumOfAvailableIssuesInSettlement EXCLUDES issues you already
                // accepted (IssueQuest != null filter — decompile-verified; field
                // round 63: Tevea's taken quest went silent). Active = being solved,
                // with a running quest (true) or a dispatched companion (false) —
                // the sighted nameplate's separate active icon.
                int active = issues.GetNumOfActiveIssuesInSettlement(settlement, true)
                    + issues.GetNumOfActiveIssuesInSettlement(settlement, false);

                // The nameplate's REMAINING sources (field round 65: Tevea's quest
                // flowed through neither issue counter): quests related to the
                // settlement — given by its people (Item1 true, counted as yours) or
                // merely pointing at it (Item1 false, "part of your quest").
                int involved = 0;
                foreach ((bool givenHere, QuestBase _) in
                    TaleWorlds.CampaignSystem.ViewModelCollection.CampaignUIHelper
                        .GetQuestsRelatedToSettlement(settlement))
                {
                    if (givenHere)
                    {
                        active++;
                    }
                    else
                    {
                        involved++;
                    }
                }

                var parts = new List<string>(3);
                if (available > 0)
                {
                    parts.Add(available == 1 ? "quest available" : $"{available} quests available");
                }

                if (active > 0)
                {
                    parts.Add(active == 1 ? "your quest here" : $"{active} of your quests here");
                }

                if (involved > 0)
                {
                    parts.Add("part of your quest");
                }

                return parts.Count == 0 ? null : string.Join(", ", parts);
            }
            catch (Exception exception)
            {
                _log.Error("Reading settlement issues failed.", exception);
                return null;
            }
        }

        private static QuestBase? FirstTrackedQuest(List<QuestBase>? quests)
        {
            if (quests == null)
            {
                return null;
            }

            foreach (QuestBase quest in quests)
            {
                if (quest != null && quest.IsTrackEnabled)
                {
                    return quest;
                }
            }

            return null;
        }

        public bool TryTravelTo(string destinationId)
        {
            if (Campaign.Current == null || MobileParty.MainParty == null)
            {
                return false;
            }

            // Quest-target ids wrap the underlying object's id; strip and dispatch —
            // settlements travel, parties engage, heroes resolve to wherever they are now.
            if (destinationId.StartsWith(QuestIdPrefix, StringComparison.Ordinal))
            {
                destinationId = destinationId.Substring(QuestIdPrefix.Length);
                if (destinationId.StartsWith(HeroIdPrefix, StringComparison.Ordinal))
                {
                    return TryTravelToHero(destinationId.Substring(HeroIdPrefix.Length));
                }
            }

            if (destinationId.StartsWith(PartyIdPrefix, StringComparison.Ordinal))
            {
                return TryEngageParty(destinationId.Substring(PartyIdPrefix.Length));
            }

            Settlement? destination = Settlement.Find(destinationId);
            if (destination == null)
            {
                _log.Warn($"Travel target '{destinationId}' no longer resolves to a settlement.");
                return false;
            }

            NavigationHelper.GetInteractionDataForMainParty(
                destination,
                out bool canNavigate,
                out MobileParty.NavigationType navigationType,
                out bool isTargetingPort);
            if (!canNavigate)
            {
                _log.Info($"Travel refused by the navigation check: {destination.Name} ({DescribeCommandState()}).");
                return false;
            }

            // The arrow keys steer the party directly (PartyMove* bindings) and leave
            // ForceAiNoPathMode set; while it is up, the map view re-issues "go to
            // current position" every tick, silently stomping any travel command. The
            // game's own click handler clears it (MapScreen, decompile-verified) — so
            // must we. This was the "G refuses after pressing arrows" field bug.
            MobileParty.MainParty.ForceAiNoPathMode = false;
            MobileParty.MainParty.SetMoveGoToSettlement(destination, navigationType, isTargetingPort);
            _log.Info($"Travel command issued: {destination.Name} ({navigationType}; {DescribeCommandState()}).");
            return true;
        }

        /// <summary>
        /// The map click on open terrain, mirrored (MapScreen.HandleLeftMouseButtonClick
        /// and MapState.ProcessTravel, decompile-verified v1.5.7): no menu up, no naval
        /// auto travel and the camera's input gate as the click checks them, the point taken as
        /// land first and sea second (the screen's own rule for a clicked point), the
        /// navigation model's own verdict, no map event — then ProcessTravel, which
        /// clears arrow steering, handles embarking, and issues SetMoveGoToPoint.
        /// </summary>
        public PointTravelVerdict TryTravelToPoint(float x, float y)
        {
            if (Campaign.Current == null || MobileParty.MainParty == null)
            {
                return PointTravelVerdict.Unavailable;
            }

            object? screen = GameLocation.TopMapScreen();
            if (screen == null)
            {
                return PointTravelVerdict.Unavailable;
            }

            if (!(Narration.ReflectionAccess.ReadProperty<object>(screen, "MapState", _log)
                is TaleWorlds.CampaignSystem.GameState.MapState mapState) || mapState.AtMenu)
            {
                _log.Info("Travel to point refused: no map state or a menu is up.");
                return PointTravelVerdict.Unavailable;
            }

            // The click ignores open terrain while the party sails on naval auto travel
            // (v1.5.7). The earlier mirror read a raft flag from the map screen, which
            // never had one; the flag lives on the party and the click checks this one.
            if (MobileParty.MainParty.IsInNavalAutoTravel)
            {
                _log.Info("Travel to point refused: the party is on naval auto travel.");
                return PointTravelVerdict.Unavailable;
            }

            object? cameraView = Narration.ReflectionAccess.ReadProperty<object>(screen, "MapCameraView", _log);
            if (cameraView == null || !Narration.ReflectionAccess.ReadProperty<bool>(cameraView, "ProcessCameraInput", _log))
            {
                _log.Info("Travel to point refused: the map camera is not taking input.");
                return PointTravelVerdict.Unavailable;
            }

            var point = new CampaignVec2(new Vec2(x, y), true);
            if (!point.Face.IsValid())
            {
                point = new CampaignVec2(new Vec2(x, y), false);
                if (!point.Face.IsValid())
                {
                    _log.Info($"Travel to point refused: ({x:F1}, {y:F1}) is off the navigation mesh.");
                    return PointTravelVerdict.Unreachable;
                }
            }

            if (!NavigationHelper.CanPlayerNavigateToPosition(point, out MobileParty.NavigationType navigationType))
            {
                _log.Info($"Travel to point refused by the navigation check: ({x:F1}, {y:F1}), land={point.IsOnLand} ({DescribeCommandState()}).");
                return PointTravelVerdict.Unreachable;
            }

            if (MobileParty.MainParty.MapEvent != null)
            {
                _log.Info($"Travel to point refused: the party is in a map event ({DescribeCommandState()}).");
                return PointTravelVerdict.InEncounter;
            }

            mapState.ProcessTravel(point);
            _log.Info($"Travel to point issued: ({x:F1}, {y:F1}), land={point.IsOnLand} ({navigationType}; {DescribeCommandState()}).");
            return PointTravelVerdict.Accepted;
        }

        /// <summary>
        /// Campaign state that decides whether an accepted move command actually moves the
        /// party — logged with every command so "G did nothing" reports are diagnosable.
        /// </summary>
        private static string DescribeCommandState()
        {
            Campaign? campaign = Campaign.Current;
            MobileParty? party = MobileParty.MainParty;
            if (campaign == null || party == null)
            {
                return "no campaign";
            }

            // The menu context is a prime suspect whenever the time lock sticks: the
            // game's own time control refuses while a non-wait menu context is up
            // (MapTimeControlVM.ExecuteTimeControlChange, decompile-verified), and a
            // wait menu can hold the map in place invisibly.
            string menu = campaign.CurrentMenuContext?.GameMenu?.StringId ?? "none";
            return $"mode={campaign.TimeControlMode}, lock={campaign.TimeControlModeLock}, "
                + $"mapEvent={party.MapEvent != null}, menu={menu}";
        }

        /// <summary>
        /// Mirror of the game's own party click (MobilePartyVisual.OnMapClick,
        /// decompile-verified): same-sea check, CanPlayerNavigateToPosition for the
        /// navigation type, then SetMoveEngageParty.
        /// </summary>
        private bool TryEngageParty(string partyId)
        {
            MobileParty? target = null;
            foreach (MobileParty party in Campaign.Current.MobileParties)
            {
                if (party != null && party.StringId == partyId)
                {
                    target = party;
                    break;
                }
            }

            if (target == null || !target.IsActive)
            {
                _log.Warn($"Engage target '{partyId}' no longer resolves to a party.");
                return false;
            }

            if (target.IsCurrentlyAtSea != MobileParty.MainParty.IsCurrentlyAtSea
                || !NavigationHelper.CanPlayerNavigateToPosition(
                    target.Position, out MobileParty.NavigationType navigationType))
            {
                _log.Info($"Engage refused by the navigation check: {target.Name} ({DescribeCommandState()}).");
                return false;
            }

            MobileParty.MainParty.ForceAiNoPathMode = false; // clear arrow-steering, as the click does
            MobileParty.MainParty.SetMoveEngageParty(target, navigationType);
            _log.Info($"Engage command issued: {target.Name} ({navigationType}; {DescribeCommandState()}).");
            return true;
        }

        /// <summary>
        /// A hero target is wherever the hero is NOW (re-resolved at travel time, never
        /// cached): their settlement travels there, their party engages it.
        /// </summary>
        private bool TryTravelToHero(string heroId)
        {
            Hero? target = null;
            foreach (Hero hero in Hero.AllAliveHeroes)
            {
                if (hero != null && hero.StringId == heroId)
                {
                    target = hero;
                    break;
                }
            }

            if (target == null)
            {
                _log.Warn($"Travel target hero '{heroId}' no longer resolves.");
                return false;
            }

            if (target.CurrentSettlement != null)
            {
                return TryTravelTo(target.CurrentSettlement.StringId);
            }

            MobileParty? party = target.PartyBelongedTo;
            if (party != null && party != MobileParty.MainParty)
            {
                return TryEngageParty(party.StringId);
            }

            _log.Info($"Hero '{target.Name}' is neither in a settlement nor a party; cannot travel.");
            return false;
        }

        public void Stop()
        {
            if (MobileParty.MainParty == null)
            {
                return;
            }

            MobileParty.MainParty.ForceAiNoPathMode = false; // clear arrow-steering, as the click does
            MobileParty.MainParty.SetMoveModeHold();
            _log.Info("Party set to hold.");
        }

        private static string? Categorize(Settlement settlement)
        {
            if (settlement.IsTown)
            {
                return MapDestinationCategories.Towns;
            }

            if (settlement.IsCastle)
            {
                return MapDestinationCategories.Castles;
            }

            if (settlement.IsVillage)
            {
                return MapDestinationCategories.Villages;
            }

            if (settlement.IsHideout)
            {
                // The game's own reveal state: unrevealed hideouts exist all over the
                // map, and offering them would leak what a sighted player cannot see.
                // v1.5.7 dropped Hideout.IsSpotted; the nameplate now shows a hideout
                // exactly while Settlement.IsVisible (SettlementNameplateVM, decompile-
                // verified). Sighted players hunt the shown ones by hovering rocks near
                // a text label — this category is that hunt, solved.
                Hideout? hideout = settlement.Hideout;
                return hideout != null && settlement.IsVisible
                    ? MapDestinationCategories.Hideouts
                    : null;
            }

            return null;
        }
    }
}
