using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The choice of an heir (round 160), which the game shows once the player's character has
    /// died: the heirs as one selector, the one chosen with all that stands beside the portrait,
    /// and the button. The game takes up a choice in its next frame, so nothing here may go by
    /// what it showed in the frame before.
    /// </summary>
    public class HeirSelectionTests : ScreenBuilderTests
    {
        private const string TypeName = HeirTypes.Popup + "HeirSelectionPopupVM";
        private const string Title = "Assign As Clan & Faction Leader";
        private const string Button = "Select As Main Character";

        private readonly FakeHeir _ira = new FakeHeir("Ira", "Daughter of Derthert", 19);
        private readonly FakeHeir _aldric = new FakeHeir("Aldric", "Son of Derthert", 31) { Culture = "Battania" };
        private readonly FakeHeir _gudra = new FakeHeir("Gudra", "Spouse of Derthert", 40);
        private readonly FakeHeirSelection _window;

        public HeirSelectionTests()
        {
            _ira.Traits.Add(new FakeEncyclopediaTrait("Mercy", "Mercy", 1, "Merciful", "An aversion to suffering."));
            _ira.Attributes.Add(new FakeAttributeWithSkills(
                "Vigor (3)", new FakeEncyclopediaSkill("OneHanded", "One Handed", 40, "Mastery of fighting with one-handed weapons.")));
            _ira.OtherSkills.Add(new FakeEncyclopediaSkill("Mariner", "Mariner", 5));
            _ira.HasOtherSkills = true;
            _aldric.Attributes.Add(new FakeAttributeWithSkills("Endurance (4)", new FakeEncyclopediaSkill("Crafting", "Smithing", 60)));
            _window = new FakeHeirSelection(_ira, _aldric, _gudra);
        }

        private static ScreenDescriptor Descriptor()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(TypeName)!;
        }

        private ListSource Source() => Descriptor().CustomListSource!(_window, Log)!;

        private ScreenInPlay Open(ScreenDescriptorRegistry? others = null) => new ScreenInPlay(Descriptor(), _window, Log, others);

        /// <summary>The window in play, with the cursor on this row.</summary>
        private ScreenInPlay On(string row)
        {
            ScreenInPlay play = Open();
            for (int at = 0; at <= System.Array.IndexOf(Spoken(Source()), row); at++)
            {
                play.SaidAt(Key.Down);
            }

            return play;
        }

        // ---- what is read ----

        [Fact]
        public void TheWindowOpensWithTheGamesTitle_AndTheKeys()
        {
            Assert.Equal(
                new[]
                {
                    Title + ". Up and down browse; Left and Right on the first row change the heir. "
                        + "Enter confirms, and the game asks first.",
                },
                Open().Opening);
        }

        [Fact]
        public void TheHeirsAreOneSelector_AndTheChosenOneFollows()
        {
            Assert.Equal(
                new[]
                {
                    "Heir, selector, Ira, Daughter of Derthert, 1 of 3",
                    "Age: 19",
                    "Culture: Vlandia",
                    "Occupation: Lord",
                    "Mercy 1",
                    "Vigor (3)",
                    "One Handed 40",
                    "Mariner 5",
                    Button,
                },
                Spoken(Source()));
        }

        [Fact]
        public void AnOnlyHeirIsASelectorOfOne()
        {
            ListSource source = Descriptor().CustomListSource!(new FakeHeirSelection(new FakeHeir("Ira", "Daughter of Derthert", 19)), Log)!;

            Assert.Equal("Heir, selector, Ira, Daughter of Derthert, 1 of 1", Spoken(source)[0]);
            Assert.Equal("Ira, Daughter of Derthert, 1 of 1", source.AdjustAt!(0, 1));
        }

        [Fact]
        public void HGoesFromTheHeirsToTheButton()
        {
            ScreenInPlay play = Open();

            Assert.Equal(new[] { "Heir, selector, Ira, Daughter of Derthert, 1 of 3, 1 of 9" }, play.SaidAt(Key.H));
            Assert.Equal(new[] { Button + ", 9 of 9" }, play.SaidAt(Key.H));
            Assert.Equal(new[] { "No more headings." }, play.SaidAt(Key.H));
        }

        [Theory]
        [InlineData("Mercy 1", "Merciful. An aversion to suffering")]
        [InlineData("One Handed 40", "One Handed. Mastery of fighting with one-handed weapons.")]
        [InlineData("Heir, selector, Ira, Daughter of Derthert, 1 of 3", "No details.")]
        [InlineData("Age: 19", "No details.")]
        [InlineData(Button, "No details.")]
        public void PeriodReadsWhatTheMouseShows(string row, string details)
        {
            Assert.Equal(new[] { details }, On(row).SaidAt(Key.Period).Select(TextSanitizer.Sanitize));
        }

        // ---- the choice ----

        /// <summary>Within the press: the game itself follows a frame later, and shows the one before until then.</summary>
        [Fact]
        public void RightChoosesTheNextHeir_AndTheRowsBelowAreThatOnesAtOnce()
        {
            ScreenInPlay play = On("Heir, selector, Ira, Daughter of Derthert, 1 of 3");

            Assert.Equal(new[] { "Aldric, Son of Derthert, 2 of 3" }, play.SaidAt(Key.Right));

            string[] aldrics =
            {
                "Heir, selector, Aldric, Son of Derthert, 2 of 3",
                "Age: 31",
                "Culture: Battania",
                "Occupation: Lord",
                "Endurance (4)",
                "Smithing 60",
                Button,
            };
            Assert.Same(_ira, _window.CurrentSelectedHero);
            Assert.Equal(aldrics, Spoken(Source()));

            _window.Update();
            Assert.Same(_aldric, _window.CurrentSelectedHero);
            Assert.Equal(aldrics, Spoken(Source()));
        }

        /// <summary>As a click on one of the game's buttons: the mark goes off every other one with it.</summary>
        [Fact]
        public void OneHeirAloneIsMarked()
        {
            ListSource source = Source();

            source.AdjustAt!(0, 1);
            Assert.Equal(new[] { false, true, false }, _window.HeirApparents.Select(heir => heir.IsSelected));

            source.AdjustAt!(0, 1);
            Assert.Equal(new[] { false, false, true }, _window.HeirApparents.Select(heir => heir.IsSelected));

            source.AdjustAt!(0, -1);
            Assert.Equal(new[] { false, true, false }, _window.HeirApparents.Select(heir => heir.IsSelected));
        }

        [Fact]
        public void TheArrowsStopAtBothEnds()
        {
            ScreenInPlay play = On("Heir, selector, Ira, Daughter of Derthert, 1 of 3");

            Assert.Equal(new[] { "Ira, Daughter of Derthert, 1 of 3" }, play.SaidAt(Key.Left));
            play.SaidAt(Key.Right);
            Assert.Equal(new[] { "Gudra, Spouse of Derthert, 3 of 3" }, play.SaidAt(Key.Right));
            Assert.Equal(new[] { "Gudra, Spouse of Derthert, 3 of 3" }, play.SaidAt(Key.Right));
        }

        /// <summary>The cursor comes back to the row: the choice stands.</summary>
        [Fact]
        public void LandingOnTheHeirsChangesNothing()
        {
            ScreenInPlay play = On("Heir, selector, Ira, Daughter of Derthert, 1 of 3");
            play.SaidAt(Key.Right);
            play.SaidAt(Key.Down);

            Assert.Equal(new[] { "Heir, selector, Aldric, Son of Derthert, 2 of 3, 1 of 7" }, play.SaidAt(Key.Up));
            Assert.Equal(new[] { false, true, false }, _window.HeirApparents.Select(heir => heir.IsSelected));
        }

        // ---- the button ----

        /// <summary>The question that comes with it speaks for itself.</summary>
        [Fact]
        public void SpaceOnTheButton_HasTheGameAsk()
        {
            ScreenInPlay play = On(Button);

            Assert.Empty(play.SaidAt(Key.Space));
            Assert.Equal(new[] { "Ira" }, _window.AskedAbout);
        }

        [Fact]
        public void SpaceElsewhereAsksNothing()
        {
            Assert.Equal(new[] { "Left and Right change it." }, On("Heir, selector, Ira, Daughter of Derthert, 1 of 3").SaidAt(Key.Space));
            Assert.Equal(new[] { "No action here." }, On("Age: 19").SaidAt(Key.Space));
            Assert.Equal(new[] { "No action here." }, On("Mercy 1").SaidAt(Key.Space));
            Assert.Empty(_window.AskedAbout);
        }

        /// <summary>The game asks at any Enter. A press of the mod's beside it would ask twice.</summary>
        [Fact]
        public void EnterIsTheGames_OnEveryRow()
        {
            Assert.Empty(On("Age: 19").SaidAtEnter());
            Assert.Empty(On(Button).SaidAtEnter());

            ScreenInPlay play = Open();
            Assert.False(play.Keys.TakesEnterFrom(_window));
            Assert.False(play.Keys.TakesScreenKeys);
            Assert.Empty(_window.AskedAbout);
        }

        private sealed class AQuestion
        {
        }

        /// <summary>After "No" the window is back as it was left.</summary>
        [Fact]
        public void BackFromTheQuestion_TheWindowSaysItsTitle_AndTheChoiceStands()
        {
            var others = new ScreenDescriptorRegistry();
            others.Register(typeof(AQuestion).FullName!, new ScreenDescriptor("Decision"));
            ScreenInPlay play = Open(others);
            play.SaidAt(Key.Down);
            play.SaidAt(Key.Right);
            _window.Update();
            var question = new AQuestion();
            play.Said(() => play.Keys.OnMovieLoaded("QueryPopup", question));

            Assert.Equal(new[] { Title }, play.Said(() => play.Keys.OnMovieReleased(question)));
            Assert.Equal("Heir, selector, Aldric, Son of Derthert, 2 of 3", Spoken(Source())[0]);
        }

        /// <summary>
        /// The news of the death comes over the window two frames after it opened (round 160), so the
        /// window's own words are long gone as Enter closes the notice. It says its title then (round 161).
        /// </summary>
        [Fact]
        public void BehindTheNoticeOfTheDeath_TheWindowSaysItsTitleAsTheNoticeCloses()
        {
            var catalog = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(catalog);
            var others = new ScreenDescriptorRegistry();
            others.Register(
                typeof(FakeSceneNotification).FullName!,
                catalog.Find("TaleWorlds.Core.ViewModelCollection.Information.SceneNotificationVM")!);
            ScreenInPlay play = Open(others);
            var notice = new FakeSceneNotification();
            notice.Tell = property => play.Keys.OnViewModelPropertyChanged(notice, property);
            play.Keys.OnMovieLoaded("SceneNotification", notice);
            Assert.Equal(
                new[] { "Notice. Derthert has died. Press Enter to continue." },
                play.Said(() => notice.ComesUp(new FakeSceneNotification.Words { Title = "Derthert has died." })));

            Assert.Equal(new[] { Title }, play.SaidAtEnter());
        }
    }
}
