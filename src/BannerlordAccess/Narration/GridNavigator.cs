using System;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The cursor over a GridSource (round 78, user design): arrows move one cell in the
    /// chess-board frame — Right along the letters, Up along the numbers — and every
    /// move speaks the cell it lands on. The first press reads the starting cell
    /// without moving (the list cursor's first Down lands on item one the same way);
    /// an edge re-reads the cell with ", edge" so the board's shape is audible; a
    /// single-row track treats Up and Down as edges. Space activates the cell, Enter
    /// runs the surface's own action when it has one and activates otherwise. Bounds
    /// are re-read from the source on every move.
    /// </summary>
    public sealed class GridNavigator
    {
        public const string NothingToDo = "Nothing to do here.";

        private readonly GridSource _source;
        private bool _entered;

        public GridNavigator(GridSource source)
        {
            _source = source;
        }

        public int X { get; private set; }

        public int Y { get; private set; }

        /// <summary>What the panel key says on coming to the grid: the declaration's own word.</summary>
        public string Name => _source.Name;

        /// <summary>What the panel key says on going from the grid to the screen's list: the declaration's own words.</summary>
        public string ListName => _source.ListName;

        public string MoveLeft() => Move(-1, 0);

        public string MoveRight() => Move(1, 0);

        public string MoveUp() => Move(0, 1);

        public string MoveDown() => Move(0, -1);

        public string Read() => _source.CellText(X, Y);

        public string Activate() => ActivateCell(X, Y);

        /// <summary>What Enter does on the cell under the cursor now, to be run once the key comes up, wherever the cursor went.</summary>
        public Func<string> RememberEnter()
        {
            (int x, int y) = (X, Y);
            return () => _source.Enter?.Invoke() ?? ActivateCell(x, y);
        }

        private string ActivateCell(int x, int y) => _source.ActivateCell(x, y) ?? NothingToDo;

        private string Move(int dx, int dy)
        {
            if (!_entered)
            {
                _entered = true;
                Clamp();
                return Read();
            }

            int newX = X + dx;
            int newY = Y + dy;
            if (newX < 0 || newY < 0 || newX >= _source.Width() || newY >= _source.Height())
            {
                Clamp();
                return $"{Read()}, edge";
            }

            X = newX;
            Y = newY;
            return Read();
        }

        /// <summary>A board that shrank (a new game on the same screen) must not leave the cursor outside it.</summary>
        private void Clamp()
        {
            int width = _source.Width();
            int height = _source.Height();
            if (X >= width)
            {
                X = width > 0 ? width - 1 : 0;
            }

            if (Y >= height)
            {
                Y = height > 0 ? height - 1 : 0;
            }
        }
    }
}
