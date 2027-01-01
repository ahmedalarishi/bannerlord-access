using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 96: what the game's event log shows once T, Y or Enter opens it in full
    /// (MPChatVM over the single-player prefab SPChatLog): the "Combat Log" checkbox above
    /// the messages, then the message history (MPChatLineVM.ChatLine), which a sighted
    /// player reads from the bottom up, so the newest message comes first here. One test
    /// hears the checkbox in German, so the class runs with the tests that set the language.
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class EventLogSourceTests : ScreenBuilderTests
    {
        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.Multiplayer.MPChatLineVM")]
        private sealed class FakeLine
        {
            public FakeLine(string chatLine)
            {
                ChatLine = chatLine;
            }

            public string ChatLine { get; }
        }

        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.Multiplayer.MPChatVM")]
        private sealed class FakeEventLog
        {
            public bool IsTypingText { get; set; } = true;

            public bool IncludeCombatLog { get; set; }

            public string ToggleCombatLogText { get; set; } = "Combat Log";

            public List<FakeLine> MessageHistory { get; } = new List<FakeLine>();

            public void ToggleIncludeCombatLog() => IncludeCombatLog = !IncludeCombatLog;
        }

        private readonly FakeEventLog _eventLog = new FakeEventLog();

        private ListSource Source() => KnownScreens.CreateEventLogSource(_eventLog, Log)!;

        [Fact]
        public void TheCheckboxComesFirst_ThenTheMessagesNewestFirst()
        {
            _eventLog.MessageHistory.Add(new FakeLine("You paid 100."));
            _eventLog.MessageHistory.Add(new FakeLine("Polmarc gained 12 renown."));
            ListSource source = Source();

            Assert.Equal(3, source.Count());
            Assert.Equal("Combat Log: off", source.TextAt(0));
            Assert.Equal("Polmarc gained 12 renown.", source.TextAt(1));
            Assert.Equal("You paid 100.", source.TextAt(2));
        }

        [Fact]
        public void SpaceOnTheCheckboxFlipsItThroughTheGamesOwnToggle_AndSaysTheNewState()
        {
            ListSource source = Source();

            Assert.Equal("Combat Log: on", Press(source, 0));
            Assert.True(_eventLog.IncludeCombatLog);
            Assert.Equal("Combat Log: on", source.TextAt(0));

            Assert.Equal("Combat Log: off", Press(source, 0));
            Assert.False(_eventLog.IncludeCombatLog);
        }

        /// <summary>
        /// The translation's second family (round 131): in German the checkbox's state is
        /// German, as on the options screen. Its name is the game's.
        /// </summary>
        [Fact]
        public void InGerman_TheCheckboxSaysItsStateInGerman()
        {
            _eventLog.ToggleCombatLogText = "Kampfprotokoll";
            ListSource source = Source();

            using (SpokenLanguage.German())
            {
                Assert.Equal("Kampfprotokoll: aus", source.TextAt(0));
                Assert.Equal("Kampfprotokoll: ein", Press(source, 0));
            }
        }

        [Fact]
        public void AMessageHasNothingToActivate_AndSaysSo()
        {
            _eventLog.MessageHistory.Add(new FakeLine("Time is paused."));
            ListSource source = Source();

            Assert.Null(source.ActivationRefusalAt!(0)); // the checkbox acts
            Assert.Equal("No action here.", source.ActivationRefusalAt!(1));
        }

        [Fact]
        public void TheListFollowsTheLiveHistory()
        {
            ListSource source = Source();
            Assert.Equal(1, source.Count());

            _eventLog.MessageHistory.Add(new FakeLine("Time is paused."));

            Assert.Equal(2, source.Count());
            Assert.Equal("Time is paused.", source.TextAt(1));
        }

        /// <summary>
        /// The game adds a message as it comes, also while the log is open (MPChatVM.Tick, read from
        /// the game's code, v1.5.7), and here the newest stands on top. The cursor stays on its
        /// message, so Down goes on to the one before it and says none twice (round 179).
        /// </summary>
        [Fact]
        public void AMessageThatComesWhileOneIsRead_LeavesTheCursorOnItsMessage()
        {
            _eventLog.MessageHistory.Add(new FakeLine("You paid 100."));
            _eventLog.MessageHistory.Add(new FakeLine("Polmarc gained 12 renown."));
            _eventLog.MessageHistory.Add(new FakeLine("Time is paused."));
            ListNavigator navigator = CursorOn(Source(), "Polmarc gained 12 renown.");

            _eventLog.MessageHistory.Add(new FakeLine("You paid 100."));

            Assert.Equal("You paid 100. 5 of 5", navigator.MoveNext());
            Assert.Equal("Polmarc gained 12 renown. 4 of 5", navigator.MovePrevious());
        }

        [Fact]
        public void EveryRow_HasAnIdentityOfItsOwn()
        {
            _eventLog.MessageHistory.Add(new FakeLine("You paid 100."));
            _eventLog.MessageHistory.Add(new FakeLine("You paid 100."));

            AssertEveryRowHasAnIdentityOfItsOwn(Source());
        }

        /// <summary>The prefab shows the checkbox only while the view model's typing flag is up.</summary>
        [Fact]
        public void WithoutTheCheckboxOnScreen_OnlyTheMessagesAreListed()
        {
            _eventLog.IsTypingText = false;
            _eventLog.MessageHistory.Add(new FakeLine("Time is paused."));
            ListSource source = Source();

            Assert.Equal(1, source.Count());
            Assert.Equal("Time is paused.", source.TextAt(0));
        }
    }
}
