using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The recruitment screen's list: the volunteers, those chosen, the numbers and the button
    /// (RecruitmentVM and the RecruitmentPopup prefab, read from the game, v1.5.7), over a fake
    /// with the game's member names. A row asked for past the end of the list reads by a name of
    /// the mod's own (round 139, the translation's fifth family).
    /// </summary>
    public class RecruitmentSourceTests : ScreenBuilderTests
    {
        private const string Screen = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Recruitment.RecruitmentVM";

        private const string Family = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Recruitment.";

        [StandsFor(Screen)]
        private sealed class FakeRecruitment
        {
            public List<FakeNotable> VolunteerList { get; } = new List<FakeNotable>();

            /// <summary>The troops chosen so far, which the screen shows in a column of their own.</summary>
            public List<FakeVolunteer> TroopsInCart { get; } = new List<FakeVolunteer>();

            public int TotalWealth { get; set; } = 100;

            /// <summary>Whether your gold pays for the chosen ones.</summary>
            public bool IsDoneEnabled { get; set; } = true;

            public string DoneText => "Done";

            public FakeHint DoneHint { get; } = new FakeHint();

            public string TotalCostText => $"{TroopsInCart.Sum(volunteer => volunteer.Cost)}";

            public FakeHint TotalCostHint { get; } = new FakeHint("Total Cost");

            public string PartyCapacityText => $"{47 + TroopsInCart.Count} / 60";

            /// <summary>The wages of the party, and behind them what the chosen ones add.</summary>
            public string PartyWageText => TroopsInCart.Count == 0 ? "120" : $"120 (+{2 * TroopsInCart.Count})";

            public string PartySpeedText => "4.9";

            /// <summary>What the mouse shows over the speed: what it is made of (CampaignUIHelper.GetPartySpeedTooltip, v1.5.7).</summary>
            public FakeBasicTooltip PartySpeedHint { get; } = new FakeBasicTooltip(() => new List<object>
            {
                new FakeTooltipRow("Party Speed", string.Empty, title: true),
                new FakeTooltipRow("Base", "+5"),
                new FakeTooltipRow("Overburdened", "-0.1"),
                new FakeTooltipRow("Total", "+4.9"),
            });

            public bool CanRecruitAll => Ready > 0;

            public string RecruitAllText => $"Recruit All ({Ready})";

            [OnlyInTheFake]
            private int Ready => VolunteerList.SelectMany(notable => notable.Troops).Count(volunteer => volunteer.CanBeRecruited);

            public void ExecuteRecruitAll()
            {
                foreach (FakeVolunteer volunteer in VolunteerList.SelectMany(notable => notable.Troops).ToList())
                {
                    volunteer.ExecuteRecruit();
                }
            }
        }

        /// <summary>One notable with the volunteers who stand with them.</summary>
        [StandsFor(Family + "RecruitVolunteerVM")]
        private sealed class FakeNotable
        {
            public FakeNotable(FakeRecruitment screen, string name, params string[] volunteers)
            {
                Owner = new FakeNotablesCard(name);
                foreach (string volunteer in volunteers)
                {
                    Troops.Add(new FakeVolunteer(screen, this, volunteer, Troops.Count));
                }
            }

            public FakeNotablesCard Owner { get; }

            public List<FakeVolunteer> Troops { get; } = new List<FakeVolunteer>();
        }

        /// <summary>
        /// The notable's portrait with the name under it. The game keeps their trade too, shows it
        /// nowhere on this screen, and has none for a headman or an artisan (round 149).
        /// </summary>
        [StandsFor(Family + "RecruitVolunteerOwnerVM")]
        private sealed class FakeNotablesCard
        {
            public FakeNotablesCard(string name)
            {
                NameText = name;
            }

            public string NameText { get; }

            public string? TitleText => null;
        }

        /// <summary>
        /// A volunteer's card. The game takes a chosen one out of its place, leaves an empty
        /// card there, and puts the card itself among the chosen troops; given back, it stands
        /// in its old place again (RecruitVolunteerVM and RecruitmentVM, read from the game's
        /// code, v1.5.7).
        /// </summary>
        [StandsFor(Family + "RecruitVolunteerTroopVM")]
        private sealed class FakeVolunteer
        {
            [OnlyInTheFake]
            private readonly FakeRecruitment _screen;

            [OnlyInTheFake]
            private readonly FakeNotable _notable;

            // What the notable thinks of the player, and what it takes for this volunteer. The game
            // keeps both to itself, for the popup.
#pragma warning disable CS0414 // read by name, as the mod does
            private int _currentRelation = 12;
            private int _requiredRelation = 5;
#pragma warning restore CS0414

            public FakeVolunteer(FakeRecruitment screen, FakeNotable notable, string? name, int index)
            {
                _screen = screen;
                _notable = notable;
                NameText = name;
                Character = name == null ? null : new FakeCharacter(name);
                Index = index;
                IsTroopEmpty = name == null;
                CanBeRecruited = name != null;
            }

            [OnlyInTheFake]
            public int Index { get; }

            public string? NameText { get; }

            public FakeCharacter? Character { get; }

            /// <summary>The picture of the kind of troop in the card's corner.</summary>
            public FakeStringItemWithHint TypeIconData { get; } = new FakeStringItemWithHint("icon_troop_type_infantry", "Infantry");

            public string Level => "Level: 6";

            public int Cost => 20;

            public bool IsTroopEmpty { get; }

            public bool CanBeRecruited { get; private set; }

            public bool IsInCart { get; private set; }

            public bool PlayerHasEnoughRelation { get; private set; } = true;

            /// <summary>The notable likes you too little to let this one go: there is a relation of 5, and it takes 20.</summary>
            [OnlyInTheFake]
            public void Refuse()
            {
                PlayerHasEnoughRelation = false;
                CanBeRecruited = false;
                _currentRelation = 5;
                _requiredRelation = 20;
            }

            public void ExecuteRecruit()
            {
                if (CanBeRecruited)
                {
                    _notable.Troops[Index] = new FakeVolunteer(_screen, _notable, null, Index);
                    CanBeRecruited = false;
                    IsInCart = true;
                    _screen.TroopsInCart.Add(this);
                }
            }

            public void ExecuteRemoveFromCart()
            {
                _notable.Troops[Index] = this;
                CanBeRecruited = true;
                IsInCart = false;
                _screen.TroopsInCart.Remove(this);
            }
        }

        private static FakeRecruitment TwoNotables()
        {
            var screen = new FakeRecruitment();
            screen.VolunteerList.Add(new FakeNotable(screen, "Bryn the Smith", "Imperial Recruit", "Imperial Archer"));
            screen.VolunteerList.Add(new FakeNotable(screen, "Tavis", "Imperial Infantryman"));
            return screen;
        }

        /// <param name="troops">What the game shows over a troop's card. Left out, no game stands behind the screen.</param>
        private static ScreenDescriptor Descriptor(ITroopPopup? troops = null)
        {
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(registry, new ModSettings(), noGame, noGame, noGame, noGame, troops: troops);
            return registry.Find(Screen)!;
        }

        /// <summary>The screen in play, with the game's popups behind it, and the cursor on the row that begins so.</summary>
        private ScreenInPlay At(FakeRecruitment screen, string row, FakeTroopPopup? troops = null)
        {
            ScreenDescriptor descriptor = Descriptor(troops ?? new FakeTroopPopup());
            var play = new ScreenInPlay(descriptor, screen, Log);
            int index = System.Array.FindIndex(Rows(descriptor.CustomListSource!(screen, Log)!), each => each.StartsWith(row));
            Assert.True(index >= 0, $"No row begins with \"{row}\".");
            for (int step = 0; step <= index; step++)
            {
                play.SaidAt(Key.Down);
            }

            return play;
        }

        private ListSource Source(FakeRecruitment screen) => Descriptor().CustomListSource!(screen, Log)!;

        private static readonly string[] NumbersWithNobodyChosen =
        {
            "Total Cost: 0", "Your gold: 100", "Party size: 47 of 60", "Wages: 120", "Speed: 4.9",
        };

        /// <summary>Presses Space on the row with these words and gives back what is said.</summary>
        private static ActivationResult Press(ListSource source, string row) =>
            new ListNavigator(source).Activate(System.Array.IndexOf(Rows(source), row));

        // ---- what the list holds (round 147, the owner's choice) ----

        [Fact]
        public void TheNumbers_AndTheButtonForEverybody_StandUnderTheVolunteers()
        {
            Assert.Equal(
                new[]
                {
                    "From Bryn the Smith: Imperial Recruit, Level: 6, cost 20",
                    "Imperial Archer, Level: 6, cost 20",
                    "From Tavis: Imperial Infantryman, Level: 6, cost 20",
                }.Concat(NumbersWithNobodyChosen).Concat(new[] { "Recruit All (3)" }),
                Rows(Source(TwoNotables())));
        }

        [Fact]
        public void TheChosenOnes_StandUnderAHeadingOfTheirOwn_AndTheNumbersFollowThem()
        {
            FakeRecruitment screen = TwoNotables();
            ListSource source = Source(screen);
            Press(source, "Imperial Archer, Level: 6, cost 20");
            Press(source, "From Bryn the Smith: Imperial Recruit, Level: 6, cost 20");

            Assert.Equal(
                new[]
                {
                    "From Tavis: Imperial Infantryman, Level: 6, cost 20",
                    "Chosen",
                    "Imperial Archer, Level: 6",
                    "Imperial Recruit, Level: 6",
                    "Total Cost: 40",
                    "Your gold: 100",
                    "Party size: 49 of 60",
                    "Wages: 120 (+4)",
                    "Speed: 4.9",
                    "Recruit All (1)",
                },
                Rows(source));
        }

        [Fact]
        public void TheHeadingKey_StopsAtEachNotable_AtTheChosenOnes_AndAtTheNumbers()
        {
            FakeRecruitment screen = TwoNotables();
            ListSource source = Source(screen);
            Press(source, "Imperial Archer, Level: 6, cost 20");

            Assert.Equal(
                new[]
                {
                    RowMarks.SectionStart, RowMarks.SectionStart, RowMarks.Heading, RowMarks.None,
                    RowMarks.SectionStart, RowMarks.None, RowMarks.None, RowMarks.None, RowMarks.None, RowMarks.None,
                },
                Marks(source));
        }

        // ---- what Space does, and says ----

        [Fact]
        public void Space_ChoosesAVolunteer_AndSaysSo()
        {
            FakeRecruitment screen = TwoNotables();

            ActivationResult pressed = Press(Source(screen), "Imperial Archer, Level: 6, cost 20");

            Assert.True(pressed.Speak);
            Assert.Equal("Chose one Imperial Archer.", pressed.Announcement);
            Assert.Equal("Imperial Archer", Assert.Single(screen.TroopsInCart).NameText);
        }

        [Fact]
        public void Space_GivesAChosenOneBack_AndTheyStandWhereTheyStood()
        {
            FakeRecruitment screen = TwoNotables();
            ListSource source = Source(screen);
            string[] before = Rows(source);
            Press(source, "Imperial Archer, Level: 6, cost 20");

            ActivationResult pressed = Press(source, "Imperial Archer, Level: 6");

            Assert.True(pressed.Speak);
            Assert.Equal("Gave back one Imperial Archer.", pressed.Announcement);
            Assert.Empty(screen.TroopsInCart);
            Assert.Equal(before, Rows(source));
        }

        /// <summary>
        /// Their row says that they need more relation, as short as it was. Space says how much, in
        /// the words that the mouse shows over their card (round 164).
        /// </summary>
        [Fact]
        public void AVolunteerWhoNeedsMoreRelation_SaysHowMuch_AndIsNotChosen()
        {
            FakeRecruitment screen = TwoNotables();
            screen.VolunteerList[0].Troops[1].Refuse();

            ScreenInPlay play = At(screen, "From Bryn the Smith");

            Assert.Equal(
                new[] { "Imperial Archer, Level: 6, cost 20, needs more relation, disabled, 2 of 9" }, play.SaidAt(Key.Down));
            Assert.Equal(
                new[] { "Imperial Archer. You don't have a high enough relation to acquire this troop. \nYou have 5. You need 20." },
                play.SaidAt(Key.Space));
            Assert.Empty(screen.TroopsInCart);
        }

        /// <summary>Where the game gives no sentence, Space says the row as it stands.</summary>
        [Fact]
        public void WithoutTheGamesSentence_AVolunteerWhoNeedsMoreRelation_SaysTheirRow()
        {
            FakeRecruitment screen = TwoNotables();
            screen.VolunteerList[0].Troops[1].Refuse();
            const string row = "Imperial Archer, Level: 6, cost 20, needs more relation, disabled";

            ActivationResult pressed = Press(Source(screen), row);

            Assert.False(pressed.Activated);
            Assert.Equal(row, pressed.Announcement);
            Assert.Empty(screen.TroopsInCart);
        }

        // ---- what the mouse shows (round 164) ----

        /// <summary>The kind of troop is a picture on the card. The rest is the popup that the game makes of a troop, without the name, which the row has said.</summary>
        [Fact]
        public void Period_OnAVolunteer_SaysTheKindAndWhatThePopupShows()
        {
            FakeRecruitment screen = TwoNotables();
            FakeVolunteer archer = screen.VolunteerList[0].Troops[1];
            var troops = new FakeTroopPopup();
            troops.StatsOf[archer.Character!] = "Tier 1. Required XP to Upgrade: 300. Daily Wage: 2 Denars. Skills. Bow: 20";

            ScreenInPlay play = At(screen, "Imperial Archer", troops);
            string[] read = play.SaidAt(Key.Period);
            Assert.Equal(new[] { "Infantry. Tier 1. Required XP to Upgrade: 300. Daily Wage: 2 Denars. Skills. Bow: 20" }, read);

            archer.ExecuteRecruit();
            Assert.Equal(read, At(screen, "Imperial Archer", troops).SaidAt(Key.Period));
        }

        /// <summary>The game shows no popup of the troop then: its place says how much relation there is and how much it takes.</summary>
        [Fact]
        public void Period_OnAVolunteerWhoNeedsMoreRelation_SaysHowMuch()
        {
            FakeRecruitment screen = TwoNotables();
            screen.VolunteerList[1].Troops[0].Refuse();

            Assert.Equal(
                new[] { "Infantry. You don't have a high enough relation to acquire this troop. \nYou have 5. You need 20." },
                At(screen, "From Tavis").SaidAt(Key.Period));
        }

        [Fact]
        public void Period_OnTheSpeed_ReadsWhatItIsMadeOf()
        {
            Assert.Equal(
                new[] { "Party Speed. Base: +5. Overburdened: -0.1. Total: +4.9" }, At(TwoNotables(), "Speed").SaidAt(Key.Period));
        }

        /// <summary>Ctrl plus Period goes on opening the page of the troop, for a volunteer and for a chosen one.</summary>
        [Fact]
        public void CtrlPlusPeriod_OpensThePageOfTheTroop()
        {
            FakeRecruitment screen = TwoNotables();
            Assert.Equal(new[] { "Page of Imperial Archer" }, At(screen, "Imperial Archer").SaidAt(Key.Period, Key.LeftControl));

            screen.VolunteerList[0].Troops[0].ExecuteRecruit();
            Assert.Equal(new[] { "Page of Imperial Recruit" }, At(screen, "Imperial Recruit").SaidAt(Key.Period, Key.LeftControl));
        }

        [Fact]
        public void TheNumbers_AreThereToHear()
        {
            ListSource source = Source(TwoNotables());

            Assert.All(NumbersWithNobodyChosen, number => Assert.Equal("No action here.", Press(source, number).Announcement));
        }

        // ---- everybody at once ----

        [Fact]
        public void TheGamesKeyForEverybody_SaysHowManyWereChosen_AndWhatTheyCost()
        {
            FakeRecruitment screen = TwoNotables();
            screen.VolunteerList[0].Troops[1].Refuse();
            var play = new ScreenInPlay(Descriptor(), screen, Log);

            Assert.Equal(new[] { "2 volunteers chosen. Total Cost: 40." }, play.SaidAtTheGames(nameof(screen.ExecuteRecruitAll)));
        }

        /// <summary>The key runs the method also while its button is grey, and then nobody comes (the view of the screen, v1.5.7).</summary>
        [Fact]
        public void WhereNobodyIsLeftToChoose_TheKeySaysTheButtonAsItStands()
        {
            FakeRecruitment screen = TwoNotables();
            var play = new ScreenInPlay(Descriptor(), screen, Log);
            play.SaidAtTheGames(nameof(screen.ExecuteRecruitAll));

            Assert.Equal(new[] { "Recruit All (0), disabled" }, play.SaidAtTheGames(nameof(screen.ExecuteRecruitAll)));
        }

        /// <summary>The words come from the patch over the game's method, which the button runs too.</summary>
        [Fact]
        public void TheButton_ChoosesEverybody_AndLeavesTheWordsToThePatch()
        {
            FakeRecruitment screen = TwoNotables();
            ListSource source = Source(screen);

            ActivationResult pressed = Press(source, "Recruit All (3)");

            Assert.True(pressed.Activated);
            Assert.False(pressed.Speak);
            Assert.Equal(3, screen.TroopsInCart.Count);
            Assert.Equal("Recruit All (0), disabled", Press(source, "Recruit All (0)").Announcement);
        }

        [Fact]
        public void TheOpeningWords_SayWhatSpaceDoes()
        {
            Assert.Equal(
                "Your gold: 100. Up and down browse volunteers. Space chooses one, or gives a chosen one back. Period reads details. "
                    + "Enter confirms, Escape cancels.",
                Descriptor().DynamicAttachHint!(TwoNotables(), Log));
        }

        /// <summary>
        /// Round 147, the owner's choice: the chosen ones cost more than you have, so the game
        /// greys out Done and its Enter does nothing. The reason stands in the button's tooltip.
        /// </summary>
        [Fact]
        public void WithTooLittleGold_EnterSaysTheGamesReason()
        {
            FakeRecruitment screen = TwoNotables();
            var play = new ScreenInPlay(Descriptor(), screen, Log);
            Assert.Empty(play.SaidAtEnter());

            screen.IsDoneEnabled = false;
            screen.DoneHint.HintText = "You don't have enough money.";

            Assert.Equal(new[] { "You don't have enough money." }, play.SaidAtEnter());
        }

        [Fact]
        public void EveryRow_HasAnIdentityOfItsOwn()
        {
            ListSource source = Source(TwoNotables());
            AssertEveryRowHasAnIdentityOfItsOwn(source);

            Press(source, "Imperial Archer, Level: 6, cost 20");
            AssertEveryRowHasAnIdentityOfItsOwn(source);
        }

        // Round 147: the game takes a chosen volunteer out of the list, and the next one moved
        // up under the cursor, unheard. A second Space then chose that one too.
        [Fact]
        public void AVolunteerWhoIsChosen_LeavesAGap_AndTheNextSpaceChoosesNobody()
        {
            FakeRecruitment screen = TwoNotables();
            var navigator = new ListNavigator(Source(screen));
            Assert.Equal("From Bryn the Smith: Imperial Recruit, Level: 6, cost 20, 1 of 9", navigator.MoveNext());

            Assert.True(navigator.Activate().Activated);

            Assert.True(navigator.Activate().NothingToActivate);
            Assert.Single(screen.TroopsInCart);
            Assert.Equal("From Bryn the Smith: Imperial Archer, Level: 6, cost 20, 1 of 10", navigator.MoveNext());
        }

        /// <summary>The same for a chosen one who is given back: a row opens among the volunteers above, and the next Space gives nobody back.</summary>
        [Fact]
        public void AChosenOneWhoIsGivenBack_LeavesAGapToo()
        {
            FakeRecruitment screen = TwoNotables();
            ListSource source = Source(screen);
            Press(source, "From Bryn the Smith: Imperial Recruit, Level: 6, cost 20");
            Press(source, "From Bryn the Smith: Imperial Archer, Level: 6, cost 20");
            var navigator = new ListNavigator(source);
            Assert.True(navigator.TryFocusIndex(System.Array.IndexOf(Rows(source), "Imperial Recruit, Level: 6")));

            Assert.Equal("Gave back one Imperial Recruit.", navigator.Activate().Announcement);

            Assert.True(navigator.Activate().NothingToActivate);
            Assert.Equal("Imperial Archer", Assert.Single(screen.TroopsInCart).NameText);
            Assert.StartsWith("Imperial Archer, Level: 6, ", navigator.MoveNext());
        }

        [Fact]
        public void A_row_past_the_end_reads_as_an_unnamed_item()
        {
            ListSource source = Source(new FakeRecruitment());

            Assert.Equal("Recruit All (0)", source.TextAt(source.Count() - 1));
            Assert.Equal("Unnamed item", source.TextAt(source.Count()));
            Assert.Equal("Unnamed item", source.TextAt(-1));
        }
    }
}
