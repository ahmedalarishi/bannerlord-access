using BannerlordAccess.Services;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// v1.5.7 turned a map incident option's outcome hint into a tree (MapIncidentHintVM:
    /// bulleted text, a chance shown beside select branches, child hints indented under
    /// their parent). The words read it in the order the sighted panel draws it: top-level
    /// outcomes as sentences, anything nested under a parent as a comma list, so a chance
    /// branch's outcomes never blend into the next outcome.
    /// </summary>
    public class IncidentHintWordsTests
    {
        private static IncidentHintLine Line(string? text, string? chance = null, params IncidentHintLine[] children) =>
            new IncidentHintLine(text, chance, children);

        [Fact]
        public void NothingToSay_IsEmpty()
        {
            Assert.Equal(string.Empty, IncidentHintWords.Describe(null));
            Assert.Equal(string.Empty, IncidentHintWords.Describe(Line(null)));
        }

        [Fact]
        public void TopLevelOutcomesAreSentences_WithTheGameBulletsDropped()
        {
            IncidentHintLine root = Line(null, null,
                Line("• Lose 100 denars."),
                Line("• Gain 1 Mercy"));

            Assert.Equal("Lose 100 denars. Gain 1 Mercy", IncidentHintWords.Describe(root));
        }

        /// <summary>
        /// Round 132: the game's Chinese ends an outcome in its own full stop, which goes as a
        /// period does before the next outcome.
        /// </summary>
        [Fact]
        public void AnOutcomeInChinese_LosesTheGamesOwnFullStop()
        {
            IncidentHintLine root = Line(null, null,
                Line("• " + WorkshopGainsRevenue + FullStop),
                Line("• " + LoseHitPoints));

            Assert.Equal(WorkshopGainsRevenue + ". " + LoseHitPoints, IncidentHintWords.Describe(root));
        }

        [Fact]
        public void AGroupIntroLeadsItsOutcomes()
        {
            IncidentHintLine root = Line(null, null,
                Line("• 30% chance of:", null,
                    Line("• Lose 2 health"),
                    Line("• Lose 1 Honor")));

            Assert.Equal("30% chance of: Lose 2 health, Lose 1 Honor", IncidentHintWords.Describe(root));
        }

        [Fact]
        public void SelectBranchesSpeakTheirChanceBeforeTheirOutcomes()
        {
            IncidentHintLine root = Line(null, null,
                Line("• Pay 50 denars"),
                Line("• One of the following happens:", null,
                    Line(null, "60%", Line("• Gain 1 Mercy")),
                    Line(null, "40%", Line(null, null, Line("• Lose 5 health"), Line("• Lose 10 morale")))),
                Line("• Party morale changes"));

            Assert.Equal(
                "Pay 50 denars. One of the following happens: 60%: Gain 1 Mercy, 40%: Lose 5 health, Lose 10 morale. "
                + "Party morale changes",
                IncidentHintWords.Describe(root));
        }

        /// <summary>
        /// Round 132: a line that ends in the game's wide colon leads its branches as one that ends
        /// in a colon does, with no second colon after it. The game's Chinese writes the colon wide.
        /// </summary>
        [Fact]
        public void ASelectLineInChinese_KeepsItsOwnColonAndGetsNoOther()
        {
            IncidentHintLine root = Line(null, null,
                Line("• " + OneOfTheFollowingHappens + Colon, null,
                    Line(null, "70%", Line("• " + NothingHappens)),
                    Line(null, "30%", Line("• " + LoseHitPoints))));

            Assert.Equal(
                OneOfTheFollowingHappens + Colon + " 70%: " + NothingHappens + ", 30%: " + LoseHitPoints,
                IncidentHintWords.Describe(root));
        }

        [Fact]
        public void ALeafWithoutTextAddsNothing()
        {
            IncidentHintLine root = Line(null, null, Line("• "), Line("• Gain 20 renown"), Line(null));

            Assert.Equal("Gain 20 renown", IncidentHintWords.Describe(root));
        }
    }
}
