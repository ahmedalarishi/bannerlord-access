using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The kingdom screen against game version 1.5.7 (K on the map): one list, the category row
    /// first, then the leader, the shown tab's entries and their actions, and the kingdom's own
    /// two buttons. Browsing an entry selects it in the game, so the action rows act on the entry
    /// last focused. Round 116, step 4 of the plan: every row is pinned over fakes that stand for
    /// the game's own view models, with the game's own texts. The screen has not been in the
    /// field yet: X2 of docs/FIELD-TESTS.md waits for a kingdom. Where a pinned line differs from
    /// what the screen shows, the line names the open question that holds it.
    /// </summary>
    public class KingdomSourceTests : ScreenBuilderTests
    {
        private const string Screen = KingdomTypes.Management + "KingdomManagementVM";

        private readonly FakeKingdomScreen _kingdom = new FakeKingdomScreen();

        /// <summary>
        /// A fief's row reads what the screen's row shows and the game fills: the prosperity and
        /// the defenders, the men of the garrison. The game's view model also has a garrison, a
        /// militia and a governor for the row, and never fills them (read from the game's code,
        /// v1.5.7): read, they said 0 for every fief.
        /// </summary>
        [Fact]
        public void AFiefReadsItsProsperityAndItsDefenders_TheNumbersOfTheScreensRow()
        {
            _kingdom.SetSelectedCategory(1);
            _kingdom.Settlement.Add("Pravend", "Derthert", 5200, 220, "Ryibelet", "Hertogea");
            _kingdom.Settlement.Add("Sargot", "Aldric", 1850, 120);

            Assert.Equal(
                new[]
                {
                    "Fiefs tab, 2 of 5",
                    "Leader: Derthert",
                    "Pravend, owner Derthert, prosperity 5200, defenders 220, 2 villages, selected",
                    "Sargot, owner Aldric, prosperity 1850, defenders 120",
                    "Propose: Pravend, costs 100 influence. "
                        + "Bring forward the proposal to give this settlement to someone else (Low support)",
                    "Leave Kingdom",
                    "Change kingdom name",
                },
                Spoken(Source()));
        }

        private ListSource Source()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(Screen)!.CustomListSource!(_kingdom, Log)!;
        }
    }
}
