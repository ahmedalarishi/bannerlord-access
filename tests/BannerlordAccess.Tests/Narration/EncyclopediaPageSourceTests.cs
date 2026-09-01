using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Field round 59: encyclopedia pages were missing what the sighted page shows —
    /// a hero's skills and traits, a troop's fact rows and skills. New page-section
    /// shapes: "skill" (SkillId camel-split + SkillValue), "trait" (TraitId + Value),
    /// "text" (a plain Text row, masked "???" spoken as "unknown").
    /// </summary>
    public class EncyclopediaPageSourceTests
    {
        private sealed class FakeSkill
        {
            public FakeSkill(string id, int value)
            {
                SkillId = id;
                SkillValue = value;
            }

            public string SkillId { get; }

            public int SkillValue { get; }
        }

        private sealed class FakeTrait
        {
            public FakeTrait(string id, int value)
            {
                TraitId = id;
                Value = value;
            }

            public string TraitId { get; }

            public int Value { get; }
        }

        private sealed class FakeTextRow
        {
            public FakeTextRow(string text)
            {
                Text = text;
            }

            public string Text { get; }
        }

        private sealed class FakePage
        {
            public List<FakeSkill> Skills { get; } = new List<FakeSkill>();

            public List<FakeTrait> Traits { get; } = new List<FakeTrait>();

            public List<FakeTextRow> PropertiesList { get; } = new List<FakeTextRow>();
        }

        private readonly LogService _log = new LogService(new FakeLogSink());

        [Fact]
        public void SkillRowsReadSplitNameAndValueWithSectionLabelFirst()
        {
            var page = new FakePage();
            page.Skills.Add(new FakeSkill("OneHanded", 25));
            page.Skills.Add(new FakeSkill("Bow", 40));

            var source = KnownScreens.CreateEncyclopediaPageSource(
                page, _log, new[] { ("Skills", "Skills", "skill", false) });

            Assert.Equal(2, source.Count());
            Assert.Equal("Skills: One Handed 25", source.TextAt(0));
            Assert.Equal("Bow 40", source.TextAt(1));
        }

        [Fact]
        public void TraitRowsReadSplitNameAndValueIncludingNegatives()
        {
            var page = new FakePage();
            page.Traits.Add(new FakeTrait("Mercy", -1));

            var source = KnownScreens.CreateEncyclopediaPageSource(
                page, _log, new[] { ("Traits", "Traits", "trait", false) });

            Assert.Equal("Traits: Mercy -1", source.TextAt(0));
        }

        [Fact]
        public void TextRowsReadPlainTextAndSpeakMaskedValuesAsUnknown()
        {
            var page = new FakePage();
            page.PropertiesList.Add(new FakeTextRow("Tier: 3"));
            page.PropertiesList.Add(new FakeTextRow("???"));

            var source = KnownScreens.CreateEncyclopediaPageSource(
                page, _log, new[] { ("Facts", "PropertiesList", "text", false) });

            Assert.Equal("Facts: Tier: 3", source.TextAt(0));
            Assert.Equal("unknown", source.TextAt(1));
        }
    }
}
