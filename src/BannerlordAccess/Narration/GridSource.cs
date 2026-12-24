using System;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The delegate contract a two-dimensional surface satisfies (round 78, the tavern
    /// board games): its live extent, what each cell says under the cursor, what Space
    /// does on a cell (a spoken outcome, or null when there is nothing to do), and an
    /// optional Enter action of its own (rolling the dice) that falls back to the cell
    /// activation when absent. Every delegate re-reads the live game state per call —
    /// the never-cache rule — so a cell always says what stands on it now.
    /// It also hands in what the panel key says on either side: the surface's name, and the
    /// name of the screen's list beside it (round 169). The engine has no word of its own for them.
    /// </summary>
    public sealed class GridSource
    {
        public GridSource(
            Func<int> width,
            Func<int> height,
            Func<int, int, string> cellText,
            Func<int, int, string?> activateCell,
            string name,
            string listName,
            Func<string?>? enter = null)
        {
            Width = width;
            Height = height;
            CellText = cellText;
            ActivateCell = activateCell;
            Name = name;
            ListName = listName;
            Enter = enter;
        }

        public Func<int> Width { get; }

        public Func<int> Height { get; }

        /// <summary>(x, y) → the cell's spoken line, its own name included ("C4, your pawn, 3 moves").</summary>
        public Func<int, int, string> CellText { get; }

        /// <summary>(x, y) → the spoken outcome of Space on the cell; null when nothing applies.</summary>
        public Func<int, int, string?> ActivateCell { get; }

        /// <summary>What the panel key says on coming to the surface from the screen's list ("Board.").</summary>
        public string Name { get; }

        /// <summary>What the panel key says on going from the surface to the screen's list, with how the list is browsed ("Controls. Down browses them.").</summary>
        public string ListName { get; }

        /// <summary>Enter's own action, when the surface has one; null result falls through to the cell.</summary>
        public Func<string?>? Enter { get; }
    }
}
