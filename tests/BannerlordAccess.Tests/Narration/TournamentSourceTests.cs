using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The tournament lobby (round 61): prize, round, fighters by team, the bet row
    /// (Left/Right set the wager, Space places it via the game's ExecuteBet), and the
    /// game's own action buttons with their gates.
    /// </summary>
    public class TournamentSourceTests
    {
        private sealed class FakeFighter
        {
            public FakeFighter(string name, bool isMainHero = false)
            {
                Name = name;
                IsMainHero = isMainHero;
            }

            public bool IsValid { get; set; } = true;

            public string Name { get; }

            public bool IsMainHero { get; }

            public string Score { get; set; } = string.Empty;
        }

        private sealed class FakeTeam
        {
            public bool IsValid { get; set; } = true;

            public List<FakeFighter> Participants { get; } = new List<FakeFighter>();
        }

        private sealed class FakeMatch
        {
            public FakeTeam Team1 { get; } = new FakeTeam();

            public FakeTeam Team2 { get; } = new FakeTeam();

            public FakeTeam Team3 { get; } = new FakeTeam { IsValid = false };

            public FakeTeam Team4 { get; } = new FakeTeam { IsValid = false };
        }

        private sealed class FakeTournament
        {
            public string TournamentTitle { get; set; } = "Tournament of Rhotae";

            public string PrizeItemName { get; set; } = "Noble Warhorse";

            public int ActiveRoundIndex { get; set; }

            public FakeMatch CurrentMatch { get; } = new FakeMatch();

            public int MaximumBetValue { get; set; } = 150;

            public int WageredDenars { get; set; }

            public string BetOddsText { get; set; } = "3 : 1";

            public int ExpectedBetDenars { get; set; }

            public bool IsBetButtonEnabled { get; set; } = true;

            public bool CanPlayerJoin { get; set; } = true;

            public bool IsTournamentIncomplete { get; set; } = true;

            public string JoinTournamentText { get; set; } = "Join";

            public string WatchRoundText { get; set; } = "Watch";

            public string SkipRoundText { get; set; } = "Skip";

            public string LeaveText { get; set; } = "Leave";

            public int Bets { get; private set; }

            public int Joins { get; private set; }

            public void ExecuteBet() => Bets++;

            public void ExecuteJoinTournament() => Joins++;

            public void ExecuteWatchRound()
            {
            }

            public void ExecuteSkipRound()
            {
            }

            public void ExecuteSkipAllRounds()
            {
            }

            public void ExecuteLeave()
            {
            }
        }

        private readonly LogService _log = new LogService(new FakeLogSink());

        private static FakeTournament ArenaWithTwoTeams()
        {
            var tournament = new FakeTournament();
            tournament.CurrentMatch.Team1.Participants.Add(new FakeFighter("Polmarc", isMainHero: true));
            tournament.CurrentMatch.Team1.Participants.Add(new FakeFighter("Gudra the Shieldmaiden"));
            tournament.CurrentMatch.Team2.Participants.Add(new FakeFighter("Vorios"));
            return tournament;
        }

        [Fact]
        public void LobbyReadsPrizeRoundFightersBetAndActions()
        {
            var source = KnownScreens.CreateTournamentSource(ArenaWithTwoTeams(), _log)!;

            Assert.Equal("Prize: Noble Warhorse", source.TextAt(0));
            Assert.Equal("Round 1 of 4", source.TextAt(1));
            Assert.Equal("Team 1: Polmarc, you", source.TextAt(2));
            Assert.Equal("Gudra the Shieldmaiden", source.TextAt(3));
            Assert.Equal("Team 2: Vorios", source.TextAt(4));
            Assert.Equal(
                "Bet: 0 of 150 denars, odds 3 : 1, possible winnings 0",
                source.TextAt(5));
            Assert.Equal("Join", source.TextAt(6));
            Assert.Equal("Leave", source.TextAt(10));
        }

        [Fact]
        public void TheBetRow_AdjustsTheWagerAndPlacesItOnSpace()
        {
            var tournament = ArenaWithTwoTeams();
            var source = KnownScreens.CreateTournamentSource(tournament, _log)!;

            Assert.Equal("10 denars.", source.AdjustAt!(5, +1));
            Assert.Equal(10, tournament.WageredDenars);

            source.ActivateAt(5);
            Assert.Equal(1, tournament.Bets);
        }

        [Fact]
        public void TheBetRow_NeverPlacesAZeroWager()
        {
            var tournament = ArenaWithTwoTeams();
            var source = KnownScreens.CreateTournamentSource(tournament, _log)!;

            source.ActivateAt(5);

            Assert.Equal(0, tournament.Bets);
        }

        [Fact]
        public void WatchIsDisabledWhileYouCanJoin_AndJoinWhenYouCannot()
        {
            var tournament = ArenaWithTwoTeams();
            var source = KnownScreens.CreateTournamentSource(tournament, _log)!;

            Assert.False(source.IsDisabledAt(6)); // Join
            Assert.True(source.IsDisabledAt(7)); // Watch

            tournament.CanPlayerJoin = false;
            Assert.True(source.IsDisabledAt(6));
            Assert.False(source.IsDisabledAt(7));
        }
    }
}
