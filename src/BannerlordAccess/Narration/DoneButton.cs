using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The game's Done button on a screen whose Enter is the game's and presses it (round 147,
    /// the owner's choice). While the button is grey, Enter does nothing, and only a tooltip
    /// on the button tells why. The names are the view model's, dotted where the button
    /// belongs to a part of the screen.
    /// </summary>
    public sealed class DoneButton
    {
        /// <summary>The flag that the button can be pressed. A screen that has the opposite one names it in <see cref="DisabledProperty"/>.</summary>
        public string? EnabledProperty { get; set; }

        /// <summary>The flag that the button is grey, in place of <see cref="EnabledProperty"/>.</summary>
        public string? DisabledProperty { get; set; }

        /// <summary>A flag that is up while one of the game's popups lies over the screen: Enter is then the popup's.</summary>
        public string? CoveredProperty { get; set; }

        /// <summary>The button's tooltip, which holds the reason while it is grey; null for a button that has none (round 164).</summary>
        public string? HintProperty { get; set; } = "DoneHint";

        /// <summary>
        /// A text of the screen's own that says what to do first, where the button has no tooltip
        /// (round 160): a child's education asks for a choice, and so do the stages of character
        /// creation. It stands in place of <see cref="HintProperty"/>.
        /// </summary>
        public string? ReasonProperty { get; set; }

        /// <summary>
        /// The mod's own words for what to do first, where the game gives no reason anywhere and a
        /// row of the screen's says them (round 164): the troop transfer of a battle. They follow
        /// the button's text.
        /// </summary>
        public string? OwnReason { get; set; }

        /// <summary>The button's text.</summary>
        public string TextProperty { get; set; } = "DoneText";

        /// <summary>Where the game's reason is read; null for a button it gives none for.</summary>
        internal string? ReasonPath => ReasonProperty ?? (HintProperty == null ? null : HintProperty + ".HintText");

        /// <summary>
        /// What Enter has to say now: the game's reason, or, where the game gives none, the
        /// button as it stands there, "Done, disabled". Null while Enter presses it.
        /// </summary>
        public string? Refusal(object viewModel, LogService log)
        {
            if (!IsGrey(viewModel, log))
            {
                return null;
            }

            return Reason(viewModel, log)
                ?? $"{ReflectionAccess.ReadPropertyAsText(viewModel, TextProperty, log)}, {RowWords.Disabled(OwnReason)}";
        }

        /// <summary>A screen's opening words, with the game's reason behind them while its Enter would do nothing.</summary>
        public string HintWithReason(string hint, object viewModel, LogService log)
        {
            string? reason = IsGrey(viewModel, log) ? Reason(viewModel, log) : null;
            return reason == null ? hint : $"{hint} {reason}";
        }

        /// <summary>A flag that cannot be read, since the part of the screen with the button is not there, claims nothing.</summary>
        private bool IsGrey(object viewModel, LogService log) =>
            ReflectionAccess.ReadProperty<object>(viewModel, EnabledProperty ?? DisabledProperty, log) is bool flag
            && flag == (EnabledProperty == null)
            && !ReflectionAccess.ReadProperty<bool>(viewModel, CoveredProperty, log);

        private string? Reason(object viewModel, LogService log) =>
            ReflectionAccess.ReadPropertyAsText(viewModel, ReasonPath, log);
    }
}
