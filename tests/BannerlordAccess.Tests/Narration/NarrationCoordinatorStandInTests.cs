using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// One view model of the game's can serve more than one thing (round 149): its dialog for
    /// a text asks for a name, and is the mod's console too. A declaration then names others
    /// that stand in for it, and which of them holds is asked as the screen comes up.
    /// </summary>
    public class NarrationCoordinatorStandInTests
    {
        private sealed class ADialog
        {
            public string Title { get; set; } = "Name your clan";

            public string Text { get; set; } = string.Empty;
        }

        private sealed class AMenu
        {
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeLogSink _log = new FakeLogSink();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly ScreenDescriptor _console = new ScreenDescriptor("Console") { AttachHint = "Type a command.", TextEchoProperty = "Text" };
        private readonly NarrationCoordinator _coordinator;
        private Func<object, bool> _isTheConsole = dialog => ((ADialog)dialog).Title == "Console";

        public NarrationCoordinatorStandInTests()
        {
            _registry.Register(typeof(ADialog).FullName!, new ScreenDescriptor("Dialog")
            {
                AnnounceProperties = new[] { "Title" },
                TextEchoProperty = "Text",
                StandIns = new[]
                {
                    ((Func<object, LogService, bool>)((dialog, log) => false), new ScreenDescriptor("Never")),
                    ((dialog, log) => _isTheConsole(dialog), _console),
                    ((dialog, log) => _isTheConsole(dialog), new ScreenDescriptor("Holds too, and stands behind")),
                },
            });
            _registry.Register(typeof(AMenu).FullName!, new ScreenDescriptor("Menu"));
            _coordinator = new NarrationCoordinator(_reader, _registry, new LogService(_log));
        }

        private string Last => _reader.Announced.Last().Text;

        private ADialog Open(string title)
        {
            var dialog = new ADialog { Title = title };
            _coordinator.OnMovieLoaded("TextQueryPopup", dialog);
            _coordinator.Tick();
            return dialog;
        }

        [Fact]
        public void Where_none_holds_the_declaration_speaks_for_itself()
        {
            Open("Name your clan");

            Assert.Equal("Dialog. Name your clan", Last);
        }

        [Fact]
        public void The_first_that_holds_takes_its_place()
        {
            Open("Console");

            Assert.Equal("Console. Type a command.", Last);
            Assert.Contains(_log.Entries, entry => entry.Message.StartsWith("Screen narration attached: 'Console'", StringComparison.Ordinal));
        }

        /// <summary>The game keeps one view model for all its text dialogs: what the last one was says nothing about the next.</summary>
        [Fact]
        public void It_is_asked_anew_each_time_the_screen_comes_up_and_not_in_between()
        {
            ADialog dialog = Open("Console");
            dialog.Title = "Name your clan";
            Assert.Same(dialog, _coordinator.InFront(_console));

            _coordinator.OnMovieReleased(dialog);
            _coordinator.OnMovieLoaded("TextQueryPopup", dialog);

            Assert.Equal("Dialog. Name your clan", Last);
            Assert.Null(_coordinator.InFront(_console));
        }

        [Fact]
        public void A_question_that_fails_is_logged_and_the_declaration_holds()
        {
            _isTheConsole = dialog => throw new InvalidOperationException("no title");

            Open("Console");

            Assert.Equal("Dialog. Console", Last);
            Assert.Contains(_log.Entries, entry => entry.Level == LogLevel.Error);
        }

        [Fact]
        public void In_front_means_up_and_nothing_over_it()
        {
            Assert.Null(_coordinator.InFront(_console));
            ADialog dialog = Open("Console");
            Assert.Same(dialog, _coordinator.InFront(_console));

            var menu = new AMenu();
            _coordinator.OnMovieLoaded("Menu", menu);
            Assert.Null(_coordinator.InFront(_console));

            _coordinator.OnMovieReleased(menu);
            Assert.Same(dialog, _coordinator.InFront(_console));

            _coordinator.OnMovieReleased(dialog);
            Assert.Null(_coordinator.InFront(_console));
        }

        /// <summary>The layer can go without a word to the mod, at a load for example.</summary>
        [Fact]
        public void A_screen_that_is_gone_is_not_in_front()
        {
            var dialog = new ADialog { Title = "Console" };
            bool isThere = true;
            _coordinator.OnMovieLoaded("TextQueryPopup", dialog, () => isThere, () => isThere);
            Assert.Same(dialog, _coordinator.InFront(_console));

            isThere = false;

            Assert.Null(_coordinator.InFront(_console));
        }

        [Fact]
        public void What_the_mod_writes_into_the_field_is_not_echoed_and_the_next_letter_is()
        {
            ADialog dialog = Open("Console");
            int before = _reader.Announced.Count;

            _coordinator.WriteIntoTheField("campaign.show");
            _coordinator.OnViewModelPropertyChanged(dialog, "Text");
            _coordinator.Tick();

            Assert.Equal("campaign.show", dialog.Text);
            Assert.Equal(before, _reader.Announced.Count);

            dialog.Text = "campaign.show_";
            _coordinator.OnViewModelPropertyChanged(dialog, "Text");
            Assert.Equal("underscore", Last);
        }

        [Fact]
        public void Without_a_field_in_front_there_is_nothing_to_write_into()
        {
            _coordinator.WriteIntoTheField("campaign.show");
            _coordinator.OnMovieLoaded("Menu", new AMenu());
            _coordinator.WriteIntoTheField("campaign.show");

            Assert.DoesNotContain(_log.Entries, entry => entry.Level >= LogLevel.Warning);
        }
    }
}
