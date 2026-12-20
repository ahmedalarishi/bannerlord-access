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

        /// <summary>
        /// Round 156, the owner's word: whoever the game's name markers name, the markers a
        /// sighted player sees when they hold Alt, is listed at any distance; everyone else
        /// within 75 meters, as before. Read from the game's code and files (v1.5.7): the game
        /// seats a prisoner lord only at a prisoners' spot, and Poros's dungeon has eleven of
        /// them, 85 to 202 meters from its door. The brackets there found only guards.
        /// </summary>
        [Theory]
        [InlineData(0.0, false, true)]
        [InlineData(30.0, false, true)]
        [InlineData(75.0, false, true)] // the edge is in, as it was
        [InlineData(75.5, false, false)]
        [InlineData(202.0, false, false)]
        [InlineData(30.0, true, true)]
        [InlineData(202.0, true, true)] // the farthest prisoners' spot of Poros's dungeon
        [InlineData(5000.0, true, true)]
        public void ThoseTheGameNamesAreListedAtAnyDistance_OthersWithin75Meters(double meters, bool namedByTheGame, bool listed)
        {
            Assert.Equal(listed, ListedPeople.InReach(meters * meters, namedByTheGame));
        }
    }
}
