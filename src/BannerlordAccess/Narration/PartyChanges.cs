using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What the changes on the party screen do to the morale, the gold and the horses, by the
    /// lines that the game writes for it. The screen has them for everything that was changed on
    /// it (round 164), and each of its two popups for what was changed since it opened (round 165).
    /// </summary>
    internal sealed class PartyChanges : ScreenRows
    {
        internal PartyChanges(LogService log)
            : base(log)
        {
        }

        /// <summary>
        /// The lines in the screen's order, the last with the tooltip that names the horses. Each is
        /// there only while it has something to say (PartyVM.OnPartyMoraleChanged and the ones beside
        /// it, and PartyTroopManagerVM.UpdateLabels, read from the game's code, v1.5.7).
        /// </summary>
        /// <param name="holder">The screen's view model, or a popup's.</param>
        internal string?[] Lines(object holder)
        {
            string horses = Text(holder, "HorseChangeText");
            return new[]
            {
                Text(holder, "MoraleChangeText"),
                Text(holder, "GoldChangeText"),
                horses,
                horses.Length > 0 ? Tooltip(holder, "UsedHorsesHint") : null,
            };
        }

        /// <summary>F1 in a popup: its lines, and that nothing has changed where it has none.</summary>
        internal string InAPopup(object popup)
        {
            string changes = Said(Lines(popup));
            return changes.Length > 0 ? changes : "No changes yet.";
        }
    }
}
