using BannerlordAccess.Services;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The marks that end a sentence, in each script the game writes (round 132). The game's
    /// Japanese and Chinese end a sentence in a full stop of their own and write "!", "?" and ":" wide; each is
    /// what its plain mark is, and the plain marks are what they were.
    /// </summary>
    public class SentenceMarksTests
    {
        [Theory]
        [InlineData("No save yet.", "No save yet")]
        [InlineData("No save yet. ", "No save yet")]
        [InlineData("Wait. . .", "Wait")]
        [InlineData("Campaign", "Campaign")]
        [InlineData("", "")]
        [InlineData(NoSavedGames + FullStop, NoSavedGames)]
        [InlineData(NoSavedGames + FullStop + " ", NoSavedGames)]
        [InlineData(NoSavedGames + FullStop + FullStop, NoSavedGames)]
        public void TheFullStopsAtTheEnd_AndTheSpacesAmongThem_Go(string text, string trimmed)
        {
            Assert.Equal(trimmed, SentenceMarks.TrimFullStops(text, ' '));
        }

        /// <summary>A full stop inside the text ends a sentence there, and stays.</summary>
        [Fact]
        public void AFullStopInsideTheText_Stays()
        {
            Assert.Equal(NotStrongEnough, SentenceMarks.TrimFullStops(NotStrongEnough + FullStop, ' '));
            Assert.Contains(FullStop, NotStrongEnough);
        }

        /// <summary>Only the marks a place gives go with the full stops: without a space, a space before them stays.</summary>
        [Theory]
        [InlineData("Seega .", "Seega ")]
        [InlineData(NoSavedGames + " " + FullStop, NoSavedGames + " ")]
        public void WithNothingElseGiven_OnlyTheFullStopsGo(string text, string trimmed)
        {
            Assert.Equal(trimmed, SentenceMarks.TrimFullStops(text));
        }

        [Theory]
        [InlineData("Quiver is empty.,", "Quiver is empty")]
        [InlineData(NoSavedGames + FullStop + ", ", NoSavedGames)]
        public void TheOtherMarksGiven_GoWithTheFullStops(string text, string trimmed)
        {
            Assert.Equal(trimmed, SentenceMarks.TrimFullStops(text, ',', ' '));
        }

        /// <summary>An exclamation mark, a question mark or a colon is no full stop: the text keeps it.</summary>
        [Theory]
        [InlineData("Attack!")]
        [InlineData("Do you yield?")]
        [InlineData("These can craft it:")]
        [InlineData(WeaponCrafted + ExclamationMark)]
        [InlineData(WhoAreYou + QuestionMark)]
        [InlineData(TheseHeroesCanCraftIt + Colon)]
        public void TheOtherMarks_Stay(string text)
        {
            Assert.Equal(text, SentenceMarks.TrimFullStops(text, ' '));
        }

        /// <summary>
        /// Each mark in both widths. The game writes no text that ends in a wide full stop
        /// (U+FF0E, counted in its files, v1.5.7), so that is no full stop here.
        /// </summary>
        [Theory]
        [InlineData('.', true, false, false, false)]
        [InlineData('\u3002', true, false, false, false)]
        [InlineData('!', false, true, false, false)]
        [InlineData('\uFF01', false, true, false, false)]
        [InlineData('?', false, false, true, false)]
        [InlineData('\uFF1F', false, false, true, false)]
        [InlineData(':', false, false, false, true)]
        [InlineData('\uFF1A', false, false, false, true)]
        [InlineData('\uFF0E', false, false, false, false)]
        [InlineData(';', false, false, false, false)]
        [InlineData(',', false, false, false, false)]
        [InlineData('a', false, false, false, false)]
        public void EachMark_IsWhatItsPlainMarkIs(char mark, bool fullStop, bool exclamationMark, bool questionMark, bool colon)
        {
            Assert.Equal(fullStop, SentenceMarks.IsFullStop(mark));
            Assert.Equal(exclamationMark, SentenceMarks.IsExclamationMark(mark));
            Assert.Equal(questionMark, SentenceMarks.IsQuestionMark(mark));
            Assert.Equal(colon, SentenceMarks.IsColon(mark));
        }

        [Theory]
        [InlineData('.', true)]
        [InlineData('!', true)]
        [InlineData('?', true)]
        [InlineData('\u3002', true)]
        [InlineData('\uFF01', true)]
        [InlineData('\uFF1F', true)]
        [InlineData(':', false)]
        [InlineData('\uFF1A', false)]
        [InlineData(',', false)]
        [InlineData('a', false)]
        public void AFullStop_AnExclamationMark_OrAQuestionMark_EndsASentence(char mark, bool ends)
        {
            Assert.Equal(ends, SentenceMarks.EndsASentence(mark));
        }

        /// <summary>
        /// Round 150, from the owner's log: the game's "You decide to..." and "You were born into a
        /// family of..." were heard as "You decide to." An ellipsis is no full stop; it stays.
        /// </summary>
        [Theory]
        [InlineData("You decide to...", "You decide to...")]
        [InlineData("You decide to... ", "You decide to...")]
        [InlineData("Born into a family of\u2026", "Born into a family of\u2026")]
        [InlineData("Done..", "Done")]
        public void AnEllipsis_Stays(string text, string trimmed)
        {
            Assert.Equal(trimmed, SentenceMarks.TrimFullStops(text, ' '));
        }

        [Theory]
        [InlineData("You decide to...", true)]
        [InlineData("Born into a family of\u2026", true)]
        [InlineData("Done.", false)]
        [InlineData("Done..", false)]
        [InlineData("", false)]
        public void AnEllipsis_IsThreePeriods_OrItsOwnSign(string text, bool ends)
        {
            Assert.Equal(ends, SentenceMarks.EndsInEllipsis(text));
        }
    }
}
