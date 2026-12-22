using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The arrows that are held on a list (round 149, the owner's wish): one more row, or one
    /// more step of an amount (RowMarks.Scale). Which key is held, and since when, is the key
    /// table's. Windows repeats a held key to the screen reader too, which cuts off at each
    /// repeat what is being said (read from NVDA's source). So the steps are hardly heard, and
    /// what the arrow came to is read when it is let go.
    /// </summary>
    public sealed partial class NarrationCoordinator
    {
        /// <summary>
        /// What the last step of an arrow left: the screen and the list it was on, the words of a
        /// step of a value, and how many have gone from the row since the arrow was pressed.
        /// </summary>
        private sealed class ArrowStep
        {
            public ArrowStep(NarrationContext context, string? said, int gone = 0)
            {
                Context = context;
                Navigator = context.Navigator;
                Said = said;
                Gone = gone;
            }

            public NarrationContext Context { get; }

            public ListNavigator? Navigator { get; }

            public string? Said { get; }

            /// <summary>Counted where the row says how many it holds (RowStock).</summary>
            public int Gone { get; }
        }

        /// <summary>Null where a held arrow goes nowhere: it opened or switched something, or no arrow is down.</summary>
        private ArrowStep? _arrowStep;

        /// <summary>One more row for an arrow that is held. False at the list's end, and where its screen is not in charge any more.</summary>
        public bool GoOnMoving(int direction)
        {
            ListNavigator? list = ScreenOfTheArrow()?.Navigator;
            if (list == null || !ReflectionAccess.Guard(_log, "row beside the cursor", false, () => list.HasRowBeside(direction)))
            {
                return false;
            }

            if (direction > 0)
            {
                MoveNext();
            }
            else
            {
                MovePrevious();
            }

            return true;
        }

        /// <summary>One more step of the amount under the cursor. False where the step changed nothing, which is its end.</summary>
        public bool GoOnAdjusting(int direction, int magnitude)
        {
            NarrationContext? context = ScreenOfTheArrow();
            return context != null && StepValue(context, direction, magnitude, saidBefore: _arrowStep!.Said);
        }

        /// <summary>
        /// The words for one step of the row's value. A row that says how many it holds
        /// (RowStock) has left the list with its last one, and all that went since the arrow was
        /// pressed is said in its place. What a step took is counted on the row, before it and
        /// after it: with Shift or Ctrl the game moves more than one.
        /// </summary>
        /// <param name="gone">How many have gone since the arrow was pressed, this step's among them.</param>
        private string? StepOfTheRow(NarrationContext context, int step, out int gone)
        {
            int row = context.Navigator!.CurrentIndex;
            gone = _arrowStep?.Gone ?? 0;
            RowStock? stock = context.Source?.StockAt?.Invoke(row);
            if (stock == null)
            {
                return context.AdjustAt!(row, step);
            }

            string? said = null;
            int went = ScreenRows.Gone(stock.Left, () => said = context.AdjustAt!(row, step));
            gone += went;
            return went > 0 && stock.Left() == 0 ? stock.AllGone(gone) : said;
        }

        /// <summary>
        /// A held arrow is over. What it came to is read as it is now. The row of an amount can be
        /// gone, as that of a stack whose last one went to the other side: what the last step said
        /// is then said again.
        /// </summary>
        /// <param name="toRead">Whether it went on and was let go.</param>
        public void ArrowIsOver(bool toRead)
        {
            NarrationContext? context = toRead ? ScreenOfTheArrow() : null;
            string? said = _arrowStep?.Said;
            _arrowStep = null;
            if (context == null)
            {
                return;
            }

            if (said != null && context.Navigator!.CurrentIndex < 0)
            {
                _screenReader.Announce(said, AnnouncementPriority.Interrupt);
            }
            else
            {
                ReadCurrent();
            }
        }

        /// <summary>The screen that the arrow's last step was on, while it is in charge and shows the same list; null otherwise. A look, and no gesture.</summary>
        private NarrationContext? ScreenOfTheArrow()
        {
            PurgeDeadContexts();
            NarrationContext? context = PeekAvailableTop();
            return context != null && _arrowStep != null
                && ReferenceEquals(context, _arrowStep.Context) && ReferenceEquals(context.Navigator, _arrowStep.Navigator)
                ? context
                : null;
        }
    }
}
