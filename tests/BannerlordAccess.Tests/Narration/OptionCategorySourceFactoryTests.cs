using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Fakes.GameOptions;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    public class OptionCategorySourceFactoryTests
    {
        private readonly LogService _log = new LogService(new FakeLogSink());

        private static FakeGroupedCategory AudioLikeCategory()
        {
            var category = new FakeGroupedCategory("Audio");
            category.BaseOptions.Add(new BooleanOptionDataVM { Name = "Mute on Focus Lost", OptionValueAsBoolean = true });
            var volumes = new FakeOptionGroup("Volumes");
            volumes.Options.Add(new NumericOptionDataVM { Name = "Master Volume", OptionValue = 80, Min = 0, Max = 100, IsDiscrete = true });
            volumes.Options.Add(new NumericOptionDataVM { Name = "Music Volume", OptionValue = 50, Min = 0, Max = 100, IsDiscrete = true });
            category.Groups.Add(volumes);
            return category;
        }

        [Fact]
        public void TryCreate_GroupedShape_FlattensBaseOptionsThenGroups()
        {
            var source = OptionCategorySourceFactory.TryCreate(AudioLikeCategory(), _log);
            Assert.NotNull(source);
            Assert.Equal(3, source!.List.Count());
        }

        [Fact]
        public void TextAt_ComposesNameTypeAndValue()
        {
            var source = OptionCategorySourceFactory.TryCreate(AudioLikeCategory(), _log)!;
            Assert.Equal("Mute on Focus Lost, toggle, on", source.List.TextAt(0));
        }

        [Fact]
        public void TextAt_FirstItemOfGroup_AnnouncesGroupFirst()
        {
            var source = OptionCategorySourceFactory.TryCreate(AudioLikeCategory(), _log)!;
            Assert.Equal("Volumes group. Master Volume, slider, 80", source.List.TextAt(1));
            Assert.Equal("Music Volume, slider, 50", source.List.TextAt(2));
        }

        [Fact]
        public void DisabledOption_MapsToDisabledFlag()
        {
            var category = AudioLikeCategory();
            ((BooleanOptionDataVM)category.BaseOptions[0]).IsEnabled = false;
            var source = OptionCategorySourceFactory.TryCreate(category, _log)!;
            Assert.True(source.List.IsDisabledAt(0));
            Assert.False(source.List.IsDisabledAt(1));
        }

        [Fact]
        public void AdjustAt_ChangesValueAndReturnsNewValueText()
        {
            var source = OptionCategorySourceFactory.TryCreate(AudioLikeCategory(), _log)!;
            Assert.Equal("81", source.AdjustAt(1, +1));
        }

        /// <summary>Held, Left and Right go on along a slider (round 149). A switch would flicker, and a selector goes round.</summary>
        [Fact]
        public void ASlider_IsAScale_AndStaysTheStartOfItsGroup()
        {
            FakeGroupedCategory category = AudioLikeCategory();
            category.Groups[0].Options.Add(new StringOptionDataVM { Name = "Sound Device" });
            ListSource list = OptionCategorySourceFactory.TryCreate(category, _log)!.List;

            Assert.Equal(
                new[] { RowMarks.None, RowMarks.SectionStart | RowMarks.Scale, RowMarks.Scale, RowMarks.None },
                new[] { 0, 1, 2, 3 }.Select(list.MarksAt!));
        }

        [Fact]
        public void List_IsLive_NewOptionsAppearWithoutRebuild()
        {
            var category = AudioLikeCategory();
            var source = OptionCategorySourceFactory.TryCreate(category, _log)!;
            Assert.Equal(3, source.List.Count());
            category.Groups[0].Options.Add(new BooleanOptionDataVM { Name = "Late" });
            Assert.Equal(4, source.List.Count());
        }

        [Fact]
        public void TryCreate_NonGroupedShape_ReturnsNull()
        {
            Assert.Null(OptionCategorySourceFactory.TryCreate(new FakeOpaqueCategory(), _log));
        }

        /// <summary>Space has nothing to press on a slider or a selector, and says what changes it (round 162). Before, it read the row again.</summary>
        [Fact]
        public void OnASliderAndASelector_SpaceSaysWhatChangesThem_AndAButtonIsPressed()
        {
            FakeGroupedCategory category = AudioLikeCategory();
            var button = new ActionOptionDataVM { Name = "Brightness" };
            category.Groups[0].Options.Add(new StringOptionDataVM { Name = "Sound Device" });
            category.Groups[0].Options.Add(button);
            var navigator = new ListNavigator(OptionCategorySourceFactory.TryCreate(category, _log)!.List);

            foreach (int row in new[] { 1, 3 })
            {
                ActivationResult pressed = navigator.Activate(row);
                Assert.False(pressed.Activated);
                Assert.Equal("Left and Right change it.", pressed.Announcement);
            }

            Assert.True(navigator.Activate(4).Activated);
            Assert.Equal(1, button.Executions);
        }

        [Fact]
        public void ActivateAt_TogglesBooleans()
        {
            var category = AudioLikeCategory();
            var source = OptionCategorySourceFactory.TryCreate(category, _log)!;
            new ListNavigator(source.List).Activate(0);
            Assert.False(((BooleanOptionDataVM)category.BaseOptions[0]).OptionValueAsBoolean);
        }
    }
}
