using System;
using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// One formation's card on the battle order panel, as numbers and names: what the
    /// sighted card shows (the prefab OrderTroopItem.xml, v1.5.7). Read from the game
    /// when it is spoken, never kept.
    /// </summary>
    public sealed class FormationCard
    {
        /// <param name="key">The digit that selects the formation.</param>
        /// <param name="kinds">Its troops by kind, as the card's icons count them. May be empty.</param>
        /// <param name="troops">The card's own total: the player is not counted.</param>
        /// <param name="morale">The morale bar's number; null when the game gives none.</param>
        /// <param name="ammunitionPercent">The ammunition bar; null for a formation that does not shoot.</param>
        /// <param name="captain">The captain's name; null without one.</param>
        /// <param name="selected">Whether orders go to it now.</param>
        public FormationCard(
            string key, IReadOnlyList<(string Kind, int Count)> kinds, int troops, int? morale, int? ammunitionPercent, string? captain, bool selected)
        {
            Key = key ?? string.Empty;
            Kinds = kinds ?? Array.Empty<(string, int)>();
            Troops = troops;
            Morale = morale;
            AmmunitionPercent = ammunitionPercent;
            Captain = string.IsNullOrWhiteSpace(captain) ? null : captain!.Trim();
            Selected = selected;
        }

        public string Key { get; }

        public IReadOnlyList<(string Kind, int Count)> Kinds { get; }

        public int Troops { get; }

        public int? Morale { get; }

        public int? AmmunitionPercent { get; }

        public string? Captain { get; }

        public bool Selected { get; }
    }
}
