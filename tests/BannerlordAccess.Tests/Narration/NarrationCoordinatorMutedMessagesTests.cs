using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 94 (the user's go-ahead, from their own board game: "Moved to B2.", then the
    /// game's "Your opponent moves a pawn." beside the mod's "Opponent moved from A2 to
    /// A1."): a screen may name the game's message-log texts it already says in its own
    /// words, and the message-log narration leaves exactly those lines unspoken while
    /// the screen is up. Every other line, and every line once the screen is gone,
    /// speaks as before.
    /// </summary>
    public class NarrationCoordinatorMutedMessagesTests
    {
        private sealed class FakeBoardScreen
        {
            public string TurnOwnerText { get; set; } = "Your Turn";
        }

        private static readonly Dictionary<string, string> GameTexts = new Dictionary<string, string>
        {
            ["str_boardgame_move_piece_player"] = "You move a pawn.",
            ["str_boardgame_move_piece_opponent"] = "Your opponent moves a pawn.",
        };

        private static string? Resolve(string id) => GameTexts.TryGetValue(id, out string text) ? text : null;

        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateCoordinator(IReadOnlyList<string> muted)
        {
            _registry.Register(typeof(FakeBoardScreen).FullName!, new ScreenDescriptor("Board game")
            {
                AnnounceProperties = new[] { "TurnOwnerText" },
                MutedMessageTextIds = muted,
            });
            return new NarrationCoordinator(new FakeScreenReader(), _registry, new LogService(new FakeLogSink()));
        }

        [Fact]
        public void WhileTheScreenIsUp_ItsOwnLinesAreMuted_AndOthersAreNot()
        {
            NarrationCoordinator coordinator = CreateCoordinator(BoardGameNarration.MoveMessageTextIds);
            coordinator.OnMovieLoaded("BoardGame", new FakeBoardScreen());

            Assert.True(coordinator.IsMessageMuted("You move a pawn.", Resolve));
            Assert.True(coordinator.IsMessageMuted(" Your opponent moves a pawn. ", Resolve));
            Assert.False(coordinator.IsMessageMuted("You roll a 3.", Resolve));
            Assert.False(coordinator.IsMessageMuted("You move a pawn. Twice.", Resolve));
            Assert.False(coordinator.IsMessageMuted(null, Resolve));
        }

        [Fact]
        public void WithoutTheScreen_NothingIsMuted()
        {
            NarrationCoordinator coordinator = CreateCoordinator(BoardGameNarration.MoveMessageTextIds);

            Assert.False(coordinator.IsMessageMuted("You move a pawn.", Resolve));

            var screen = new FakeBoardScreen();
            coordinator.OnMovieLoaded("BoardGame", screen);
            coordinator.OnMovieReleased(screen);
            Assert.False(coordinator.IsMessageMuted("You move a pawn.", Resolve));
        }

        [Fact]
        public void AScreenThatNamesNoTexts_MutesNothing()
        {
            NarrationCoordinator coordinator = CreateCoordinator(new string[0]);
            coordinator.OnMovieLoaded("BoardGame", new FakeBoardScreen());

            Assert.False(coordinator.IsMessageMuted("You move a pawn.", Resolve));
        }

        /// <summary>A text the game cannot resolve, or a resolver that throws, mutes nothing: the line speaks.</summary>
        [Fact]
        public void AnUnresolvedTextMutesNothing()
        {
            NarrationCoordinator coordinator = CreateCoordinator(new[] { "str_missing" });
            coordinator.OnMovieLoaded("BoardGame", new FakeBoardScreen());

            Assert.False(coordinator.IsMessageMuted("You move a pawn.", Resolve));
            Assert.False(coordinator.IsMessageMuted("You move a pawn.", _ => throw new System.InvalidOperationException()));
        }
    }
}
