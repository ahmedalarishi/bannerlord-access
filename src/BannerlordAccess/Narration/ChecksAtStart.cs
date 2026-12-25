using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The checks that one check start asks for, run one after another (round 169). Each opens a
    /// screen of the mod's own over the main menu, and none of those opens over another, so two
    /// that begin in the same frame cannot both pass. The next one begins when the one before is
    /// over, the main menu is ready again, nothing is in the way of a screen of the mod's, and
    /// the keyboard is back with whoever had it before the first. Then one line says that all
    /// are over: tools\smoke-start.ps1 waits for it before it closes the game. With nothing
    /// asked, as in every session of a player, a frame asks nothing of the game and does nothing.
    /// </summary>
    internal sealed class ChecksAtStart
    {
        /// <summary>How the lines of the log begin that are this class's own. The script looks for them by it.</summary>
        internal const string Line = "The checks of this start";

        private const string TheMainMenuIsNotReady = "the main menu is not ready";

        /// <summary>A wait for the next check, or for the closing line, that lasts this long is written into the log.</summary>
        private static readonly TimeSpan WrittenAfter = TimeSpan.FromSeconds(10);

        private readonly IReadOnlyList<ICheckAtStart> _asked;
        private readonly Func<bool> _isTheMainMenuReady;
        private readonly Func<string?> _whatHasTheKeyboard;
        private readonly IGameScreens _screens;
        private readonly IClock _clock;
        private readonly LogService _log;
        private ICheckAtStart? _running;
        private int _begun;
        private bool _over;
        private string? _keyboardBefore;

        /// <summary>From when a wait counts. Null before the first check, until the main menu is ready.</summary>
        private DateTime? _waitingSince;

        /// <param name="asked">The checks that this start asks for, in the order they run in.</param>
        /// <param name="isTheMainMenuReady">Whether the main menu is up, narrated and not covered by a loading screen.</param>
        /// <param name="whatHasTheKeyboard">Why no screen of the mod's own opens now, as the sentence a player hears, or null.</param>
        internal ChecksAtStart(
            IReadOnlyList<ICheckAtStart> asked, Func<bool> isTheMainMenuReady, Func<string?> whatHasTheKeyboard, IGameScreens screens, IClock clock, LogService log)
        {
            _asked = asked ?? throw new ArgumentNullException(nameof(asked));
            _isTheMainMenuReady = isTheMainMenuReady ?? throw new ArgumentNullException(nameof(isTheMainMenuReady));
            _whatHasTheKeyboard = whatHasTheKeyboard ?? throw new ArgumentNullException(nameof(whatHasTheKeyboard));
            _screens = screens ?? throw new ArgumentNullException(nameof(screens));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _over = _asked.Count == 0;
        }

        /// <summary>
        /// One frame. A check takes its first step in the frame that it begins in: nothing is in its
        /// way then, and in the next one a key could have opened another screen of the mod's.
        /// </summary>
        internal void Tick()
        {
            if (_over)
            {
                return;
            }

            if (_running == null)
            {
                string? waitsFor = WhatItWaitsFor();
                if (waitsFor != null)
                {
                    WriteDownAWaitThatLasts(waitsFor);
                    return;
                }

                if (_begun == _asked.Count)
                {
                    _over = true;
                    _log.Info(Line + " are over: " + string.Join(", ", _asked.Select(check => check.Name)) + ".");
                    return;
                }

                _running = _asked[_begun++];
                _keyboardBefore ??= _screens.KeyboardOwner;
                _log.Info($"{Line}: {_running.Name} begins, asked for by {_running.Variable}. The keyboard is with '{_keyboardBefore}'.");
                _running.Start();
            }

            _running.Tick();
            if (_running.IsOver)
            {
                _running = null;
                _waitingSince = _clock.UtcNow;
            }
        }

        /// <summary>What keeps the next check from beginning, or the closing line from being written. Null: nothing.</summary>
        private string? WhatItWaitsFor()
        {
            if (!_isTheMainMenuReady())
            {
                return TheMainMenuIsNotReady;
            }

            string? inTheWay = _whatHasTheKeyboard();
            if (inTheWay != null)
            {
                return $"no screen of the mod's own opens now, and a player would hear \"{inTheWay}\"";
            }

            string now = _screens.KeyboardOwner;
            return _keyboardBefore == null || now == _keyboardBefore
                ? null
                : $"the keyboard is with '{now}', and it was with '{_keyboardBefore}' before the first";
        }

        /// <summary>
        /// A wait is a finding once it lasts, and the log names it once, with what it waits for. It
        /// is no giving up: the next check begins when it can. Before the first check the game loads
        /// for as long as it does, and that is nothing to write down: the wait for that one counts
        /// from where the main menu is ready.
        /// </summary>
        private void WriteDownAWaitThatLasts(string waitsFor)
        {
            if (_begun == 0 && waitsFor == TheMainMenuIsNotReady)
            {
                _waitingSince = null;
                return;
            }

            DateTime now = _clock.UtcNow;
            DateTime since = _waitingSince ??= now;
            if (now - since < WrittenAfter)
            {
                return;
            }

            _log.InfoOnce(Line + (_begun == _asked.Count ? " do NOT end: " : ": " + _asked[_begun].Name + " does NOT begin: ") + waitsFor + ".");
        }
    }
}
