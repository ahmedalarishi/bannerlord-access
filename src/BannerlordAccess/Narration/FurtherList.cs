using System;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// A list of the mod's own that Slash goes on to from a screen, once the screen's side panels
    /// are through (round 158): the map's notices, from a menu that covers the map. The list is a
    /// screen of its own, and its close names the screen beneath again. While it has nothing in
    /// it the key passes it by, and no hint names it.
    /// </summary>
    internal sealed class FurtherList
    {
        private readonly string _name;
        private readonly Func<bool> _hasRows;
        private readonly Action _open;

        /// <param name="name">As a hint names it after "the": "notices".</param>
        /// <param name="hasRows">Whether it has something in it, asked anew each time.</param>
        internal FurtherList(string name, Func<bool> hasRows, Action open)
        {
            _name = name ?? throw new ArgumentNullException(nameof(name));
            _hasRows = hasRows ?? throw new ArgumentNullException(nameof(hasRows));
            _open = open ?? throw new ArgumentNullException(nameof(open));
        }

        /// <summary>The list's name while it has something in it; null while it has not.</summary>
        internal string? NameNow => _hasRows() ? _name : null;

        internal void Open() => _open();
    }
}
