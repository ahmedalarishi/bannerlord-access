using System;
using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The battle order panel as it stands at one moment: a card for each formation that has
    /// troops, and the order sets with their keys. Read from the game when it is spoken, never
    /// kept.
    /// </summary>
    public sealed class OrderPanel
    {
        public OrderPanel(IReadOnlyList<FormationCard> cards, IReadOnlyList<(string Key, string Name)> sets)
        {
            Cards = cards ?? throw new ArgumentNullException(nameof(cards));
            Sets = sets ?? throw new ArgumentNullException(nameof(sets));
        }

        public IReadOnlyList<FormationCard> Cards { get; }

        public IReadOnlyList<(string Key, string Name)> Sets { get; }
    }
}
