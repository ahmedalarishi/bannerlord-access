using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The table of the campaign map's notices (round 158). By the owner's answer the mod says
    /// those that no other line tells, and the rest stands in the list only: the message log and
    /// the game's top line have them in words of their own, which the mod says.
    ///
    /// Each entry was held against the game's code, v1.5.7: who puts up the notice, and which log
    /// entry or top line comes with it; and for the list, what the game does where a player
    /// clicks its picture, and where they put it away. A test holds the names to the game's types,
    /// so a kind that a later version brings is seen at the build. Until then it is said.
    /// </summary>
    internal static class MapNoticeKinds
    {
        /// <summary>A decision of the player's realm that waits for them.</summary>
        internal const string Decision = "KingdomDecisionMapNotification";

        /// <summary>The same kind of the game's, for a decision that the realm made without the player.</summary>
        internal const string DecisionMade = Decision + ", already made";

        /// <summary>A settlement that is the player's now, and nothing else says so: a clan left their realm or died out.</summary>
        internal const string NewOwner = "SettlementOwnerChangedMapNotification";

        /// <summary>The same kind of the game's, for a settlement whose way to the player another line told.</summary>
        internal const string NewOwnerKnown = NewOwner + ", by a siege or an election";

        /// <summary>An offer of peace to the player's realm. Put away by a vassal, it goes to the realm's vote.</summary>
        internal const string PeaceOffer = "PeaceOfferMapNotification";

        /// <summary>The same kind of the game's, where the player rules the realm: put away, it is declined.</summary>
        internal const string PeaceOfferToTheRuler = PeaceOffer + ", to the ruler";

        /// <summary>The title of the game's own dialogs on a decision.</summary>
        private static readonly GameText DecisionWord = new GameText("ho5EndaV", "Decision");

        private const string AnOfferWaits = "no other line says that an offer waits";
        private const string TheFeud = "no other line tells the feud";
        private const string DeclinesTheOffer = "declines the offer";

        internal static IReadOnlyList<MapNoticeKind> All { get; } = new[]
        {
            // ---- what waits for the player ----
            new MapNoticeKind(Decision, true, "no other line says that a decision waits") { Label = DecisionWord },
            new MapNoticeKind(PeaceOffer, true, AnOfferWaits),
            new MapNoticeKind(PeaceOfferToTheRuler, true, AnOfferWaits) { PuttingItAway = DeclinesTheOffer },
            new MapNoticeKind("RansomOfferMapNotification", true, AnOfferWaits) { PuttingItAway = DeclinesTheOffer },
            new MapNoticeKind("MarriageOfferMapNotification", true, AnOfferWaits) { PuttingItAway = DeclinesTheOffer },
            new MapNoticeKind("MercenaryOfferMapNotification", true, AnOfferWaits) { PuttingItAway = DeclinesTheOffer },
            // Its text says to speak with the ruler in person, and the offer stands without the notice.
            new MapNoticeKind("VassalOfferMapNotification", true, AnOfferWaits) { Click = MapNoticeClick.Nothing },
            new MapNoticeKind("AllianceOfferMapNotification", true, AnOfferWaits) { PuttingItAway = DeclinesTheOffer },
            new MapNoticeKind("AcceptCallToWarOfferMapNotification", true, AnOfferWaits) { PuttingItAway = DeclinesTheOffer },
            new MapNoticeKind("ProposeCallToWarOfferMapNotification", true, "no other line says that an ally can be called")
            {
                PuttingItAway = "gives up the call to war",
            },
            new MapNoticeKind("PartyLeaderChangeNotification", true, "no other line says that a party is without a leader"),
            new MapNoticeKind("AlleyUnderAttackMapNotification", true, "no other line tells the attack") { Click = MapNoticeClick.TurnsTheCamera },
            new MapNoticeKind("AlleyLeaderDiedMapNotification", true, "no other line says that an alley is without a leader"),
            new MapNoticeKind("EducationMapNotification", true, "no other line says that a child waits for a choice"),
            new MapNoticeKind("ConspiracyQuestMapNotification", true, "the game's top line has the quest's name alone"),
            // Its click turns the camera too, and marks the place for the player: that it does under a menu as well.
            new MapNoticeKind("BloodFeudClanMemberCapturedMapNotification", true, TheFeud),

            // ---- news that only the notice brings ----
            new MapNoticeKind("BloodFeudClanMemberExecuteCancelledMapNotification", true, TheFeud) { Click = MapNoticeClick.Nothing },
            new MapNoticeKind("BloodFeudClanMemberGotExecutedMapNotification", true, "the message log has the execution, and not that it was for the feud"),
            new MapNoticeKind("BloodFeudClanMemberExecutedLordMapNotification", true, "the message log has the execution, and not that it was for the feud"),
            new MapNoticeKind("BloodFeudStartedMapNotification", true, TheFeud) { Click = MapNoticeClick.Nothing },
            new MapNoticeKind("BloodFeudEndedMapNotification", true, TheFeud) { Click = MapNoticeClick.Nothing },
            new MapNoticeKind("TraitChangedMapNotification", true, "no other line tells the trait") { BeginsAt = SheetHeadings.Traits },
            new MapNoticeKind("HeirComeOfAgeMapNotification", true, "no other line says that a child is of age"),
            new MapNoticeKind("TributeFinishedMapNotification", true, "no other line says that a tribute has ended") { Click = MapNoticeClick.OpensTheKingdom },
            new MapNoticeKind("ArmyDispersionMapNotification", true, "the message log has it only where the player is in the army, and there is no notice then")
            {
                Click = MapNoticeClick.OpensTheKingdom,
            },
            new MapNoticeKind(NewOwner, true, "no other line says that the settlement fell to the player") { Click = MapNoticeClick.TurnsTheCamera },

            // ---- what another line tells ----
            new MapNoticeKind(NewOwnerKnown, false, "the game's top line, or the election, told how it came") { Click = MapNoticeClick.TurnsTheCamera },
            new MapNoticeKind(DecisionMade, false, "the message log and the game's top line have the outcome"),
            new MapNoticeKind("WarMapNotification", false, "the message log has every declaration of war") { Click = MapNoticeClick.OpensTheKingdom },
            new MapNoticeKind("PeaceMapNotification", false, "the message log has every peace") { Click = MapNoticeClick.OpensTheKingdom },
            new MapNoticeKind("SettlementUnderSiegeMapNotification", false, "the message log and the game's top line have the siege")
            {
                Click = MapNoticeClick.TurnsTheCamera,
            },
            new MapNoticeKind("SettlementRebellionMapNotification", false, "the game's top line has the rebellion") { Click = MapNoticeClick.TurnsTheCamera },
            new MapNoticeKind("ChildBornMapNotification", false, "the message log and the game's top line have the birth"),
            new MapNoticeKind("DeathMapNotification", false, "the message log has the death"),
            new MapNoticeKind("MarriageMapNotification", false, "the message log has the marriage"),
            new MapNoticeKind("ArmyCreationMapNotification", false, "the message log says who gathers an army") { Click = MapNoticeClick.TurnsTheCamera },
            new MapNoticeKind("KingdomDestroyedMapNotification", false, "the message log has the end of the kingdom"),
        };

        private static readonly IReadOnlyDictionary<string, MapNoticeKind> ByName =
            All.ToDictionary(kind => kind.Name, StringComparer.Ordinal);

        /// <summary>The entry of a kind. One that the table does not know is said: better twice than not at all.</summary>
        internal static MapNoticeKind Of(string name) =>
            ByName.TryGetValue(name, out MapNoticeKind? known)
                ? known
                : new MapNoticeKind(name, true, "the mod's table does not know this kind") { IsKnown = false };

        /// <summary>
        /// Which of the two notices on a decision this is. The game's code gives the one that
        /// waits the title of the choice, or for a player who only votes the title of the vote;
        /// the one that is made has the outcome (DefaultLogsCampaignBehavior, v1.5.7).
        /// </summary>
        internal static string ForADecision(string? text, string? choiceTitle, string? voteTitle) =>
            text == choiceTitle || text == voteTitle ? Decision : DecisionMade;

        /// <summary>Whether the game's click on a notice does something as the map is now: only then does Space open it.</summary>
        internal static bool HasAnAction(MapNotice notice) => !notice.HasNoClick && Of(notice.Kind).Click switch
        {
            MapNoticeClick.TurnsTheCamera => !notice.IsUnderAMenu,
            MapNoticeClick.OpensTheKingdom => !notice.IsWithoutAKingdom,
            MapNoticeClick.Nothing => false,
            _ => true,
        };

        /// <summary>
        /// Whether the game's click on a notice turns the map's camera as the map is now: to its place,
        /// or for a new army to the leader's party, which is no place. A captured relative's notice
        /// does so among other things, and its place tells it.
        /// </summary>
        internal static bool TurnsTheCamera(MapNotice notice) =>
            !notice.IsUnderAMenu && (notice.PlaceId != null || Of(notice.Kind).Click == MapNoticeClick.TurnsTheCamera);

        /// <summary>
        /// Which offer of peace this is. As the game takes its notice away, a ruler's offer is
        /// gone, and a vassal's becomes a decision of the realm (PeaceOfferNotificationItemVM,
        /// v1.5.7).
        /// </summary>
        internal static string ForAPeaceOffer(bool thePlayerRules) => thePlayerRules ? PeaceOfferToTheRuler : PeaceOffer;

        /// <summary>
        /// Which notice of a new owner this is. The game puts one up for each settlement that
        /// becomes the player's, whichever way (CommentOnChangeSettlementOwnerBehavior, v1.5.7).
        /// </summary>
        /// <param name="fromAnEnemy">It was an enemy's: the top line said that it is taken.</param>
        /// <param name="fromTheRuler">It was the ruler's, who holds a conquest until its election.</param>
        /// <param name="wasThePlayersBefore">It was the player's before: a ruler who holds it, and is elected.</param>
        internal static string ForANewOwner(bool fromAnEnemy, bool fromTheRuler, bool wasThePlayersBefore) =>
            fromAnEnemy || fromTheRuler || wasThePlayersBefore ? NewOwnerKnown : NewOwner;
    }
}
