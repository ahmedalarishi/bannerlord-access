using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Starting in first person, an option that is on by default (rounds 110 and 174). The game
    /// begins every launch in third person and has no option for it. With the mod's
    /// option on, the mod switches once: at the start of the first scene of a session, as
    /// soon as the game would let the view be switched. After that the view is the
    /// player's, by the game's own key, for the rest of the session.
    /// </summary>
    public class FirstPersonStartTests
    {
        [Fact]
        public void WithTheOptionOff_ItNeverSwitches()
        {
            var start = new FirstPersonStart();
            start.BeginScene();

            Assert.False(start.ShouldSwitchNow(optionOn: false, viewCanChange: true));
            start.BeginScene();
            Assert.False(start.ShouldSwitchNow(optionOn: false, viewCanChange: true));
        }

        [Fact]
        public void WithTheOptionOn_ItSwitchesOnce_AtTheStartOfTheSessionsFirstScene()
        {
            var start = new FirstPersonStart();
            start.BeginScene();

            Assert.True(start.ShouldSwitchNow(optionOn: true, viewCanChange: true));
            Assert.False(start.ShouldSwitchNow(optionOn: true, viewCanChange: true));

            // A later scene of the same session: the view is the player's by now.
            start.BeginScene();
            Assert.False(start.ShouldSwitchNow(optionOn: true, viewCanChange: true));
        }

        [Fact]
        public void WhileTheGameWouldNotLetTheViewBeSwitched_ItWaits()
        {
            // A battle begins with its deployment, where the game's own key does nothing.
            var start = new FirstPersonStart();
            start.BeginScene();

            Assert.False(start.ShouldSwitchNow(optionOn: true, viewCanChange: false));
            Assert.False(start.ShouldSwitchNow(optionOn: true, viewCanChange: false));
            Assert.True(start.ShouldSwitchNow(optionOn: true, viewCanChange: true));
        }

        [Fact]
        public void SwitchedOnInTheMiddleOfAScene_ItTakesHoldInTheNextScene()
        {
            var start = new FirstPersonStart();
            start.BeginScene();
            Assert.False(start.ShouldSwitchNow(optionOn: false, viewCanChange: true)); // the scene began with it off

            Assert.False(start.ShouldSwitchNow(optionOn: true, viewCanChange: true));  // switched on in the options

            start.BeginScene();
            Assert.True(start.ShouldSwitchNow(optionOn: true, viewCanChange: true));
        }

        [Fact]
        public void ItWaitsOnlyFromASceneBeginningUntilItsStartIsDecided()
        {
            // Asked on every frame of a scene: once the start is decided there is nothing left to ask.
            var start = new FirstPersonStart();
            Assert.False(start.IsWaiting); // no scene yet

            start.BeginScene();
            Assert.True(start.IsWaiting);

            start.ShouldSwitchNow(optionOn: true, viewCanChange: false);
            Assert.True(start.IsWaiting); // a deployment: still to be decided

            start.ShouldSwitchNow(optionOn: true, viewCanChange: true);
            Assert.False(start.IsWaiting);
        }

        [Fact]
        public void AScenePassedOverWithTheOptionOff_DoesNotUseUpTheSwitch()
        {
            var start = new FirstPersonStart();
            start.BeginScene();
            start.ShouldSwitchNow(optionOn: false, viewCanChange: true);
            start.BeginScene();
            start.ShouldSwitchNow(optionOn: false, viewCanChange: true);

            start.BeginScene();
            Assert.True(start.ShouldSwitchNow(optionOn: true, viewCanChange: true));
        }

        [Fact]
        public void ASceneForOneTalk_IsPassedOver_AndDoesNotUseUpTheSwitch()
        {
            // Round 147. The game shows such a scene in first person by itself and puts the old
            // view back with the talk's end (ConversationMissionLogic, read from the game's code,
            // v1.5.7). The tavern that came after a talk from the clan screen then stayed in third.
            var start = new FirstPersonStart();
            start.BeginScene();
            Assert.True(start.IsWaiting); // left before its start was decided, as from a deployment

            start.BeginScene(forOneTalk: true);
            Assert.False(start.IsWaiting);
            Assert.False(start.ShouldSwitchNow(optionOn: true, viewCanChange: true));

            start.BeginScene();
            Assert.True(start.ShouldSwitchNow(optionOn: true, viewCanChange: true));
        }
    }
}
