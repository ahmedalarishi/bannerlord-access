using System.Collections.Generic;
using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A list made of panel rows (PanelRow.ToSource), which many screens build their rows
    /// with. The rows are built anew at every read, so a row asked for can be gone by then:
    /// it reads by a name of the mod's own (round 139, the translation's fifth family).
    /// </summary>
    public class PanelRowTests
    {
        [Fact]
        public void A_row_past_the_end_reads_as_an_unnamed_item()
        {
            ListSource source = PanelRow.ToSource(() => new List<PanelRow> { new PanelRow(() => "Recruit") });

            Assert.Equal("Recruit", source.TextAt(0));
            Assert.Equal("Unnamed item", source.TextAt(1));
            Assert.Equal("Unnamed item", source.TextAt(-1));
        }
    }
}
