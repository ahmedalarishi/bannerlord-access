using System;
using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// A row of the mod's own behind the rows of the game's list, on a screen of the game's (round
    /// 163, the owner's choice): the menu of a siege has one that opens the siege's engines, which
    /// the game keeps on the map for the mouse. It stands last, so the game's own rows keep their
    /// places. It is there only while it has something to lead to, asked anew at every key.
    /// </summary>
    internal sealed class AddedRow
    {
        private readonly Func<object, LogService, string?> _textNow;
        private readonly Action _press;

        /// <param name="textNow">The row's text on the screen's view model; null while the row is not there.</param>
        /// <param name="press">What a press does on it, with the keys that press a row of that screen. What it opens speaks for itself.</param>
        internal AddedRow(Func<object, LogService, string?> textNow, Action press)
        {
            _textNow = textNow ?? throw new ArgumentNullException(nameof(textNow));
            _press = press ?? throw new ArgumentNullException(nameof(press));
        }

        /// <summary>The row as a list of its own, empty while the row is not there. It has an identity, so the cursor on it stays with it as the game fills its list anew.</summary>
        internal ListSource ListOn(object viewModel, LogService log) => PanelRow.ToSource(() =>
        {
            var rows = new List<PanelRow>();
            if (_textNow(viewModel, log) is string text)
            {
                rows.Add(new PanelRow(() => text, activate: _press, identity: this));
            }

            return rows;
        });
    }
}
