using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Who of a scene's people is listed at all (round 145): everyone but an arena's
    /// spectators, and a spectator only by all three of the game's marks.
    /// </summary>
    public class ListedPeopleTests
    {
        /// <summary>
        /// Round 145, the owner's word: an arena's spectators are left out of the lists, of
        /// a sweep and of pulses. Read from the game's code (v1.5.7): they are made on no
        /// team, nobody controls them, and they are put into an action of their own. All
        /// three have to hold: hiding someone a player could walk to is the worse mistake.
        /// </summary>
        [Fact]
        public void ASpectatorIsOnNoTeam_ControlledByNobody_AndInTheSpectatorsAction()
        {
            Assert.True(ListedPeople.IsSpectator(hasTeam: false, isControlled: false, inSpectatorsAction: true));
        }

        [Theory]
        [InlineData(true, false, true)]  // on a team
        [InlineData(false, true, true)]  // someone the game or a player controls
        [InlineData(false, false, false)] // standing still for another reason
        [InlineData(true, true, false)]
        public void WhoeverLacksOneOfTheThreeIsNoSpectator(bool hasTeam, bool isControlled, bool inSpectatorsAction)
        {
            Assert.False(ListedPeople.IsSpectator(hasTeam, isControlled, inSpectatorsAction));
        }

        [Fact]
        public void ASpectatorIsNotListed_AndEveryoneElseIs()
        {
            Assert.False(ListedPeople.Lists(isSpectator: true));
            Assert.True(ListedPeople.Lists(isSpectator: false));
        }
    }
}
