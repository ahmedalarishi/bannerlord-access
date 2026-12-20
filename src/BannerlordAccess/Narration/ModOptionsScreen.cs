using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The mod's own options screen (round 110; the user's go, with the word to be a
    /// little careful). The second screen of the mod's own after the hearing quiz, and
    /// the first that opens everywhere: at the main menu, on the campaign map, in a scene.
    ///
    /// Its rows are the options table (<see cref="ModOptions"/>), a tab at a time (round
    /// 146, the owner's word: as the game's own options have them). The first row names the
    /// tab that shows; Left and Right on it turn the tab, and Tab and Shift plus Tab turn it
    /// from any row. It opens on the tab that was open last in the session. The Controls tab
    /// has the keys a player can change in place of options (round 153, <see cref="ControlsTab"/>).
    ///
    /// Space switches a switch; Left and Right choose; Period explains; a change holds
    /// at once, is spoken, and is written to the settings file by the store. There is no
    /// save step and nothing to cancel: what is heard is what holds.
    ///
    /// While it is open it has the keyboard to itself, through <see cref="IModalHost"/>.
    /// It never opens without it, closes if it is ever lost, and gives it back whatever
    /// way it closes: the three rules that keep a screen of the mod from sitting over a
    /// game that still listens, and the game from staying deaf or paused after it.
    /// </summary>
    internal sealed class ModOptionsScreen
    {
        public const string ScreenName = "Bannerlord Access options";

        public const string ClosedLine = "Options closed.";

        private readonly SettingsStore _store;
        private readonly ControlsTab _controls;
        private readonly IScreenReaderService _speech;
        private readonly LogService _log;
        private readonly IModalHost _host;
        private readonly Action<ModOptionsScreen> _show;
        private readonly Action<ModOptionsScreen> _hide;
        private readonly Action<Action<bool>>? _ensureSoundOutput;
        private readonly Action<string>? _playCue;
        private readonly Func<string?>? _refuseToOpen;
        private readonly Func<bool>? _isOnTop;
        private bool _open;
        private string? _soundToPlay;

        /// <summary>The tab that shows, by its place in ModOptions.Tabs. It stays while the screen is closed.</summary>
        private int _tab;

        /// <param name="controls">The Controls tab: the keys a player can change.</param>
        /// <param name="show">Puts the screen on the mod's screen stack, as a screen of the game is put there.</param>
        /// <param name="hide">Takes it off again.</param>
        /// <param name="ensureSoundOutput">
        /// Opens the mod's sound output if it is not open and tells whether it is there:
        /// at once when it is open already, later when it had to be opened first.
        /// </param>
        /// <param name="playCue">Plays a cue sound by its name: the answer to a change of a sound.</param>
        /// <param name="refuseToOpen">A sentence when something else of the mod's is in the way, else null.</param>
        /// <param name="isOnTop">Whether the screen is still the last one on the mod's screen stack: false once the game has brought up a screen of its own over it.</param>
        public ModOptionsScreen(
            SettingsStore store,
            ControlsTab controls,
            IScreenReaderService speech,
            LogService log,
            IModalHost host,
            Action<ModOptionsScreen> show,
            Action<ModOptionsScreen> hide,
            Action<Action<bool>>? ensureSoundOutput = null,
            Action<string>? playCue = null,
            Func<string?>? refuseToOpen = null,
            Func<bool>? isOnTop = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _controls = controls ?? throw new ArgumentNullException(nameof(controls));
            _speech = speech ?? throw new ArgumentNullException(nameof(speech));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _show = show ?? throw new ArgumentNullException(nameof(show));
            _hide = hide ?? throw new ArgumentNullException(nameof(hide));
            _ensureSoundOutput = ensureSoundOutput;
            _playCue = playCue;
            _refuseToOpen = refuseToOpen;
            _isOnTop = isOnTop;
        }

        public bool IsOpen => _open;

        /// <summary>
        /// True once the Close row was chosen: the screen closes as soon as the key that
        /// chose it is up (the key table sees to it), so that the key does not come up,
        /// or stay down, in a game that has the keyboard back.
        /// </summary>
        public bool CloseAsked { get; private set; }

        /// <summary>True while it is open and the keyboard is with it: false under a dialog of the game.</summary>
        public bool HasKeyboard => _open && _host.HasKeyboard;

        /// <summary>The keys, said when the screen opens. The heading key is named on a tab that has headings.</summary>
        public string Hint => IsOnTheControls ? _controls.Hint :
            "Tab switches tabs. Up and Down move through the options"
            + (OptionsOfTheTab.Any(option => option.Heading != null) ? ", H jumps to the next heading. " : ". ")
            + "Space switches an option on or off. Left and Right choose. Period explains the option. Escape closes.";

        /// <summary>The tab that shows, with its place: "Sound tab, 1 of 4".</summary>
        private string TabLine => TabWords.Tab(ModOptions.Tabs[_tab], _tab + 1, ModOptions.Tabs.Count);

        /// <summary>The tab that was turned to: its line, and on the Controls tab how a key is chosen there.</summary>
        private string TurnedToLine => IsOnTheControls ? $"{TabLine}. {_controls.TurnedTo}" : TabLine;

        private IEnumerable<ModOption> OptionsOfTheTab => ModOptions.All.Where(option => option.Tab == ModOptions.Tabs[_tab]);

        private bool IsOnTheControls => ModOptions.Tabs[_tab] == ModOptions.Controls;

        public static ScreenDescriptor CreateDescriptor()
        {
            return new ScreenDescriptor(ScreenName)
            {
                AnnounceBody = (viewModel, log) => (viewModel as ModOptionsScreen)?.TabLine,
                CustomListSource = (viewModel, log) => (viewModel as ModOptionsScreen)?.CreateSource(),
                DynamicAttachHint = (viewModel, log) => (viewModel as ModOptionsScreen)?.Hint,
                ItemInspect = (item, log) => item switch
                {
                    OptionRow row => Explain(row.Option, row.Keys),
                    KeySlot slot => KeyChoiceWords.Explain(slot),
                    ControlsTab.TheGamesKey key => key.Explain(),
                    _ => null,
                },
                TabSwitch = (viewModel, log, direction) => (viewModel as ModOptionsScreen)?.TurnTab(direction) != null,
                TabAnnounce = (viewModel, log) => (viewModel as ModOptionsScreen)?.TurnedToLine,
            };
        }

        /// <summary>The screen's own key: opens it, or closes it.</summary>
        public void Toggle()
        {
            if (_open)
            {
                Close();
                return;
            }

            string? inTheWay = _refuseToOpen?.Invoke();
            if (inTheWay != null)
            {
                _speech.Announce(inTheWay, AnnouncementPriority.Interrupt);
                return;
            }

            // The keyboard first: without it there is no screen.
            if (!_host.TryTake(out string? refusal))
            {
                _log.Info("The options screen did not open: " + (refusal ?? "the keyboard could not be taken") + ".");
                _speech.Announce(refusal ?? ScreenRefusals.CannotOpenNow("The options"), AnnouncementPriority.Interrupt);
                return;
            }

            _open = true;
            try
            {
                // What the rows say is what the settings file says now: it may have been
                // edited by hand, or written by the setup program, since the game started.
                _store.Refresh();
                _log.Info("Options screen opened.");
                _show(this);
            }
            catch (Exception exception)
            {
                // From here on the keyboard is taken: whatever fails on the way onto the
                // screen stack, a screen that could not be shown must not keep it.
                _log.Error("The options screen could not be shown; the keyboard is given back.", exception);
                _open = false;
                _host.Release();
            }
        }

        public void Close()
        {
            Close(AnnouncementPriority.Interrupt);
        }

        private void Close(AnnouncementPriority priority)
        {
            if (!_open)
            {
                return;
            }

            CloseAsked = false;

            // A key that was being chosen is no longer: the mod's keys act again.
            _controls.Stop();
            _speech.Announce(ClosedLine, priority);
            try
            {
                // Taken off the stack while it still counts as open, so that the screen
                // underneath says its name again (the hearing quiz's lesson, round 106).
                _hide(this);
            }
            catch (Exception exception)
            {
                _log.Error("Taking the options screen off the screen stack failed.", exception);
            }
            finally
            {
                // Whatever happened above: the keyboard goes back to the game.
                _open = false;
                _host.Release();
                _log.Info("Options screen closed.");
            }
        }

        /// <summary>One frame of the game. While open, the keyboard is kept; a keyboard lost for good closes the screen.</summary>
        public void Tick()
        {
            if (!_open)
            {
                return;
            }

            if (!_host.Keep())
            {
                _log.Warn("The options screen lost the keyboard and closes, so that it does not sit over a game that listens.");
                Close();
                return;
            }

            // The game brought up a screen of its own (on the campaign map its pause menu
            // opens by itself when the game's window loses focus). The mod's screen goes,
            // so that there is one screen and the keys are that screen's. Said without
            // cutting off what the game's screen says about itself.
            if (_isOnTop != null && !_isOnTop())
            {
                _log.Info("Something of the game's came up over the options screen: it closes and leaves the keys to the game.");
                Close(AnnouncementPriority.Normal);
                return;
            }

            _controls.Tick();
        }

        /// <summary>What Period reads for an option: a key it names is the player's.</summary>
        internal static string Explain(ModOption option, KeyBindings keys)
        {
            string named = option.Keys?.In(keys) ?? string.Empty;
            string explained = named.Length == 0 ? option.Explanation : option.Explanation + " " + named;
            string when = option.TakesEffect == null ? string.Empty : $" A change takes effect {option.TakesEffect}.";
            return $"{explained}{when} The default is {option.WordsFor(option.DefaultValue)}.";
        }

        internal ListSource CreateSource()
        {
            return PanelRow.ToSource(BuildRows);
        }

        /// <summary>The tab that shows: the tab row, its options with a heading where a new one begins, and Close.</summary>
        private List<PanelRow> BuildRows()
        {
            var rows = new List<PanelRow>
            {
                new PanelRow(() => TabLine, adjust: TurnTab, refusal: () => "Left and Right switch the tab."),
            };
            if (IsOnTheControls)
            {
                rows.AddRange(_controls.Rows());
            }

            string? above = null;
            foreach (ModOption option in OptionsOfTheTab)
            {
                if (option.Heading != null && option.Heading != above)
                {
                    string heading = option.Heading;
                    rows.Add(PanelRow.Heading(() => heading));
                    above = heading;
                }

                rows.Add(RowFor(option));
            }

            rows.Add(new PanelRow(() => "Close", activate: () => CloseAsked = true));
            return rows;
        }

        /// <summary>The tab beside the one that shows comes up, and is named.</summary>
        private string TurnTab(int direction)
        {
            _tab = Beside(_tab, direction, ModOptions.Tabs.Count);
            return TurnedToLine;
        }

        /// <summary>One step from a place in a row of so many; past either end it goes around.</summary>
        private static int Beside(int place, int direction, int count) => (place + Math.Sign(direction) + count) % count;

        private PanelRow RowFor(ModOption option)
        {
            Func<string> text = () => $"{option.Label}: {option.WordsFor(_store.Get(option))}";
            if (option.IsSwitch)
            {
                return new PanelRow(
                    text,
                    adjust: direction => Change(option, direction > 0 ? "true" : "false"),
                    activateForResult: () => Change(option, _store.IsOn(option) ? "false" : "true"),
                    item: () => new OptionRow(option, _controls.Bindings));
            }

            return new PanelRow(
                text,
                adjust: direction => Change(option, Neighbor(option, direction)),
                refusal: () => ListNavigator.ArrowsChangeIt,
                item: () => new OptionRow(option, _controls.Bindings));
        }

        /// <summary>An option's row as Period sees it: the option, and the keys the player has, which its words name.</summary>
        private sealed class OptionRow
        {
            internal OptionRow(ModOption option, KeyBindings keys)
            {
                Option = option;
                Keys = keys;
            }

            internal ModOption Option { get; }

            internal KeyBindings Keys { get; }
        }

        /// <summary>The choice beside the one an option has now.</summary>
        private string Neighbor(ModOption option, int direction)
        {
            int now = Math.Max(0, option.IndexOf(_store.Get(option)));
            return option.Choices[Beside(now, direction, option.Choices.Count)].Value;
        }

        /// <summary>
        /// Lets a newly chosen sound be heard, once. The first sound of a session has to
        /// open the sound output first, which takes a moment and now and then seconds:
        /// of the choices made meanwhile only the latest is played when the output is
        /// there, and none once the screen has closed.
        /// </summary>
        private void PlayChosenSound(string cue)
        {
            Action<Action<bool>>? ensure = _ensureSoundOutput;
            Action<string>? play = _playCue;
            if (ensure == null || play == null)
            {
                return;
            }

            _soundToPlay = cue;
            try
            {
                ensure(opened =>
                {
                    string? latest = _soundToPlay;
                    _soundToPlay = null;
                    if (!opened || latest == null || !_open)
                    {
                        return;
                    }

                    try
                    {
                        play(latest);
                    }
                    catch (Exception exception)
                    {
                        _log.Error("Playing the chosen sound failed.", exception);
                    }
                });
            }
            catch (Exception exception)
            {
                _log.Error("Opening the sound output for the chosen sound failed.", exception);
            }
        }

        /// <summary>Sets an option and says what it is now: the line spoken after a change.</summary>
        private string Change(ModOption option, string value)
        {
            bool changes = _store.Get(option) != value;
            SettingChange result = _store.Set(option, value);
            string now = _store.Get(option);
            string line = $"{option.Label}: {option.WordsFor(now)}.";
            if (!changes || result == SettingChange.Refused)
            {
                return line;
            }

            _log.Info($"Option changed on the options screen: {option.Key}={now}.");
            if (option.PreviewsSound)
            {
                PlayChosenSound(now);
            }

            if (option.TakesEffect != null)
            {
                line += $" It takes effect {option.TakesEffect}.";
            }

            if (result == SettingChange.HeldForThisSession)
            {
                line += " It could not be saved and holds until the game closes.";
            }

            return line;
        }
    }
}
