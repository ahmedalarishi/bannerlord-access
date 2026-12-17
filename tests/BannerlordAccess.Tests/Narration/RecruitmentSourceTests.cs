using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The recruitment screen's list of volunteers (RecruitmentVM, read from the game's code,
    /// v1.5.7), over a fake with the game's member names. A row asked for past the end of the
    /// list reads by a name of the mod's own (round 139, the translation's fifth family).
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
        }

        /// <summary>One notable with the volunteers who stand with them.</summary>
        [StandsFor(Family + "RecruitVolunteerVM")]
        private sealed class FakeNotable
        {
            public FakeNotable(FakeRecruitment screen, string title, params string[] volunteers)
            {
                Owner = new FakeNotablesCard(title);
                foreach (string name in volunteers)
                {
                    Troops.Add(new FakeVolunteer(screen, this, name, Troops.Count));
                }
            }

            public FakeNotablesCard Owner { get; }

            public List<FakeVolunteer> Troops { get; } = new List<FakeVolunteer>();
        }

        [StandsFor(Family + "RecruitVolunteerOwnerVM")]
        private sealed class FakeNotablesCard
        {
            public FakeNotablesCard(string title)
            {
                TitleText = title;
            }

            public string TitleText { get; }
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

            public FakeVolunteer(FakeRecruitment screen, FakeNotable notable, string? name, int index)
            {
                _screen = screen;
                _notable = notable;
                NameText = name;
                Index = index;
                IsTroopEmpty = name == null;
                CanBeRecruited = name != null;
            }

            [OnlyInTheFake]
            public int Index { get; }

            public string? NameText { get; }

            public string Level => "Level: 6";

            public int Cost => 20;

            public bool IsTroopEmpty { get; }

            public bool CanBeRecruited { get; private set; }

            public bool IsInCart { get; private set; }

            public bool PlayerHasEnoughRelation => true;

            public void ExecuteRecruit()
            {
                _notable.Troops[Index] = new FakeVolunteer(_screen, _notable, null, Index);
                CanBeRecruited = false;
                IsInCart = true;
                _screen.TroopsInCart.Add(this);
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
            screen.VolunteerList.Add(new FakeNotable(screen, "Merchant", "Imperial Recruit", "Imperial Archer"));
            screen.VolunteerList.Add(new FakeNotable(screen, "Headman", "Imperial Infantryman"));
            return screen;
        }

        private static ScreenDescriptor Descriptor()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(Screen)!;
        }

        private ListSource Source(FakeRecruitment screen) => Descriptor().CustomListSource!(screen, Log)!;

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
        public void EveryRow_HasAnIdentityOfItsOwn() => AssertEveryRowHasAnIdentityOfItsOwn(Source(TwoNotables()));

        // Round 147: the game takes a chosen volunteer out of the list, and the next one moved
        // up under the cursor, unheard. A second Space then chose that one too.
        [Fact]
        public void AVolunteerWhoIsChosen_LeavesAGap_AndTheNextSpaceChoosesNobody()
        {
            FakeRecruitment screen = TwoNotables();
            var navigator = new ListNavigator(Source(screen));
            Assert.Equal("From Merchant: Imperial Recruit, Level: 6, cost 20, 1 of 3", navigator.MoveNext());

            Assert.True(navigator.Activate().Activated);

            Assert.True(navigator.Activate().NothingToActivate);
            Assert.Single(screen.TroopsInCart);
            Assert.Equal("From Merchant: Imperial Archer, Level: 6, cost 20, 1 of 2", navigator.MoveNext());
        }

        [Fact]
        public void A_row_past_the_end_reads_as_an_unnamed_item()
        {
            ListSource source = Source(new FakeRecruitment());

            Assert.Equal(0, source.Count());
            Assert.Equal("Unnamed item", source.TextAt(0));
            Assert.Equal("Unnamed item", source.TextAt(-1));
        }
    }
}
