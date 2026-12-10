using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The course of an unattended tour (round 131). The check start continues the latest
    /// save; this then opens each screen of TourStops by the game's own call, walks its rows
    /// as the Down arrow does, and closes it the way Escape does. It reads the game at every
    /// step and stops at whatever it does not know: the campaign's time running, a question
    /// of the game, a popup of the map, a screen that does not open or does not close. A
    /// finding about the mod, such as a row without text, is a warning, and the tour goes on;
    /// a stop is an error, and the tour does nothing more. Pure: the hook ticks it once a
    /// frame, and docs/UNATTENDED-TOUR.md has the rules it keeps.
    /// </summary>
    public sealed class TourCourse
    {
        /// <summary>The variable by which the check start asks the game it starts for a tour; a test holds the script to it.</summary>
        public const string StartVariable = "BANNERLORDACCESS_TOUR";

        /// <summary>How the log's line begins that ends a tour which went through: the check start waits for it.</summary>
        public const string DoneLine = "Tour done:";

        /// <summary>How the log's line begins that ends a tour which stopped: the check start waits for it too.</summary>
        public const string StoppedLine = "Tour stopped:";

        /// <summary>The most rows the tour walks on one screen.</summary>
        public const int RowCap = 1000;

        /// <summary>The game's name for the one mode of the campaign's time in which it stands; a contract test holds it to the game.</summary>
        internal const string TimeStands = "Stop";

        /// <summary>How long the map stands before the first screen: time for what a load brings up by itself.</summary>
        private static readonly TimeSpan SettleAfterMap = TimeSpan.FromSeconds(3);

        /// <summary>How long the map stands between two screens: the game opens its escape menu, when it does, within a few frames.</summary>
        private static readonly TimeSpan SettleBetween = TimeSpan.FromSeconds(1);

        private static readonly TimeSpan WaitToOpen = TimeSpan.FromSeconds(10);

        private static readonly TimeSpan WaitToClose = TimeSpan.FromSeconds(10);

        private readonly IReadOnlyList<TourStop> _stops;
        private readonly ITourGame _game;
        private readonly ITourNarration _narration;
        private readonly IClock _clock;
        private readonly LogService _log;
        private readonly List<string> _skipped = new List<string>();

        private Step _step = Step.WaitingForMap;
        private DateTime _since;
        private int _index;

        /// <summary>The stop being closed, and whether the tour had opened it.</summary>
        private TourStop? _closing;
        private bool _closingOwn;

        /// <summary>The screen on top before the stop was opened, so that its own can be told apart.</summary>
        private object? _topBefore;

        /// <summary>The walk on the open screen: which screen, where the cursor stood, how often it was moved.</summary>
        private object? _walked;
        private int _lastPosition;
        private int _readPosition;
        private int _moves;
        private int _rowsHere;
        private bool _walkedHere;

        private int _screens;
        private int _rows;
        private int _findings;

        public TourCourse(IReadOnlyList<TourStop> stops, ITourGame game, ITourNarration narration, IClock clock, LogService log)
        {
            _stops = stops;
            _game = game;
            _narration = narration;
            _clock = clock;
            _log = log;
        }

        private enum Step
        {
            WaitingForMap,
            Settling,
            BeforeStop,
            Opening,
            Walking,
            Closing,
            Done,
            Stopped,
        }

        /// <summary>The tour is done, or stopped: nothing more is read or done.</summary>
        public bool IsOver => _step == Step.Done || _step == Step.Stopped;

        private TourStop Current => _stops[_index];

        /// <summary>One frame of the game.</summary>
        public void Tick()
        {
            if (IsOver)
            {
                return;
            }

            DateTime now = _clock.UtcNow;

            // From the first frame on: every read worked, no save was asked for, and no question waits.
            string? alarm = Alarm();
            if (alarm != null)
            {
                Stop(alarm);
                return;
            }

            if (_step == Step.WaitingForMap)
            {
                if (_game.IsMapUp)
                {
                    Enter(Step.Settling, now);
                }

                return;
            }

            // From the map on, at every step: the campaign's time stands. Only the mode named
            // Stop is time standing: the game's normal play mode has "Stop" in its name too,
            // and so has its fast forward's pause.
            string time = _game.TimeControl;
            if (!string.Equals(time, TimeStands, StringComparison.Ordinal))
            {
                Stop($"the campaign's time is {time}, not stopped");
                return;
            }

            switch (_step)
            {
                case Step.Settling:
                    if (now - _since >= SettleAfterMap)
                    {
                        Begin(now);
                    }

                    break;
                case Step.BeforeStop:
                    BeforeStop(now);
                    break;
                case Step.Opening:
                    Opening(now);
                    break;
                case Step.Walking:
                    Walking(now);
                    break;
                case Step.Closing:
                    Closing(now);
                    break;
            }
        }

        private string? Alarm()
        {
            string? fault = _game.Fault;
            if (fault != null)
            {
                return "a read of the game failed: " + fault;
            }

            if (_game.SavesRefused > 0)
            {
                return "the game asked to write or to delete a save, and the belt refused it";
            }

            return _game.IsQuestionUp ? "the game asks a question, which the tour does not answer" : null;
        }

        private void Begin(DateTime now)
        {
            if (_game.IsIronman)
            {
                Stop("the campaign is an ironman campaign, whose every save goes to its one slot");
                return;
            }

            var named = new HashSet<string>(_stops.Where(stop => stop.BarElement != null).Select(stop => stop.BarElement!));
            foreach (string element in _game.BarElements.Where(element => !named.Contains(element)))
            {
                Finding($"the map's bar has '{element}', which no stop of the tour names; it was not opened");
            }

            _log.Info($"Tour: the map is up and its time stands; {Count(_stops.Count, "screen")} to visit.");
            Enter(Step.BeforeStop, now - SettleBetween);
        }

        private void BeforeStop(DateTime now)
        {
            if (!_game.IsMapUp)
            {
                if (now - _since >= WaitToClose)
                {
                    Stop($"the map went away, and did not come back within {WaitToClose.TotalSeconds} seconds");
                }

                return;
            }

            if (now - _since < SettleBetween)
            {
                return;
            }

            // The game opens its escape menu by itself when its window loses focus and the
            // map comes back: a screen of the tour's that the tour did not open.
            TourStop? stray = _stops.FirstOrDefault(stop => _game.IsOpen(stop));
            if (stray != null)
            {
                _log.Info($"Tour: {stray.Name} was open, and the tour had not opened it: the game opens its escape menu by itself when its window loses focus. Closed the way Escape closes it.");
                BeginClose(stray, own: false, now);
                return;
            }

            string? popup = _game.MapPopup;
            if (popup != null)
            {
                Stop($"the map shows something the tour does not know: {popup}");
                return;
            }

            if (_index >= _stops.Count)
            {
                Finish();
                return;
            }

            TourStop stop = Current;
            if (stop.BarElement != null && !_game.BarElements.Contains(stop.BarElement))
            {
                Finding($"{stop.Name}: the map's bar has no '{stop.BarElement}'; skipped");
                Skip(stop, now);
                return;
            }

            string? refusal = _game.Refusal(stop);
            if (refusal != null)
            {
                _log.Info($"Tour: {stop.Name} skipped: the game does not open it now. {refusal}".TrimEnd());
                Skip(stop, now);
                return;
            }

            _topBefore = _narration.ProbeTop()?.Identity;
            _rowsHere = 0;
            _walkedHere = false;
            _game.Open(stop);
            Enter(Step.Opening, now);
        }

        private void Opening(DateTime now)
        {
            TourStop stop = Current;
            bool open = _game.IsOpen(stop);
            TopScreenProbe? top = open ? _narration.ProbeTop() : null;
            if (top != null && !ReferenceEquals(top.Identity, _topBefore))
            {
                _log.Info($"Tour: {stop.Name} opened, '{top.ScreenName}', {Count(top.RowCount, "row")}.");
                _walked = top.Identity;
                _lastPosition = top.Position;
                _readPosition = int.MinValue;
                _moves = 0;
                _walkedHere = true;
                Enter(Step.Walking, now);
                return;
            }

            if (now - _since < WaitToOpen)
            {
                return;
            }

            if (open)
            {
                // The game's state is known: its screen stands open. The mod's silence is a finding.
                Finding($"{stop.Name} opened, and the mod narrates nothing on it");
                BeginClose(stop, own: true, now);
                return;
            }

            Stop($"{stop.Name} did not open within {WaitToOpen.TotalSeconds} seconds");
        }

        private void Walking(DateTime now)
        {
            TourStop stop = Current;
            TopScreenProbe? top = _narration.ProbeTop();
            if (top == null || !ReferenceEquals(top.Identity, _walked))
            {
                Stop($"{stop.Name} went away by itself while the tour walked it");
                return;
            }

            // The row under the cursor, read once at each place it stands on.
            if (top.Position >= 0 && top.Position != _readPosition)
            {
                _readPosition = top.Position;
                _rowsHere++;
                if (string.IsNullOrWhiteSpace(top.RowText))
                {
                    Finding($"'{top.ScreenName}', row {top.Position + 1} of {top.RowCount} has no text");
                }
            }

            if (top.RowCount == 0)
            {
                Finding($"'{top.ScreenName}' has no rows");
                BeginClose(stop, own: true, now);
                return;
            }

            if (top.Position >= top.RowCount - 1)
            {
                BeginClose(stop, own: true, now);
                return;
            }

            if (_moves > 0 && top.Position == _lastPosition)
            {
                string from = top.Position < 0 ? "above the first row" : $"row {top.Position + 1}";
                Finding($"'{top.ScreenName}': the cursor did not move from {from}, of {top.RowCount}");
                BeginClose(stop, own: true, now);
                return;
            }

            if (_moves >= RowCap)
            {
                Finding($"'{top.ScreenName}' has more than {RowCap} rows; the first {RowCap} were walked");
                BeginClose(stop, own: true, now);
                return;
            }

            _lastPosition = top.Position;
            _narration.MoveNext();
            _moves++;
        }

        private void BeginClose(TourStop stop, bool own, DateTime now)
        {
            if (!_game.Close(stop))
            {
                Stop($"{stop.Name}: the call its Escape ends in could not be made");
                return;
            }

            _closing = stop;
            _closingOwn = own;
            Enter(Step.Closing, now);
        }

        private void Closing(DateTime now)
        {
            TourStop stop = _closing!;
            if (!_game.IsOpen(stop) && _game.IsMapUp)
            {
                _log.Info($"Tour: {stop.Name} closed.");
                if (_closingOwn)
                {
                    _screens += _walkedHere ? 1 : 0;
                    _rows += _rowsHere;
                    _index++;
                }

                Enter(Step.BeforeStop, now);
                return;
            }

            if (now - _since >= WaitToClose)
            {
                Stop(_game.IsOpen(stop)
                    ? $"{stop.Name} did not close within {WaitToClose.TotalSeconds} seconds"
                    : $"the map did not come back within {WaitToClose.TotalSeconds} seconds after {stop.Name} closed");
            }
        }

        private void Skip(TourStop stop, DateTime now)
        {
            _skipped.Add(stop.Name);
            _index++;
            Enter(Step.BeforeStop, now - SettleBetween);
        }

        private void Finish()
        {
            _step = Step.Done;
            string skipped = _skipped.Count == 0 ? "none skipped" : "skipped: " + string.Join(", ", _skipped);
            _log.Info($"{DoneLine} {Count(_screens, "screen")} walked, {Count(_rows, "row")}; {skipped}. Findings: {_findings}.");
        }

        private void Stop(string reason)
        {
            _step = Step.Stopped;
            _log.Error($"{StoppedLine} {reason}. Nothing more is done; the check start closes the game through its window.");
        }

        private void Finding(string text)
        {
            _findings++;
            _log.Warn($"Tour: {text}.");
        }

        private void Enter(Step step, DateTime since)
        {
            _step = step;
            _since = since;
        }

        private static string Count(int count, string what) => count == 1 ? $"1 {what}" : $"{count} {what}s";
    }
}
