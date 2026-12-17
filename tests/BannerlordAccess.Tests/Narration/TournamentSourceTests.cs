using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The tournament lobby (round 61): prize, round, fighters by team, the bet row
    /// (Left/Right set the wager, Space places it via the game's ExecuteBet), and the
    /// game's own action buttons with their gates.
    /// </summary>
    public class TournamentSourceTests : ScreenBuilderTests
    {
        /// <summary>A place in a team: as the game's, empty and not valid until a fighter is seated.</summary>
        [StandsFor("SandBox.ViewModelCollection.Tournament.TournamentParticipantVM")]
        private sealed class FakeFighter
        {
            public bool IsValid { get; set; }

            public string Name { get; set; } = string.Empty;

            public bool IsMainHero { get; set; }

            // The game's own start: a fighter's score is "-" until the match is refreshed, which
            // the lobby's next match never is before its fight (TournamentParticipantVM and
            // TournamentMatchVM, read from the game's code, v1.5.7).
            public string Score { get; set; } = "-";
        }

        [StandsFor("SandBox.ViewModelCollection.Tournament.TournamentTeamVM")]
        private sealed class FakeTeam
        {
            // As the game's: every team holds eight places, and the places no fighter fills stay
            // not valid (TournamentTeamVM and TournamentParticipantVM, read from the game's code,
            // v1.5.7).
            public FakeTeam()
            {
                for (int place = 0; place < 8; place++)
                {
                    Participants.Add(new FakeFighter());
                }
            }

            public bool IsValid { get; set; } = true;

            public List<FakeFighter> Participants { get; } = new List<FakeFighter>();

            /// <summary>Seats a fighter in the first empty place, as the game's Initialize does.</summary>
            [OnlyInTheFake]
            public void Seat(string name, bool isMainHero = false)
            {
                FakeFighter place = Participants.Find(fighter => !fighter.IsValid)!;
                place.Name = name;
                place.IsMainHero = isMainHero;
                place.IsValid = true;
            }
        }

        [StandsFor("SandBox.ViewModelCollection.Tournament.TournamentMatchVM")]
        private sealed class FakeMatch
        {
            public FakeTeam Team1 { get; } = new FakeTeam();

            public FakeTeam Team2 { get; } = new FakeTeam();

            public FakeTeam Team3 { get; } = new FakeTeam { IsValid = false };

            public FakeTeam Team4 { get; } = new FakeTeam { IsValid = false };
        }

        [StandsFor("SandBox.ViewModelCollection.Tournament.TournamentVM")]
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

            [OnlyInTheFake]
            public int Bets { get; private set; }

            [OnlyInTheFake]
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

        private static FakeTournament ArenaWithTwoTeams()
        {
            var tournament = new FakeTournament();
            tournament.CurrentMatch.Team1.Seat("Polmarc", isMainHero: true);
            tournament.CurrentMatch.Team1.Seat("Gudra the Shieldmaiden");
            tournament.CurrentMatch.Team2.Seat("Vorios");
            return tournament;
        }

        [Fact]
        public void LobbyReadsPrizeRoundFightersBetAndActions()
        {
            var source = KnownScreens.CreateTournamentSource(ArenaWithTwoTeams(), Log)!;

            Assert.Equal("Prize: Noble Warhorse", source.TextAt(0));
            Assert.Equal("Round 1 of 4", source.TextAt(1));
            // The match to come is not fought yet: the game holds its "-" as the score (round 131).
            Assert.Equal("Team 1: Polmarc, you, score -", source.TextAt(2));
            Assert.Equal("Gudra the Shieldmaiden, score -", source.TextAt(3));
            Assert.Equal("Team 2: Vorios, score -", source.TextAt(4));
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
            var source = KnownScreens.CreateTournamentSource(tournament, Log)!;

            Assert.Equal("10 denars.", source.AdjustAt!(5, +1));
            Assert.Equal(10, tournament.WageredDenars);

            new ListNavigator(source).Activate(5);
            Assert.Equal(1, tournament.Bets);
        }

        [Fact]
        public void TheBetGoesOnWhileHeld() => Assert.Equal(
            new[] { "Bet: 0 of 150 denars, odds 3 : 1, possible winnings 0" },
            RowsThatGoOn(KnownScreens.CreateTournamentSource(ArenaWithTwoTeams(), Log)!));

        [Fact]
        public void TheBetRow_NeverPlacesAZeroWager()
        {
            var tournament = ArenaWithTwoTeams();
            var source = KnownScreens.CreateTournamentSource(tournament, Log)!;

            new ListNavigator(source).Activate(5);

            Assert.Equal(0, tournament.Bets);
        }

        [Fact]
        public void WatchIsDisabledWhileYouCanJoin_AndJoinWhenYouCannot()
        {
            var tournament = ArenaWithTwoTeams();
            var source = KnownScreens.CreateTournamentSource(tournament, Log)!;

            Assert.False(source.IsDisabledAt(6)); // Join
            Assert.True(source.IsDisabledAt(7)); // Watch

            tournament.CanPlayerJoin = false;
            Assert.True(source.IsDisabledAt(6));
            Assert.False(source.IsDisabledAt(7));
        }
    }
}
