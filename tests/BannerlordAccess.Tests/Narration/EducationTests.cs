using System;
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
    /// A child's education (round 160), which said nothing. The real registration runs through
    /// the real coordinator, over a fake that changes as the game's view model does (EducationVM,
    /// read from the game's code, v1.5.7): one view model hosts every page. At the next one it
    /// clears the texts and the options, fills them again one after another, each with its own
    /// change, and all of it in one call.
    /// </summary>
    public class EducationTests : ScreenBuilderTests
    {
        private const string Education = "TaleWorlds.CampaignSystem.ViewModelCollection.Education.";

        /// <summary>What a test puts on a page. In the game the campaign's behavior gives it.</summary>
        private sealed class Page
        {
            public Page(string description, string instruction, params (string Text, string Description, string Effect)[] options)
            {
                Description = description;
                Instruction = instruction;
                Options = options;
            }

            public string Description { get; }

            public string Instruction { get; }

            public (string Text, string Description, string Effect)[] Options { get; }
        }

        [StandsFor(Education + "EducationVM")]
        private sealed class FakeEducation
        {
            private readonly Action<bool> _onDone;
            private readonly List<string> _selectedOptions = new List<string>();
            private object? _latestOptionId;
            private int _currentPageIndex;
            private string _stageTitleText = string.Empty;
            private string _chooseText = string.Empty;
            private string _pageDescriptionText = string.Empty;
            private string _optionEffectText = string.Empty;
            private string _optionDescriptionText = string.Empty;
            private bool _canAdvance;

            [OnlyInTheFake]
            private readonly string _stage;

            [OnlyInTheFake]
            private readonly Page[] _pages;

            public FakeEducation(string stage, Action<bool> onDone, params Page[] pages)
            {
                _stage = stage;
                _onDone = onDone;
                _pages = pages;
                Review = new FakeReview(pages.Length);
                InitWithStageIndex(0);
            }

            /// <summary>The change events of the view model, by the property's name.</summary>
            [OnlyInTheFake]
            public Action<string>? Changed { get; set; }

            public string StageTitleText { get => _stageTitleText; set => Set(ref _stageTitleText, value, nameof(StageTitleText)); }

            public string ChooseText { get => _chooseText; set => Set(ref _chooseText, value, nameof(ChooseText)); }

            public string PageDescriptionText { get => _pageDescriptionText; set => Set(ref _pageDescriptionText, value, nameof(PageDescriptionText)); }

            public string OptionEffectText { get => _optionEffectText; set => Set(ref _optionEffectText, value, nameof(OptionEffectText)); }

            public string OptionDescriptionText { get => _optionDescriptionText; set => Set(ref _optionDescriptionText, value, nameof(OptionDescriptionText)); }

            public string NextText { get; private set; } = string.Empty;

            public bool CanAdvance { get => _canAdvance; set => Set(ref _canAdvance, value, nameof(CanAdvance)); }

            public bool OnlyHasOneOption { get; private set; }

            public List<FakeOption> Options { get; } = new List<FakeOption>();

            public FakeGainedProperties GainedPropertiesController { get; } = new FakeGainedProperties();

            public FakeReview Review { get; }

            public void ExecuteNextStage()
            {
                if (_currentPageIndex < _pages.Length)
                {
                    InitWithStageIndex(_currentPageIndex + 1);
                    return;
                }

                _onDone(false);
            }

            public void ExecutePreviousStage()
            {
                if (_currentPageIndex > 0)
                {
                    InitWithStageIndex(_currentPageIndex - 1);
                    return;
                }

                _onDone(true);
            }

            private void InitWithStageIndex(int index)
            {
                _latestOptionId = null;
                CanAdvance = false;
                _currentPageIndex = index;
                OptionEffectText = string.Empty;
                OptionDescriptionText = string.Empty;
                Options.Clear();
                Page? page = index < _pages.Length ? _pages[index] : null;
                if (page != null)
                {
                    Options.AddRange(page.Options.Select(option => new FakeOption(option.Text, option.Description, option.Effect, OnOptionSelect)));
                    OnlyHasOneOption = Options.Count == 1;
                    if (_selectedOptions.Count > index)
                    {
                        Options.Find(option => option.ActionText == _selectedOptions[index])!.ExecuteAction();
                    }

                    if (OnlyHasOneOption)
                    {
                        Options[0].ExecuteAction();
                    }
                }
                else
                {
                    OnlyHasOneOption = false;
                    CanAdvance = true;
                }

                StageTitleText = page == null ? "Summary" : _stage;
                ChooseText = page?.Instruction ?? string.Empty;
                PageDescriptionText = page?.Description ?? string.Empty;
                NextText = page == null ? "Done" : "Next";
                Review.IsEnabled = page == null;
            }

            private void OnOptionSelect(object optionIdAsObj)
            {
                if (optionIdAsObj == _latestOptionId)
                {
                    return;
                }

                FakeOption chosen = Options.Find(option => option.ActionText == (string)optionIdAsObj)!;
                Options.ForEach(option => option.IsSelected = false);
                chosen.IsSelected = true;
                if (_currentPageIndex == _selectedOptions.Count)
                {
                    _selectedOptions.Add(chosen.ActionText);
                }
                else
                {
                    _selectedOptions[_currentPageIndex] = chosen.ActionText;
                }

                OptionEffectText = chosen.OptionEffect;
                OptionDescriptionText = chosen.OptionDescription;
                CanAdvance = true;
                _latestOptionId = optionIdAsObj;
                Review.ReviewList[_currentPageIndex].GainText = OptionEffectText;
            }

            private void Set<T>(ref T field, T value, string name)
            {
                if (!Equals(field, value))
                {
                    field = value;
                    Changed?.Invoke(name);
                }
            }
        }

        [StandsFor(Education + "EducationOptionVM")]
        private sealed class FakeOption
        {
            [OnlyInTheFake]
            private readonly Action<object> _chosen;

            public FakeOption(string text, string description, string effect, Action<object> chosen)
            {
                ActionText = text;
                OptionDescription = description;
                OptionEffect = effect;
                _chosen = chosen;
            }

            public string ActionText { get; }

            public bool IsSelected { get; set; }

            public string OptionDescription { get; }

            public string OptionEffect { get; }

            public void ExecuteAction() => _chosen(ActionText);
        }

        [StandsFor(Education + "EducationReviewVM")]
        private sealed class FakeReview
        {
            public FakeReview(int pages)
            {
                ReviewList.AddRange(Enumerable.Range(1, pages).Select(page => new FakeReviewItem { Title = $"Page {page}" }));
            }

            public bool IsEnabled { get; set; }

            public string StageCompleteText => "Stage Complete";

            public List<FakeReviewItem> ReviewList { get; } = new List<FakeReviewItem>();
        }

        [StandsFor(Education + "EducationReviewItemVM")]
        private sealed class FakeReviewItem
        {
            public string Title { get; set; } = string.Empty;

            public string? GainText { get; set; }
        }

        [StandsFor(Education + "EducationGainedPropertiesVM")]
        private sealed class FakeGainedProperties
        {
            public List<FakeGainGroup> GainGroups { get; } = new List<FakeGainGroup>();

            public List<FakeGainedSkill> OtherSkills { get; } = new List<FakeGainedSkill>();
        }

        [StandsFor(Education + "EducationGainGroupItemVM")]
        private sealed class FakeGainGroup
        {
            public FakeGainedAttribute Attribute { get; } = new FakeGainedAttribute();

            public List<FakeGainedSkill> Skills { get; } = new List<FakeGainedSkill>();
        }

        [StandsFor(Education + "EducationGainedAttributeItemVM")]
        private sealed class FakeGainedAttribute
        {
            public string NameText { get; set; } = string.Empty;

            public bool HasIncreasedInCurrentStage { get; set; }
        }

        [StandsFor(Education + "EducationGainedSkillItemVM")]
        private sealed class FakeGainedSkill
        {
            public FakeSkill SkillObj { get; } = new FakeSkill();

            public int SkillValueInt { get; set; }

            public bool HasSkillValueIncreasedInCurrentStage { get; set; }

            /// <summary>One mark under the skill's icon for each focus point, the new ones bright.</summary>
            public List<object> FocusPointGainList { get; } = new List<object>();

            public bool HasFocusIncreasedInCurrentStage { get; set; }
        }

        [StandsFor("TaleWorlds.Core.SkillObject")]
        private sealed class FakeSkill
        {
            public string Name { get; set; } = string.Empty;
        }

        private const string FirstPage =
            "Early Childhood. Ira is now old enough to play with the other children. You are struck by how she...";

        private const string SecondPage = "Early Childhood. Ira spends time by herself as well, frequently...";

        private const string TheGainOfTheFirst = "Leadership gains 1 Focus Point and 15 Skill Points. Social is increased by 1.";

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeEducation _education;
        private readonly NarrationCoordinator _coordinator;
        private readonly string _opening;

        /// <summary>How the game closed the screen: true for the way out on the first page, which leaves everything as it was. Null while it is open.</summary>
        private bool? _leftWithoutAChoice;

        public EducationTests()
        {
            _education = new FakeEducation(
                "Early Childhood",
                isCancel =>
                {
                    _leftWithoutAChoice = isCancel;
                    _coordinator!.OnMovieReleased(_education!);
                },
                new Page(
                    "Ira is now old enough to play with the other children. You are struck by how she...",
                    "Choose a Talent",
                    ("takes charge.", "Ira decides what the others play.", "Leadership gains 1 Focus Point and 15 Skill Points.\nSocial is increased by 1."),
                    ("never tires out.", "Ira runs all day.", "Athletics gains 1 Focus Point and 15 Skill Points.\nEndurance is increased by 1."),
                    ("avoids chores.", "Ira hides well.", "Roguery gains 1 Focus Point and 15 Skill Points.\nCunning is increased by 1.")),
                new Page(
                    "Ira spends time by herself as well, frequently...",
                    "Choose a Task",
                    ("caring for your horses.", "The horses know Ira.", "Riding gains 1 Focus Point and 15 Skill Points.\nEndurance is increased by 1."),
                    ("shooting at targets.", "Ira has a good eye.", "Bow gains 1 Focus Point and 15 Skill Points.\nControl is increased by 1.")),
                new Page(
                    "Her tutors speak well of Ira.",
                    "Confirm the Results",
                    ("Presence", "Ira has a strong voice.", "Social is increased by 1.")));
            var real = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(real);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeEducation).FullName!, real.Find(Education + "EducationVM")!);
            _coordinator = new NarrationCoordinator(_reader, registry, Log);
            _education.Changed = name => _coordinator.OnViewModelPropertyChanged(_education, name);
            _opening = Said(() => _coordinator.OnMovieLoaded("EducationScreen", _education));
        }

        /// <summary>What is said from here to the end of the frame, each line as speech gets it.</summary>
        private string Said(Action action)
        {
            _reader.Announced.Clear();
            action();
            _coordinator.Tick();
            return string.Join(" | ", _reader.Announced.Select(line => TextSanitizer.Sanitize(line.Text)));
        }

        private string Down() => Said(_coordinator.MoveNext);

        private string Space() => Said(_coordinator.ActivateCurrentItem);

        /// <summary>Enter as it goes down, which is the mod's to answer while the game would do nothing.</summary>
        private string EnterGoesDown() => Said(() => _coordinator.NoteEnterPressed());

        /// <summary>Escape, down and up again on the page: as the game is about to open its menu with it, the mod acts in its place (OwnKeysPatchTests).</summary>
        private string Escape() => Said(() =>
        {
            _coordinator.NoteEscapeWentDown();
            Assert.True(_coordinator.NoteEscapeReleasedOn(_education), "The key is the game's, which opens its menu.");
        });

        /// <summary>Enter as it comes up in the game: its screen goes on where its button is not grey (GauntletEducationScreen.OnFrameTick).</summary>
        private string TheGameGoesOn()
        {
            Assert.True(_education.CanAdvance);
            return Said(_education.ExecuteNextStage);
        }

        /// <summary>The first option of the page is chosen, and the game goes on.</summary>
        private string ChooseTheFirstAndGoOn()
        {
            Down();
            Space();
            return TheGameGoesOn();
        }

        [Fact]
        public void The_page_opens_with_its_title_its_text_and_what_it_asks_for()
        {
            Assert.Equal(
                FirstPage + " Choose a Talent. Up and down browse, Space selects, Enter continues. "
                + "Escape leaves it for later. F1 reads what the child has.",
                _opening);
        }

        [Fact]
        public void An_option_is_a_row()
        {
            Assert.Equal("takes charge. 1 of 3", Down());
            Assert.Equal("never tires out. 2 of 3", Down());
        }

        /// <summary>The screen shows the text and the effect of the chosen option alone, at its bottom.</summary>
        [Fact]
        public void Space_chooses_an_option_and_reads_what_the_screen_then_shows_of_it()
        {
            Down();

            Assert.Equal("takes charge, selected, 1 of 3. Ira decides what the others play. " + TheGainOfTheFirst, Space());
            Assert.Equal("never tires out. 2 of 3", Down());
            Assert.Equal(
                "never tires out, selected, 2 of 3. Ira runs all day. Athletics gains 1 Focus Point and 15 Skill Points. Endurance is increased by 1.",
                Space());
            Assert.Equal("takes charge. 1 of 3", Said(_coordinator.MovePrevious));
        }

        /// <summary>The game does nothing with a second press on it. The player hears again what they chose.</summary>
        [Fact]
        public void Space_on_the_chosen_option_reads_it_again()
        {
            Down();
            string chosen = Space();

            Assert.Equal(chosen, Space());
        }

        /// <summary>The game's button is grey until an option is chosen, and says nothing of why. Its page does, on top of the screen.</summary>
        [Fact]
        public void Enter_before_a_choice_says_what_the_page_asks_for()
        {
            Assert.Equal("Choose a Talent", EnterGoesDown());

            Down();
            Space();

            Assert.Equal(string.Empty, EnterGoesDown());
        }

        /// <summary>Of the keys only the one that does something else from here on.</summary>
        [Fact]
        public void The_next_page_is_said_once_and_whole_with_the_key_that_is_new_on_it()
        {
            Assert.Equal(SecondPage + " Choose a Task. Escape goes back a page.", ChooseTheFirstAndGoOn());
        }

        /// <summary>In the options of the page before the cursor stood somewhere. That is no place in these.</summary>
        [Fact]
        public void The_options_of_the_next_page_are_read_from_the_first()
        {
            Down();
            ChooseTheFirstAndGoOn();

            Assert.Equal("caring for your horses. 1 of 2", Down());
        }

        /// <summary>The game chooses a single option by itself, shows its texts and hides the list.</summary>
        [Fact]
        public void A_page_with_one_option_says_what_came_of_it_and_that_Enter_goes_on()
        {
            ChooseTheFirstAndGoOn();

            string page = ChooseTheFirstAndGoOn();

            Assert.Equal(
                "Early Childhood. Her tutors speak well of Ira. Ira has a strong voice. Social is increased by 1. Enter continues.", page);
            Assert.Equal(page + " Escape goes back a page. F1 reads what the child has.", Down());
            Assert.Equal(string.Empty, EnterGoesDown());
        }

        [Fact]
        public void The_last_page_has_what_each_page_brought_and_the_games_Done()
        {
            ChooseTheFirstAndGoOn();
            ChooseTheFirstAndGoOn();

            Assert.Equal("Summary. Stage Complete. Up and down browse, Enter presses Done.", TheGameGoesOn());

            Assert.Equal("Page 1: " + TheGainOfTheFirst + " 1 of 3", Down());
            Assert.Equal("No action here.", Space());
            Assert.Equal("Page 2: Riding gains 1 Focus Point and 15 Skill Points. Endurance is increased by 1. 2 of 3", Down());
            Assert.Equal("Page 3: Social is increased by 1. 3 of 3", Down());
            Assert.Equal(string.Empty, EnterGoesDown());
            Assert.Equal(string.Empty, TheGameGoesOn());
            Assert.False(_leftWithoutAChoice);
        }

        /// <summary>The owner's word: Escape does what the screen's own button for the way back does. The game chooses the answer again that the page had.</summary>
        [Fact]
        public void Escape_goes_back_a_page_and_the_answer_it_has_is_said()
        {
            ChooseTheFirstAndGoOn();

            Assert.Equal(FirstPage + " takes charge, selected. Escape leaves it for later.", Escape());
            Assert.Null(_leftWithoutAChoice);
            Assert.Equal("takes charge, selected, 1 of 3. Ira decides what the others play. " + TheGainOfTheFirst, Down());
        }

        /// <summary>From the summary, whose keys are others, the page before says its own again.</summary>
        [Fact]
        public void Escape_on_the_summary_goes_back_to_the_last_page()
        {
            ChooseTheFirstAndGoOn();
            ChooseTheFirstAndGoOn();
            TheGameGoesOn();

            Assert.Equal(
                "Early Childhood. Her tutors speak well of Ira. Ira has a strong voice. Social is increased by 1. Enter continues.",
                Escape());
        }

        /// <summary>On the first page there is no page before. The game leaves the screen, gives the child nothing and keeps the notice.</summary>
        [Fact]
        public void Escape_on_the_first_page_leaves_it_for_later()
        {
            Down();
            Space();

            Assert.Equal("Left for later. Its notice stays on the map.", Escape());
            Assert.True(_leftWithoutAChoice);
        }

        /// <summary>The screen shows a panel that adds up what the child has, and marks with an arrow what the page's choice has raised.</summary>
        [Fact]
        public void F1_reads_what_the_child_has_and_what_the_page_has_raised()
        {
            Group("Vigor: 2", false, Skill("One Handed", 0, 0));
            Group("Endurance: 2", false, Skill("Riding", 15, 1), Skill("Athletics", 0, 0));
            FakeGainedSkill leadership = Skill("Leadership", 15, 1);
            leadership.HasSkillValueIncreasedInCurrentStage = true;
            leadership.HasFocusIncreasedInCurrentStage = true;
            Group("Social: 3", true, Skill("Charm", 20, 2), leadership);
            _education.GainedPropertiesController.OtherSkills.Add(Skill("Mariner", 5, 0));

            Assert.Equal(
                "Vigor: 2, Endurance: 2, Social: 3 increased. Skill points: Riding 15, Charm 20, Leadership 15 increased, Mariner 5. "
                + "Focus points: Riding 1, Charm 2, Leadership 1 increased.",
                Said(_coordinator.ReadSummary));
        }

        /// <summary>The screen has an arrow beside a skill's number and one beside its focus points.</summary>
        [Fact]
        public void The_skill_points_and_the_focus_points_are_marked_each_by_itself()
        {
            FakeGainedSkill charm = Skill("Charm", 20, 2);
            charm.HasSkillValueIncreasedInCurrentStage = true;
            FakeGainedSkill leadership = Skill("Leadership", 15, 1);
            leadership.HasFocusIncreasedInCurrentStage = true;
            Group("Social: 3", false, charm, leadership);

            Assert.Equal(
                "Social: 3. Skill points: Charm 20 increased, Leadership 15. Focus points: Charm 2, Leadership 1 increased.",
                Said(_coordinator.ReadSummary));
        }

        private void Group(string attribute, bool isIncreased, params FakeGainedSkill[] skills)
        {
            var group = new FakeGainGroup();
            group.Attribute.NameText = attribute;
            group.Attribute.HasIncreasedInCurrentStage = isIncreased;
            group.Skills.AddRange(skills);
            _education.GainedPropertiesController.GainGroups.Add(group);
        }

        private static FakeGainedSkill Skill(string name, int value, int focus)
        {
            var skill = new FakeGainedSkill { SkillValueInt = value };
            skill.SkillObj.Name = name;
            skill.FocusPointGainList.AddRange(Enumerable.Range(0, focus).Select(_ => new object()));
            return skill;
        }
    }
}
