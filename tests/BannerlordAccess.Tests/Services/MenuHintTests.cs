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
        [InlineData(null, "Leave {0} and {PLAYER", "Up and down browse options, Space selects. Tab chooses Leave {0} and {PLAYER.")]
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

        /// <summary>
        /// Round 158: and so is its key for the menu's way out. The option's own words are the
        /// game's, and a brace in them is no place for a key.
        /// </summary>
        [Theory]
        [InlineData("Leave", "F10 chooses Leave.")]
        [InlineData("Abandon army.", "F10 chooses Abandon army.")]
        [InlineData("Leave {0} and {PLAYER", "F10 chooses Leave {0} and {PLAYER.")]
        public void TheGamesKeyForTheWayOut_IsNamedAsTheGameBindsItNow(string leaveOption, string said)
        {
            var game = new Fakes.FakeGameKeyBindings();
            game.Keys[GameKeyId.Leave] = Key.F10;
            game.KeyTexts[Key.F10] = "F10";

            Assert.Equal(
                new[] { "Up and down browse options, Space selects.", said },
                MenuHint.Parts(null, leaveOption, hasOptions: true, timeRuns: false, new KeyBindings(KeyActions.All, game)));
        }

        /// <summary>A way out that no key of the game's chooses is not named: Space on the option does it.</summary>
        [Fact]
        public void WhereTheGameBindsNoKeyToTheWayOut_NothingIsSaidOfIt()
        {
            var game = new Fakes.FakeGameKeyBindings();
            game.Keys[GameKeyId.Leave] = null;

            Assert.Equal(
                new[] { "Up and down browse options, Space selects." },
                MenuHint.Parts(null, "Leave", hasOptions: true, timeRuns: false, new KeyBindings(KeyActions.All, game)));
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

        /// <summary>
        /// Round 158: the way to the map's keys stands behind the time keys, as a part of its own.
        /// A menu that changes in place then says it only where it is new. Round 159: a menu that
        /// does not wait has it too, without the time keys.
        /// </summary>
        [Fact]
        public void TheWayToTheMap_IsAPartOfItsOwn_BehindTheTimeKeys()
        {
            Assert.Equal(
                new[]
                {
                    "Up and down browse options, Space selects.", "1 pauses time, 2 and 3 run it.", "Shift plus Tab turns to the map.",
                    "Slash opens the settlement panel.", "Tab chooses Stop waiting.",
                },
                MenuHint.Parts("settlement panel", "Stop waiting", hasOptions: true, timeRuns: true, turnsToTheMap: true));
            Assert.Equal(
                new[] { "Up and down browse options, Space selects.", "Shift plus Tab turns to the map.", "Tab chooses Leave." },
                MenuHint.Parts(null, "Leave", hasOptions: true, timeRuns: false, turnsToTheMap: true));
            Assert.DoesNotContain(
                MenuHint.Parts("settlement panel", "Stop waiting", hasOptions: true, timeRuns: true), part => part.Contains("map"));
        }

        /// <summary>What is said on the map names the keys as the player and the game have them now. Where time stands it promises no key for it.</summary>
        [Fact]
        public void OnTheMap_TheWordsNameThePlayersKeysAndTheGames()
        {
            var asTheyCome = new KeyBindings(KeyActions.All);
            Assert.Equal(
                "Map. The brackets, M and Period read the map around you. Space pauses or runs time. Shift plus Tab returns to the menu.",
                MenuHint.OnTheMap(asTheyCome, timeRuns: true));
            Assert.Equal(
                "Map. The brackets, M and Period read the map around you. Time stands still. Shift plus Tab returns to the menu.",
                MenuHint.OnTheMap(asTheyCome, timeRuns: false));
            Assert.Equal("On the map. Shift plus Tab returns to the menu.", MenuHint.AtRestOnTheMap(asTheyCome));
            Assert.Equal("The map's keys work here already.", MenuHint.TheMapHasItsKeys);

            var game = new Fakes.FakeGameKeyBindings();
            game.Keys[GameKeyId.TimeTogglePause] = Key.P;
            game.KeyTexts[Key.P] = "P";
            var keys = new KeyBindings(KeyActions.All, game);
            keys.Choose(keys.Choices.With(MapActions.TurnToTheMap.Slots[0], KeyChord.Ctrl(Key.F10)));

            Assert.EndsWith("P pauses or runs time. Ctrl plus F10 returns to the menu.", MenuHint.OnTheMap(keys, timeRuns: true));
            Assert.EndsWith("Time stands still. Ctrl plus F10 returns to the menu.", MenuHint.OnTheMap(keys, timeRuns: false));
            Assert.Equal("On the map. Ctrl plus F10 returns to the menu.", MenuHint.AtRestOnTheMap(keys));
        }

        /// <summary>Round 158: behind the panel Slash goes on to a list of the mod's own, while that has something in it. One part, as Slash is one key.</summary>
        [Theory]
        [InlineData("settlement panel", "notices", "Slash opens the settlement panel, then the notices.")]
        [InlineData("settlement panel", null, "Slash opens the settlement panel.")]
        [InlineData(null, "notices", "Slash opens the notices.")]
        [InlineData(null, null, null)]
        public void TheHint_SaysWhereSlashGoesOnTo(string? panel, string? then, string? slash)
        {
            IReadOnlyList<string> parts = MenuHint.Parts(panel, null, hasOptions: false, timeRuns: false, then: then);

            Assert.Equal(slash == null ? new string[0] : new[] { slash }, parts);
        }

        [Theory]
        [InlineData("notices", "Slash opens the notices.")]
        [InlineData(null, "Slash returns to the menu.")]
        public void FromThePanel_SlashGoesOnOrBack(string? then, string slash)
        {
            Assert.Equal(slash, MenuHint.FromThePanel(then));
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
