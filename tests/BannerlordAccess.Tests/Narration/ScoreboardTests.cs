using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The battle's scoreboard. The real registration runs through the real coordinator here,
    /// over a fake that changes as the game's view model does (SPScoreboardVM and
    /// MissionGauntletBattleScore, v1.5.7): a battle's end sets the flag, then the rewards, then
    /// the result, inside one update. The board itself is up while Tab is held, and after the
    /// end or a fall from one press of Tab to the next. Enter leaves only while it is up.
    /// </summary>
    public class ScoreboardTests : ScreenBuilderTests
    {
        private const string BoardType = "SandBox.ViewModelCollection.SPScoreboardVM";

        [StandsFor(BoardType)]
        private sealed class FakeBoard
        {
            public bool IsOver { get; set; }

            public bool ShowScoreboard { get; set; }

            public string? BattleResult { get; set; } = string.Empty;

            public List<FakeReward> BattleResults { get; } = new List<FakeReward>();

            public FakeSide Defenders { get; } = new FakeSide();

            public FakeSide Attackers { get; } = new FakeSide { IsPlayerSide = true };
        }

        [StandsFor("TaleWorlds.Core.ViewModelCollection.BattleResultVM")]
        private sealed class FakeReward
        {
            public string? Text { get; set; }
        }

        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.Scoreboard.SPScoreboardSideVM")]
        private sealed class FakeSide
        {
            public bool IsPlayerSide { get; set; }

            public FakeScore Score { get; } = new FakeScore();
        }

        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.Scoreboard.SPScoreboardStatsVM")]
        private sealed class FakeScore
        {
            public int Remaining { get; set; }

            public int Dead { get; set; }

            public int Wounded { get; set; }
        }

        private const string Sides =
            "Enemy side: 0 remaining, 3 dead, 4 wounded. Your side: 7 remaining, 0 dead, 1 wounded.";

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeBoard _board = new FakeBoard();
        private readonly NarrationCoordinator _coordinator;

        public ScoreboardTests()
        {
            var real = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(real);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeBoard).FullName!, real.Find(BoardType)!);
            _coordinator = new NarrationCoordinator(_reader, registry, Log);
            _board.Defenders.Score.Dead = 3;
            _board.Defenders.Score.Wounded = 4;
            _board.Attackers.Score.Remaining = 7;
            _board.Attackers.Score.Wounded = 1;
            _coordinator.OnMovieLoaded("SPScoreboard", _board);
        }

        /// <summary>What was said in the frame in which this happened.</summary>
        private string Frame(params System.Action[] changes)
        {
            int before = _reader.Announced.Count;
            foreach (System.Action change in changes)
            {
                change();
            }

            _coordinator.SpeakOverlaysThatChanged();
            return string.Join(" | ", _reader.Announced.Skip(before).Select(line => line.Text));
        }

        private void Show(bool shown)
        {
            _board.ShowScoreboard = shown;
            _coordinator.OnViewModelPropertyChanged(_board, "ShowScoreboard");
        }

        private void End(string? result, params string[] rewards)
        {
            _board.IsOver = true;
            _coordinator.OnViewModelPropertyChanged(_board, "IsOver");
            _board.BattleResults.AddRange(rewards.Select(text => new FakeReward { Text = text }));
            if (result != null)
            {
                _board.BattleResult = result;
                _coordinator.OnViewModelPropertyChanged(_board, "BattleResult");
            }
        }

        [Fact]
        public void While_tab_is_held_the_numbers_are_read_and_letting_go_says_nothing()
        {
            Assert.Equal("", Frame());
            Assert.Equal(Sides, Frame(() => Show(true)));
            Assert.Equal("", Frame(() => Show(false)));
        }

        /// <summary>
        /// From a log (round 149): the end was said twice, at first without the result, and with
        /// "Press Enter to continue." The board was not up: Enter opened the game's event log.
        /// </summary>
        [Fact]
        public void The_end_is_said_once_with_its_result_and_names_the_key_that_opens_the_board()
        {
            Assert.Equal(
                "Battle over. Victory. " + Sides + " Press Tab for the results, then Enter to continue.",
                Frame(() => End("Victory", "You gained 2 renown.")));
            Assert.Equal("", Frame());
        }

        /// <summary>What the battle earned stands on the board between the result and the two sides.</summary>
        [Fact]
        public void The_board_after_the_end_is_read_whole_with_what_was_earned_and_closing_it_says_nothing()
        {
            Frame(() => End("Victory", "You gained 2 renown.", "", "You gained 5 morale."));

            Assert.Equal(
                "Battle over. Victory. You gained 2 renown. You gained 5 morale. " + Sides + " Press Enter to continue.",
                Frame(() => Show(true)));
            Assert.Equal("", Frame(() => Show(false)));
        }

        /// <summary>The board of a battle that troops fight without the player is up from its start; so is one that was up as the battle ended.</summary>
        [Fact]
        public void An_end_under_an_open_board_is_read_with_the_board()
        {
            Frame(() => Show(true));

            Assert.Equal(
                "Battle over. Defeat. " + Sides + " Press Enter to continue.",
                Frame(() => End("Defeat")));
        }

        /// <summary>While the enemy still flees the game ends the battle without a word for how.</summary>
        [Fact]
        public void An_end_without_a_result_is_an_end()
        {
            Assert.Equal(
                "Battle over. " + Sides + " Press Tab for the results, then Enter to continue.",
                Frame(() => End(null)));
        }

        [Fact]
        public void The_key_for_the_objectives_reads_the_end_again()
        {
            Frame(() => End("Victory"));
            _coordinator.AnnounceOverlays();

            Assert.Equal(
                "Battle over. Victory. " + Sides + " Press Tab for the results, then Enter to continue.",
                _reader.Announced.Last().Text);
        }
    }
}
