using System;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// A list of the mod's own that a screen of the game's goes on to. Slash does it once the
    /// screen's side panels are through (round 158): from a menu that covers the map it is the map's
    /// notices, and in an army the choice between these and the army's panel (round 160). A row
    /// behind the game's own does it in the menu of a siege, whose engines are the list (round 163).
    /// The list is a screen of its own, and its close names the screen beneath again. While it has
    /// nothing in it the key passes it by, no hint names it, and the row is not there.
    /// </summary>
    internal sealed class FurtherList
    {
        private readonly Func<string?> _nameNow;
        private readonly Action _open;

        /// <param name="nameNow">As a hint names it after "the", "notices", or as its row says it. Null while it has nothing in it. Asked anew each time.</param>
        internal FurtherList(Func<string?> nameNow, Action open)
        {
            _nameNow = nameNow ?? throw new ArgumentNullException(nameof(nameNow));
            _open = open ?? throw new ArgumentNullException(nameof(open));
        }

        /// <summary>The list's name while it has something in it; null while it has not.</summary>
        internal string? NameNow => _nameNow();

        internal void Open() => _open();
    }
}
