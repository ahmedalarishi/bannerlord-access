namespace BannerlordAccess.Services
{
    /// <summary>What the order panel did that is worth a line of its own.</summary>
    internal enum OrderPanelChange
    {
        None,

        /// <summary>It was opened with its own key: nothing else says so.</summary>
        Opened,

        /// <summary>It was closed without an order being given.</summary>
        Closed,
    }

    /// <summary>
    /// When "Orders open" and "Orders closed" are said (round 111). Pure: one
    /// observation a frame.
    ///
    /// The game's order panel opens in three ways (GauntletOrderUIHandler and
    /// MissionOrderVM, decompiled v1.5.7): on its own key, Backspace by default
    /// (ViewOrders); on a digit that selects a formation; and on an order key that
    /// opens a set. A digit already says whom it selected and an order key reads its
    /// set, so only the panel's own key gets "Orders open", with the formation cards.
    ///
    /// It closes by itself after every order given with a key (TryCloseToggleOrder),
    /// and the order's own line has just said what happened. "Orders closed" is for a
    /// panel closed without an order: its own key again, or Escape.
    ///
    /// The mod reads the panel key raw, and the game's handler may run before or after
    /// the mod within a frame, so a key press counts for a few frames. The same slack
    /// holds between an order and the closing that follows it.
    /// </summary>
    internal sealed class OrderPanelWatch
    {
        /// <summary>How many frames a key press or an order stays "just now".</summary>
        internal const int SlackFrames = 3;

        private bool _wasShown;
        private int _framesSinceKey = int.MaxValue;
        private int _framesSinceOrder = int.MaxValue;

        /// <param name="shown">Whether the game's order panel is open in this frame.</param>
        /// <param name="panelKeyPressed">Whether the panel's own key went down in this frame.</param>
        /// <param name="orderExecuted">Whether an order was given since the last frame.</param>
        public OrderPanelChange Observe(bool shown, bool panelKeyPressed, bool orderExecuted)
        {
            _framesSinceKey = panelKeyPressed ? 0 : Older(_framesSinceKey);
            _framesSinceOrder = orderExecuted ? 0 : Older(_framesSinceOrder);

            OrderPanelChange change = OrderPanelChange.None;
            if (shown && !_wasShown)
            {
                if (_framesSinceKey <= SlackFrames)
                {
                    change = OrderPanelChange.Opened;
                }
            }
            else if (!shown && _wasShown)
            {
                if (_framesSinceOrder > SlackFrames)
                {
                    change = OrderPanelChange.Closed;
                }
            }

            _wasShown = shown;
            return change;
        }

        /// <summary>A new battle: nothing is open, nothing was pressed.</summary>
        public void Forget()
        {
            _wasShown = false;
            _framesSinceKey = int.MaxValue;
            _framesSinceOrder = int.MaxValue;
        }

        private static int Older(int frames) => frames == int.MaxValue ? int.MaxValue : frames + 1;
    }
}
