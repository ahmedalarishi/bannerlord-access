using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The game menu's hint from its declaration, over fakes of the game's menu (round 150).
    /// Slash reaches the panel the game shows beside the menu, and Tab runs the option the
    /// game marks as leaving, which carries the key's sign (MapScreen.OnFrameTick and
    /// GameMenuVM.Refresh, read from the game's code, v1.5.7).
    /// </summary>
    public class GameMenuHintTests : ScreenBuilderTests
    {
        private const string Screen = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM";

        private readonly FakeGameMenuVM _menu = new FakeGameMenuVM();

        [Fact]
        public void BanditsWhoBlockTheWay_LeaveNoPanelOfASettlementAndNoWayOut()
        {
            _menu.MenuContext.GameMenu.OverlayType = FakeMenuOverlayType.Encounter;
            foreach (string option in new[] { "Attack!", "Send troops.", "Try to get away.", "Surrender." })
            {
                _menu.ItemList.Add(new FakeGameMenuItemVM(option));
            }

            Assert.Equal(
                "Up and down browse options, Space selects. Slash opens the encounter panel.",
                Hint());
        }

        [Fact]
        public void ATown_HasItsPanel_AndTabChoosesTheOptionWithTheKey()
        {
            _menu.MenuContext.GameMenu.OverlayType = FakeMenuOverlayType.SettlementWithBoth;
            _menu.ItemList.Add(new FakeGameMenuItemVM("Take a walk around the town center"));
            _menu.ItemList.Add(new FakeGameMenuItemVM("Leave", leaves: true));

            Assert.Equal(
                "Up and down browse options, Space selects. Slash opens the settlement panel. Tab chooses Leave.",
                Hint());
        }

        [Fact]
        public void AMenuWithoutAPanel_SaysNothingOfSlash()
        {
            _menu.MenuContext.GameMenu.OverlayType = FakeMenuOverlayType.None;
            _menu.ItemList.Add(new FakeGameMenuItemVM("Wait"));

            Assert.Equal("Up and down browse options, Space selects.", Hint());
        }

        /// <summary>Round 158: the notices of the map, which Slash opens from a menu too. The hint knows of them only while there are any.</summary>
        [Fact]
        public void WithNoticesOnTheMap_SlashGoesOnToThem_AndWithoutThemTheHintIsAsBefore()
        {
            bool thereAreNotices = true;
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(
                registry, new ModSettings(), noGame, noGame, noGame, noGame, notices: new FurtherList("notices", () => thereAreNotices, () => { }));
            _menu.MenuContext.GameMenu.OverlayType = FakeMenuOverlayType.SettlementWithBoth;
            string Now() => Sentences.Join(registry.Find(Screen)!.AttachHintParts!(_menu, Log));

            Assert.Equal("Slash opens the settlement panel, then the notices.", Now());

            thereAreNotices = false;
            Assert.Equal("Slash opens the settlement panel.", Now());
        }

        /// <summary>
        /// Round 155, the owner's word: from the town into its keep, the menu changes in place,
        /// and Tab then does something else. Only that is said behind the keep's text, and the
        /// way back says it again.
        /// </summary>
        [Fact]
        public void FromATownIntoItsKeep_TheKeyThatChangedIsSaid_AndOnTheWayBackToo()
        {
            _menu.MenuContext.GameMenu.OverlayType = FakeMenuOverlayType.SettlementWithBoth;
            TheMenuBecomes("Town Center", "You have arrived at your fief of Lycaron.", "Go to the keep", "Leave");
            var play = new ScreenInPlay(Declaration(), _menu, Log);
            Assert.Equal(
                "Town Center. You have arrived at your fief of Lycaron. Up and down browse options, Space selects. "
                + "Slash opens the settlement panel. Tab chooses Leave.",
                Assert.Single(play.Opening));

            TheMenuBecomes("Keep", "You are in your town of Lycaron.", "Go to the dungeon", "Back to town center");
            Assert.Equal(
                new[] { "Keep. You are in your town of Lycaron. Tab chooses Back to town center." },
                play.Said(() => play.Report("ContextText")));

            TheMenuBecomes("Town Center", "You have arrived at your fief of Lycaron.", "Go to the keep", "Leave");
            Assert.Equal(
                new[] { "Town Center. You have arrived at your fief of Lycaron. Tab chooses Leave." },
                play.Said(() => play.Report("ContextText")));
        }

        /// <summary>
        /// Round 159: every menu of the map names the turn to it, and on the way through a town
        /// that would come again and again. It is one of the parts, so it is said once, and in the
        /// wait only the time keys are new.
        /// </summary>
        [Fact]
        public void OnTheWayThroughATown_TheTurnToTheMapIsNamedOnce()
        {
            _menu.MenuContext.GameMenu.OverlayType = FakeMenuOverlayType.SettlementWithBoth;
            TheMenuBecomes("Town Center", "You have arrived at your fief of Lycaron.", "Go to the keep", "Leave");
            var play = new ScreenInPlay(Declaration(keepsTheMapTurn: () => true), _menu, Log);
            Assert.Equal(
                "Town Center. You have arrived at your fief of Lycaron. Up and down browse options, Space selects. "
                + "Shift plus Tab turns to the map. Slash opens the settlement panel. Tab chooses Leave.",
                Assert.Single(play.Opening));

            TheMenuBecomes("Keep", "You are in your town of Lycaron.", "Go to the dungeon", "Back to town center");
            Assert.Equal(
                new[] { "Keep. You are in your town of Lycaron. Tab chooses Back to town center." }, play.Said(() => play.Report("ContextText")));

            TheMenuBecomes(string.Empty, "You are waiting in Lycaron.", "Go to the arena", "Stop waiting", waits: true);
            Assert.Equal(
                new[] { "You are waiting in Lycaron. 1 pauses time, 2 and 3 run it. Tab chooses Stop waiting." },
                play.Said(() => play.Report("ContextText")));

            TheMenuBecomes("Town Center", "You have arrived at your fief of Lycaron.", "Go to the keep", "Leave");
            Assert.Equal(
                new[] { "Town Center. You have arrived at your fief of Lycaron. Tab chooses Leave." }, play.Said(() => play.Report("ContextText")));
        }

        /// <summary>From the keep into the dungeon Tab chooses the same option, and nothing is said of it.</summary>
        [Fact]
        public void WhereNoKeyChanged_AMenuThatChangesInPlaceKeepsItsHintToItself()
        {
            TheMenuBecomes("Backstreet", "You are in the backstreets.", "Go to the tavern", "Back to town center");
            var play = new ScreenInPlay(Declaration(), _menu, Log);

            TheMenuBecomes("Arena", "You are at the arena.", "Join a practice fight", "Back to town center");
            Assert.Equal(new[] { "Arena. You are at the arena." }, play.Said(() => play.Report("ContextText")));
        }

        /// <summary>The game fills the options before the text (GameMenuVM.Refresh, read from the game's code, v1.5.7).</summary>
        private void TheMenuBecomes(string title, string text, string option, string wayOut, bool waits = false)
        {
            _menu.MenuContext.GameMenu.IsWaitActive = waits;
            _menu.TitleText = title;
            _menu.ItemList.Clear();
            _menu.ItemList.Add(new FakeGameMenuItemVM(option));
            _menu.ItemList.Add(new FakeGameMenuItemVM(wayOut, leaves: true));
            _menu.ContextText = text;
        }

        /// <param name="keepsTheMapTurn">Whether the key for the turn to the map can be kept from the game. Left out, it cannot, and nothing of the turn is said.</param>
        private static ScreenDescriptor Declaration(System.Func<bool>? keepsTheMapTurn = null)
        {
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(registry, new ModSettings(), noGame, noGame, noGame, noGame, keepsTheMapTurn: keepsTheMapTurn);
            return registry.Find(Screen)!;
        }

        private string Hint() => Sentences.Join(Declaration().AttachHintParts!(_menu, Log));
    }
}
