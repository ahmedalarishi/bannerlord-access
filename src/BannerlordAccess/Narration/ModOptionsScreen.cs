using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The mod's own options screen (round 110; the user's go, with the word to be a
    /// little careful). The second screen of the mod's own after the hearing quiz, and
    /// the first that opens everywhere: at the main menu, on the campaign map, in a scene.
    ///
    /// Its rows are the options table (<see cref="ModOptions"/>) under their sections.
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

        /// <summary>The keys, said when the screen opens.</summary>
        public string Hint =>
            "Up and Down move through the options, H jumps to the next section. "
            + "Space switches an option on or off. Left and Right choose. Period explains the option. Escape closes.";

        public static ScreenDescriptor CreateDescriptor()
        {
            return new ScreenDescriptor(ScreenName)
            {
                CustomListSource = (viewModel, log) => (viewModel as ModOptionsScreen)?.CreateSource(),
                DynamicAttachHint = (viewModel, log) => (viewModel as ModOptionsScreen)?.Hint,
                ItemInspect = (item, log) => item is ModOption option ? Explain(option) : null,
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
                _speech.Announce(refusal ?? "The options cannot open right now.", AnnouncementPriority.Interrupt);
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
            }
        }

        /// <summary>What Period reads for an option.</summary>
        internal static string Explain(ModOption option)
        {
            string when = option.TakesEffect == null ? string.Empty : $" A change takes effect {option.TakesEffect}.";
            return $"{option.Explanation}{when} The default is {option.WordsFor(option.DefaultValue)}.";
        }

        internal ListSource CreateSource()
        {
            return PanelRow.ToSource(BuildRows);
        }

        private List<PanelRow> BuildRows()
        {
            var rows = new List<PanelRow>();
            foreach (string section in ModOptions.Sections)
            {
                string heading = section;
                rows.Add(PanelRow.Heading(() => heading));
                foreach (ModOption option in ModOptions.All)
                {
                    if (option.Section == section)
                    {
                        rows.Add(RowFor(option));
                    }
                }
            }

            rows.Add(new PanelRow(() => "Close", activate: () => CloseAsked = true));
            return rows;
        }

        private PanelRow RowFor(ModOption option)
        {
            Func<string> text = () => $"{option.Label}: {option.WordsFor(_store.Get(option))}";
            if (option.IsSwitch)
            {
                return new PanelRow(
                    text,
                    adjust: direction => Change(option, direction > 0 ? "true" : "false"),
                    activateForResult: () => Change(option, _store.IsOn(option) ? "false" : "true"),
                    item: () => option);
            }

            return new PanelRow(
                text,
                adjust: direction => Change(option, Neighbor(option, direction)),
                refusal: () => "Left and Right change it.",
                item: () => option);
        }

        /// <summary>The choice beside the one an option has now; past either end it goes around.</summary>
        private string Neighbor(ModOption option, int direction)
        {
            int count = option.Choices.Count;
            int now = Math.Max(0, option.IndexOf(_store.Get(option)));
            int next = (((now + (direction > 0 ? 1 : -1)) % count) + count) % count;
            return option.Choices[next].Value;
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
