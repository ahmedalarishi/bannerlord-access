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
    /// While it is open it has the keyboard to itself, as every <see cref="OwnScreen"/> has.
    /// </summary>
    internal sealed class ModOptionsScreen : OwnScreen
    {
        public const string ScreenName = "Bannerlord Access options";

        public const string ClosedLine = "Options closed.";

        private readonly SettingsStore _store;
        private readonly ControlsTab _controls;
        private readonly LogService _log;
        private readonly Action<Action<bool>>? _ensureSoundOutput;
        private readonly Action<string>? _playCue;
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
            Action<OwnScreen> show,
            Action<OwnScreen> hide,
            Action<Action<bool>>? ensureSoundOutput = null,
            Action<string>? playCue = null,
            Func<string?>? refuseToOpen = null,
            Func<bool>? isOnTop = null)
            : base(speech, log, host, show, hide, refuseToOpen, isOnTop)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _controls = controls ?? throw new ArgumentNullException(nameof(controls));
            _log = log;
            _ensureSoundOutput = ensureSoundOutput;
            _playCue = playCue;
        }

        protected override string NameInTheLog => "options screen";

        protected override string NameInARefusal => "The options";

        protected override string SaidAsItCloses => ClosedLine;

        /// <summary>The keys, said when the screen opens. The heading key is named on a tab that has headings.</summary>
        public string Hint => IsOnTheControls ? _controls.Hint :
            KeyNames.In("Tab switches tabs. Up and Down move through the options"
                + (OptionsOfTheTab.Any(option => option.Heading != null) ? ", {H} jumps to the next heading. " : ". ")
                + "Space switches an option on or off. Left and Right choose. {Period} explains the option. Escape closes.");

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

        /// <summary>
        /// What the rows say is what the settings file says now: it may have been edited by
        /// hand, or written by the setup program, since the game started.
        /// </summary>
        protected override void OnOpening() => _store.Refresh();

        protected override void WhileOpen() => _controls.Tick();

        /// <summary>A key that was being chosen is no longer: the mod's keys act again.</summary>
        protected override void OnClosing() => _controls.Stop();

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

            rows.Add(new PanelRow(() => "Close", activate: AskToClose));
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
                    if (!opened || latest == null || !IsOpen)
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
