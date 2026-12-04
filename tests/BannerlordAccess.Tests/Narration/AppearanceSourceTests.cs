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
    /// has been in the field since round 37. Where a pinned line differs from what the screen
    /// shows, the line names the open question that holds it.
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

            public int Tab { get; set; }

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

            public List<FakeStyle> HairTypes { get; set; } = new List<FakeStyle>();

            public List<FakeStyle> BeardTypes { get; set; } = new List<FakeStyle>();

            public List<FakeStyle> TaintTypes { get; set; } = new List<FakeStyle>();

            public string FlipHairLbl { get; set; } = "Flip Hair";

            public bool FlipHairCb { get; set; }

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

        [StandsFor("TaleWorlds.Core.ViewModelCollection.Selector.SelectorVM`1")]
        private sealed class FakeSelector
        {
            public FakeSelector(int selectedIndex, params string[] items)
            {
                ItemList = items.Select(item => new FakeSelectorItem(item)).ToList();
                SelectedIndex = selectedIndex;
            }

            public List<FakeSelectorItem> ItemList { get; }

            public int SelectedIndex { get; set; }

            public FakeSelectorItem? SelectedItem => SelectedIndex >= 0 && SelectedIndex < ItemList.Count ? ItemList[SelectedIndex] : null;

            // Both ways around the end of the list, as the game's selector goes.
            public void ExecuteSelectNextItem() => SelectedIndex = (SelectedIndex + 1) % ItemList.Count;

            public void ExecuteSelectPreviousItem() => SelectedIndex = SelectedIndex <= 0 ? ItemList.Count - 1 : SelectedIndex - 1;
        }

        [StandsFor("TaleWorlds.Core.ViewModelCollection.Selector.SelectorItemVM")]
        private sealed class FakeSelectorItem
        {
            public FakeSelectorItem(string text)
            {
                StringItem = text;
            }

            public string StringItem { get; }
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
    }
}
