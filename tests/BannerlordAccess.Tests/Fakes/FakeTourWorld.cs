using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The game and the mod's narration as an unattended tour meets them, in one fake: a map
    /// that is up or not, a campaign's time, a question, the map's bar, and screens that open
    /// over the map with rows a cursor walks. A stop opens and closes at once, unless a test
    /// says otherwise.
    /// </summary>
    public sealed class FakeTourWorld : ITourGame, ITourNarration
    {
        private readonly Dictionary<TourStop, List<string>> _rows = new Dictionary<TourStop, List<string>>();
        private readonly object _mapIdentity = new object();
        private TourStop? _open;
        private object _openIdentity = new object();
        private int _position = -1;

        public bool IsMapUp { get; set; } = true;

        public bool IsIronman { get; set; }

        public string TimeControl { get; set; } = "Stop";

        public bool IsQuestionUp { get; set; }

        public int SavesRefused { get; set; }

        public string? Fault { get; set; }

        public string? MapPopup { get; set; }

        public List<string> Bar { get; } = new List<string>();

        public IReadOnlyList<string> BarElements => Bar;

        /// <summary>The game's refusals, by stop.</summary>
        public Dictionary<TourStop, string> Refusals { get; } = new Dictionary<TourStop, string>();

        /// <summary>Stops the game opens and the mod does not narrate.</summary>
        public HashSet<TourStop> Unnarrated { get; } = new HashSet<TourStop>();

        /// <summary>Stops that do not open when asked.</summary>
        public HashSet<TourStop> NeverOpen { get; } = new HashSet<TourStop>();

        /// <summary>Stops that stay open when their Escape's call is made.</summary>
        public HashSet<TourStop> NeverClose { get; } = new HashSet<TourStop>();

        /// <summary>Stops whose Escape's call cannot be made.</summary>
        public HashSet<TourStop> Unclosable { get; } = new HashSet<TourStop>();

        /// <summary>A screen whose cursor stays where it is.</summary>
        public bool CursorStuck { get; set; }

        /// <summary>The rows the mod narrates where no screen of the tour stands over the map; none when null.</summary>
        public string[]? MapRows { get; set; }

        public List<string> Calls { get; } = new List<string>();

        public int Moves { get; private set; }

        public TourStop? OpenStop => _open;

        /// <summary>Gives a stop the rows its screen shows, and puts it on the bar where the bar opens it.</summary>
        public void Has(TourStop stop, params string[] rows)
        {
            _rows[stop] = rows.ToList();
            if (stop.BarElement != null && !Bar.Contains(stop.BarElement))
            {
                Bar.Add(stop.BarElement);
            }
        }

        /// <summary>The game opens a stop by itself, as it opens its escape menu when its window loses focus.</summary>
        public void OpensByItself(TourStop stop)
        {
            _open = stop;
            _openIdentity = new object();
            _position = -1;
        }

        public string? Refusal(TourStop stop) => Refusals.TryGetValue(stop, out string? reason) ? reason : null;

        public void Open(TourStop stop)
        {
            Calls.Add("open " + stop.Name);
            if (!NeverOpen.Contains(stop))
            {
                OpensByItself(stop);
            }
        }

        public bool IsOpen(TourStop stop) => _open == stop;

        public bool Close(TourStop stop)
        {
            Calls.Add("close " + stop.Name);
            if (Unclosable.Contains(stop))
            {
                return false;
            }

            if (_open == stop && !NeverClose.Contains(stop))
            {
                _open = null;
            }

            return true;
        }

        public TopScreenProbe? ProbeTop()
        {
            if (_open == null || Unnarrated.Contains(_open))
            {
                return MapRows == null ? null : new TopScreenProbe("the map", _mapIdentity, MapRows.Length, -1, null);
            }

            List<string> rows = _rows.TryGetValue(_open, out List<string>? known) ? known : new List<string>();
            string? text = _position >= 0 && _position < rows.Count ? rows[_position] : null;
            return new TopScreenProbe(_open.Name, _openIdentity, rows.Count, _position, text);
        }

        public void MoveNext()
        {
            Moves++;
            if (_open == null || CursorStuck)
            {
                return;
            }

            int count = _rows.TryGetValue(_open, out List<string>? rows) ? rows.Count : 0;
            _position = count == 0 ? -1 : System.Math.Min(_position + 1, count - 1);
        }
    }
}
