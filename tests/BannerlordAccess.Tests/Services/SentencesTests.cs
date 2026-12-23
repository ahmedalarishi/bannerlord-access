using BannerlordAccess.Services;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>Pieces of text joined into one spoken line (Sentences): one mark between two pieces, never two.</summary>
    public class SentencesTests
    {
        [Theory]
        [InlineData("Kingdom. Clan of the Wolf", "Kingdom", "Clan of the Wolf")]
        [InlineData("It is late. Rest.", "It is late.", "Rest.")]
        [InlineData("These can craft it: Ira. Gudra", "These can craft it:", "Ira", "Gudra")]
        [InlineData("Are you sure? Press Enter for Yes.", "Are you sure?", "Press Enter for Yes.")]
        [InlineData("Weapon Crafted! Falchion", "Weapon Crafted!", "Falchion")]
        [InlineData("Alone.", "Alone.")]
        public void OneMarkStandsBetweenTwoPieces(string line, params string[] pieces)
        {
            Assert.Equal(line, Sentences.Join(pieces));
        }

        /// <summary>
        /// Round 132: the game's Japanese and Chinese end a sentence in a full stop of their own and write "!", "?"
        /// and ":" wide. A piece loses that full stop as it loses a period, and a piece that ends in a
        /// wide mark keeps it and gets no period after it.
        /// </summary>
        [Theory]
        [InlineData(HandOverTheMoney + ". " + NotStrongEnough + FullStop, HandOverTheMoney + FullStop, NotStrongEnough + FullStop)]
        [InlineData(WeaponCrafted + ExclamationMark + " Falchion", WeaponCrafted + ExclamationMark, "Falchion")]
        [InlineData(WhoAreYou + QuestionMark + " " + HandOverTheMoney + FullStop, WhoAreYou + QuestionMark, HandOverTheMoney + FullStop)]
        [InlineData(TheseHeroesCanCraftIt + Colon + " Ira. Gudra", TheseHeroesCanCraftIt + Colon, "Ira", "Gudra")]
        public void TheGamesOwnMarks_AreWhatThePlainOnesAre(string line, params string[] pieces)
        {
            Assert.Equal(line, Sentences.Join(pieces));
        }

        /// <summary>Round 150: a piece that ends in the game's ellipsis keeps it, and no period follows it.</summary>
        [Theory]
        [InlineData("You decide to... Up and down browse options", "You decide to...", "Up and down browse options")]
        [InlineData("A family of\u2026 Up and down browse", "A family of\u2026", "Up and down browse")]
        public void AnEllipsis_StaysBetweenTwoPieces(string line, params string[] pieces)
        {
            Assert.Equal(line, Sentences.Join(pieces));
        }

        /// <summary>
        /// Round 159: what the game writes in lines, a list with a dash before each entry too, is one
        /// line with a sentence for each. A line that begins with a small letter is one as well: many
        /// of its clans are written so. A number keeps its sign. Round 164: a bullet goes as a dash does.
        /// </summary>
        [Theory]
        [InlineData("Forest Battle. Infantry gain minor bonus. Archers suffer medium penalty.",
            "Forest Battle\n\n\u2022 Infantry gain minor bonus.\n \u2022 Archers suffer medium penalty.")]
        [InlineData("Hurts your reputation. Starts a blood feud", "- Hurts your reputation\n- Starts a blood feud")]
        [InlineData("Relation Changes: dey Tihr: -20. dey Meroc: -10", "Relation Changes:\ndey Tihr: -20\ndey Meroc: -10")]
        [InlineData("The option is off. Start a new campaign.", "The option is off.\r\n\r\n  Start a new campaign.  ")]
        [InlineData("-3 loyalty", "-3 loyalty")]
        [InlineData("One line.", "One line.")]
        [InlineData("", " \n ")]
        [InlineData("", null)]
        public void TheLinesOfAText_AreASentenceEach(string line, string? text)
        {
            Assert.Equal(line, Sentences.OfLines(text));
        }

        /// <summary>Round 150: a piece of spaces and full stops adds nothing to a line, not even a mark between two pieces, and the line still ends as its last word does.</summary>
        [Theory]
        [InlineData("Village. Up and down browse options.", "Village.", " ", "Up and down browse options.")]
        [InlineData("Village. Up and down browse options.", " ", "Village.", ".", "Up and down browse options.")]
        [InlineData("Village.", "Village.", "\u00A0")]
        [InlineData("", " ", ".")]
        public void APieceThatSaysNothing_AddsNothing(string line, params string[] pieces)
        {
            Assert.Equal(line, Sentences.Join(pieces));
        }

        [Theory]
        [InlineData("Deserters", true)]
        [InlineData("1", true)]
        [InlineData(" ", false)]
        [InlineData(". .", false)]
        [InlineData("...", false)]
        [InlineData("", false)]
        public void OnlyALetterOrADigit_SaysSomething(string text, bool saysSomething)
        {
            Assert.Equal(saysSomething, Sentences.SaysSomething(text));
        }

        /// <summary>Round 150: a text that ends a line gets one period, unless it ends in another mark or an ellipsis.</summary>
        [Theory]
        [InlineData("Inventory", "Inventory.")]
        [InlineData("Inventory. ", "Inventory.")]
        [InlineData("You decide to...", "You decide to...")]
        [InlineData("Who are you?", "Who are you?")]
        [InlineData("", "")]
        public void AFinishedSentence_HasOneMarkAtItsEnd(string text, string finished)
        {
            Assert.Equal(finished, Sentences.Finish(text));
        }

        [Fact]
        public void NoPieces_AreNoLine()
        {
            Assert.Equal(string.Empty, Sentences.Join(new string[0]));
        }
    }
}
