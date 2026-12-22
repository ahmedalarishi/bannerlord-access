using System.Collections.Generic;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A skill where the game shows it as a small picture with its number: on the encyclopedia's
    /// pages, on the clan's member panel, and in the two windows about a person
    /// (EncyclopediaSkillVM, read from the game's code, v1.5.7). The id picks the picture. The
    /// skill's own name stands in the hint over it alone.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Items.EncyclopediaSkillVM")]
    internal sealed class FakeEncyclopediaSkill
    {
#pragma warning disable IDE0052 // read by its name through reflection, as the game's own is
        private readonly FakeNamedSkill? _skill;
#pragma warning restore IDE0052

        /// <param name="id">The game's id for the skill.</param>
        /// <param name="name">What the game calls the skill; null for a name that cannot be read.</param>
        /// <param name="value">How far the person has come in it.</param>
        /// <param name="description">The hint's second line.</param>
        public FakeEncyclopediaSkill(string id, string? name, int value, string description = "")
        {
            _skill = name == null ? null : new FakeNamedSkill(name);
            SkillId = id;
            SkillValue = value;
            Hint = new FakeBasicTooltip(() => name + "\n" + description);
        }

        public string SkillId { get; }

        public int SkillValue { get; }

        public FakeBasicTooltip Hint { get; }
    }

    /// <summary>A trait shown the same way, with its level as the number (EncyclopediaTraitItemVM, read from the game's code, v1.5.7).</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Items.EncyclopediaTraitItemVM")]
    internal sealed class FakeEncyclopediaTrait
    {
#pragma warning disable IDE0052 // read by its name through reflection, as the game's own is
        private readonly FakeNamedTrait? _traitObj;
#pragma warning restore IDE0052

        /// <param name="id">The game's id for the trait.</param>
        /// <param name="name">What the game calls the trait; null for a name that cannot be read.</param>
        /// <param name="value">The level, below nought for the trait's opposite.</param>
        /// <param name="hint">The hint's lines: the level's own name, then what the trait means. None for a test that does not ask.</param>
        public FakeEncyclopediaTrait(string id, string? name, int value, params string[] hint)
        {
            _traitObj = name == null ? null : new FakeNamedTrait(name);
            TraitId = id;
            Value = value;
            Hint = new FakeBasicTooltip(() => new List<object>(System.Array.ConvertAll(hint, line => new FakeTooltipRow(string.Empty, line))));
        }

        public string TraitId { get; }

        public int Value { get; }

        public FakeBasicTooltip Hint { get; }
    }

    /// <summary>The skill itself: its name is the game's own kind of text.</summary>
    [StandsFor("TaleWorlds.Core.SkillObject")]
    internal sealed class FakeNamedSkill
    {
        public FakeNamedSkill(string name)
        {
            Name = new FakeTextObject(name);
        }

        public FakeTextObject Name { get; }
    }

    /// <summary>The trait itself, named the same way.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.CharacterDevelopment.TraitObject")]
    internal sealed class FakeNamedTrait
    {
        public FakeNamedTrait(string name)
        {
            Name = new FakeTextObject(name);
        }

        public FakeTextObject Name { get; }
    }
}
