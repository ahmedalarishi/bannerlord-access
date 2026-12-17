using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The appearance screen, on the map and in character creation (round 116, step 4 of the
    /// plan): the category row, every row of each of the seven categories, and what Left, Right
    /// and Space do on them. The fakes stand for the game's own view models of v1.5.7, with the
    /// game's own kinds of text in them, and the contract test holds them to the game. The screen
    /// has been in the field since round 37; the one colon of a slider's line waits for the game,
    /// P14 of docs/FIELD-TESTS.md. Since round 117 the rows follow the screen: the game's words,
    /// what the screen shows and hides, and its order, read from its layout files.
    /// </summary>
    public class AppearanceSourceTests : ScreenBuilderTests
    {
        private const string FaceGen = "TaleWorlds.MountAndBlade.ViewModelCollection.FaceGenerator.";

        [StandsFor(FaceGen + "FaceGenVM")]
        private sealed class FakeFaceGen
        {
            // The palettes the game makes its color selectors from, and keeps private: the mod
            // names a color from its value there. Light brown, tan, brown, dark brown; three
            // blacks and a blonde; blue, red, green.
            private readonly List<uint> _skinColors = new List<uint> { 0xFFA97B50u, 0xFFD2B48Cu, 0xFF6B4423u, 0xFF2E1B10u };
            private readonly List<uint> _hairColors = new List<uint> { 0xFF0A0A0Au, 0xFF101010u, 0xFF151515u, 0xFFE6C878u };
            private readonly List<uint> _tattooColors = new List<uint> { 0xFF2E5FBFu, 0xFFC81E1Eu, 0xFF3A8F3Au };

            // Which categories the game has open, which its own category switch skips by.
            private readonly List<bool> _tabAvailabilities = Enumerable.Repeat(true, 7).ToList();

            public FakeFaceGen()
            {
                SkinColorSelector = ColorsOf(_skinColors);
                HairColorSelector = ColorsOf(_hairColors);
                TattooColorSelector = ColorsOf(_tattooColors);
            }

            private int _tab;

            /// <summary>The category shown. As the game's, it tells of a change, and only of a change.</summary>
            public int Tab
            {
                get => _tab;
                set
                {
                    if (_tab != value)
                    {
                        _tab = value;
                        Reports?.Invoke(nameof(Tab));
                    }
                }
            }

            /// <summary>Who hears the screen tell of a change, by the name of what changed.</summary>
            [OnlyInTheFake]
            public Action<string>? Reports { get; set; }

            // The screen's title, and the hover texts of its category and action buttons, which
            // are icons: the game's own words, v1.5.7.
            public string Title { get; set; } = "Character Customization";

            public FakeHint BodyHint { get; set; } = new FakeHint("Body");

            public FakeHint FaceHint { get; set; } = new FakeHint("Face");

            public FakeHint EyesHint { get; set; } = new FakeHint("Eyes");

            public FakeHint NoseHint { get; set; } = new FakeHint("Nose");

            public FakeHint MouthHint { get; set; } = new FakeHint("Mouth");

            public FakeHint HairHint { get; set; } = new FakeHint("Hair");

            public FakeHint TaintHint { get; set; } = new FakeHint("Markings");

            public FakeHint RandomizeHint { get; set; } = new FakeHint("Randomize");

            public FakeHint RandomizeAllHint { get; set; } = new FakeHint("Randomize All");

            public FakeHint ResetHint { get; set; } = new FakeHint("Reset");

            public FakeHint ResetAllHint { get; set; } = new FakeHint("Reset All");

            public FakeHint UndoHint { get; set; } = new FakeHint("Undo");

            public FakeHint RedoHint { get; set; } = new FakeHint("Redo");

            public FakeHint ClothHint { get; set; } = new FakeHint("Change Clothing");

            public string GenderLbl { get; set; } = "Gender";

            public int SelectedGender { get; set; }

            public bool CanChangeGender { get; set; } = true;

            public bool CanChangeRace { get; set; }

            public string RaceLbl { get; set; } = "Race";

            public FakeSelector RaceSelector { get; } = new FakeSelector(0, "human");

            public string SkinColorLbl { get; set; } = "Skin Color";

            public FakeSelector SkinColorSelector { get; }

            public FakeSelector HairColorSelector { get; }

            public FakeSelector TattooColorSelector { get; }

            public List<FakeProperty> BodyProperties { get; } = new List<FakeProperty>();

            public List<FakeProperty> FaceProperties { get; } = new List<FakeProperty>();

            public List<FakeProperty> EyesProperties { get; } = new List<FakeProperty>();

            public List<FakeProperty> NoseProperties { get; } = new List<FakeProperty>();

            public List<FakeProperty> MouthProperties { get; } = new List<FakeProperty>();

            public List<FakeProperty> HairProperties { get; } = new List<FakeProperty>();

            public List<FakeProperty> TaintProperties { get; } = new List<FakeProperty>();

            public FakeProperty? SoundPreset { get; set; }

            public FakeProperty? EyebrowTypes { get; set; }

            public FakeProperty? TeethTypes { get; set; }

            // The Face category's "Skin Type" picker.
            public FakeProperty? FaceTypes { get; set; }

            public List<FakeStyle> HairTypes { get; set; } = new List<FakeStyle>();

            public List<FakeStyle> BeardTypes { get; set; } = new List<FakeStyle>();

            public List<FakeStyle> TaintTypes { get; set; } = new List<FakeStyle>();

            // As in the game: the screen hides the beards for a female figure, and shows
            // Randomize All and Reset All only while every category is open.
            public bool IsFemale => SelectedGender != 0;

            public bool AreAllTabsEnabled => _tabAvailabilities.All(open => open);

            public bool IsUndoEnabled { get; set; }

            public bool IsRedoEnabled { get; set; }

            [OnlyInTheFake]
            public List<string> Pressed { get; } = new List<string>();

            // Both ways around the end, past the categories the game has closed, as the game goes.
            public void SelectNextTab()
            {
                int next = (Tab + 1) % 7;
                while (!_tabAvailabilities[next] && next != Tab)
                {
                    next = (next + 1) % 7;
                }

                Tab = next;
            }

            public void SelectPreviousTab()
            {
                int previous = Tab <= 0 ? 6 : Tab - 1;
                while (!_tabAvailabilities[previous] && previous != Tab)
                {
                    previous = previous <= 0 ? 6 : previous - 1;
                }

                Tab = previous;
            }

            public void ExecuteHearCurrentVoiceSample() => Pressed.Add("hear the voice");

            public void ExecuteUndo() => Pressed.Add("undo");

            public void ExecuteRedo() => Pressed.Add("redo");

            public void ExecuteRandomize() => Pressed.Add("randomize the category");

            public void ExecuteRandomizeAll() => Pressed.Add("randomize all");

            public void ExecuteReset() => Pressed.Add("reset the category");

            public void ExecuteResetAll() => Pressed.Add("reset all");

            /// <summary>As the game's: the figure is dressed or undressed.</summary>
            public void ExecuteChangeClothing()
            {
                Pressed.Add("change clothing");
                IsDressed = !IsDressed;
            }

            public bool IsDressed { get; set; }

            /// <summary>Opens one category alone, as the game does where only part of the appearance may change.</summary>
            [OnlyInTheFake]
            public void OpenOnly(int tab)
            {
                for (int index = 0; index < _tabAvailabilities.Count; index++)
                {
                    _tabAvailabilities[index] = index == tab;
                }

                Tab = tab;
            }

            // As the game does, one entry for each color of the palette, its text the color's code.
            private static FakeSelector ColorsOf(List<uint> palette) =>
                new FakeSelector(1, palette.Select(color => $"#{color & 0xFFFFFFu:X6}FF").ToArray());
        }

        [StandsFor(FaceGen + "FaceGenPropertyVM")]
        private sealed class FakeProperty
        {
            // A field in the game, not a property: the slider's deform key, -12 for the eye color.
            public int KeyNo;

            public FakeProperty(string name, float value, float min = 0f, float max = 1f, bool isDiscrete = false, int keyNo = 0, int tabId = 0)
            {
                Name = name;
                Value = value;
                Min = min;
                Max = max;
                IsDiscrete = isDiscrete;
                KeyNo = keyNo;
                TabID = tabId;
            }

            public string Name { get; }

            public float Value { get; set; }

            public float Min { get; }

            public float Max { get; }

            public bool IsDiscrete { get; }

            public bool IsEnabled { get; set; } = true;

            public int TabID { get; }
        }

        [StandsFor(FaceGen + "FacegenListItemVM")]
        private sealed class FakeStyle
        {
            private readonly Action<FakeStyle, bool> _setSelected;

            public FakeStyle(Action<FakeStyle, bool> setSelected)
            {
                _setSelected = setSelected;
            }

            public bool IsSelected { get; set; }

            public void ExecuteAction() => _setSelected(this, true);
        }

        // The screen's column of buttons, top to bottom.
        private static readonly string[] Buttons =
        {
            "Randomize", "Randomize All", "Reset", "Reset All", "Undo", "Redo", "Change Clothing",
        };

        /// <summary>A grid of styles, one of them chosen or none (-1); choosing one lets go of the others, as the game does.</summary>
        private static List<FakeStyle> Styles(int count, int chosen)
        {
            var grid = new List<FakeStyle>();
            for (int index = 0; index < count; index++)
            {
                grid.Add(new FakeStyle((style, _) => grid.ForEach(other => other.IsSelected = other == style)) { IsSelected = index == chosen });
            }

            return grid;
        }

        /// <summary>
        /// The screen as the game fills it, in every category, with the game's own names: a slider's
        /// name ends in a colon, a picker's does not. The game's data has no sliders under Hair or
        /// Markings, so their lists stay empty.
        /// </summary>
        private static FakeFaceGen Full()
        {
            var face = new FakeFaceGen
            {
                SoundPreset = new FakeProperty("Voice", 1f, max: 3f, keyNo: -9, tabId: 0),
                FaceTypes = new FakeProperty("Skin Type", 2f, max: 5f, keyNo: -3, tabId: 1),
                TeethTypes = new FakeProperty("Teeth Type", 0f, max: 3f, keyNo: -14, tabId: 4),
                EyebrowTypes = new FakeProperty("Eyebrow Type", 2f, max: 7f, keyNo: -15, tabId: 4),
                HairTypes = Styles(12, 2),
                BeardTypes = Styles(5, 0),
                TaintTypes = Styles(6, 0),
                IsUndoEnabled = true,
            };
            face.BodyProperties.Add(new FakeProperty("Voice Pitch:", 0.5f, keyNo: -19));
            face.BodyProperties.Add(new FakeProperty("Height:", 0.25f, keyNo: -16));
            face.BodyProperties.Add(new FakeProperty("Age:", 28f, min: 3f, max: 128f, keyNo: -11));
            face.BodyProperties.Add(new FakeProperty("Weight:", 0.8f, keyNo: -17));
            face.BodyProperties.Add(new FakeProperty("Build:", 0.1f, keyNo: -18));
            face.FaceProperties.Add(new FakeProperty("Face Width:", 0.4f, tabId: 1));
            face.FaceProperties.Add(new FakeProperty("Cheekbone Height:", 0.65f, tabId: 1));
            face.EyesProperties.Add(new FakeProperty("Eye Size:", 0.7f, tabId: 2));
            face.EyesProperties.Add(new FakeProperty("Eye Color:", 0.4f, keyNo: -12, tabId: 2));
            face.NoseProperties.Add(new FakeProperty("Nose Width:", 0.4f, tabId: 3));
            face.MouthProperties.Add(new FakeProperty("Mouth Width:", 0.55f, tabId: 4));
            return face;
        }

        private ListSource Screen(FakeFaceGen face) => KnownScreens.CreateFaceGenSource(face, Log)!;

        [Fact]
        public void A_slider_reads_its_name_and_value_with_one_colon_though_the_game_ends_the_name_with_one()
        {
            // The game's names of its sliders end in a colon of their own, "Eye Size:", and the
            // eye color reads its percent alone (rounds 37 and 38).
            var face = new FakeFaceGen { Tab = 2 };
            face.EyesProperties.Add(new FakeProperty("Eye Size:", 0.7f));
            face.EyesProperties.Add(new FakeProperty("Eye Color:", 0.4f, keyNo: -12));
            ListSource source = KnownScreens.CreateFaceGenSource(face, Log)!;

            Assert.Equal("Eye Size: 70 percent, high", source.TextAt(1));
            Assert.Equal("Eye Color: 40 percent", source.TextAt(2));
        }

        [Fact]
        public void The_body_category_reads_the_gender_the_skin_color_the_voice_its_sliders_and_the_buttons()
        {
            // As in character creation, where the game lets the gender change.
            ListSource source = Screen(Full());

            Assert.Equal(
                new[]
                {
                    "Body, 1 of 7",
                    "Gender: male",
                    "Skin Color: tan, 2 of 4",
                    "Voice: option 2 of 4",
                    "Voice Pitch: 50 percent, medium",
                    "Height: 25 percent, low",
                    "Age: 20 percent, low",
                    "Weight: 80 percent, high",
                    "Build: 10 percent, low",
                }.Concat(Buttons),
                Rows(source));
        }

        [Fact]
        public void Where_the_game_does_not_let_the_gender_change_the_screen_hides_it_and_so_does_the_list()
        {
            // As on the map's V screen (game version 1.5.7).
            FakeFaceGen face = Full();
            face.CanChangeGender = false;
            ListSource source = Screen(face);

            Assert.Equal(new[] { "Body, 1 of 7", "Skin Color: tan, 2 of 4", "Voice: option 2 of 4" }, Rows(source).Take(3));
            Assert.Equal("Skin Color: light brown, 1 of 4", source.AdjustAt!(1, -1));
            Assert.Equal(0, face.SelectedGender);
        }

        [Fact]
        public void The_race_is_read_after_the_gender_only_where_the_game_lets_it_change()
        {
            FakeFaceGen face = Full();
            face.CanChangeRace = true;
            ListSource source = Screen(face);

            Assert.Equal("Race: human, 1 of 1", source.TextAt(2));
            Assert.Equal("Skin Color: tan, 2 of 4", source.TextAt(3));
            Assert.Equal("Race: human, 1 of 1", source.AdjustAt!(2, 1));
        }

        [Fact]
        public void Every_other_category_reads_its_rows_in_the_screens_order_then_the_buttons()
        {
            FakeFaceGen face = Full();
            ListSource source = Screen(face);
            var categories = new Dictionary<int, string[]>
            {
                [1] = new[] { "Face, 2 of 7", "Skin Type: option 3 of 6", "Face Width: 40 percent, medium", "Cheekbone Height: 65 percent, medium" },

                // The screen shows the eyebrows here, though the game's own number for them points to Mouth.
                [2] = new[] { "Eyes, 3 of 7", "Eyebrow Type: option 3 of 8", "Eye Size: 70 percent, high", "Eye Color: 40 percent" },
                [3] = new[] { "Nose, 4 of 7", "Nose Width: 40 percent, medium" },
                [4] = new[] { "Mouth, 5 of 7", "Teeth Type: option 1 of 4", "Mouth Width: 55 percent, medium" },

                // The screen leaves the styles and the colors unnamed, so the mod names them.
                [5] = new[] { "Hair, 6 of 7", "Hair color: black, shade 2 of 3, 2 of 4", "Hair style: 3 of 12", "Beard style: 1 of 5" },
                [6] = new[] { "Markings, 7 of 7", "Tattoo color: red, 2 of 3", "Tattoo style: 1 of 6" },
            };

            foreach (KeyValuePair<int, string[]> category in categories)
            {
                face.Tab = category.Key;
                Assert.Equal(category.Value.Concat(Buttons), Rows(source));
            }
        }

        [Fact]
        public void Left_and_Right_on_the_category_row_switch_categories_around_the_end_as_the_game_does()
        {
            FakeFaceGen face = Full();
            ListSource source = Screen(face);
            // The row itself says nothing: a category that turned is said in one place,
            // whatever turned it.
            string Turn(int direction)
            {
                Assert.Null(source.AdjustAt!(0, direction));
                return source.TextAt(0);
            }

            Assert.Equal("Face, 2 of 7", Turn(1));
            Assert.Equal(1, face.Tab);
            Assert.Equal("Skin Type: option 3 of 6", source.TextAt(1));
            Assert.Equal("Body, 1 of 7", Turn(-1));
            Assert.Equal("Markings, 7 of 7", Turn(-1));
            Assert.Equal("Body, 1 of 7", Turn(1));

            // Where the game opens one category alone, its switch stays there, and the row reads
            // it again. The screen still shows all seven category buttons, so the count stays seven.
            face.OpenOnly(5);
            Assert.Equal("Hair, 6 of 7", source.AdjustAt!(0, 1));
            Assert.Equal("Hair, 6 of 7", source.AdjustAt!(0, -1));
        }

        /// <summary>
        /// Round 147: the game's own Q and E turn the categories too, and nothing was said then.
        /// Whatever turned the category, it is said once, and the cursor stands on the category
        /// row, as in the smithy. One that the game keeps open alone is read again.
        /// </summary>
        [Fact]
        public void A_category_that_turned_is_said_once_whatever_turned_it_and_Down_reads_it_from_its_top()
        {
            FakeFaceGen face = Full();
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            var play = new ScreenInPlay(registry.Find(FaceGen + "FaceGenVM")!, face, Log);
            face.Reports = play.Report;
            play.Said(play.Keys.MoveNext);
            play.Said(play.Keys.MoveNext);
            play.Said(play.Keys.MoveNext);

            Assert.Equal(new[] { "Face, 2 of 7" }, play.Said(face.SelectNextTab)); // the game's E
            Assert.Equal(new[] { "Skin Type: option 3 of 6, 2 of 11" }, play.Said(play.Keys.MoveNext));

            Assert.Equal(new[] { "Eyes, 3 of 7" }, play.Said(play.Keys.NextTab));
            Assert.Equal(new[] { "Eyebrow Type: option 3 of 8, 2 of 11" }, play.Said(play.Keys.MoveNext));

            play.Said(play.Keys.MovePrevious);
            Assert.Equal(new[] { "Face, 2 of 7" }, play.Said(() => play.Keys.AdjustCurrent(-1)));

            face.OpenOnly(1);
            Assert.Equal(new[] { "Face, 2 of 7" }, play.Said(() => play.Keys.AdjustCurrent(1)));
            Assert.Equal(new[] { "Face, 2 of 7" }, play.Said(play.Keys.NextTab));
            Assert.Empty(play.Said(face.SelectNextTab)); // the screen shows no change either
        }

        [Fact]
        public void The_categories_and_buttons_say_the_games_hover_texts_read_again_on_every_call()
        {
            // The category and action buttons are icons, and their hover texts are the screen's
            // words for them: in another language the game's own words, and the game's English
            // where a text is empty.
            FakeFaceGen face = Full();
            face.Tab = 6;
            ListSource source = Screen(face);

            face.TaintHint = new FakeHint("Marcas");
            face.RandomizeHint = new FakeHint("Aleatorio");
            face.ResetAllHint = new FakeHint("Restablecer todo");
            Assert.Equal("Marcas, 7 of 7", source.TextAt(0));
            Assert.Equal("Aleatorio", source.TextAt(3));
            Assert.Equal("Restablecer todo", source.TextAt(6));

            var empty = new FakeHint(null);
            face.BodyHint = face.FaceHint = face.EyesHint = face.NoseHint = face.MouthHint = face.HairHint = empty;
            face.TaintHint = new FakeHint(" ");
            face.RandomizeHint = face.RandomizeAllHint = face.ResetHint = face.ResetAllHint = face.UndoHint = face.RedoHint = face.ClothHint = empty;
            var categories = new List<string>();
            for (int tab = 0; tab < 7; tab++)
            {
                face.Tab = tab;
                categories.Add(source.TextAt(0));
            }

            Assert.Equal(new[] { "Body, 1 of 7", "Face, 2 of 7", "Eyes, 3 of 7", "Nose, 4 of 7", "Mouth, 5 of 7", "Hair, 6 of 7", "Markings, 7 of 7" }, categories);
            Assert.Equal(Buttons, Rows(source).Skip(3));
        }

        [Fact]
        public void Left_and_Right_move_a_slider_by_a_twentieth_of_its_range_and_stop_at_its_ends()
        {
            FakeFaceGen face = Full();
            ListSource source = Screen(face);
            FakeProperty age = face.BodyProperties[2];

            Assert.Equal("25 percent, low", source.AdjustAt!(6, 1));
            Assert.Equal(34.25f, age.Value);
            Assert.Equal("20 percent, low", source.AdjustAt!(6, -1));

            face.Tab = 3;
            FakeProperty nose = face.NoseProperties[0];
            nose.Value = 0.98f;
            Assert.Equal("100 percent, high", source.AdjustAt!(1, 1));
            Assert.Equal(1f, nose.Value);
            Assert.Equal("100 percent, high", source.AdjustAt!(1, 1));
            nose.Value = 0.02f;
            Assert.Equal("0 percent, low", source.AdjustAt!(1, -1));
            Assert.Equal(0f, nose.Value);
        }

        /// <summary>
        /// Round 149: the sliders, the pickers, the colors and the styles go on while the key is
        /// held. The category turns a press at a time, and so does the gender.
        /// </summary>
        [Fact]
        public void Every_row_of_looks_goes_on_while_held_but_not_the_category_the_gender_or_a_button()
        {
            FakeFaceGen face = Full();
            ListSource source = Screen(face);
            for (int tab = 0; tab < 7; tab++)
            {
                face.Tab = tab;
                string[] looks = Spoken(source).Skip(1).TakeWhile(row => row != Buttons[0]).Where(row => row != "Gender: male").ToArray();
                Assert.NotEmpty(looks);
                Assert.Equal(looks, RowsThatGoOn(source));
            }
        }

        [Fact]
        public void A_slider_the_game_marks_as_stepped_reads_and_moves_as_options()
        {
            // No slider of game version 1.5.7 carries the mark; the mod follows it where one does.
            FakeFaceGen face = Full();
            face.Tab = 3;
            face.NoseProperties.Add(new FakeProperty("Nose Shape:", 2f, max: 4f, isDiscrete: true, tabId: 3));
            ListSource source = Screen(face);

            Assert.Equal("Nose Shape: option 3 of 5", source.TextAt(2));
            Assert.Equal("option 4 of 5", source.AdjustAt!(2, 1));
            Assert.Equal(3f, face.NoseProperties[1].Value);
        }

        [Fact]
        public void The_voice_teeth_and_eyebrow_pickers_step_one_option_at_a_time_and_Space_plays_the_voice()
        {
            // The game makes the three without its stepped mark (round 38).
            FakeFaceGen face = Full();
            ListSource source = Screen(face);

            Assert.Equal("option 3 of 4", source.AdjustAt!(3, 1));
            Assert.Equal(2f, face.SoundPreset!.Value);
            Assert.Equal("option 4 of 4", source.AdjustAt!(3, 1));
            Assert.Equal("option 4 of 4", source.AdjustAt!(3, 1));
            new ListNavigator(source).Activate(3);
            Assert.Equal(new[] { "hear the voice" }, face.Pressed);

            face.Tab = 2;
            Assert.Equal("option 2 of 8", source.AdjustAt!(1, -1));
            Assert.Equal(1f, face.EyebrowTypes!.Value);
            new ListNavigator(source).Activate(1);
            face.Tab = 4;
            Assert.Equal("option 2 of 4", source.AdjustAt!(1, 1));
            Assert.Equal(1f, face.TeethTypes!.Value);
            new ListNavigator(source).Activate(1);
            Assert.Single(face.Pressed);
        }

        [Fact]
        public void A_color_steps_through_its_palette_both_ways_around_the_end_as_the_game_does()
        {
            FakeFaceGen face = Full();
            ListSource source = Screen(face);

            Assert.Equal("Skin Color: brown, 3 of 4", source.AdjustAt!(2, 1));
            Assert.Equal("Skin Color: dark brown, 4 of 4", source.AdjustAt!(2, 1));
            Assert.Equal("Skin Color: light brown, 1 of 4", source.AdjustAt!(2, 1));
            Assert.Equal("Skin Color: dark brown, 4 of 4", source.AdjustAt!(2, -1));
            Assert.Equal(3, face.SkinColorSelector.SelectedIndex);

            face.Tab = 5;
            Assert.Equal("Hair color: black, shade 3 of 3, 3 of 4", source.AdjustAt!(1, 1));
            Assert.Equal("Hair color: blonde, 4 of 4", source.AdjustAt!(1, 1));

            face.Tab = 6;
            Assert.Equal("Tattoo color: blue, 1 of 3", source.AdjustAt!(1, -1));
        }

        [Fact]
        public void Left_and_Right_on_a_style_choose_the_next_or_the_previous_and_stop_at_the_ends()
        {
            FakeFaceGen face = Full();
            face.Tab = 5;
            ListSource source = Screen(face);

            Assert.Equal("Hair style: 4 of 12", source.AdjustAt!(2, 1));
            Assert.True(face.HairTypes[3].IsSelected);
            Assert.False(face.HairTypes[2].IsSelected);
            Assert.Equal("Beard style: 1 of 5", source.AdjustAt!(3, -1));

            face.HairTypes[11].ExecuteAction();
            Assert.Equal("Hair style: 12 of 12", source.AdjustAt!(2, 1));

            // A grid with no style chosen starts at the first.
            face.BeardTypes = Styles(5, -1);
            Assert.Equal("Beard style: none of 5", source.TextAt(3));
            Assert.Equal("Beard style: 1 of 5", source.AdjustAt!(3, 1));
        }

        [Fact]
        public void A_figure_without_beards_has_no_beard_row_and_an_empty_grid_reads_none()
        {
            FakeFaceGen face = Full();
            face.Tab = 5;
            face.BeardTypes = new List<FakeStyle>();
            ListSource source = Screen(face);

            Assert.Equal(
                new[] { "Hair, 6 of 7", "Hair color: black, shade 2 of 3, 2 of 4", "Hair style: 3 of 12" }.Concat(Buttons),
                Rows(source));

            face.Tab = 6;
            face.TaintTypes = new List<FakeStyle>();
            Assert.Equal("Tattoo style: none", source.TextAt(2));
            Assert.Null(source.AdjustAt!(2, 1));
        }

        [Fact]
        public void The_screen_hides_the_beards_of_a_female_figure_and_so_does_the_list()
        {
            FakeFaceGen face = Full();
            face.Tab = 5;
            face.SelectedGender = 1;
            ListSource source = Screen(face);

            Assert.Equal(new[] { "Hair, 6 of 7", "Hair color: black, shade 2 of 3, 2 of 4", "Hair style: 3 of 12", "Randomize" }, Rows(source).Take(4));
        }

        [Fact]
        public void The_gender_changes_with_Left_and_Right()
        {
            FakeFaceGen face = Full();
            ListSource source = Screen(face);

            Assert.Equal("female", source.AdjustAt!(1, 1));
            Assert.Equal(1, face.SelectedGender);
            Assert.Equal("Gender: female", source.TextAt(1));
            Assert.Equal("male", source.AdjustAt!(1, -1));
            Assert.Equal(0, face.SelectedGender);
        }

        [Fact]
        public void No_list_of_sliders_is_read_where_the_screen_shows_none()
        {
            // The game's lists for Hair and Markings stay empty with its own data (v1.5.7), and the
            // screen shows neither list. No screen shows the game's Flip Hair either.
            FakeFaceGen face = Full();
            face.HairProperties.Add(new FakeProperty("Hair Length:", 0.5f, tabId: 5));
            face.TaintProperties.Add(new FakeProperty("Marking Size:", 0.5f, tabId: 6));
            ListSource source = Screen(face);

            face.Tab = 5;
            Assert.Equal("Hair color: black, shade 2 of 3, 2 of 4", source.TextAt(1));
            Assert.DoesNotContain(Rows(source), row => row.Contains("Hair Length") || row.Contains("Flip"));
            face.Tab = 6;
            Assert.Equal("Tattoo color: red, 2 of 3", source.TextAt(1));
            Assert.DoesNotContain(Rows(source), row => row.Contains("Marking Size"));
        }

        [Fact]
        public void Randomize_All_and_Reset_All_are_there_only_where_every_category_is_open()
        {
            // As at a barber, which opens Hair alone.
            FakeFaceGen face = Full();
            face.OpenOnly(5);
            ListSource source = Screen(face);

            Assert.Equal(new[] { "Randomize", "Reset", "Undo", "Redo", "Change Clothing" }, Rows(source).Skip(4));
            new ListNavigator(source).Activate(4);
            new ListNavigator(source).Activate(5);
            Assert.Equal(new[] { "randomize the category", "reset the category" }, face.Pressed);
        }

        [Fact]
        public void Space_presses_a_button_and_Undo_and_Redo_are_unavailable_until_the_game_allows_them()
        {
            FakeFaceGen face = Full();
            face.Tab = 3;
            ListSource source = Screen(face);

            Assert.False(source.IsDisabledAt(6));
            Assert.True(source.IsDisabledAt(7));
            Assert.All(new[] { 0, 1, 2, 3, 4, 5, 8 }, index => Assert.False(source.IsDisabledAt(index)));
            var navigator = new ListNavigator(source);
            Assert.All(Enumerable.Range(2, 5), index => Assert.True(navigator.Activate(index).Activated));
            Assert.False(navigator.Activate(7).Activated);

            face.IsUndoEnabled = false;
            face.IsRedoEnabled = true;
            Assert.True(source.IsDisabledAt(6));
            Assert.False(source.IsDisabledAt(7));
            Assert.False(navigator.Activate(6).Activated);
            Assert.All(new[] { 7, 8 }, index => Assert.True(navigator.Activate(index).Activated));

            Assert.Equal(
                new[] { "randomize the category", "randomize all", "reset the category", "reset all", "undo", "redo", "change clothing" },
                face.Pressed);
        }

        /// <summary>
        /// Change Clothing is a toggle: its look shows whether the figure is dressed (the button's
        /// IsSelected bound to IsDressed, FaceGen prefab, read from the game's layout, v1.5.7). The
        /// row says "selected" while the figure is dressed, as the owner ruled on Q47 in round 118,
        /// and Space changes it, as the button does.
        /// </summary>
        [Fact]
        public void Change_Clothing_says_selected_while_the_figure_is_dressed()
        {
            FakeFaceGen face = Full();
            face.Tab = 3;
            ListSource source = Screen(face);
            string[] undressed = Rows(source);
            Assert.Equal("Change Clothing", undressed[8]);

            // Only the toggle says so: every other row reads as it did.
            var navigator = new ListNavigator(source);
            navigator.Activate(8);
            Assert.Equal(undressed.Take(8).Append("Change Clothing, selected"), Rows(source));

            navigator.Activate(8);
            Assert.Equal(undressed, Rows(source));
        }

        /// <summary>Round 149, from a session's log: Space gave a click, and the next key was the one that reads the row again.</summary>
        [Fact]
        public void Change_Clothing_says_its_new_state_as_Space_changes_it()
        {
            FakeFaceGen face = Full();
            face.Tab = 3;
            var navigator = new ListNavigator(Screen(face));

            ActivationResult on = navigator.Activate(8);
            Assert.True(on.Speak);
            Assert.Equal("Change Clothing, selected", on.Announcement);

            ActivationResult off = navigator.Activate(8);
            Assert.True(off.Speak);
            Assert.Equal("Change Clothing", off.Announcement);
        }

        /// <summary>
        /// Round 149, from a session's log: Space on a slider gave the click of a button, and
        /// nothing happened. Every row that Left and Right change says so now, in each category.
        /// The voice is the one that Space does something on: it plays the sample.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        public void Space_on_a_row_that_Left_and_Right_change_says_so(int tab)
        {
            FakeFaceGen face = Full();
            face.Tab = tab;
            ListSource source = Screen(face);
            var navigator = new ListNavigator(source);
            string[] rows = Rows(source);
            int buttons = Array.IndexOf(rows, "Randomize");
            Assert.True(buttons > 1);

            ActivationResult category = navigator.Activate(0);
            Assert.Equal((false, "Left and Right switch the category."), (category.Activated, category.Announcement));
            foreach (int row in Enumerable.Range(1, buttons - 1).Where(row => !rows[row].StartsWith("Voice:", StringComparison.Ordinal)))
            {
                ActivationResult result = navigator.Activate(row);
                Assert.Equal((rows[row], false, "Left and Right change it."), (rows[row], result.Activated, result.Announcement));
            }

            Assert.Empty(face.Pressed);
        }

        [Fact]
        public void A_slider_the_game_has_switched_off_is_unavailable()
        {
            FakeFaceGen face = Full();
            face.Tab = 3;
            ListSource source = Screen(face);

            face.NoseProperties[0].IsEnabled = false;
            Assert.True(source.IsDisabledAt(1));
        }

        [Fact]
        public void The_rows_are_read_again_on_every_call()
        {
            FakeFaceGen face = Full();
            ListSource source = Screen(face);

            face.SelectedGender = 1;
            face.SkinColorSelector.SelectedIndex = 3;
            face.BodyProperties[0].Value = 0.9f;
            face.SoundPreset!.Value = 0f;
            Assert.Equal("Gender: female", source.TextAt(1));
            Assert.Equal("Skin Color: dark brown, 4 of 4", source.TextAt(2));
            Assert.Equal("Voice: option 1 of 4", source.TextAt(3));
            Assert.Equal("Voice Pitch: 90 percent, high", source.TextAt(4));

            face.Tab = 3;
            Assert.Equal(9, source.Count());
            Assert.Equal("Nose, 4 of 7", source.TextAt(0));
        }

        [Fact]
        public void A_row_past_the_end_reads_as_unnamed_and_does_nothing()
        {
            FakeFaceGen face = Full();
            ListSource source = Screen(face);

            Assert.Equal("Unnamed item", source.TextAt(16));
            Assert.Equal("Unnamed item", source.TextAt(-1));
            Assert.Null(source.AdjustAt!(16, 1));
            Assert.False(source.IsDisabledAt(16));
            new ListNavigator(source).Activate(16);
            Assert.Empty(face.Pressed);
            Assert.Null(source.ItemAt!(1));
            Assert.False(source.IsHiddenAt(1));

            // Before the game has chosen a category, the row reads the mod's own word.
            face.Tab = -1;
            Assert.Equal("Category", source.TextAt(0));
        }

        [Fact]
        public void The_screen_names_itself_and_its_keys_and_Tab_reads_the_category()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            ScreenDescriptor descriptor = registry.Find(FaceGen + "FaceGenVM")!;
            FakeFaceGen face = Full();
            face.Tab = 5;

            // The screen opens with its title, the game's words, as a game menu does; the mod's
            // own name is for the log.
            Assert.Equal("Appearance", descriptor.ScreenName);
            Assert.Equal(ScreenNameSpeech.Never, descriptor.ScreenNameSpeech);
            Assert.Equal(new[] { "Title" }, descriptor.AnnounceProperties);
            Assert.Equal("Character Customization", ReflectionAccess.ReadProperty<string>(face, descriptor.AnnounceProperties[0], Log));
            Assert.Equal(
                "The first row is the category; Left and Right on it, or Tab, switch categories. "
                    + "Up and down browse, Left and Right adjust values, styles, and colors, "
                    + "Space presses buttons and plays the voice. Enter confirms, Escape cancels.",
                descriptor.AttachHint);
            Assert.True(descriptor.SuppressEnterActivation);
            Assert.Equal("SelectNextTab", descriptor.TabNextMethod);
            Assert.Equal("SelectPreviousTab", descriptor.TabPreviousMethod);
            Assert.Equal("Hair, 6 of 7", descriptor.TabAnnounce!(face, Log));
            Assert.Equal(Rows(Screen(face)), Rows(descriptor.CustomListSource!(face, Log)!));
        }
    }
}
