using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Fakes.GameOptions;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The mod's signs in Japanese (round 132). NVDA's Japanese says the mod's period and
    /// colon aloud at its default level of punctuation: "ピリオド" after a group's name,
    /// "コロン" before the reason a row cannot be used. Both signs come from the language
    /// file with their words, and the Japanese file gives "、", which NVDA keeps for the
    /// voice before a word and does not say (NVDA 2026.3). English keeps its period and
    /// its colon.
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class SignsInJapaneseTests
    {
        private static readonly LogService Log = new LogService(new FakeLogSink());

        /// <summary>A tab of the game's options in Japanese, with one group.</summary>
        private static FakeGroupedCategory JapaneseTab()
        {
            var tab = new FakeGroupedCategory("オーディオ");
            var volumes = new FakeOptionGroup("音量");
            volumes.Options.Add(new NumericOptionDataVM { Name = "マスター音量", OptionValue = 80, Min = 0, Max = 100, IsDiscrete = true });
            tab.Groups.Add(volumes);
            return tab;
        }

        [Fact]
        public void AGroupsFirstRow_FollowsTheGroupAfterTheJapaneseSign()
        {
            OptionListSource source = OptionCategorySourceFactory.TryCreate(JapaneseTab(), Log)!;

            using (SpokenLanguage spoken = SpokenLanguage.Japanese())
            {
                Assert.Equal("音量 グループ、マスター音量, スライダー, 80", source.List.TextAt(0));

                spoken.Language.ActiveLanguage = "English";

                Assert.Equal("音量 group. マスター音量, slider, 80", source.List.TextAt(0));
            }
        }

        [Fact]
        public void TheReasonARowCannotBeUsed_FollowsTheJapaneseSign()
        {
            string[] rows = { "キャンペーン", "ロード" };
            var navigator = new ListNavigator(new ListSource(
                count: () => rows.Length,
                textAt: index => rows[index],
                isDisabledAt: index => index == 1,
                isHiddenAt: _ => false,
                activateAt: _ => { },
                disabledReasonAt: index => index == 1 ? "セーブデータがありません" : null,
                marksAt: _ => RowMarks.None));

            using (SpokenLanguage spoken = SpokenLanguage.Japanese())
            {
                navigator.MoveNext();

                Assert.Equal("ロード, 無効、セーブデータがありません, 2の2", navigator.MoveNext());

                spoken.Language.ActiveLanguage = "English";

                Assert.Equal("disabled: セーブデータがありません", RowWords.Disabled("セーブデータがありません"));
            }
        }
    }
}
