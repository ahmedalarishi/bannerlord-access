using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Round 94 (the user's ask, from the field log: walking presses from a board
    /// game seat that moved nowhere): a movement key pressed while seated says so. The
    /// game locks a seated player in place and only F (or the crouch key) stands them
    /// up; nothing told a blind player why W did nothing.
    /// </summary>
    public class SeatedMoveNoticeTests
    {
        [Fact]
        public void AMovementKeyPressedWhileSeatedSpeaksOnce_UntilPressedAgain()
        {
            var notice = new SeatedMoveNotice();

            Assert.True(notice.ShouldSpeak(seated: true, movementInput: true));
            Assert.False(notice.ShouldSpeak(seated: true, movementInput: true));
            Assert.False(notice.ShouldSpeak(seated: true, movementInput: true));

            Assert.False(notice.ShouldSpeak(seated: true, movementInput: false));
            Assert.True(notice.ShouldSpeak(seated: true, movementInput: true));
        }

        [Fact]
        public void StandingAndWalkingSaysNothing()
        {
            var notice = new SeatedMoveNotice();

            Assert.False(notice.ShouldSpeak(seated: false, movementInput: true));
            Assert.False(notice.ShouldSpeak(seated: false, movementInput: false));
            Assert.False(notice.ShouldSpeak(seated: true, movementInput: false));
        }

        /// <summary>A key already held when the player sat down is not a new press.</summary>
        [Fact]
        public void AKeyHeldSinceBeforeSittingIsNotANewPress()
        {
            var notice = new SeatedMoveNotice();
            notice.ShouldSpeak(seated: false, movementInput: true);

            Assert.False(notice.ShouldSpeak(seated: true, movementInput: true));

            notice.ShouldSpeak(seated: true, movementInput: false);
            Assert.True(notice.ShouldSpeak(seated: true, movementInput: true));
        }

        [Fact]
        public void TheLineSaysWhatStandsThePlayerUp()
        {
            Assert.Equal("You are sitting. F stands you up.", SeatedMoveNotice.Line);
        }
    }
}
