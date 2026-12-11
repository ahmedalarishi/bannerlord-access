using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The recruitment screen's list of volunteers (RecruitmentVM, read from the game's code,
    /// v1.5.7), over a fake with the game's member names. A row asked for past the end of the
    /// list reads by a name of the mod's own (round 139, the translation's fifth family).
    /// </summary>
    public class RecruitmentSourceTests : ScreenBuilderTests
    {
        private const string Screen = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Recruitment.RecruitmentVM";

        [StandsFor(Screen)]
        private sealed class FakeRecruitment
        {
            public List<object> VolunteerList { get; } = new List<object>();
        }

        [Fact]
        public void A_row_past_the_end_reads_as_an_unnamed_item()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            ListSource source = registry.Find(Screen)!.CustomListSource!(new FakeRecruitment(), Log)!;

            Assert.Equal(0, source.Count());
            Assert.Equal("Unnamed item", source.TextAt(0));
            Assert.Equal("Unnamed item", source.TextAt(-1));
        }
    }
}
