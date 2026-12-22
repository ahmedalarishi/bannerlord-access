using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Map;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The campaign seam for keyboard travel. Destinations come from Settlement.All
    /// (towns, castles, villages), and travel issues exactly the call the game's own
    /// settlement click makes: NavigationHelper.GetInteractionDataForMainParty followed
    /// by SetMoveGoToSettlement (decompile-verified from SettlementVisual.OnMapClick).
    /// Everything re-queries live and returns safe defaults without a campaign.
    /// </summary>
    public sealed partial class MapTravelAdapter : IMapTravelProvider
    {
        private readonly LogService _log;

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
                return CampaignStatusComposer.PartyStateOf(
                    party.Position.X, party.Position.Y, party.Speed,
                    Campaign.Current.TimeControlMode.ToString(), CampaignStatusAdapter.ShownTimeMode(),
                    Campaign.Current.TimeControlModeLock);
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
                    note: DescribePlate(settlement, () => DescribeQuests(settlement)),
                    plate: DescribeSide(settlement),
                    isHere: IsPartyAt(settlement)));
            }

            // Visible mobile parties (raiders, lords, caravans): IsVisible is the game's
            // own spotting state, so this offers exactly what a sighted player sees.
            foreach (MobileParty party in Campaign.Current.MobileParties)
            {
                if (!IsInSight(party))
                {
                    continue;
                }

                string? name = NameOf(party);
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                into.Add(new MapDestination(
                    PartyIdPrefix + party.StringId,
                    name!,
                    party.Position.X, party.Position.Y,
                    MapDestinationCategories.Parties,
                    plate: DescribePlate(party),
                    partyId: party.StringId));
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
                string? note = null;
                string? plate = null;
                string? partyId = null;
                bool isHere = false;
                float x, y;
                if (target is Settlement settlement)
                {
                    innerId = settlement.StringId;
                    var gate = settlement.GatePosition;
                    x = gate.X;
                    y = gate.Y;
                    name = settlement.Name?.ToString();
                    note = DescribePlate(settlement, quests: () => null); // the row names its quest already
                    plate = DescribeSide(settlement);
                    isHere = IsPartyAt(settlement);
                }
                else if (target is MobileParty party)
                {
                    if (party == MobileParty.MainParty || !party.IsActive)
                    {
                        continue;
                    }

                    partyId = party.StringId;
                    innerId = PartyIdPrefix + partyId;
                    x = party.Position.X;
                    y = party.Position.Y;
                    name = NameOf(party);
                    plate = DescribePlate(party);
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
                        _log.DebugOnce($"Quest target hero '{hero.Name}' ({hero.StringId}) has no map position; skipped (logged once).");

                        continue;
                    }

                    innerId = HeroIdPrefix + hero.StringId;
                    x = position.X;
                    y = position.Y;
                    name = hero.Name?.ToString();
                    isHere = WhereaboutsOf(hero) is Settlement where && IsPartyAt(where);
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
                    quest.Title?.ToString(),
                    note,
                    plate,
                    partyId,
                    isHere));
            }
        }

        /// <summary>
        /// Whether the player's party is at a settlement (<see cref="EncounterRule.IsAtSettlement"/>).
        /// The way in and the reach are those of PartyBase.CanPartyInteract, which can only be asked
        /// after an order: the port for a party at sea, else the gate; and a town's own reach, or the
        /// one of every other place (read from the game's code, v1.5.7).
        /// </summary>
        private bool IsPartyAt(Settlement settlement)
        {
            return Part("whether the party is at a settlement", () =>
            {
                MobileParty party = MobileParty.MainParty;
                bool atSea = party.IsCurrentlyAtSea;
                bool canGoIn = !party.IsTransitionInProgress && (!atSea || settlement.HasPort);
                EncounterModel model = Campaign.Current.Models.EncounterModel;
                float reach = settlement.IsTown
                    ? model.NeededMaximumDistanceForEncounteringTown
                    : model.NeededMaximumDistanceForEncounteringVillage;
                if (atSea && settlement.SiegeEvent?.IsBlockadeActive == true)
                {
                    reach = model.NeededMaximumDistanceForEncounteringBlockade;
                }

                return EncounterRule.IsAtSettlement(
                    inside: party.CurrentSettlement == settlement,
                    besieging: party.BesiegedSettlement == settlement,
                    distanceToTheWayIn: canGoIn
                        ? party.Position.Distance(atSea ? settlement.PortPosition : settlement.GatePosition)
                        : (float?)null,
                    reach);
            }, false);
        }

        /// <summary>
        /// What a settlement's name plate shows beside its name right now (SettlementNameplateVM,
        /// SettlementNameplateEventsVM and the plate's prefabs, read from the game's code and files,
        /// v1.5.7). A siege, a rebellion, what a village produces and the banner show at any
        /// distance. A tournament and the quests, the markers above the name among them, show only
        /// in range: also for a tracked settlement, whose plate stays on the screen from far away.
        /// The banner is the owner clan's in its kingdom's colors, so it is said as that kingdom; a
        /// clan without one, or a hideout's bandits, by its own name.
        /// </summary>
        private string? DescribePlate(Settlement settlement, Func<string?> quests)
        {
            return MapPlateComposer.Settlement(
                Part("a siege or a rebellion", () => PictureAboveThePlate(settlement), null),
                Part("a village's product", () => settlement.Village?.VillageType?.PrimaryProduction?.Name?.ToString(), null),
                Part("whether a settlement is in range", () => MapPlateComposer.IsInRange(
                    settlement.IsHideout, settlement.IsVisible, settlement.IsInspected), false),
                () => Part("a tournament", () => settlement.IsTown
                    && Campaign.Current.TournamentManager.GetTournamentGame(settlement.Town) != null, false),
                quests,
                Part("a settlement's kingdom", () => settlement.MapFaction?.Name?.ToString(), null));
        }

        /// <summary>
        /// The color of a settlement's name plate, in a word (SettlementNameplateVM.RefreshRelationStatus,
        /// read from the game's code, v1.5.7): the same reads in the same order, so that the word and
        /// the color cannot differ. It shows at any distance. A hideout's plate has it too: its
        /// bandits are at war with the player.
        /// </summary>
        private string? DescribeSide(Settlement settlement)
        {
            return Part("whose side a settlement is on", () =>
            {
                IFaction? own = Hero.MainHero?.MapFaction;
                return settlement.OwnerClan == null ? null : MapPlateComposer.Side(
                    FactionManager.IsAtWarAgainstFaction(settlement.MapFaction, own),
                    DiplomacyHelper.IsSameFactionAndNotEliminated(settlement.MapFaction, own),
                    DiplomacyHelper.HasAllianceWithFaction(settlement.MapFaction, own));
            }, null);
        }

        /// <summary>The one picture above a settlement's plate, in the game's own words: a siege goes before a rebellion.</summary>
        private static string? PictureAboveThePlate(Settlement settlement)
        {
            if (settlement.IsUnderSiege)
            {
                return GameTexts.FindText("str_under_siege").ToString();
            }

            return settlement.IsFortification && settlement.OwnerClan != null && settlement.OwnerClan.IsRebelClan
                ? GameTexts.FindText("str_rebellion").ToString()
                : null;
        }

        /// <summary>
        /// A party by the name on its plate: the party that leads an army goes by the army's name,
        /// and the plate's number counts the whole army (PartyNameplateVM, read from the game's
        /// code, v1.5.7).
        /// </summary>
        private static string? NameOf(MobileParty party) => party.ArmyName?.ToString();

        /// <summary>
        /// What a party's name plate shows beside its name right now (PartyNameplateVM, read from
        /// the game's code, v1.5.7): its color and its number. A party that has joined an army has
        /// no plate, since the army's stands for it: only an enemy is said there. Nothing for a
        /// quest's target that is out of sight.
        /// </summary>
        private string? DescribePlate(MobileParty party)
        {
            if (!party.IsVisible)
            {
                return null;
            }

            return MapPlateComposer.Party(
                Part("whether a party is an enemy", () => IsEnemy(party), false),
                Part("a party's number", () => party.IsInfoHidden || party.AttachedTo != null
                    ? (int?)null
                    : FitToFight(party), null));
        }

        /// <summary>The number on a party's plate: its healthy men, and the whole army's for the party that leads one.</summary>
        private static int FitToFight(MobileParty party) => party.Army != null && party.Army.LeaderParty == party
            ? party.Army.TotalHealthyMembers
            : party.Party.NumberOfHealthyMembers;

        /// <summary>At war with the player, bandits included: what colors a plate red.</summary>
        private static bool IsEnemy(MobileParty party)
        {
            IFaction? own = Hero.MainHero?.MapFaction;
            return own != null && party.MapFaction != null && FactionManager.IsAtWarAgainstFaction(party.MapFaction, own);
        }

        /// <summary>One part of a row. Where the game does not give it, the row goes without it.</summary>
        private T Part<T>(string what, Func<T> read, T without)
        {
            try
            {
                return read();
            }
            catch (Exception exception)
            {
                _log.ErrorOnce($"Reading {what} for a row of the map's brackets failed (MapTravelAdapter); the row goes without it.", exception);
                return without;
            }
        }

        /// <summary>
        /// The quest pictures of a settlement's plate, by the plate's own reads and sums
        /// (SettlementNameplateEventsVM.RefreshQuestCounts, read from the game's code, v1.5.7). An
        /// issue that has become a quest is asked for once only, as that quest: StartQuest tracks
        /// its giver.
        ///
        /// The journal's switch for a quest's tracking takes its people's pictures off the plate. It
        /// does not take off the marker above the name: that one stands in range as long as a quest
        /// has the place itself among its targets, until the quest lets go of it or ends.
        /// </summary>
        private string? DescribeQuests(Settlement settlement)
        {
            return MapPlateComposer.Quests(
                Part("the quests to be had in a settlement",
                    () => Campaign.Current.IssueManager.GetNumOfAvailableIssuesInSettlement(settlement), 0),
                Part("what is solved for the player in a settlement without a quest",
                    () => Campaign.Current.IssueManager.GetNumOfActiveIssuesInSettlement(settlement, includeQuests: false), 0),
                Part("the quests that have someone in a settlement",
                    () => CampaignUIHelper.GetQuestsRelatedToSettlement(settlement).Select(quest => quest.isHeroQuestGiver).ToArray(),
                    Array.Empty<bool>()),
                Part("whether a quest points at a settlement itself",
                    () => Campaign.Current.QuestManager.TrackedObjects.TryGetValue(settlement, out List<QuestBase> quests) && quests.Count > 0,
                    false));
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

        public TravelVerdict TryTravelTo(string destinationId)
        {
            if (Campaign.Current == null || MobileParty.MainParty == null)
            {
                return TravelVerdict.Refused;
            }

            switch (Find(destinationId))
            {
                case Settlement settlement:
                    return TravelTo(settlement);
                case MobileParty party:
                    return Engage(party);
                case Hero hero:
                    return TravelTo(hero);
                default:
                    _log.Warn($"Travel target '{destinationId}' is not on the map any more.");
                    return TravelVerdict.Refused;
            }
        }

        /// <summary>
        /// What a row of the brackets stands for, found anew by the row's id: a settlement, a
        /// party, or a quest's person, whose id is wrapped as its quest's. Null where it is gone.
        /// </summary>
        private static object? Find(string destinationId)
        {
            string id = Without(QuestIdPrefix, destinationId);
            if (id.StartsWith(PartyIdPrefix, StringComparison.Ordinal))
            {
                return PartyOf(Without(PartyIdPrefix, id));
            }

            if (id.StartsWith(HeroIdPrefix, StringComparison.Ordinal))
            {
                id = Without(HeroIdPrefix, id);
                return Hero.AllAliveHeroes.FirstOrDefault(hero => hero != null && hero.StringId == id);
            }

            return Settlement.Find(id);
        }

        private static string Without(string prefix, string id) =>
            id.StartsWith(prefix, StringComparison.Ordinal) ? id.Substring(prefix.Length) : id;

        /// <summary>
        /// Where a quest's person is now, never remembered: a settlement, or a party they are with.
        /// Null where they are in neither, or travel with the player.
        /// </summary>
        private static object? WhereaboutsOf(Hero hero)
        {
            if (hero.CurrentSettlement != null)
            {
                return hero.CurrentSettlement;
            }

            return hero.PartyBelongedTo == MobileParty.MainParty ? null : hero.PartyBelongedTo;
        }

        public string? DescribeDestination(string destinationId)
        {
            if (Campaign.Current == null || MobileParty.MainParty == null)
            {
                return null;
            }

            object? target = Find(destinationId);
            switch (target is Hero hero ? WhereaboutsOf(hero) : target)
            {
                case Settlement settlement:
                    return MapTooltip.Over(settlement, _log);
                case MobileParty party:
                    return MapTooltip.Over(party, _log);
                default:
                    return null;
            }
        }

        public string? EncyclopediaLinkOf(string destinationId)
        {
            if (Campaign.Current == null)
            {
                return null;
            }

            switch (Find(destinationId))
            {
                case Settlement settlement:
                    // The settlements' page takes nothing else, though every settlement has a link
                    // (DefaultEncyclopediaSettlementPage.IsValidEncyclopediaItem, read from the
                    // game's code, v1.5.7).
                    return settlement.IsFortification || settlement.IsVillage ? settlement.EncyclopediaLink : null;
                case MobileParty party:
                    // The game's own way from a party to a page (MobilePartyVisual.OnOpenEncyclopedia,
                    // read from the game's code, v1.5.7).
                    return party.IsLordParty ? party.LeaderHero?.EncyclopediaLink : null;
                case Hero hero:
                    return hero.EncyclopediaLink;
                default:
                    return null;
            }
        }

        private TravelVerdict TravelTo(Settlement destination)
        {
            NavigationHelper.GetInteractionDataForMainParty(
                destination,
                out bool canNavigate,
                out MobileParty.NavigationType navigationType,
                out bool isTargetingPort);
            if (!canNavigate)
            {
                _log.Info($"Travel refused by the navigation check: {destination.Name} ({DescribeCommandState()}).");
                return TravelVerdict.Refused;
            }

            // The arrow keys steer the party directly (PartyMove* bindings) and leave
            // ForceAiNoPathMode set; while it is up, the map view re-issues "go to
            // current position" every tick, silently stomping any travel command. The
            // game's own click handler clears it (MapScreen, decompile-verified) — so
            // must we. This was the "G refuses after pressing arrows" field bug.
            MobileParty.MainParty.ForceAiNoPathMode = false;
            MobileParty.MainParty.SetMoveGoToSettlement(destination, navigationType, isTargetingPort);
            return OrderGiven("Travel", destination.Name, navigationType);
        }

        /// <summary>The log's line about an order just given, and the verdict on it.</summary>
        private TravelVerdict OrderGiven(string kind, TextObject target, MobileParty.NavigationType navigationType)
        {
            bool atOnce = EncounterStartsAtOnce();
            _log.Info($"{kind} command issued: {target} ({navigationType}; {DescribeCommandState()}, encounterAtOnce={atOnce}).");
            return atOnce ? TravelVerdict.AlreadyThere : TravelVerdict.Accepted;
        }

        /// <summary>
        /// Asked right after an order: will the game's next frame start the encounter
        /// (<see cref="EncounterRule"/>)? The order has already made its target the party's
        /// short-term target, and zero is the time step the game asks with there.
        /// </summary>
        private bool EncounterStartsAtOnce()
        {
            try
            {
                MobileParty main = MobileParty.MainParty;
                IInteractablePoint? target = main.Ai.AiBehaviorInteractable;
                MobileParty? party = main.ShortTermTargetParty; // none when the target is a settlement
                MobileParty? met = party?.AttachedTo ?? party; // in an army, the party it is attached to
                return EncounterRule.StartsAtOnce(
                    inReach: target != null && target.CanPartyInteract(main, 0f),
                    hidden: party != null && !party.IsVisible,
                    insideSettlement: party?.CurrentSettlement != null,
                    engagesPlayer: met != null && met.IsEngaging && met.ShortTermTargetParty == main);
            }
            catch (Exception exception)
            {
                _log.Error("Asking whether the encounter starts at once failed.", exception);
                return false;
            }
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
        private TravelVerdict Engage(MobileParty target)
        {
            if (!target.IsVisible)
            {
                _log.Info($"Engage refused: {target.Name} is out of sight, and the game would give the chase up at once ({DescribeCommandState()}).");
                return TravelVerdict.OutOfSight;
            }

            if (target.IsCurrentlyAtSea != MobileParty.MainParty.IsCurrentlyAtSea
                || !NavigationHelper.CanPlayerNavigateToPosition(
                    target.Position, out MobileParty.NavigationType navigationType))
            {
                _log.Info($"Engage refused by the navigation check: {target.Name} ({DescribeCommandState()}).");
                return TravelVerdict.Refused;
            }

            MobileParty.MainParty.ForceAiNoPathMode = false; // clear arrow-steering, as the click does
            MobileParty.MainParty.SetMoveEngageParty(target, navigationType);
            return OrderGiven("Engage", target.Name, navigationType);
        }

        /// <summary>To a person is to where they are now: their settlement travels there, their party engages it.</summary>
        private TravelVerdict TravelTo(Hero target)
        {
            switch (WhereaboutsOf(target))
            {
                case Settlement settlement:
                    return TravelTo(settlement);
                case MobileParty party when party.IsActive:
                    return Engage(party);
                default:
                    _log.Info($"Hero '{target.Name}' is neither in a settlement nor a party; cannot travel.");
                    return TravelVerdict.Refused;
            }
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

        public string? MapActionRefusal()
        {
            if (Campaign.Current == null || Hero.MainHero == null || MobileParty.MainParty == null)
            {
                return null;
            }

            return TaleWorlds.CampaignSystem.ViewModelCollection.CampaignUIHelper
                .GetMapScreenActionIsEnabledWithReason(out TextObject reason)
                ? null
                : reason?.ToString();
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
