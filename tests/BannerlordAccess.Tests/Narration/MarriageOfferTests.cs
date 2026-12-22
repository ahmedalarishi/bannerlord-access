using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// An offer of marriage (round 160, the owner's choices): the one of the player's clan with
    /// every row, then the one who is offered, then what it would bring, and the two buttons as
    /// rows of their own. Neither answer can be taken back, and an offer that was opened does not
    /// come again: so nothing but the two buttons answers, and Escape opens the pause menu.
    /// </summary>
    public class MarriageOfferTests : ScreenBuilderTests
    {
        private const string TypeName = "TaleWorlds.CampaignSystem.ViewModelCollection.Map.MarriageOfferPopup.MarriageOfferPopupVM";
        private const string Title = "Marriage offer from dey Meroc";
        private const string NoAction = "No action here.";

        private readonly FakeOfferedPerson _aldric = new FakeOfferedPerson("Aldric", "Banu Qild", 23, 12);
        private readonly FakeOfferedPerson _ira = new FakeOfferedPerson("Ira", "dey Meroc", 19, -5);
        private readonly FakeMarriageOffer _offer;

        public MarriageOfferTests()
        {
            _aldric.Traits.Add(new FakeEncyclopediaTrait("Mercy", "Mercy", 1, "Merciful", "An aversion to suffering."));
            _aldric.Traits.Add(new FakeEncyclopediaTrait("Valor", "Valor", -1));
            _aldric.Attributes.Add(new FakeAttributeWithSkills(
                "Vigor (3)",
                new FakeEncyclopediaSkill("OneHanded", "One Handed", 40, "Mastery of fighting with one-handed weapons."),
                new FakeEncyclopediaSkill("TwoHanded", "Two Handed", 0)));
            _aldric.Attributes.Add(new FakeAttributeWithSkills("Social (6)", new FakeEncyclopediaSkill("Charm", "Charm", 30)));
            _ira.Attributes.Add(new FakeAttributeWithSkills("Endurance (2)", new FakeEncyclopediaSkill("Crafting", "Smithing", 15)));
            _ira.OtherSkills.Add(new FakeEncyclopediaSkill("Mariner", "Mariner", 5));
            _ira.HasOtherSkills = true;
            _offer = new FakeMarriageOffer(_aldric, _ira);
        }

        private static ScreenDescriptor Descriptor()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(TypeName)!;
        }

        private ListSource Source() => Descriptor().CustomListSource!(_offer, Log)!;

        private ScreenInPlay Open(ScreenDescriptorRegistry? others = null) => new ScreenInPlay(Descriptor(), _offer, Log, others);

        /// <summary>What is said, as speech gets it: the names carry the markup of their links.</summary>
        private static string[] Heard(string[] said) => said.Select(TextSanitizer.Sanitize).ToArray();

        /// <summary>The window in play, with the cursor on this row.</summary>
        private ScreenInPlay On(string row)
        {
            ScreenInPlay play = Open();
            foreach (string _ in Spoken(Source()))
            {
                if (Heard(play.SaidAt(Key.Down)).Single().StartsWith(row + ",", StringComparison.Ordinal))
                {
                    return play;
                }
            }

            throw new InvalidOperationException($"No row \"{row}\" was reached.");
        }

        // ---- what is read ----

        [Fact]
        public void TheOfferOpensWithTheGamesTitle_AndTheKeys()
        {
            Assert.Equal(
                new[]
                {
                    Title + ". Up and down read, H goes to the next person. The last two rows decline and accept.",
                },
                Open().Opening);
        }

        /// <summary>The owner's choice: one after the other, the one of the player's clan first.</summary>
        [Fact]
        public void EachOfTheTwoIsReadWhole_AndThenWhatItBrings()
        {
            Assert.Equal(
                new[]
                {
                    "Aldric",
                    "Clan: Banu Qild",
                    "Age: 23",
                    "Occupation: Lord",
                    "Relation: +12",
                    "Mercy 1",
                    "Valor -1",
                    "Vigor (3)",
                    "One Handed 40",
                    "Two Handed 0",
                    "Social (6)",
                    "Charm 30",
                    "Ira",
                    "Clan: dey Meroc",
                    "Age: 19",
                    "Occupation: Lord",
                    "Relation: -5",
                    "Endurance (2)",
                    "Smithing 15",
                    "Mariner 5",
                    "Consequences",
                    "Ira will join Banu Qild",
                    "You will gain +10 relation with dey Meroc",
                    "Decline",
                    "Accept",
                },
                Spoken(Source()));
        }

        /// <summary>The screen hides them then, whatever the list holds.</summary>
        [Fact]
        public void TheOtherSkillsAreLeftOut_WhereTheScreenHidesThem()
        {
            _ira.HasOtherSkills = false;

            Assert.DoesNotContain("Mariner 5", Spoken(Source()));
        }

        [Fact]
        public void ARelationOfNoughtHasNoSign()
        {
            var offer = new FakeMarriageOffer(_aldric, new FakeOfferedPerson("Ira", "dey Meroc", 19, 0));

            Assert.Contains("Relation: 0", Spoken(Descriptor().CustomListSource!(offer, Log)!));
        }

        [Fact]
        public void HGoesFromOneToTheOther_ThenToTheConsequences_ThenToTheButtons()
        {
            ScreenInPlay play = Open();

            Assert.Equal(new[] { "Aldric, heading, 1 of 25" }, Heard(play.SaidAt(Key.H)));
            Assert.Equal(new[] { "Ira, heading, 13 of 25" }, Heard(play.SaidAt(Key.H)));
            Assert.Equal(new[] { "Consequences, heading, 21 of 25" }, Heard(play.SaidAt(Key.H)));
            Assert.Equal(new[] { "Decline, 24 of 25" }, Heard(play.SaidAt(Key.H)));
            Assert.Equal(new[] { "No more headings." }, Heard(play.SaidAt(Key.H)));
        }

        /// <summary>The two people at a glance, as they stand side by side on the screen.</summary>
        [Fact]
        public void F1NamesBothWithTheirAges_AndWhatItBrings()
        {
            Assert.Equal(
                new[]
                {
                    "Aldric, Age: 23. Ira, Age: 19. Consequences: Ira will join Banu Qild. You will gain +10 relation with dey Meroc",
                },
                Heard(Open().SaidAt(Key.F1)));
        }

        // ---- what the mouse shows, and the pages ----

        [Theory]
        [InlineData("Mercy 1", "Merciful. An aversion to suffering")]
        [InlineData("One Handed 40", "One Handed. Mastery of fighting with one-handed weapons.")]
        [InlineData("Vigor (3)", "No details.")]
        [InlineData("Aldric", "No details.")]
        [InlineData("Age: 23", "No details.")]
        [InlineData("Consequences", "No details.")]
        [InlineData("Accept", "No details.")]
        public void PeriodReadsWhatTheMouseShows(string row, string details)
        {
            Assert.Equal(new[] { details }, Heard(On(row).SaidAt(Key.Period)));
        }

        [Theory]
        [InlineData("Aldric", "Page of Aldric")]
        [InlineData("Clan: Banu Qild", "Page of Banu Qild")]
        [InlineData("Ira", "Page of Ira")]
        [InlineData("Clan: dey Meroc", "Page of dey Meroc")]
        [InlineData("Age: 23", "No encyclopedia entry here.")]
        [InlineData("Mercy 1", "No encyclopedia entry here.")]
        [InlineData("Decline", "No encyclopedia entry here.")]
        public void CtrlAndPeriodOpenThePageOfAPersonAndOfAClan(string row, string page)
        {
            Assert.Equal(new[] { page }, On(row).SaidAt(Key.Period, Key.LeftControl));
        }

        private sealed class AnEncyclopediaPage
        {
        }

        /// <summary>The encyclopedia lies over the offer, and closing it comes back to an offer that still stands.</summary>
        [Fact]
        public void BackFromAPage_TheOfferSaysItsTitle()
        {
            var others = new ScreenDescriptorRegistry();
            others.Register(typeof(AnEncyclopediaPage).FullName!, new ScreenDescriptor("Encyclopedia"));
            ScreenInPlay play = Open(others);
            var page = new AnEncyclopediaPage();
            play.Said(() => play.Keys.OnMovieLoaded("EncyclopediaHeroPage", page));

            Assert.Equal(new[] { Title }, play.Said(() => play.Keys.OnMovieReleased(page)));
            Assert.Empty(_offer.Answers);
        }

        // ---- the answer ----

        /// <summary>The game takes the window away within the press, so the row says what came of it.</summary>
        [Theory]
        [InlineData("Accept", false, "accepted", "Offer accepted.")]
        [InlineData("Accept", true, "accepted", "Offer accepted.")]
        [InlineData("Decline", false, "declined", "Offer declined.")]
        [InlineData("Decline", true, "declined", "Offer declined.")]
        public void AButtonAnswers_WithEnterAndWithSpace_AndSaysSo(string row, bool space, string answer, string said)
        {
            ScreenInPlay play = On(row);
            _offer.Closes = () => play.Keys.OnMovieReleased(_offer);

            Assert.Equal(new[] { said }, space ? play.SaidAt(Key.Space) : play.SaidAtEnter());
            Assert.Equal(new[] { answer }, _offer.Answers);
        }

        [Fact]
        public void NoOtherRowAnswers()
        {
            ListSource source = Source();
            string[] rows = Spoken(source);

            foreach (int row in Enumerable.Range(0, rows.Length).Where(row => rows[row] != "Accept" && rows[row] != "Decline"))
            {
                new ListNavigator(source).Activate(row);
                Assert.Equal(NoAction, source.ActivationRefusalAt!(row));
            }

            ScreenInPlay play = On("Relation: -5");
            Assert.Equal(new[] { NoAction }, play.SaidAtEnter());
            Assert.Equal(new[] { NoAction }, play.SaidAt(Key.Space));
            Assert.Empty(_offer.Answers);
        }

        /// <summary>The first key of a hasty player, before any row was read: in the game it accepts at once.</summary>
        [Fact]
        public void EnterBeforeAnyRow_DoesNothingToTheOffer()
        {
            ScreenInPlay play = Open();

            play.SaidAtEnter();
            play.Said(() =>
            {
                play.Keys.NoteEnterPressed(shift: true);
                play.Keys.NoteEnterReleased();
            });
            play.SaidAt(Key.Space);

            Assert.Empty(_offer.Answers);
        }

        /// <summary>The map behind the window has Enter for its event log, and hears the key come up once the window has gone.</summary>
        [Fact]
        public void EnterIsTheModsAlone()
        {
            Assert.True(Open().Keys.TakesScreenKeys);
            Assert.True(Open().Keys.TakesEnterFrom(_offer));
        }

        private sealed class AnOfferThatFails
        {
            public void ExecuteAcceptOffer() => throw new InvalidOperationException("The game failed.");
        }

        /// <summary>What the game did not do is not said to be done.</summary>
        [Fact]
        public void WhereTheGameFails_ThatIsSaid_AndNotThatItWasAccepted()
        {
            var offer = new AnOfferThatFails();
            ListSource source = Descriptor().CustomListSource!(offer, Log)!;

            Assert.Equal("That did not work.", source.ActivateForResultAt!(source.Count() - 1));

            Assert.Contains("ExecuteAcceptOffer", Assert.Single(TakeErrors()));
            TakeWarnings(); // the names that this one lacks
        }

        // ---- Escape ----

        /// <summary>
        /// The owner's word: the game's menu opens over the offer, on the row that declines as on
        /// any other. The key's own way is tested over the patch (OwnKeysPatchTests).
        /// </summary>
        [Theory]
        [InlineData("Aldric")]
        [InlineData("Decline")]
        public void EscapeOpensTheGamesMenu_AndDeclinesNothing(string row)
        {
            ScreenInPlay play = On(row);

            Assert.Empty(play.SaidAtEscape());

            Assert.Equal(1, play.MenusOpened);
            Assert.Empty(_offer.Answers);
        }

        /// <summary>
        /// The view looks at its keys in every frame, and the map asks its views about Escape
        /// besides (GauntletMarriageOfferPopupView, read from the game's code, v1.5.7). Each of the
        /// two declines at once, so neither can be left to the game.
        /// </summary>
        [Fact]
        public void NoneOfTheGamesTwoWaysToHearEscape_IsLeftToTheGame()
        {
            Assert.Equal(
                new[] { "HandleInput", "IsEscaped" },
                Descriptor().Escape!.HeardIn.Select(place => place.Method).OrderBy(method => method, StringComparer.Ordinal));
        }

        /// <summary>The window of an offer that lapsed: nobody answered, and nothing is said of an answer.</summary>
        [Fact]
        public void WhereTheGameTakesTheOfferAway_NoAnswerIsSaid()
        {
            ScreenInPlay play = On("Accept");

            Assert.Empty(play.Said(() => play.Keys.OnMovieReleased(_offer)));
        }
    }
}
