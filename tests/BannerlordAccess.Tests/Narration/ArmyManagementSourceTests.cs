using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The army management screen against game version 1.5.7, opened from the kingdom screen's
    /// Armies tab: the army's strength and cost, the parties in the army, the parties that could
    /// join, and, while you lead an army, its cohesion boost and its disbanding. Round 116, step 4
    /// of the plan: every row is pinned over fakes that stand for the game's own view models. The
    /// screen has not been in the field yet: X14 of docs/FIELD-TESTS-KINGDOM.md waits for a kingdom.
    /// </summary>
    public class ArmyManagementSourceTests : ScreenBuilderTests
    {
        private const string Screen = KingdomTypes.ArmyManagement + "ArmyManagementVM";

        private readonly FakeArmyManagement _army = new FakeArmyManagement();

        /// <summary>
        /// The screen names itself and reads the game's title. Enter and Escape stay the game's:
        /// the kingdom screen that hosts this layer runs Done on Enter and Cancel on Escape
        /// (GauntletKingdomScreen, read from the game's code, v1.5.7). A row is read again after
        /// Space, so a party moved or a boost chosen is heard.
        /// </summary>
        [Fact]
        public void TheScreenNamesItself_AndLeavesEnterAndEscapeToTheGame()
        {
            ScreenDescriptor descriptor = Descriptor();

            Assert.Equal("Army management", descriptor.ScreenName);
            Assert.Equal(new[] { "TitleText" }, descriptor.AnnounceProperties);
            Assert.True(descriptor.SuppressEnterActivation);
            Assert.True(descriptor.AnnounceCurrentAfterActivate);
        }

        /// <summary>
        /// While you lead an army the list reads the totals, the parties in the army, every party
        /// of your kingdom that could be called, and the army's boost and disbanding. The game
        /// keeps a party of the army in the second list too, so it is read in both (ArmyManagementVM,
        /// read from the game's code, v1.5.7). Q43 kept the mod's words here: the two headings,
        /// where the screen shows the two lists side by side without titles; "your party", where
        /// your card shows your name; and "in the army", where the screen marks a party in it by
        /// its look, and writes "In Army" only on the card of a party already with you.
        /// </summary>
        [Fact]
        public void TheListReadsTheTotals_TheArmy_TheOtherParties_AndTheArmysOwnButtons()
        {
            LeadAnArmy();
            ListSource source = Source();

            Assert.Equal(
                new[]
                {
                    "Strength: 184, Total Cost: 0 / 250",
                    "In the army: 2",
                    "Talia, 120 men, your party",
                    "Aldric, 64 men, Nearby, in the army",
                    "Available parties: 2",
                    "Aldric's Party, 64 men, Nearby, in the army",
                    "Bryn's Party, 40 men, 0d 6hr, cost 12 influence",
                    "Cohesion: 60, +10, costs 30 influence",
                    "Disband Army",
                },
                Spoken(source));
            Assert.Equal(
                new[]
                {
                    RowMarks.None, RowMarks.Heading, RowMarks.None, RowMarks.None, RowMarks.Heading,
                    RowMarks.None, RowMarks.None, RowMarks.None, RowMarks.None,
                },
                Marks(source));
        }

        /// <summary>
        /// Space runs the party's own action, which the game turns into adding the party to the
        /// army or taking it out, as a click on its card does (ArmyManagementItemVM.ExecuteAction,
        /// read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void SpaceAddsOrRemovesAPartyThroughItsOwnAction()
        {
            (FakeArmyParty ally, FakeArmyParty free) = LeadAnArmy();
            ListSource source = Source();

            new ListNavigator(source).Activate(6);
            new ListNavigator(source).Activate(3);

            Assert.Equal(1, free.Runs);
            Assert.Equal(1, ally.Runs);
        }

        [Fact]
        public void EveryRow_HasAnIdentityOfItsOwn()
        {
            LeadAnArmy();

            AssertEveryRowHasAnIdentityOfItsOwn(Source());
        }

        /// <summary>
        /// Round 147: the army stands above the list of parties, so a party that joins opens a
        /// row up there. Held by its place alone, the cursor slid onto the row above its own,
        /// and what was read after Space was another party.
        /// </summary>
        [Fact]
        public void APartyThatJoins_KeepsTheCursorOnItsRow_AndThatRowIsReadAgain()
        {
            LeadAnArmy();
            var navigator = new ListNavigator(Source());
            Assert.True(navigator.TryFocusIndex(6));
            Assert.Equal("Bryn's Party, 40 men, 0d 6hr, cost 12 influence, 7 of 9", navigator.ReadCurrent());

            Assert.False(navigator.Activate().Speak);
            Assert.Equal("Bryn's Party, 40 men, 0d 6hr, cost 12 influence, in the army, 8 of 10", navigator.ReadCurrent());

            Assert.False(navigator.Activate().Speak);
            Assert.Equal("Bryn's Party, 40 men, 0d 6hr, cost 12 influence, 7 of 9", navigator.ReadCurrent());
        }

        /// <summary>
        /// Space on a party's card takes the party out of the army, and the card goes. What is
        /// said is the party as it stands now, in the list of parties below; the card that
        /// moved up into the place is neither read nor taken out by the next Space.
        /// </summary>
        [Fact]
        public void APartyTakenOutAtItsCard_IsReadAsItStandsNow_AndTheNextSpaceTakesNobody()
        {
            (_, FakeArmyParty free) = LeadAnArmy();
            free.ExecuteAction();
            var navigator = new ListNavigator(Source());
            Assert.True(navigator.TryFocusIndex(3));
            Assert.Equal("Aldric, 64 men, Nearby, in the army, 4 of 10", navigator.ReadCurrent());

            ActivationResult result = navigator.Activate();

            Assert.True(result.Speak);
            Assert.Equal("Aldric's Party, 64 men, Nearby", result.Announcement);
            Assert.True(navigator.Activate().NothingToActivate);
            Assert.True(free.IsInCart);
            Assert.Equal("Bryn, 40 men, 0d 6hr, cost 12 influence, in the army, 4 of 9", navigator.MoveNext());
        }

        /// <summary>A card the game does not let go still reads as a card.</summary>
        [Fact]
        public void ACardThatStays_IsReadAsTheCardItIs()
        {
            (FakeArmyParty ally, _) = LeadAnArmy();
            ally.Army = null;

            ActivationResult result = new ListNavigator(Source()).Activate(3);

            Assert.Equal("Aldric, 64 men, Nearby, in the army", result.Announcement);
        }

        /// <summary>
        /// A party in the army stays open to Space, which takes it out, though the game's check
        /// no longer finds it eligible to be called: the game takes a party out without asking
        /// that check (ArmyManagementItemVM.OnRemove, read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void APartyInTheArmyStaysOpenToSpace_ThoughTheGameNoLongerFindsItEligible()
        {
            LeadAnArmy();
            ListSource source = Source();

            Assert.False(source.IsDisabledAt(3));
            Assert.False(source.IsDisabledAt(5));
        }

        /// <summary>
        /// While you besiege a settlement the screen fixes every card, and a party's hover says
        /// the game's reason (ArmyManagementItemVM and the game's army model, read from the
        /// game's code and the screen's prefabs, v1.5.7). The row is greyed out, with that reason.
        /// </summary>
        [Fact]
        public void DuringYourSiegeAPartyIsGreyedOut_WithTheGamesReason()
        {
            var party = new FakeArmyParty("Bryn", 40, 12, "0d 6hr") { IsTransferDisabled = true };
            party.CannotJoin("You cannot perform this action while you are in a siege.");
            _army.PartyList.Add(party);
            ListSource source = Source();

            Assert.True(source.IsDisabledAt(3));
            Assert.Equal("You cannot perform this action while you are in a siege.", source.DisabledReasonAt!(3));
        }

        /// <summary>
        /// While you are in a siege the game fixes every card, and the army's own cards hide a
        /// party's cost and its "In Army"; the cards of the parties that could join still show
        /// their cost (ArmyCartItem, GatherArmyTuple and ArmyManagementItemVM, read from the
        /// game's code and the screen's prefabs, v1.5.7). The rows of the army leave both out
        /// too, as the owner ruled on Q53 in round 118.
        /// </summary>
        [Fact]
        public void InYourSiegeTheArmysCardsLeaveOutACostAndInTheArmy_AsTheScreenHidesThem()
        {
            (FakeArmyParty ally, _) = LeadAnArmy();
            ally.IsCostRelevant = true;
            ally.Cost = 8;
            ListSource source = Source();

            Assert.Equal("Aldric, 64 men, Nearby, cost 8 influence, in the army", Spoken(source)[3]);

            ally.IsTransferDisabled = true;
            Assert.Equal("Aldric, 64 men, Nearby", Spoken(source)[3]);
            Assert.Equal("Aldric's Party, 64 men, Nearby, cost 8 influence, in the army", Spoken(source)[5]);
            Assert.Equal("Talia, 120 men, your party", Spoken(source)[2]);
        }

        /// <summary>
        /// The boost and the disbanding run the game's own buttons, and while the game greys one
        /// out the row says the reason its hover shows (ArmyManagementVM, read from the game's
        /// code and the screen's prefab, v1.5.7). Each is greyed out by its own gate, so the
        /// other stays open.
        /// </summary>
        [Fact]
        public void TheBoostAndTheDisbandingAct_AndSayTheGamesReasonWhenGreyedOut()
        {
            LeadAnArmy();
            ListSource source = Source();

            new ListNavigator(source).Activate(7);
            new ListNavigator(source).Activate(8);
            Assert.Equal(new[] { "Boost Cohesion", "Disband Army" }, _army.Pressed);

            _army.BoostCohesionHint.HintText = "Cohesion needs to be lower than 90 to boost";
            _army.DisbandArmyHint.HintText = "Cannot disband the army right now.";
            _army.CanBoostCohesion = false;
            Assert.True(source.IsDisabledAt(7));
            Assert.Equal("Cohesion needs to be lower than 90 to boost", source.DisabledReasonAt!(7));
            Assert.False(source.IsDisabledAt(8));

            _army.CanBoostCohesion = true;
            _army.CanDisbandArmy = false;
            Assert.False(source.IsDisabledAt(7));
            Assert.True(source.IsDisabledAt(8));
            Assert.Equal("Cannot disband the army right now.", source.DisabledReasonAt!(8));
        }

        /// <summary>
        /// Without an army of your own the screen hides the cohesion and its boost, and nothing
        /// is there to disband (ArmyManagementVM.PlayerHasArmy and the screen's prefab, read from
        /// the game's code, v1.5.7): the list ends with the parties.
        /// </summary>
        [Fact]
        public void WithoutAnArmyTheListEndsWithTheParties()
        {
            _army.PartiesInCart.Add(You());
            _army.PartyList.Add(new FakeArmyParty("Bryn", 40, 12, "0d 6hr"));
            _army.TotalStrength = 120;
            _army.TotalCostNumbersText = "0 / 250";

            Assert.Equal(
                new[]
                {
                    "Strength: 120, Total Cost: 0 / 250",
                    "In the army: 1",
                    "Talia, 120 men, your party",
                    "Available parties: 1",
                    "Bryn's Party, 40 men, 0d 6hr, cost 12 influence",
                },
                Spoken(Source()));
        }

        /// <summary>
        /// The screen as the game opens it while you lead an army: your own party and one ally in
        /// the army, the ally also in the list of parties, beside one party free to be called.
        /// Nothing is added yet, so the cost is none and the cohesion is the army's own.
        /// </summary>
        private (FakeArmyParty Ally, FakeArmyParty Free) LeadAnArmy()
        {
            var ally = new FakeArmyParty("Aldric", 64, 0, "Nearby") { IsInCart = true, IsCostRelevant = false };
            ally.CannotJoin("Already in army.");
            var free = new FakeArmyParty("Bryn", 40, 12, "0d 6hr");
            ally.Army = _army.PartiesInCart;
            free.Army = _army.PartiesInCart;
            _army.PartiesInCart.Add(You());
            _army.PartiesInCart.Add(ally);
            _army.PartyList.Add(ally);
            _army.PartyList.Add(free);
            _army.TotalStrength = 184;
            _army.TotalCostNumbersText = "0 / 250";
            _army.PlayerHasArmy = true;
            _army.Cohesion = 60;
            _army.NewCohesion = 60;
            _army.CohesionBoostCost = 30;
            return (ally, free);
        }

        /// <summary>
        /// The game's Enter does nothing while the army cannot be confirmed, and the screen shows
        /// why on the greyed-out Done button: the screen's keys then add that reason, as the
        /// election popup's do (ArmyManagementVM.ExecuteDone, read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void TheKeysSayWhyEnterDoesNothing_WhileTheGameGreysOutDone()
        {
            const string keys = "Up and down browse parties. Space adds or removes the focused party. "
                + "Enter confirms the army, Escape cancels.";
            ScreenDescriptor descriptor = Descriptor();

            Assert.Equal(keys, descriptor.DynamicAttachHint!(_army, Log));

            _army.CanConfirm = false;
            _army.DoneHint.HintText = "You don't have enough influence.";
            Assert.Equal(keys + " You don't have enough influence.", descriptor.DynamicAttachHint!(_army, Log));
        }

        /// <summary>Round 147, the owner's choice: the reason is said at Enter itself too, where the army costs too much by then.</summary>
        [Fact]
        public void WhileTheArmyCannotBeConfirmed_EnterSaysTheGamesReason()
        {
            var play = new ScreenInPlay(Descriptor(), _army, Log);
            Assert.Empty(play.SaidAtEnter());

            _army.CanConfirm = false;
            _army.DoneHint.HintText = "You don't have enough influence.";

            Assert.Equal(new[] { "You don't have enough influence." }, play.SaidAtEnter());
        }

        private static ScreenDescriptor Descriptor()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(Screen)!;
        }

        /// <summary>
        /// A party that cannot join says the game's reason: the text its hover shows while the
        /// game finds it not eligible (ArmyManagementItemVM.ExecuteBeginHint, read from the game's
        /// code and the screen's prefab, v1.5.7).
        /// </summary>
        [Fact]
        public void APartyThatCannotJoinSaysTheGamesReason()
        {
            var busy = new FakeArmyParty("Aldric", 64, 12, "Nearby");
            busy.CannotJoin("Already in another army.");
            _army.PartyList.Add(busy);
            ListSource source = Source();
            int row = Array.FindIndex(Spoken(source), line => line.StartsWith("Aldric's Party", StringComparison.Ordinal));

            Assert.True(source.IsDisabledAt(row));
            Assert.Equal("Already in another army.", source.DisabledReasonAt!(row));
        }

        /// <summary>
        /// Your own party's card in the army takes no click and no hover, so the screen shows
        /// no reason on it, though the game's check of the party still holds one, such as
        /// "Already in army." (ArmyCartItem and ArmyManagementItemVM, read from the game's code
        /// and the screen's prefab, v1.5.7). The row says no reason either.
        /// </summary>
        [Fact]
        public void YourOwnPartyCannotLeaveTheArmy_AndSaysNoReasonTheScreenDoesNotShow()
        {
            _army.PartiesInCart.Add(You());
            ListSource source = Source();

            Assert.Equal("Talia, 120 men, your party", Spoken(source)[2]);
            Assert.True(source.IsDisabledAt(2));
            Assert.Null(source.DisabledReasonAt!(2));
        }

        /// <summary>
        /// Your own party as the game makes it: in the army, its card fixed, no cost, and the
        /// game's check of the party holding a reason the screen never shows on it.
        /// </summary>
        private static FakeArmyParty You()
        {
            var you = new FakeArmyParty("Talia", 120, 0, string.Empty)
            {
                IsMainHero = true,
                IsInCart = true,
                IsTransferDisabled = true,
                IsCostRelevant = false,
            };
            you.CannotJoin("Already in army.");
            return you;
        }

        /// <summary>
        /// A party reads the columns of the screen's row in their order: Name, Strength, Distance
        /// and Cost; the clan's column is a banner (read from the screen's prefabs, v1.5.7).
        /// </summary>
        [Fact]
        public void APartyReadsTheColumnsOfTheScreensRowInTheirOrder()
        {
            _army.PartyList.Add(new FakeArmyParty("Aldric", 64, 12, "Nearby"));

            Assert.Equal("Aldric's Party, 64 men, Nearby, cost 12 influence", Spoken(Source())[3]);
        }

        /// <summary>
        /// A party in the army reads its leader's name, as its card shows it, and its ships while
        /// it has any; the card of a party that could join shows the party's name and no ships
        /// (ArmyCartItem and GatherArmyTuple, read from the screen's prefabs, v1.5.7). Only the
        /// naval expansion gives a party ships (read from the game's code, v1.5.7). The owner
        /// asked for both in round 117.
        /// </summary>
        [Fact]
        public void APartyInTheArmyReadsItsLeadersName_AndItsShipsWhileItHasAny()
        {
            (FakeArmyParty ally, _) = LeadAnArmy();
            ally.ShipCount = 3;
            ListSource source = Source();

            Assert.Equal("Aldric, 64 men, 3 ships, Nearby, in the army", Spoken(source)[3]);
            Assert.Equal("Aldric's Party, 64 men, Nearby, in the army", Spoken(source)[5]);

            ally.ShipCount = 1;
            Assert.Equal("Aldric, 64 men, 1 ship, Nearby, in the army", Spoken(source)[3]);
        }

        /// <summary>
        /// The first row reads the army's totals as the screen shows them, in the game's words:
        /// the strength, and the cost over your influence (ArmyManagementVM, read from the game's
        /// code and the screen's prefab, v1.5.7).
        /// </summary>
        [Fact]
        public void TheFirstRowReadsTheTotalsInTheGamesWords_WithYourInfluence()
        {
            _army.TotalStrength = 304;
            _army.TotalCost = 36;
            _army.TotalCostNumbersText = "36 / 250";

            Assert.Equal("Strength: 304, Total Cost: 36 / 250", Spoken(Source())[0]);
        }

        /// <summary>
        /// While you lead an army, the screen shows its cohesion as it will be with the boosts
        /// chosen there, then a "+10" button and the boost's cost in influence: the row reads
        /// them in that order, in the game's words (ArmyManagementVM, read from the game's code
        /// and the screen's prefab, v1.5.7).
        /// </summary>
        [Fact]
        public void TheBoostReadsTheCohesionAsTheScreenShowsIt_InTheGamesWords()
        {
            _army.PlayerHasArmy = true;
            _army.Cohesion = 60;
            _army.NewCohesion = 70;
            _army.CohesionBoostCost = 30;

            Assert.Equal("Cohesion: 70, +10, costs 30 influence", Spoken(Source())[3]);
        }

        private ListSource Source()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(Screen)!.CustomListSource!(_army, Log)!;
        }
    }
}
