using System.Linq;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The rules of TextRules find what they are written for (round 129): each is shown a
    /// text that breaks it, so that a clean result over the mod's texts can be believed.
    /// </summary>
    public class TextRulesTests
    {
        [Theory]
        [InlineData("BannerlordAccess.Row.Position", true)]
        [InlineData("BannerlordAccess.List_Empty", true)]
        [InlineData("Row.Position", false)]
        [InlineData("BannerlordAccess.", false)]
        [InlineData("BannerlordAccess.Row Position", false)]
        [InlineData("BannerlordAccess.Row-Position", false)]
        public void AnId_IsJudged(string id, bool good)
        {
            Assert.Equal(good, !TextRules.ProblemsOfId(id).Any());
        }

        [Theory]
        [InlineData("{POSITION} of {TOTAL}", true)]
        [InlineData("disabled", true)]
        [InlineData("disabled: {REASON}", true)]
        [InlineData("{COUNT} {?COUNT>1}days{?}day{\\?}", false)]
        [InlineData("{.a} sword", false)]
        [InlineData("{=abc}Done", false)]
        [InlineData("{%a comment}Done", false)]
        [InlineData("{position} of 3", false)]
        [InlineData("{POSITION of 3", false)]
        [InlineData("POSITION} of 3", false)]
        [InlineData("{{POSITION}}", false)]
        public void AnEnglishText_IsJudged(string english, bool good)
        {
            Assert.Equal(good, !TextRules.ProblemsOfEnglish(english).Any());
        }

        [Theory]
        [InlineData("{POSITION} von {TOTAL}", true)]
        [InlineData("{TOTAL} insgesamt, Nummer {POSITION}", true)]
        [InlineData("{POSITION} von {TOTAL}{?TOTAL>1} Zeilen{?} Zeile{\\?}", true)]
        [InlineData("{POSITION}", true)]
        [InlineData("{POSITION} von {ALL}", false)]
        [InlineData("{POSITION} von {?ALL>1}vielen{?}einem{\\?}", false)]
        [InlineData("{POSITION} von {TOTAL", false)]
        [InlineData("{POSITION} von TOTAL}", false)]
        public void ATranslationOfPositionOfTotal_IsJudged(string translation, bool good)
        {
            Assert.Equal(good, !TextRules.ProblemsOfTranslation(translation, "{POSITION} of {TOTAL}").Any());
        }

        /// <summary>
        /// A Japanese translation holds no sign that NVDA's Japanese says aloud at its default
        /// level of punctuation (round 132): the period and the colon are spoken anywhere, and
        /// "、" where it ends a phrase. A part in braces is the engine's, whatever it holds.
        /// </summary>
        [Theory]
        [InlineData("無効、{REASON}", true)]
        [InlineData("{GROUP} グループ、{ROW}", true)]
        [InlineData("{POSITION}の{TOTAL}", true)]
        [InlineData("読み上げ未対応", true)]
        [InlineData("「{NAME}」(なし)", true)]
        [InlineData("{COUNT}{?COUNT>1}件{?}件{\\?}", true)]
        [InlineData("無効：{REASON}", false)]
        [InlineData("無効: {REASON}", false)]
        [InlineData("{GROUP} グループ. {ROW}", false)]
        [InlineData("読み上げ未対応。", false)]
        [InlineData("{POSITION}／{TOTAL}", false)]
        [InlineData("無効、 {REASON}", false)]
        [InlineData("無効、", false)]
        [InlineData("無効、”{REASON}”", false)]
        [InlineData("(無効、)", false)]
        public void AJapaneseTranslation_IsJudgedForTheSignsNvdaSaysAloud(string translation, bool good)
        {
            Assert.Equal(good, !TextRules.SignsSpokenInJapanese(translation).Any());
        }

        [Fact]
        public void TheNamesOfATextsValues_AreFoundInEveryForm()
        {
            Assert.Equal(new[] { "POSITION", "TOTAL" }, TextRules.ValueNames("{POSITION} of {TOTAL}{?TOTAL>1}s{?}{\\?}"));
            Assert.Empty(TextRules.ValueNames("disabled"));
        }
    }
}
