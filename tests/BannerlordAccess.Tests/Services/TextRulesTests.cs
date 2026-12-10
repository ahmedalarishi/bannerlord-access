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

        [Fact]
        public void TheNamesOfATextsValues_AreFoundInEveryForm()
        {
            Assert.Equal(new[] { "POSITION", "TOTAL" }, TextRules.ValueNames("{POSITION} of {TOTAL}{?TOTAL>1}s{?}{\\?}"));
            Assert.Empty(TextRules.ValueNames("disabled"));
        }
    }
}
