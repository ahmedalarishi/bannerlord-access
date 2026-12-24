using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What stands behind the rows of the clan screen (round 166): Ctrl plus Period opens the page
    /// that a click on the picture opens, and H goes from one list of names to the next. What the
    /// rows themselves say is held in ClanSourceTests.
    /// </summary>
    public sealed class ClanHoversTests : ClanScreenTests
    {
        private const string NoPage = "No encyclopedia entry here.";

        /// <summary>
        /// The people and the villages of a fief's panel, each a picture with a name (the owner's
        /// word): every name has its own page, as on the kingdom screen since round 165.
        /// </summary>
        [Theory]
        [InlineData("Bertold")]
        [InlineData("Gisela")]
        [InlineData("Ira")]
        [InlineData("Furbec")]
        public void EachNameOfAFiefsPanel_OpensItsPage(string name)
        {
            ScreenInPlay play = InThePanelOf("Galend", name);

            Assert.Equal("Page of " + name, Page(play));
        }

        /// <summary>
        /// H passes over the names: from title to title, and from the last name of a list to what
        /// stands behind it, the button of the members and the governor.
        /// </summary>
        [Fact]
        public void TheHeadingKey_GoesFromListToList()
        {
            ScreenInPlay play = InThePanelOf("Galend", "Profit, heading");

            Assert.StartsWith("From Notables, heading", Heading(play));
            Assert.StartsWith("Members, heading", Heading(play));
            Assert.StartsWith("Send members", Heading(play));
            Assert.StartsWith("Villages, heading", Heading(play));
            Assert.StartsWith("Governor: Ira", Heading(play));
            Assert.Equal("No more headings.", Heading(play));
        }

        /// <summary>A title without a name is left out. The button beside the members' title stands on the screen all the same, and H finds it.</summary>
        [Fact]
        public void WhereNobodyIsThere_TheButtonStandsAlone()
        {
            FakeFief galend = Clan.ClanFiefs.Settlements.Single();
            galend.Notables.Clear();
            galend.Members.Clear();
            galend.VillagesOwned.Clear();
            ScreenInPlay play = InThePanelOf("Galend", "Profit, heading");

            Assert.StartsWith("Send members", Heading(play));
            Assert.StartsWith("Profit: +310", Assert.Single(play.SaidAt(Key.Up)));
            play.SaidAt(Key.Down);
            Assert.StartsWith("Governor: Ira", Heading(play));
        }

        /// <summary>
        /// A member's row opens their page, and so does every row of their panel. A row that names
        /// nobody, and a party, which the game has no page for, have none.
        /// </summary>
        [Fact]
        public void AMembersRow_AndEveryRowOfTheirPanel_OpenTheirPage()
        {
            ScreenInPlay play = InPlay();
            play.GoToTheRow("Gudra, In your party");
            Assert.Equal("Page of Gudra", Page(play));
            play.GoToTheRow("Polmarc's Party");
            Assert.Equal(NoPage, Page(play));

            play = InThePanelOf("Gudra", "Skills, heading");
            Assert.Equal("Page of Gudra", Page(play));
            play.GoToTheRow("Medicine 62");
            Assert.Equal("Page of Gudra", Page(play));
        }

        private static string Page(ScreenInPlay play) => Assert.Single(play.SaidAt(Key.Period, Key.LeftControl));

        private static string Heading(ScreenInPlay play) => Assert.Single(play.SaidAt(Key.H));
    }
}
