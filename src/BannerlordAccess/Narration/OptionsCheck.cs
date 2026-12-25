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
    /// and the game's layer has it again afterwards, and that the game's list of its keys and its
    /// texts are read. A line about something that is not as it should be says NOT, outside the
    /// texts that it quotes: the script looks for the word there. No setting is touched.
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

            List<PanelRow> rows = _controls.Rows().ToList();
            WriteDownTheModsKeys(rows);
            WriteDownTheGamesKeys(rows);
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

        /// <summary>The mod's keys on the Controls tab, as its rows read them in the game (round 153): how many, and what the first says.</summary>
        private void WriteDownTheModsKeys(List<PanelRow> rows)
        {
            PanelRow[] keys = rows.Where(row => row.Item?.Invoke() is KeySlot).ToArray();
            if (keys.Length == 0)
            {
                _log.Info("Options check: the Controls tab does NOT have a key of the mod's.");
                return;
            }

            string said = keys[0].Text();
            _log.Info($"Options check: the Controls tab has {keys.Length} keys; {TheFirst(("a name", NameIn(said)))} \"{said}\".");
        }

        /// <summary>
        /// The game's own keys, as the tab reads them from the game's own list (round 156): how many,
        /// and what the first says with the game's texts, its row, its group's heading and Period.
        /// </summary>
        private void WriteDownTheGamesKeys(List<PanelRow> rows)
        {
            int first = rows.FindIndex(row => row.Item?.Invoke() is ControlsTab.TheGamesKey);
            if (first < 1)
            {
                _log.Info("Options check: the Controls tab has 0 keys of the game's: its own list could NOT be read.");
                return;
            }

            int count = rows.Count(row => row.Item?.Invoke() is ControlsTab.TheGamesKey);
            var key = (ControlsTab.TheGamesKey)rows[first].Item!()!;
            string said = rows[first].Text();
            string heading = rows[first - 1].Text();
            string explained = key.Explain();
            string theDefault = GameKeyChoiceWords.Explain(string.Empty, TheGamesKeys.SaidOrItsNumber(_controls.Bindings.Game, key.Option.AtStart));
            string theFirst = TheFirst(
                ("a name", NameIn(said)),
                ("a group's name", heading.Replace(GameKeyChoiceWords.Heading(string.Empty), string.Empty)),
                ("an explanation", explained.Replace(theDefault, string.Empty)));
            _log.Info($"Options check: the Controls tab has {count} keys of the game's; {theFirst} \"{said}\" under \"{heading}\", and Period on it \"{explained}\"");
        }

        /// <summary>
        /// How a line goes on to what the first key says. Each text comes without the words that the
        /// tab puts around it, for those stand around an empty one too: ": W", ", the game's keys",
        /// "The default is W.". NOT stands before all that is quoted: a text of the game's can hold a
        /// quotation mark or a line's end, and behind one the script could miss the word.
        /// </summary>
        private static string TheFirst(params (string What, string Text)[] texts)
        {
            string[] empty = texts.Where(text => string.IsNullOrWhiteSpace(text.Text)).Select(text => text.What).ToArray();
            return empty.Length == 0 ? "the first reads" : $"the first does NOT have {string.Join(" or ", empty)}: it reads";
        }

        /// <summary>The name in a key's row: what stands before the words between it and the key.</summary>
        private static string NameIn(string row) => row.Split(new[] { GameKeyChoiceWords.Row(string.Empty, string.Empty) }, StringSplitOptions.None)[0];
    }
}
