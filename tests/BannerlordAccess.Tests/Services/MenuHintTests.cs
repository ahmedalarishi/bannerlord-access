using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The hint of a game menu, from what the menu has (round 150). The owner's log had a
    /// menu where bandits block the way say the settlement panel and leaving the settlement:
    /// there it has neither.
    /// </summary>
    public class MenuHintTests
    {
        [Theory]
        [InlineData(null, null, "Up and down browse options, Space selects.")]
        [InlineData("settlement panel", "Leave", "Up and down browse options, Space selects. Slash opens the settlement panel. Tab chooses Leave.")]
        [InlineData("encounter panel", null, "Up and down browse options, Space selects. Slash opens the encounter panel.")]
        [InlineData("encounter panel", "Leave...", "Up and down browse options, Space selects. Slash opens the encounter panel. Tab chooses Leave...")]
        [InlineData(null, "Abandon army.", "Up and down browse options, Space selects. Tab chooses Abandon army.")]
        [InlineData("settlement panel", "Back to town center", "Up and down browse options, Space selects. Slash opens the settlement panel. Tab chooses Back to town center.")]
        public void TheHint_SaysOnlyWhatTheMenuHas(string? panel, string? leaveOption, string hint)
        {
            Assert.Equal(hint, Said(panel, leaveOption, hasOptions: true, timeRuns: false));
        }

        /// <summary>
        /// Round 152, the owner's note: captivity's wait has no option, and the hint said to
        /// browse them. A menu says to browse only where it has options. Where it has none and
        /// the game runs time in it, the game's Space pauses and runs time (MapScreen.BeforeTick,
        /// read from the game's code, v1.5.7), and the map's own keys read around you. Round 158:
        /// where it has options and the game runs time in it, a siege's menu, Space is theirs,
        /// and the hint names the game's other time keys.
        /// </summary>
        [Theory]
        [InlineData(false, true, "Space pauses or runs time. The brackets, M and Period read the map around you.")]
        [InlineData(false, false, "")]
        [InlineData(true, true, "Up and down browse options, Space selects. 1 pauses time, 2 and 3 run it.")]
        [InlineData(true, false, "Up and down browse options, Space selects.")]
        public void TheHint_SaysToBrowseOnlyWhereThereAreOptions(bool hasOptions, bool timeRuns, string hint)
        {
            Assert.Equal(hint, Said(null, null, hasOptions, timeRuns));
        }

        /// <summary>Round 153: the map's keys that read under such a menu are the player's.</summary>
        [Fact]
        public void TheMapsKeysUnderTheMenu_AreThePlayers()
        {
            var keys = new KeyBindings(KeyActions.All);
            keys.Choose(keys.Choices.With(MapActions.Spot.Slots[0], KeyChord.Ctrl(Key.F10)));

            Assert.Equal(
                "Space pauses or runs time. Next destination: right bracket. Previous destination: left bracket. "
                + "Repeat the destination: M. Details: Ctrl plus F10.",
                Said(null, null, hasOptions: false, timeRuns: true, keys));
        }

        /// <summary>Round 156: the game's own key for pausing time is named as the game binds it now.</summary>
        [Fact]
        public void TheGamesPauseKey_IsNamedAsTheGameBindsItNow()
        {
            var game = new Fakes.FakeGameKeyBindings();
            game.Keys[GameKeyId.TimeTogglePause] = Key.P;
            game.KeyTexts[Key.P] = "P";

            Assert.StartsWith(
                "P pauses or runs time. The brackets",
                Said(null, null, hasOptions: false, timeRuns: true, new KeyBindings(KeyActions.All, game)));
        }

        /// <summary>Round 158: so are the game's other time keys, in a wait with options.</summary>
        [Fact]
        public void TheGamesOtherTimeKeys_AreNamedAsTheGameBindsThemNow()
        {
            var game = new Fakes.FakeGameKeyBindings();
            game.Keys[GameKeyId.TimeStop] = Key.P;
            game.Keys[GameKeyId.TimeNormal] = Key.CloseBraces;
            game.KeyTexts[Key.P] = "P";

            Assert.Equal(
                "Up and down browse options, Space selects. P pauses time, right bracket and 3 run it.",
                Said(null, null, hasOptions: true, timeRuns: true, new KeyBindings(KeyActions.All, game)));
        }

        /// <summary>Where the game has no key bound to one of them, the sentence would have a hole: it is left out, and no part stands in its place.</summary>
        [Fact]
        public void WhereOneOfTheTimeKeysHasNoKey_NothingIsSaidOfThem()
        {
            var game = new Fakes.FakeGameKeyBindings();
            game.Keys[GameKeyId.TimeFastForward] = null;

            Assert.Equal(
                new[] { "Up and down browse options, Space selects.", "Tab chooses Leave." },
                MenuHint.Parts(null, "Leave", hasOptions: true, timeRuns: true, new KeyBindings(KeyActions.All, game)));
        }

        /// <summary>Round 155: each key's words are a part of their own, so that a menu that changes in place can say only the ones that changed.</summary>
        [Fact]
        public void TheHint_HasAPartForEachKey()
        {
            Assert.Equal(
                new[] { "Up and down browse options, Space selects.", "Slash opens the settlement panel.", "Tab chooses Leave." },
                MenuHint.Parts("settlement panel", "Leave", hasOptions: true, timeRuns: false));
            Assert.Equal(
                new[]
                {
                    "Up and down browse options, Space selects.", "1 pauses time, 2 and 3 run it.", "Slash opens the encounter panel.", "Tab chooses Leave.",
                },
                MenuHint.Parts("encounter panel", "Leave", hasOptions: true, timeRuns: true));
        }

        private static string Said(string? panel, string? leaveOption, bool hasOptions, bool timeRuns, KeyBindings? keys = null) =>
            Sentences.Join(MenuHint.Parts(panel, leaveOption, hasOptions, timeRuns, keys));

        /// <summary>GameMenu.MenuOverlayType, v1.5.7: the settlement's three kinds show its panel, an encounter its own, and None nothing.</summary>
        [Theory]
        [InlineData("SettlementWithParties", "settlement panel")]
        [InlineData("SettlementWithCharacters", "settlement panel")]
        [InlineData("SettlementWithBoth", "settlement panel")]
        [InlineData("Encounter", "encounter panel")]
        [InlineData("None", null)]
        [InlineData(null, null)]
        public void ThePanel_IsTheOneTheGameShowsBesideTheMenu(string? overlayType, string? panel)
        {
            Assert.Equal(panel, MenuHint.PanelOf(overlayType));
        }
    }
}
