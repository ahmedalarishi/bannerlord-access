using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Narration;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The table of the campaign map's notices (round 158): which of them the mod says as they
    /// come, by the owner's answer those that no other line tells. Each kind was held against the
    /// game's code, v1.5.7.
    /// </summary>
    public class MapNoticeKindsTests
    {
        /// <summary>A game update that brings a kind, or takes one away, is seen here.</summary>
        [Fact]
        public void TheTable_HasEveryKindOfTheGames_AndNoOther()
        {
            string[] games;
            using (var game = new GameMetadata())
            {
                // A notice of the campaign's lives where the campaign is known.
                const string Campaign = "TaleWorlds.CampaignSystem";
                Type notice = game.Find("TaleWorlds.Core.InformationData");
                games = game.Assemblies
                    .Where(assembly => assembly.GetName().Name == Campaign || assembly.GetReferencedAssemblies().Any(other => other.Name == Campaign))
                    .SelectMany(assembly => assembly.GetTypes())
                    .Where(type => !type.IsAbstract && notice.IsAssignableFrom(type))
                    .Select(type => type.Name)
                    .ToArray();
            }

            // A changed way of looking must not pass as "every kind is there".
            Assert.True(games.Length >= 34, $"Only {games.Length} kinds of notice were found in the game.");

            string[] table = MapNoticeKinds.All.Select(kind => kind.Name.Split(',')[0]).Distinct().ToArray();
            Problems.AssertNone(games.Except(table).Select(name => $"The table has no {name}.")
                .Concat(table.Except(games).Select(name => $"The game has no {name}.")));
        }

        [Fact]
        public void EveryKind_HasOneEntryWithItsReason()
        {
            Assert.Empty(MapNoticeKinds.All.GroupBy(kind => kind.Name).Where(entries => entries.Count() > 1).Select(entries => entries.Key));
            Assert.Empty(MapNoticeKinds.All.Where(kind => string.IsNullOrWhiteSpace(kind.Reason)).Select(kind => kind.Name));
        }

        /// <summary>What waits for an answer, and the news that only the picture brings.</summary>
        [Theory]
        [InlineData("KingdomDecisionMapNotification")]
        [InlineData("PeaceOfferMapNotification")]
        [InlineData("PeaceOfferMapNotification, to the ruler")]
        [InlineData("RansomOfferMapNotification")]
        [InlineData("MarriageOfferMapNotification")]
        [InlineData("MercenaryOfferMapNotification")]
        [InlineData("VassalOfferMapNotification")]
        [InlineData("AllianceOfferMapNotification")]
        [InlineData("AcceptCallToWarOfferMapNotification")]
        [InlineData("ProposeCallToWarOfferMapNotification")]
        [InlineData("PartyLeaderChangeNotification")]
        [InlineData("AlleyUnderAttackMapNotification")]
        [InlineData("AlleyLeaderDiedMapNotification")]
        [InlineData("EducationMapNotification")]
        [InlineData("ConspiracyQuestMapNotification")]
        [InlineData("BloodFeudClanMemberCapturedMapNotification")]
        [InlineData("BloodFeudClanMemberExecuteCancelledMapNotification")]
        [InlineData("BloodFeudClanMemberGotExecutedMapNotification")]
        [InlineData("BloodFeudClanMemberExecutedLordMapNotification")]
        [InlineData("BloodFeudStartedMapNotification")]
        [InlineData("BloodFeudEndedMapNotification")]
        [InlineData("TraitChangedMapNotification")]
        [InlineData("HeirComeOfAgeMapNotification")]
        [InlineData("TributeFinishedMapNotification")]
        [InlineData("ArmyDispersionMapNotification")]
        [InlineData("SettlementOwnerChangedMapNotification")]
        public void WhatNoOtherLineTells_IsSaid(string kind)
        {
            Assert.True(MapNoticeKinds.Of(kind).IsSaid);
        }

        /// <summary>The message log or the game's top line has these in its own words, and the mod says those.</summary>
        [Theory]
        [InlineData("WarMapNotification")]
        [InlineData("PeaceMapNotification")]
        [InlineData("SettlementUnderSiegeMapNotification")]
        [InlineData("SettlementRebellionMapNotification")]
        [InlineData("ChildBornMapNotification")]
        [InlineData("DeathMapNotification")]
        [InlineData("MarriageMapNotification")]
        [InlineData("ArmyCreationMapNotification")]
        [InlineData("KingdomDestroyedMapNotification")]
        [InlineData("KingdomDecisionMapNotification, already made")]
        [InlineData("SettlementOwnerChangedMapNotification, by a siege or an election")]
        public void WhatAnotherLineTells_StandsInTheListOnly(string kind)
        {
            Assert.False(MapNoticeKinds.Of(kind).IsSaid);
        }

        [Fact]
        public void EveryEntry_IsNamedInOneOfTheTwoListsAbove()
        {
            IEnumerable<string> named = NamedBy(nameof(WhatNoOtherLineTells_IsSaid)).Concat(NamedBy(nameof(WhatAnotherLineTells_StandsInTheListOnly)));

            Assert.Equal(MapNoticeKinds.All.Select(kind => kind.Name).OrderBy(name => name, StringComparer.Ordinal), named.OrderBy(name => name, StringComparer.Ordinal));
        }

        // ---- what the game's click on a notice does ----

        private static MapNotice ANotice(string kind) => new MapNotice(kind, "A title", "A text.");

        /// <summary>
        /// The click of these only turns the map's camera to a place, and the game's camera stays
        /// where it is while a menu is up.
        /// </summary>
        [Theory]
        [InlineData("SettlementOwnerChangedMapNotification")]
        [InlineData("SettlementOwnerChangedMapNotification, by a siege or an election")]
        [InlineData("SettlementUnderSiegeMapNotification")]
        [InlineData("SettlementRebellionMapNotification")]
        [InlineData("ArmyCreationMapNotification")]
        [InlineData("AlleyUnderAttackMapNotification")]
        public void AClickThatMovesTheCamera_DoesNothingUnderAMenu(string kind)
        {
            MapNotice notice = ANotice(kind);
            Assert.True(MapNoticeKinds.HasAnAction(notice));

            notice.IsUnderAMenu = true;
            Assert.False(MapNoticeKinds.HasAnAction(notice));
        }

        /// <summary>
        /// Round 162: each click that turns the camera is told to the map's keys, which say where it
        /// goes. A new army's notice has no place, and a captured relative's marks its place under a
        /// menu too, where the camera stays.
        /// </summary>
        [Theory]
        [InlineData("SettlementOwnerChangedMapNotification", "castle_S5", true)]
        [InlineData("ArmyCreationMapNotification", null, true)]
        [InlineData("BloodFeudClanMemberCapturedMapNotification", "castle_S5", true)]
        [InlineData("BloodFeudClanMemberCapturedMapNotification", null, false)]
        [InlineData("WarMapNotification", null, false)]
        public void WhichClicksTurnTheCamera(string kind, string? placeId, bool turnsIt)
        {
            MapNotice notice = ANotice(kind);
            notice.PlaceId = placeId;
            Assert.Equal(turnsIt, MapNoticeKinds.TurnsTheCamera(notice));

            notice.IsUnderAMenu = true;
            Assert.False(MapNoticeKinds.TurnsTheCamera(notice));
        }

        /// <summary>
        /// The click of these opens the kingdom screen, which the game opens for a player with a
        /// kingdom only, and says nothing of it. A clan of its own can have a war all the same.
        /// </summary>
        [Theory]
        [InlineData("WarMapNotification")]
        [InlineData("PeaceMapNotification")]
        [InlineData("TributeFinishedMapNotification")]
        [InlineData("ArmyDispersionMapNotification")]
        public void AClickThatOpensTheKingdom_DoesNothingWithoutOne(string kind)
        {
            MapNotice notice = ANotice(kind);
            notice.IsUnderAMenu = true;
            Assert.True(MapNoticeKinds.HasAnAction(notice));

            notice.IsWithoutAKingdom = true;
            Assert.False(MapNoticeKinds.HasAnAction(notice));
        }

        /// <summary>The text is all there is of these. The vassal's offer is taken up in a talk, as its own text says.</summary>
        [Theory]
        [InlineData("VassalOfferMapNotification")]
        [InlineData("BloodFeudStartedMapNotification")]
        [InlineData("BloodFeudEndedMapNotification")]
        [InlineData("BloodFeudClanMemberExecuteCancelledMapNotification")]
        public void SomeKindsHaveNoClick(string kind)
        {
            Assert.False(MapNoticeKinds.HasAnAction(ANotice(kind)));
        }

        /// <summary>
        /// Every other one opens a screen, a dialog or a scene, under a menu too and without a
        /// kingdom. A kind the table does not know is taken for one of them.
        /// </summary>
        [Fact]
        public void EveryOtherKind_OpensSomething_WhereverThePlayerIs()
        {
            string[] others = MapNoticeKinds.All.Select(kind => kind.Name)
                .Except(NamedBy(nameof(AClickThatMovesTheCamera_DoesNothingUnderAMenu)))
                .Except(NamedBy(nameof(AClickThatOpensTheKingdom_DoesNothingWithoutOne)))
                .Except(NamedBy(nameof(SomeKindsHaveNoClick)))
                .Append("SomethingNewMapNotification")
                .ToArray();

            Assert.Contains("PeaceOfferMapNotification", others);
            Assert.All(others, kind => Assert.True(
                MapNoticeKinds.HasAnAction(new MapNotice(kind, "A title", "A text.") { IsUnderAMenu = true, IsWithoutAKingdom = true }), kind));
        }

        /// <summary>The game gives a single notice no click where there is nothing to show: a birth without its child.</summary>
        [Fact]
        public void ANoticeWithoutAClickOfItsOwn_HasNoAction()
        {
            Assert.True(MapNoticeKinds.HasAnAction(ANotice("ChildBornMapNotification")));
            Assert.False(MapNoticeKinds.HasAnAction(new MapNotice("ChildBornMapNotification", "A title", "A text.") { HasNoClick = true }));
        }

        // ---- what is lost where one is put away ----

        [Theory]
        [InlineData("PeaceOfferMapNotification, to the ruler", "declines the offer")]
        [InlineData("RansomOfferMapNotification", "declines the offer")]
        [InlineData("MarriageOfferMapNotification", "declines the offer")]
        [InlineData("MercenaryOfferMapNotification", "declines the offer")]
        [InlineData("AllianceOfferMapNotification", "declines the offer")]
        [InlineData("AcceptCallToWarOfferMapNotification", "declines the offer")]
        [InlineData("ProposeCallToWarOfferMapNotification", "gives up the call to war")]
        public void PuttingAnOfferAway_Refuses(string kind, string whatThatDoes)
        {
            Assert.Equal(whatThatDoes, MapNoticeKinds.Of(kind).PuttingItAway);
        }

        /// <summary>
        /// With every other one only the picture goes: a decision still waits on the kingdom
        /// screen, and a realm votes on an offer of peace that its vassal put away.
        /// </summary>
        [Fact]
        public void PuttingAnyOtherOneAway_LosesNothing()
        {
            Assert.Null(MapNoticeKinds.Of("SomethingNewMapNotification").PuttingItAway);
            Assert.Equal(
                Array.Empty<string>(),
                MapNoticeKinds.All.Where(kind => kind.PuttingItAway != null).Select(kind => kind.Name)
                    .Except(NamedBy(nameof(PuttingAnOfferAway_Refuses))));
        }

        /// <summary>An offer of peace goes to the player's realm: its ruler answers it alone, and a vassal puts it to the vote.</summary>
        [Fact]
        public void AnOfferOfPeace_IsTheRulersToDecline()
        {
            Assert.Equal("PeaceOfferMapNotification, to the ruler", MapNoticeKinds.ForAPeaceOffer(thePlayerRules: true));
            Assert.Equal("PeaceOfferMapNotification", MapNoticeKinds.ForAPeaceOffer(thePlayerRules: false));
        }

        /// <summary>The kinds that a test above names in its lines.</summary>
        private static IEnumerable<string> NamedBy(string test) =>
            typeof(MapNoticeKindsTests).GetMethod(test)!.GetCustomAttributesData()
                .Where(attribute => attribute.AttributeType == typeof(InlineDataAttribute))
                .Select(attribute => (string)((IReadOnlyList<System.Reflection.CustomAttributeTypedArgument>)attribute.ConstructorArguments[0].Value)[0].Value);

        /// <summary>A kind of a later version, or of another mod: better said twice than not at all.</summary>
        [Fact]
        public void AKindTheTableDoesNotKnow_IsSaid()
        {
            MapNoticeKind unknown = MapNoticeKinds.Of("SomethingNewMapNotification");

            Assert.True(unknown.IsSaid);
            Assert.Equal("SomethingNewMapNotification", unknown.Name);
            Assert.Equal("the mod's table does not know this kind", unknown.Reason);
        }

        // ---- the two kinds of which another line tells some ----

        /// <summary>
        /// The game has one kind of notice for a decision that waits and for one that the realm
        /// made without the player. The first has the title of the choice, or of the vote, as its
        /// text; the second has the outcome.
        /// </summary>
        [Theory]
        [InlineData("Owner of Vostrum", "KingdomDecisionMapNotification")]
        [InlineData("Vote for the new owner of Vostrum", "KingdomDecisionMapNotification")]
        [InlineData("The Southern Empire council has decided to grant Vostrum to the Prienicos.", "KingdomDecisionMapNotification, already made")]
        public void ADecision_IsToldFromOneThatIsMade(string text, string kind)
        {
            Assert.Equal(kind, MapNoticeKinds.ForADecision(text, choiceTitle: "Owner of Vostrum", voteTitle: "Vote for the new owner of Vostrum"));
        }

        /// <summary>
        /// The notice of a settlement that is the player's now. After a siege the game's top line
        /// says that it is taken, and an election tells its outcome. Where a clan leaves the
        /// player's realm or dies out, its fiefs fall to the player without another word.
        /// </summary>
        [Theory]
        [InlineData(false, false, false, "SettlementOwnerChangedMapNotification")]
        [InlineData(true, false, false, "SettlementOwnerChangedMapNotification, by a siege or an election")]
        [InlineData(false, true, false, "SettlementOwnerChangedMapNotification, by a siege or an election")]
        [InlineData(false, false, true, "SettlementOwnerChangedMapNotification, by a siege or an election")]
        public void ANewOwner_IsToldByHowTheSettlementCame(bool fromAnEnemy, bool fromTheRuler, bool wasThePlayersBefore, string kind)
        {
            Assert.Equal(kind, MapNoticeKinds.ForANewOwner(fromAnEnemy, fromTheRuler, wasThePlayersBefore));
        }
    }
}
