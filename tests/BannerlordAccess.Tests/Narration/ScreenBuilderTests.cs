using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Input;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The base of a hand-built screen's tests (round 116): the builder may write no warning
    /// and no error. A builder that reads a name its fake lacks warns and goes on with a
    /// default, and a default can read the same as the fake's value would; so the test fails
    /// on the warning itself. With the fakes held to the game by the contract test, every name
    /// the builder reads is then one the game has. The builder's own debug lines are allowed.
    /// It also reads a built list for the tests, row by row.
    /// </summary>
    public abstract class ScreenBuilderTests : IDisposable
    {
        private readonly FakeLogSink _sink = new FakeLogSink();

        protected ScreenBuilderTests()
        {
            Log = new LogService(_sink);
        }

        protected LogService Log { get; }

        /// <summary>Every row of a list, as the list gives it.</summary>
        protected static string[] Rows(ListSource source) =>
            Enumerable.Range(0, source.Count()).Select(source.TextAt).ToArray();

        /// <summary>Every row of a list as speech gets it: the game's markup and tokens are taken out.</summary>
        protected static string[] Spoken(ListSource source) => Rows(source).Select(TextSanitizer.Sanitize).ToArray();

        /// <summary>
        /// The place of the one row that says this. A test names the row it means, and a row that
        /// comes to stand in front of it changes nothing for the test (round 165).
        /// </summary>
        protected static int RowOf(ListSource source, string words)
        {
            string[] rows = Spoken(source);
            int[] found = Enumerable.Range(0, rows.Length).Where(index => rows[index].Contains(words)).ToArray();
            Assert.True(found.Length == 1, $"{found.Length} rows say \"{words}\":\n{string.Join("\n", rows)}");
            return found[0];
        }

        /// <summary>The list with its cursor on the row that says this.</summary>
        private protected static ListNavigator CursorOn(ListSource source, string words)
        {
            var navigator = new ListNavigator(source);
            Assert.True(navigator.TryFocusIndex(RowOf(source, words)));
            return navigator;
        }

        /// <summary>Space on a row, through the list: what it says; null when the row leaves the saying to what it opened.</summary>
        protected static string? Press(ListSource source, int row)
        {
            ActivationResult result = new ListNavigator(source).Activate(row);
            return result.Activated && !result.Speak ? null : result.Announcement;
        }

        /// <summary>The marks of every row of a list.</summary>
        protected static RowMarks[] Marks(ListSource source) =>
            Enumerable.Range(0, source.Count()).Select(index => source.MarksAt!(index)).ToArray();

        /// <summary>The rows on which Left and Right go on while they are held (round 149): amounts and sliders.</summary>
        protected static string[] RowsThatGoOn(ListSource source)
        {
            string[] rows = Spoken(source);
            return Marks(source)
                .Select((marks, index) => (marks, index))
                .Where(row => (row.marks & RowMarks.Scale) != 0)
                .Select(row => rows[row.index])
                .ToArray();
        }

        /// <summary>
        /// The cursor follows its row by the row's identity (PanelRow.Identity). Where one row
        /// of a list has one, every row has, the headings and the buttons too, and no two may be
        /// taken for each other: a row without one is told by its place alone.
        /// </summary>
        protected static void AssertEveryRowHasAnIdentityOfItsOwn(ListSource source)
        {
            object?[] identities = source.Identities!()!.ToArray();
            Assert.Equal(source.Count(), identities.Length);
            Assert.DoesNotContain(null, identities);
            Assert.Equal(identities.Length, identities.Distinct().Count());
        }

        /// <summary>
        /// A registered screen as a player meets it (round 147): up in the real coordinator, over
        /// the fake that stands for its view model.
        /// </summary>
        private protected sealed class ScreenInPlay
        {
            private readonly FakeScreenReader _screenReader = new FakeScreenReader();
            private readonly FakeMovieButtons _buttons = new FakeMovieButtons();
            private readonly object _viewModel;

            /// <param name="others">The screens that can come up beside it or over it. Left out, none can.</param>
            /// <param name="buttons">The buttons of the screen's movie, where they do more than keep the record of a click.</param>
            public ScreenInPlay(
                ScreenDescriptor screen, object viewModel, LogService log, ScreenDescriptorRegistry? others = null, IMovieButtons? buttons = null)
            {
                ScreenDescriptorRegistry registry = others ?? new ScreenDescriptorRegistry();
                registry.Register(viewModel.GetType().FullName!, screen);
                _viewModel = viewModel;
                // The game's jump to a page is refused with the link itself, so Ctrl plus Period
                // says which page it would have been. The filter in front of the game's keys is in
                // place, as it is in the game.
                Keys = new NarrationCoordinator(
                    _screenReader, registry, log, openEncyclopediaLink: link => link, openTheGamesMenu: () => ++MenusOpened > 0,
                    keepsKeysFromTheGame: () => true);
                Keys.OnMovieLoaded("the screen", viewModel, buttons: buttons ?? _buttons);
                Opening = _screenReader.Announced.Select(line => line.Text).ToArray();
            }

            public NarrationCoordinator Keys { get; }

            /// <summary>The buttons of the screen's movie on which the game's record of a click was left (ScreenDescriptor.PopupButton), in order.</summary>
            public IReadOnlyList<string> ClicksLeftOn => _buttons.ClicksLeftOn;

            /// <summary>What the screen said as it opened.</summary>
            public string[] Opening { get; }

            /// <summary>How often the game's menu was opened over the screen, as an Escape of the mod's can do (ScreenEscape).</summary>
            public int MenusOpened { get; private set; }

            /// <summary>The game tells of a change, on the screen's view model or on one of the parts it is made of.</summary>
            public void Report(string property) => Keys.OnViewModelPropertyChanged(_viewModel, property);

            /// <summary>Everything said during this, and at the frame's upkeep after it.</summary>
            public string[] Said(Action action)
            {
                int before = _screenReader.Announced.Count;
                action();
                Keys.Tick();
                return _screenReader.Announced.Skip(before).Select(line => line.Text).ToArray();
            }

            /// <summary>Everything said at Enter, pressed and let go.</summary>
            public string[] SaidAtEnter() => Said(() =>
            {
                Keys.NoteEnterPressed();
                Keys.NoteEnterReleased();
            });

            /// <summary>Everything said at Escape, pressed and let go, where the screen has one of the mod's.</summary>
            public string[] SaidAtEscape() => Said(() =>
            {
                Keys.NoteEscapeWentDown();
                Assert.True(Keys.NoteEscapeReleasedOn(_viewModel), "The key is the game's here.");
            });

            /// <summary>Everything said at a key, pressed while others are held, through the mod's own key table.</summary>
            public string[] SaidAt(Key key, params Key[] held) => Said(() =>
            {
                var keyboard = new FakeInputSource();
                keyboard.Hold(held);
                keyboard.Press(key);
                KeyTables.Navigation(Keys, keyboard).Tick(1f / 60f);
            });

            /// <summary>Down, until the cursor stands on a row that says this, and what was said there.</summary>
            public string GoTo(string words) => DownTo(said => said.Contains(words), words);

            /// <summary>The same for the row that begins so, where others before it say the words too.</summary>
            public string GoToTheRow(string start) => DownTo(said => said.StartsWith(start, StringComparison.Ordinal), start);

            private string DownTo(Func<string, bool> isThere, string words)
            {
                for (int step = 0; step < 60; step++)
                {
                    string said = string.Join(" ", SaidAt(Key.Down));
                    if (isThere(said))
                    {
                        return said;
                    }
                }

                throw new InvalidOperationException($"The cursor never came to \"{words}\".");
            }

            /// <summary>
            /// Everything said while the game runs a method of the view model's, for its own key
            /// or button, with the patch over it (Hooks/HarmonyPatches/BulkMovePatch.cs).
            /// </summary>
            public string[] SaidAtTheGames(string method) => Said(() =>
            {
                Action? sayWhatMoved = Keys.WatchBulkMove(_viewModel, method);
                _viewModel.GetType().GetMethod(method)!.Invoke(_viewModel, null);
                sayWhatMoved?.Invoke();
            });
        }

        /// <summary>
        /// The warnings the builder wrote so far, taken out of the log, for a test whose case is
        /// one the builder has to warn about. A warning left in the log still fails the test.
        /// </summary>
        protected string[] TakeWarnings() => Take(LogLevel.Warning);

        /// <summary>The errors it wrote so far, taken out the same way: for a test in which a read fails.</summary>
        protected string[] TakeErrors() => Take(LogLevel.Error);

        /// <summary>The log's lines that begin so, in order. They stay in it.</summary>
        protected string[] Logged(string beginning) => _sink.Entries
            .Select(entry => entry.Message)
            .Where(line => line.StartsWith(beginning, StringComparison.Ordinal))
            .ToArray();

        private string[] Take(LogLevel level)
        {
            string[] lines = _sink.Entries
                .Where(entry => entry.Level == level)
                .Select(entry => entry.Message)
                .ToArray();
            _sink.Entries.RemoveAll(entry => entry.Level == level);
            return lines;
        }

        public void Dispose()
        {
            Problems.AssertNone(_sink.Entries
                .Where(entry => entry.Level >= LogLevel.Warning)
                .Select(entry => $"The builder wrote to the log: {entry.Level}, {entry.Message}"));
            GC.SuppressFinalize(this);
        }
    }
}
