using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// A short list that opens in the place of the one it was opened from, on the same screen: a
    /// party's popup on a panel with portraits (round 118), and since round 163 on a class of its
    /// own. A key on a row opens it, and the cursor stands on the row that matters there. Left closes
    /// it, and the cursor is back on the row it was opened from, wherever that one stands by then, or
    /// on the one in its place where it has gone.
    ///
    /// It can hold something open in the game, such as a popup. That goes with it, whatever closes it:
    /// Left, a row of its own, or the focus leaving the screen. One that holds nothing open, as a
    /// panel of the clan screen (round 166), stays where the focus leaves the screen for a while.
    /// </summary>
    internal sealed class ListInAListsPlace
    {
        private readonly Action? _closeInTheGame;

        /// <summary>What it is open for; null while the screen's own list is there.</summary>
        private object? _opener;

        /// <summary>Where the opener's row stood in the screen's own list: one that has gone leaves its place to the next.</summary>
        private int _openersPlace;

        // Where the next rebuild stands: on the row that matters once it has opened, on the
        // opener's row once it has closed, also where the focus left the screen.
        private bool _hasJustOpened;
        private object? _backTo;

        /// <param name="closeInTheGame">Closes what the list holds open in the game. Left out, it holds nothing open.</param>
        internal ListInAListsPlace(Action? closeInTheGame = null)
        {
            _closeInTheGame = closeInTheGame;
        }

        /// <summary>What the list was opened from; null while it is not open.</summary>
        internal object? Opener => _opener;

        /// <summary>The game has opened its side: the list takes the place of the screen's own.</summary>
        /// <param name="opener">What it is open for, as a row of the screen's own list stands for it.</param>
        internal void Open(object opener)
        {
            _opener = opener ?? throw new ArgumentNullException(nameof(opener));
            _hasJustOpened = true;
        }

        /// <summary>Closes it, and the game's side with it. Nothing is said of it: the opener's row reads itself.</summary>
        internal string Close()
        {
            GoBack();
            _closeInTheGame?.Invoke();
            return string.Empty;
        }

        /// <summary>For a row's Left (PanelRow.Adjust): it closes the list. Right does nothing.</summary>
        internal string? CloseOnLeft(int direction) => direction < 0 ? Close() : null;

        /// <summary>The way back alone, for what closes the game's side itself.</summary>
        internal void GoBack()
        {
            _backTo = _opener;
            _opener = null;
        }

        /// <summary>The focus left the screen, or the screen closes: where the list is open, it goes with it.</summary>
        internal void LetGo()
        {
            bool wasOpen = _opener != null;
            GoBack();
            if (wasOpen)
            {
                _closeInTheGame?.Invoke();
            }
        }

        /// <summary>The screen's list, with this one in its place while it is open.</summary>
        /// <param name="ownRows">The rows of the screen's own list.</param>
        /// <param name="rowsFor">The rows of this one, for what it is open for.</param>
        /// <param name="landingFor">The row of these that the cursor comes to.</param>
        /// <param name="standsFor">What a row of the screen's own list stands for, by which the opener's is found again.</param>
        /// <param name="headerAdjust">What Left and Right do above the first row while the screen's own list is there. Left out, nothing.</param>
        /// <param name="whatHappened">What the screen has to say of a press that the player answered since (ListSource.WhatHappened).</param>
        internal ListSource ToSource(
            Func<List<PanelRow>> ownRows, Func<object, List<PanelRow>> rowsFor, Func<object, int> landingFor, Func<PanelRow, object?> standsFor,
            Func<int, string?>? headerAdjust = null, Func<string?>? whatHappened = null)
        {
            return PanelRow.ToSource(
                () => _opener == null ? ownRows() : rowsFor(_opener),
                previous => FocusAfterRebuild(previous, ownRows, landingFor, standsFor),
                headerAdjust: direction => _opener == null ? headerAdjust?.Invoke(direction) : CloseOnLeft(direction),
                leave: _closeInTheGame == null ? null : LetGo,
                whatHappened: whatHappened,
                whichList: () => _opener);
        }

        private int FocusAfterRebuild(
            int previous, Func<List<PanelRow>> ownRows, Func<object, int> landingFor, Func<PanelRow, object?> standsFor)
        {
            bool opened = _hasJustOpened;
            object? backTo = _backTo;
            _hasJustOpened = false;
            _backTo = null;
            if (opened && _opener != null)
            {
                _openersPlace = PlaceOf(_opener, ownRows(), standsFor);
                return landingFor(_opener);
            }

            if (backTo == null)
            {
                return previous;
            }

            List<PanelRow> rows = ownRows();
            int row = PlaceOf(backTo, rows, standsFor);
            return row >= 0 ? row : Math.Min(_openersPlace, rows.Count - 1);
        }

        private static int PlaceOf(object opener, List<PanelRow> rows, Func<PanelRow, object?> standsFor) =>
            rows.FindIndex(row => Equals(standsFor(row), opener));
    }
}
