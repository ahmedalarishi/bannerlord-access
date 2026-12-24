using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The check of the mod's console without a key press (round 149), which
    /// <c>tools\smoke-start.ps1 -Console</c> asks for. It shows in the real game what no
    /// offline test reaches: that the game's dialog comes up as the console and gets the
    /// keyboard, that the engine hands out its commands, group by group, that a command of the
    /// game's managed code and one for the engine are answered, that the field with the
    /// keyboard is read as the cursor's words read it (round 150), that the mod's Home puts its
    /// cursor at the start (round 151), and that the keyboard is back at the end.
    /// What the console says stands in the log with everything else that is spoken. No command
    /// of it changes anything.
    /// </summary>
    internal sealed class ConsoleCheck : ICheckAtStart
    {
        /// <summary>Set to 1 by the script for the game it starts. The mod reads it once at load and never sets it.</summary>
        internal const string StartVariable = "BANNERLORDACCESS_CONSOLE";

        /// <summary>Names the runtime the game runs on, and does nothing else. It is of the game's managed code.</summary>
        internal const string ManagedCommand = "dotnet.show_version";

        /// <summary>No command has this name: the engine itself answers that it does not know it.</summary>
        internal const string UnknownCommand = "bannerlord_access.no_such_command";

        /// <summary>How the command that the manual names begins.</summary>
        internal const string BeginningOfACommand = "config.cheat";

        private const string Line = "Console check: ";

        /// <summary>From one step to the next. The game has its frames in between, and the log's times tell how long a step took.</summary>
        private static readonly TimeSpan BetweenSteps = TimeSpan.FromSeconds(1);

        private readonly ConsoleWindow _console;
        private readonly NarrationCoordinator _narration;
        private readonly IGameScreens _screens;
        private readonly ITextCaret _caret;
        private readonly IClock _clock;
        private readonly LogService _log;
        private readonly Queue<Action> _steps = new Queue<Action>();
        private DateTime _next;
        private string _keyboardBefore = string.Empty;
        private bool _started;

        internal ConsoleCheck(ConsoleWindow console, NarrationCoordinator narration, IGameScreens screens, IClock clock, ITextCaret caret, LogService log)
        {
            _console = console ?? throw new ArgumentNullException(nameof(console));
            _narration = narration ?? throw new ArgumentNullException(nameof(narration));
            _screens = screens ?? throw new ArgumentNullException(nameof(screens));
            _caret = caret ?? throw new ArgumentNullException(nameof(caret));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public string Name => "Console";

        public string Variable => StartVariable;

        /// <summary>It is over once its last step is taken, or once the console was found not to be up.</summary>
        public bool IsOver => _started && _steps.Count == 0;

        /// <summary>Begins it. Its steps follow in <see cref="Tick"/>.</summary>
        public void Start()
        {
            _started = true;
            _steps.Enqueue(Open);
            _steps.Enqueue(() => Complete(string.Empty));
            _steps.Enqueue(GoIntoTheGroup);
            _steps.Enqueue(() => Complete(BeginningOfACommand));
            _steps.Enqueue(ReadTheField);
            _steps.Enqueue(JumpToTheStart);
            _steps.Enqueue(() => Run(ManagedCommand));
            _steps.Enqueue(() => Run(UnknownCommand));
            _steps.Enqueue(Close);
        }

        /// <summary>One frame. Where the console is not up, the check ends: nothing is typed into another screen.</summary>
        public void Tick()
        {
            if (_steps.Count == 0 || _clock.UtcNow < _next)
            {
                return;
            }

            _next = _clock.UtcNow + BetweenSteps;
            _steps.Dequeue()();
            if (_steps.Count > 0 && !_console.IsUp)
            {
                _steps.Clear();
                _log.Info(Line + "the console is NOT up, and the check ends.");
            }
        }

        private void Open()
        {
            _keyboardBefore = _screens.KeyboardOwner;
            _console.Toggle();
            _log.Info(Line + (_console.IsUp ? "open" : "NOT open")
                + $"; the keyboard was with '{_keyboardBefore}' and is with '{_screens.KeyboardOwner}'; {Engine}");
        }

        private void Complete(string typed)
        {
            _log.Info(Line + $"completes '{typed}'.");
            _narration.WriteIntoTheField(typed);
            _console.Complete(+1);
        }

        /// <summary>With nothing typed the first thing that fits is a group, and Enter is to go into it.</summary>
        private void GoIntoTheGroup()
        {
            _log.Info(Line + "Enter on the group.");
            _console.Run();
        }

        /// <summary>
        /// The console's field, as the cursor's words read it: what it holds after the
        /// completion, with the cursor after the last letter, where the game puts it.
        /// </summary>
        private void ReadTheField()
        {
            CaretState? field = _caret.Read();
            _log.Info(Line + (field == null
                ? "NOT a text field with the keyboard."
                : $"the field with the keyboard holds '{field.Text}', its cursor at {field.Cursor} of {field.Text.Length}."));
        }

        /// <summary>
        /// The mod's Home in the console's field (round 151): the calls on the game's own field
        /// that put the cursor at the start, and the field read back.
        /// </summary>
        private void JumpToTheStart()
        {
            bool jumped = _caret.JumpToAnEnd(toTheEnd: false, selecting: false);
            CaretState? field = _caret.Read();
            _log.Info(Line + (jumped && field != null
                ? $"Home put the cursor at {field.Cursor} of {field.Text.Length}."
                : "Home could NOT put the cursor at the start."));
        }

        private void Run(string command)
        {
            _narration.WriteIntoTheField(command);
            _console.Run();
        }

        private void Close()
        {
            _console.Toggle();
            string after = _screens.KeyboardOwner;
            _log.Info(Line + $"closed; the keyboard is with '{after}', "
                + (after == _keyboardBefore ? "as before" : $"NOT as before: it was with '{_keyboardBefore}'")
                + $"; {Engine}");
        }

        private string Engine => "the engine is " + (_screens.IsPaused ? "paused." : "not paused.");
    }
}
