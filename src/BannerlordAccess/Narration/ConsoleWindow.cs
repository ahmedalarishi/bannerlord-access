using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The mod's console (round 149, the owner's choice), in the place of the engine's own
    /// window, which no screen reader sees into. It is the game's dialog for a text: the
    /// dialog's field takes the typing, with the mod's echo, and its text holds what was said
    /// last, for whoever reads the screen. A command is run and its answer read, earlier
    /// commands come back, and what is typed can be completed.
    ///
    /// Whether it is up is asked of the narration, and never remembered: the game closes its
    /// dialogs by itself too, and another can come up over this one.
    /// </summary>
    internal sealed class ConsoleWindow
    {
        internal const string ScreenName = "Console";

        /// <summary>In the engine's own window this command closes the window. Run from here it would open that one.</summary>
        private const string CloseCommand = "close";

        private const string Label = "PopUpLabel";
        private const string Field = "InputText";

        /// <summary>How the game's dialog for a text speaks while it is the console.</summary>
        internal static readonly ScreenDescriptor Declaration = new ScreenDescriptor(ScreenName)
        {
            AnnounceProperties = new[] { Label, Field },
            TextEchoProperty = Field,
            HasItsOwnKeys = true,
        };

        private readonly IConsoleGame _game;
        private readonly NarrationCoordinator _narration;
        private readonly IScreenReaderService _screenReader;
        private readonly LogService _log;
        private readonly Func<string?> _inTheWay;
        private readonly ConsoleSession _session = new ConsoleSession();
        private string _saidLast = string.Empty;

        /// <param name="game">The game's commands, and its dialog.</param>
        /// <param name="narration">What knows the screen in front, and writes into its field without an echo.</param>
        /// <param name="screenReader">Where the answers go.</param>
        /// <param name="log">Where each command is noted, and each failure.</param>
        /// <param name="inTheWay">Why the console cannot open now, as a sentence; null where nothing is in the way.</param>
        internal ConsoleWindow(
            IConsoleGame game, NarrationCoordinator narration, IScreenReaderService screenReader, LogService log, Func<string?> inTheWay)
        {
            _game = game ?? throw new ArgumentNullException(nameof(game));
            _narration = narration ?? throw new ArgumentNullException(nameof(narration));
            _screenReader = screenReader ?? throw new ArgumentNullException(nameof(screenReader));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _inTheWay = inTheWay ?? throw new ArgumentNullException(nameof(inTheWay));
        }

        /// <summary>Whether the console is the screen in front.</summary>
        internal bool IsUp => Window != null;

        private object? Window => _narration.InFront(Declaration);

        /// <summary>Whether a dialog for a text that comes up is the console: its text is then the mod's own.</summary>
        internal static bool IsIn(object dialog, LogService log) =>
            ReflectionAccess.ReadProperty<string>(dialog, Label, log) == ConsoleWords.Usage;

        /// <summary>The console's key: opens it, closes it, or says what is in the way.</summary>
        internal void Toggle()
        {
            if (IsUp)
            {
                Close();
                return;
            }

            string? refusal = _inTheWay() ?? (_game.HasADialogUp ? ScreenRefusals.ADialogIsUp : null);
            if (refusal != null)
            {
                _screenReader.Announce(refusal, AnnouncementPriority.Interrupt);
                return;
            }

            _game.OpenTheWindow(ScreenName, ConsoleWords.Usage, SayItIsClosed);
            if (!_game.HasADialogUp)
            {
                _log.Info("The game brought up no dialog for the console.");
                _screenReader.Announce(ScreenRefusals.CannotOpenNow("The console"), AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>
        /// Runs what is typed. What was still being read is cut off before, and the answer
        /// waits behind what the game says because of the command. A group of commands is none
        /// to run: it goes into that one.
        /// </summary>
        internal void Run()
        {
            object? window = Window;
            if (window == null)
            {
                return;
            }

            string command = TextIn(window).Trim();
            if (command.Length == 0)
            {
                Say(ConsoleWords.NothingTyped);
                return;
            }

            if (NameOf(command).Equals(CloseCommand, StringComparison.OrdinalIgnoreCase))
            {
                Close();
                return;
            }

            if (_session.GoInto(command, _game.WhatFits) is { } first)
            {
                Show(first);
                return;
            }

            _narration.WriteIntoTheField(string.Empty);
            _screenReader.Stop();
            _log.Info($"Console command: {command}");
            Say(_session.Ran(command, Answer(command)), AnnouncementPriority.Again, shownAfter: ConsoleWords.Command(command));
        }

        /// <summary>Brings the command before or after the one in the field into it.</summary>
        /// <param name="direction">-1 for the one before, 1 for the one after.</param>
        /// <param name="goesOn">Whether the key is held: at the end it then falls silent, where a press reads the same again.</param>
        /// <returns>Whether there was one.</returns>
        internal bool OtherCommand(int direction, bool goesOn = false)
        {
            object? window = Window;
            if (window == null)
            {
                return false;
            }

            string inTheField = TextIn(window);
            string? command = _session.OtherCommand(direction, inTheField);
            if (command != null)
            {
                _narration.WriteIntoTheField(command);
                Say(command.Length == 0 ? ConsoleWords.NothingTyped : command);
                return true;
            }

            if (!goesOn)
            {
                Say(direction < 0 && !_session.HasCommands ? ConsoleWords.NoEarlierCommand
                    : inTheField.Length == 0 ? ConsoleWords.NothingTyped
                    : inTheField);
            }

            return false;
        }

        /// <summary>Reads the line of the answers before or after the one that was read last.</summary>
        /// <param name="direction">-1 for the one before, 1 for the one after.</param>
        /// <param name="goesOn">Whether the key is held: at the end it then falls silent, where a press reads the same again.</param>
        /// <returns>Whether there was one.</returns>
        internal bool OtherLine(int direction, bool goesOn = false)
        {
            if (!IsUp)
            {
                return false;
            }

            string? line = _session.OtherLine(direction);
            if (line != null || !goesOn)
            {
                Say(line ?? _session.Line ?? ConsoleWords.NoLines);
            }

            return line != null;
        }

        /// <summary>Completes what is typed to the next group or command that fits it, or to the one before.</summary>
        /// <returns>Whether there is another one to go on to.</returns>
        internal bool Complete(int direction)
        {
            object? window = Window;
            if (window == null)
            {
                return false;
            }

            string inTheField = TextIn(window);
            (string Command, int Place, int Count)? found = _session.Complete(direction, inTheField, _game.WhatFits);
            if (found == null)
            {
                Say(ConsoleWords.NothingFits(inTheField));
                return false;
            }

            Show(found.Value);
            return found.Value.Count > 1;
        }

        private void Show((string Command, int Place, int Count) completion)
        {
            _narration.WriteIntoTheField(completion.Command);
            Say(ConsoleWords.Completed(completion.Command, completion.Place, completion.Count));
        }

        /// <summary>Says once more what was said last: a key that was held is up, and its repeats cut that off.</summary>
        internal void SayAgain()
        {
            if (IsUp)
            {
                _screenReader.Announce(_saidLast, AnnouncementPriority.Interrupt);
            }
        }

        private void Close()
        {
            _game.CloseTheWindow();
            SayItIsClosed();
        }

        private void SayItIsClosed() => _screenReader.Announce(ConsoleWords.Closed, AnnouncementPriority.Interrupt);

        /// <summary>
        /// The engine has no catch around a command: without this one, an error in it would end the
        /// game. The command goes by the name the engine has for it, since the game's table of its
        /// own commands, which is asked behind this, tells capital letters from small ones.
        /// </summary>
        private string? Answer(string command)
        {
            try
            {
                string typed = NameOf(command);
                string name = _game.WhatFits(typed).FirstOrDefault(fits => fits.Equals(typed, StringComparison.OrdinalIgnoreCase)) ?? typed;
                return _game.Run(name + command.Substring(typed.Length));
            }
            catch (Exception exception)
            {
                _log.Error($"The console command '{command}' failed.", exception);
                return ConsoleWords.Failed;
            }
        }

        private static string NameOf(string command) => command.Split(' ')[0];

        private string TextIn(object window) => ReflectionAccess.ReadProperty<string>(window, Field, _log) ?? string.Empty;

        /// <summary>Says a line, and shows it in the window, where that is still up. The game takes the signs of its markup out of both, so they are brackets here.</summary>
        /// <param name="line">What is said.</param>
        /// <param name="priority">How it stands to what is being said.</param>
        /// <param name="shownAfter">What stands before it in the window, and is not said.</param>
        private void Say(string line, AnnouncementPriority priority = AnnouncementPriority.Interrupt, string? shownAfter = null)
        {
            _saidLast = WithoutMarkup(line);
            object? window = Window;
            if (window != null)
            {
                string shown = shownAfter == null ? _saidLast : Sentences.Join(new[] { WithoutMarkup(shownAfter), _saidLast });
                ReflectionAccess.WriteProperty(window, Label, shown, _log);
            }

            _screenReader.Announce(_saidLast, priority);
        }

        private static string WithoutMarkup(string text) => text.Replace('<', '(').Replace('>', ')');
    }
}
