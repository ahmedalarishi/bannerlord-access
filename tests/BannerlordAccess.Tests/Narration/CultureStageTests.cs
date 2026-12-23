using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The first stage of character creation, the culture, by its real registration. Read from the
    /// game's code and its prefab, v1.5.7 (CharacterCreationCultureStageVM, CharacterCreationCultureVM,
    /// CharacterCreationCultureStage.xml): the list of the cultures stands on the right under what the
    /// page asks for, and what the chosen one is on the left.
    /// </summary>
    public class CultureStageTests : ScreenBuilderTests
    {
        private const string Creation = "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.";
        private const string StageType = Creation + "CharacterCreationCultureStageVM";

        [StandsFor(StageType)]
        private sealed class FakeStage
        {
            public FakeStage()
            {
                Cultures = new List<FakeCulture>
                {
                    new FakeCulture("Vlandians", "They fight on horseback.", Choose),
                    new FakeCulture(
                        "Empire", "The Empire is in decline.", Choose, "20% less garrison troop wage.", "Village hearths increase 20% less."),
                };
            }

            public string Title => "Culture";

            public string Description => "Choose your character's culture:";

            public string NextStageText => "Next";

            public bool CanAdvance { get; private set; }

            public int CurrentStageIndex => 0;

            public int TotalStageCount => 9;

            public List<FakeCulture> Cultures { get; }

            /// <summary>The game's own method for it is OnCultureSelection.</summary>
            [OnlyInTheFake]
            private void Choose(FakeCulture chosen)
            {
                Cultures.ForEach(culture => culture.IsSelected = culture == chosen);
                CanAdvance = true;
            }
        }

        [StandsFor(Creation + "CharacterCreationCultureVM")]
        private sealed class FakeCulture
        {
            [OnlyInTheFake]
            private readonly Action<FakeCulture> _onSelection;

            public FakeCulture(string name, string description, Action<FakeCulture> onSelection, params string[] feats)
            {
                NameText = name;
                DescriptionText = description;
                _onSelection = onSelection;
                Feats = feats.Select(feat => new FakeFeat { Description = feat }).ToList();
            }

            public string NameText { get; }

            public string DescriptionText { get; }

            /// <summary>What it is good at, and then what it is bad at.</summary>
            public List<FakeFeat> Feats { get; }

            public bool IsSelected { get; set; }

            public void ExecuteSelectCulture() => _onSelection(this);
        }

        [StandsFor(Creation + "CharacterCreationCultureFeatVM")]
        private sealed class FakeFeat
        {
            public string? Description { get; set; }
        }

        private ScreenInPlay Open(FakeStage stage)
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return new ScreenInPlay(registry.Find(StageType)!, stage, Log);
        }

        /// <summary>
        /// Round 164. Enter is the game's, and goes on once a culture is chosen. Before that it does
        /// nothing, and the mod said nothing. It says what the page asks for.
        /// </summary>
        [Fact]
        public void Enter_before_a_culture_is_chosen_says_what_the_page_asks_for()
        {
            ScreenInPlay screen = Open(new FakeStage());
            Assert.Equal(new[] { "Choose your character's culture:" }, screen.SaidAtEnter());

            screen.SaidAt(Key.Down);
            Assert.Equal(new[] { "Vlandians, selected, 1 of 2. They fight on horseback." }, screen.SaidAt(Key.Space));
            Assert.Empty(screen.SaidAtEnter());
        }

        /// <summary>
        /// Round 164. Under what the chosen culture is the page writes what it is good at, in green, and
        /// what it is bad at, in red. The mod left them out, and only the review told of them, after the
        /// choice. A culture that is not chosen shows neither, and says its name alone.
        /// </summary>
        [Fact]
        public void A_chosen_culture_says_what_it_is_good_and_bad_at()
        {
            ScreenInPlay screen = Open(new FakeStage());
            screen.SaidAt(Key.Down);

            Assert.Equal(new[] { "Empire, 2 of 2" }, screen.SaidAt(Key.Down));
            Assert.Equal(
                new[]
                {
                    "Empire, selected, 2 of 2. The Empire is in decline. "
                    + "20% less garrison troop wage. Village hearths increase 20% less.",
                },
                screen.SaidAt(Key.Space));
        }
    }
}
