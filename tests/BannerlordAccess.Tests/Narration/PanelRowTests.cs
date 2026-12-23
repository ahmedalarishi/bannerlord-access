using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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

        /// <summary>A step on a row that is gone by then has no stock to count on (round 155).</summary>
        [Fact]
        public void A_row_past_the_end_has_no_stock()
        {
            var grain = new RowStock(() => 3, went => $"{went} went.");
            ListSource source = PanelRow.ToSource(() => new List<PanelRow> { new PanelRow(() => "Grain", stock: grain) });

            Assert.Same(grain, source.StockAt!(0));
            Assert.Null(source.StockAt(1));
            Assert.Null(source.StockAt(-1));
        }

        /// <summary>
        /// Round 162: Space on a row with nothing to press says so, on every screen, and no row has
        /// to remember to. A row that the arrows change has words of its own, and so has one that
        /// gives a reason.
        /// </summary>
        [Fact]
        public void A_row_with_nothing_to_press_says_so_by_itself()
        {
            string? Answer(PanelRow row) => PanelRow.ToSource(() => new List<PanelRow> { row }).ActivationRefusalAt!(0);

            Assert.Equal("No action here.", Answer(new PanelRow(() => "Round 1 of 4")));
            Assert.Equal("No action here.", Answer(new PanelRow(() => "Round 1 of 4", refusal: () => null)));
            Assert.Equal("U unequips it.", Answer(new PanelRow(() => "Sword", refusal: () => "U unequips it.")));
            Assert.Null(Answer(new PanelRow(() => "Recruit", activate: () => { })));
            Assert.Null(Answer(new PanelRow(() => "Randomize", activateForResult: () => null)));
            Assert.Null(Answer(new PanelRow(() => "Share", adjust: _ => null)));
        }

        /// <summary>
        /// A list marks some of its rows once they are made, as the first of a section
        /// (PanelRow.Marked), and the marked row is a copy. A part that the copy leaves out is lost
        /// without a word, so each part is compared (round 155). A new part of a row is given here
        /// as well.
        /// </summary>
        [Fact]
        public void A_marked_row_keeps_every_part_it_has()
        {
            var row = new PanelRow(
                text: () => "Grain",
                adjust: _ => null,
                activate: () => { },
                disabled: () => false,
                disabledReason: () => null,
                item: () => null,
                alternate: () => null,
                activateForResult: () => null,
                refusal: () => null,
                focus: () => { },
                popupOutcome: () => null,
                marks: RowMarks.Scale,
                identity: "grain",
                sound: "a sound",
                details: () => null,
                putBack: () => null,
                enter: () => null,
                stock: new RowStock(() => 3, went => $"{went} went."));

            PanelRow marked = row.Marked(RowMarks.SectionStart);

            Assert.Equal(RowMarks.Scale | RowMarks.SectionStart, marked.Marks);
            PropertyInfo[] others = typeof(PanelRow).GetProperties().Where(part => part.Name != nameof(PanelRow.Marks)).ToArray();
            Assert.All(others, part => Assert.NotNull(part.GetValue(row)));
            Assert.All(others, part => Assert.Same(part.GetValue(row), part.GetValue(marked)));
        }
    }
}
