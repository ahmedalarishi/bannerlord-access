using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What is said for a skill and for a trait that the game shows as a small picture with a
    /// number (round 160): the game's own name for it, then the number.
    /// </summary>
    public class SkillsAndTraitsTests : ScreenBuilderTests
    {
        /// <summary>The game's id for smithing is "Crafting" (DefaultSkills, read from the game's code, v1.5.7).</summary>
        [Fact]
        public void ASkill_GoesByTheGamesNameForIt_AndNotByItsId()
        {
            Assert.Equal("Smithing 40", SkillsAndTraits.Skill(new FakeEncyclopediaSkill("Crafting", "Smithing", 40), Log));
        }

        /// <summary>The name is in the language of the game's texts. The id never is.</summary>
        [Fact]
        public void ATrait_GoesByTheGamesNameForItToo()
        {
            Assert.Equal("Barmherzigkeit -1", SkillsAndTraits.Trait(new FakeEncyclopediaTrait("Mercy", "Barmherzigkeit", -1), Log));
        }

        [Fact]
        public void WithoutAName_TheIdIsSaidInWords()
        {
            Assert.Equal("One Handed 25", SkillsAndTraits.Skill(new FakeEncyclopediaSkill("OneHanded", null, 25), Log));
            Assert.Equal("Mercy 1", SkillsAndTraits.Trait(new FakeEncyclopediaTrait("Mercy", null, 1), Log));
        }

        /// <summary>The character sheet and the clan's member panel have no key for the hint, so it follows the trait there.</summary>
        [Fact]
        public void ATraitInFull_HasWhatTheMouseShowsBehindIt()
        {
            var mercy = new FakeEncyclopediaTrait("Mercy", "Mercy", 1, "Merciful", "An aversion to suffering.");

            Assert.Equal("Mercy 1. Merciful. An aversion to suffering", SkillsAndTraits.TraitInFull(mercy, Log));
            Assert.Equal("Mercy 1", SkillsAndTraits.TraitInFull(new FakeEncyclopediaTrait("Mercy", "Mercy", 1), Log));
        }

        [Fact]
        public void TheHintOfEither_IsReadAsTheMouseShowsIt()
        {
            Assert.Equal(
                "Riding\nMastery of horses.",
                SkillsAndTraits.Hint(new FakeEncyclopediaSkill("Riding", "Riding", 40, "Mastery of horses."), Log));
            Assert.Null(SkillsAndTraits.Hint(new FakeEncyclopediaTrait("Mercy", "Mercy", 1), Log));
        }
    }
}
