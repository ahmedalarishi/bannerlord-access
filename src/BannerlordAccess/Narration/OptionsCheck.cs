using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The check of the options screen without a key press, which
    /// <c>tools\smoke-start.ps1 -Options</c> asks for. The screen opens over the main menu and
    /// closes two seconds later, and the log gets who has the keyboard before, while it is open
    /// and after it has closed, and how the Controls tab reads its keys in the game. It shows
    /// in the real game what no offline test reaches: that the mod's own layer gets the keyboard
    /// and the game's layer has it again afterwards. No setting is touched.
    /// </summary>
    internal sealed class OptionsCheck : ICheckAtStart
    {
        /// <summary>Set to 1 by the script for the game it starts. The mod reads it once at load and never sets it.</summary>
        internal const string StartVariable = "BANNERLORDACCESS_OPTIONS";

        private readonly ModOptionsScreen _options;
        private readonly ControlsTab _controls;
        private readonly IGameScreens _screens;
        private readonly IClock _clock;
        private readonly LogService _log;
        private bool _started;
        private DateTime _closeAt;
        private string? _keyboardBefore;

        internal OptionsCheck(ModOptionsScreen options, ControlsTab controls, IGameScreens screens, IClock clock, LogService log)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _controls = controls ?? throw new ArgumentNullException(nameof(controls));
            _screens = screens ?? throw new ArgumentNullException(nameof(screens));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public string Name => "Options";

        public string Variable => StartVariable;

        /// <summary>It is over once the screen has been closed again, or at once where it did not open.</summary>
        public bool IsOver => _started && _closeAt == DateTime.MinValue;

        /// <summary>Opens the screen and reads the Controls tab. The screen is closed in <see cref="Tick"/>, two seconds later.</summary>
        public void Start()
        {
            _started = true;
            _keyboardBefore = _screens.KeyboardOwner;
            _options.Toggle();
            bool open = _options.IsOpen;
            _log.Info("Options check: " + (open ? "open" : "NOT open") + "; the keyboard is with '"
                + _screens.KeyboardOwner + "'; the mod's screen "
                + (_options.HasKeyboard ? "has the keys" : "does NOT have the keys") + "; the engine is "
                + (_screens.IsPaused ? "paused" : "not paused") + ".");
            _closeAt = open ? _clock.UtcNow.AddSeconds(2) : DateTime.MinValue;

            // Round 153: the Controls tab's keys, as its rows read them in the game.
            PanelRow[] keys = _controls.Rows().Where(row => row.Item?.Invoke() is KeySlot).ToArray();
            _log.Info($"Options check: the Controls tab has {keys.Length} keys; the first reads \"{(keys.Length == 0 ? string.Empty : keys[0].Text())}\".");

            // Round 156: the game's own keys, as the tab reads them from the game's own list,
            // with its four texts: a group's name, a key's, a key of the keyboard's, and an explanation.
            List<PanelRow> rows = _controls.Rows().ToList();
            int first = rows.FindIndex(row => row.Item?.Invoke() is ControlsTab.TheGamesKey);
            int count = rows.Count(row => row.Item?.Invoke() is ControlsTab.TheGamesKey);
            _log.Info(first < 1
                ? "Options check: the Controls tab has 0 keys of the game's: its own list could NOT be read."
                : $"Options check: the Controls tab has {count} keys of the game's; the first reads \"{rows[first].Text()}\" under \"{rows[first - 1].Text()}\", "
                    + $"and Period on it \"{((ControlsTab.TheGamesKey)rows[first].Item!()!).Explain()}\"");
        }

        /// <summary>One frame: nothing until the two seconds are over, then the screen is closed and the log gets who has the keyboard.</summary>
        public void Tick()
        {
            if (_closeAt == DateTime.MinValue || _clock.UtcNow < _closeAt)
            {
                return;
            }

            _closeAt = DateTime.MinValue;
            bool stillOpen = _options.IsOpen;
            _options.Close();
            string after = _screens.KeyboardOwner;
            _log.Info("Options check: " + (stillOpen ? "closed" : "it had closed by itself, NOT as expected")
                + "; the keyboard is with '" + after + "'"
                + (after == _keyboardBefore ? ", as before" : ", and it was with '" + _keyboardBefore + "' before: NOT the same")
                + "; the engine is " + (_screens.IsPaused ? "paused" : "not paused") + ".");
        }
    }
}
