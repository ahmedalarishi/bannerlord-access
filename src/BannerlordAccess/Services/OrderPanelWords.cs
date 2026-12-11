using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// One formation's card on the battle order panel, as numbers and names: what the
    /// sighted card shows (the prefab OrderTroopItem.xml, v1.5.7). Read from the game
    /// when it is spoken, never kept.
    /// </summary>
    internal sealed class FormationCard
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

    /// <summary>
    /// The battle order panel in words (round 111, the user's ask: Backspace reads the
    /// formation cards, and the whole panel is generally accessible). Pure: the
    /// game-facing reader is <c>Hooks/OrderPanelNarrator</c>.
    ///
    /// What is spoken where:
    ///  - the panel opened with its own key (Backspace): "Orders open", the cards, the
    ///    sets with their keys;
    ///  - an order set opened: its orders with their keys, and what the selected
    ///    formations are doing now marked "active" (the sighted highlight);
    ///  - the overview on demand (Ctrl plus O): the same as the opened panel, live,
    ///    without opening it.
    ///
    /// The four kinds of troops are the mod's own words for the card's four icons.
    /// </summary>
    internal static class OrderPanelWords
    {
        public const string Closed = "Orders closed.";

        public const string NoTroops = "No troops to command.";

        /// <summary>F1 to F9 in a scene without the order panel, such as the training field or a walk in a town.</summary>
        public const string NoBattleOrders = "No battle orders here.";

        /// <summary>A kind of troops by the game's formation class number; null for a number the mod has no word for.</summary>
        public static string? KindWord(int formationClass)
        {
            switch (formationClass)
            {
                case 0: return "Infantry";
                case 1: return "Archers";
                case 2: return "Cavalry";
                case 3: return "Horse archers";
                default: return null;
            }
        }

        /// <summary>One card: the digit, the troops by kind, then what its bars and portrait show.</summary>
        public static string Card(FormationCard card)
        {
            if (card == null)
            {
                throw new ArgumentNullException(nameof(card));
            }

            var parts = new List<string>();
            if (card.Kinds.Count == 1)
            {
                // One kind: the card's own total, which leaves the player out.
                parts.Add($"{card.Kinds[0].Kind} {Number(card.Troops)}");
            }
            else if (card.Kinds.Count > 1)
            {
                parts.AddRange(card.Kinds.Select(kind => $"{kind.Kind} {Number(kind.Count)}"));
            }
            else
            {
                parts.Add($"{Number(card.Troops)} troops");
            }

            if (card.Morale.HasValue)
            {
                parts.Add($"morale {Number(card.Morale.Value)}");
            }

            if (card.AmmunitionPercent.HasValue)
            {
                parts.Add($"ammunition {Number(card.AmmunitionPercent.Value)} percent");
            }

            if (card.Captain != null)
            {
                parts.Add($"captain {card.Captain}");
            }

            return $"{card.Key}: {string.Join(", ", parts)}";
        }

        /// <summary>Every card as a sentence, then who is selected, once.</summary>
        public static string Cards(IReadOnlyList<FormationCard> cards)
        {
            if (cards == null || cards.Count == 0)
            {
                return NoTroops;
            }

            string sentences = string.Join(" ", cards.Select(card => Card(card) + "."));
            string? selection = Selection(cards);
            return selection == null ? sentences : sentences + " " + selection;
        }

        private static string? Selection(IReadOnlyList<FormationCard> cards)
        {
            List<string> chosen = cards.Where(card => card.Selected).Select(card => card.Key).ToList();
            if (chosen.Count == 0)
            {
                return "None selected.";
            }

            if (chosen.Count == cards.Count)
            {
                return cards.Count == 1 ? null : "All selected.";
            }

            return LabelWords.Selected(JoinWithAnd(chosen)) + ".";
        }

        /// <summary>
        /// A key as it is on the keyboard. The game names a key by its code: an order key
        /// is "F1", a digit of the top row "D1". Without a name the place in the list
        /// stands for it, as the game's default keys have it.
        /// </summary>
        public static string KeyWord(string? keyId, int index)
        {
            string id = (keyId ?? string.Empty).Trim();
            if (id.Length == 0)
            {
                return "F" + Number(index + 1);
            }

            if (id.Length == 2 && id[0] == 'D' && char.IsDigit(id[1]))
            {
                return id.Substring(1);
            }

            return id;
        }

        /// <summary>The sets with their keys: "F1 Charge, F2 Line".</summary>
        public static string Sets(IReadOnlyList<(string Key, string Name)> sets)
        {
            return sets == null ? string.Empty : string.Join(", ", sets.Select(set => $"{set.Key} {set.Name}"));
        }

        /// <summary>An opened set: its name, then its orders with their keys and their marks.</summary>
        public static string SetOpened(string setName, IReadOnlyList<(string Key, string Name, string State)> orders)
        {
            IEnumerable<string> parts = (orders ?? Array.Empty<(string, string, string)>())
                .Select(order => $"{order.Key} {order.Name}{StateMark(order.State)}");
            return $"{setName}. {string.Join(", ", parts)}.";
        }

        /// <summary>The game's order states (OrderState, v1.5.7) as the mark a sighted player sees on the order.</summary>
        private static string StateMark(string? state)
        {
            switch (state)
            {
                case "Active": return ", active";
                case "PartiallyActive": return ", partly active";
                case "Disabled": return ", not available";
                default: return string.Empty;
            }
        }

        /// <summary>The panel opened with its own key.</summary>
        public static string PanelOpened(IReadOnlyList<FormationCard> cards, IReadOnlyList<(string Key, string Name)> sets)
        {
            return JoinSentences("Orders open.", Cards(cards), SetsSentence(sets));
        }

        /// <summary>The same on demand, without opening the panel.</summary>
        public static string Overview(IReadOnlyList<FormationCard> cards, IReadOnlyList<(string Key, string Name)> sets)
        {
            return JoinSentences(
                "Battle orders.",
                Cards(cards),
                SetsSentence(sets),
                "Backspace opens and closes the order panel. Digits select formations. F9 goes back inside a set.");
        }

        /// <summary>
        /// Whether a formation gets a card on the panel, by the game's own rule
        /// (MissionOrderTroopControllerVM.UpdateTroops, v1.5.7): it has troops, and while the
        /// player steers their own body, troops besides the player.
        /// </summary>
        /// <param name="units">The formation's units, the player among them when they stand in it.</param>
        /// <param name="playerInIt">Whether the player stands in the formation.</param>
        /// <param name="playerSteers">The game's test: the player has no body, or steers their own.</param>
        public static bool HasCard(int units, bool playerInIt, bool playerSteers)
        {
            return units > 0 && (!playerSteers || !playerInIt || units > 1);
        }

        /// <summary>The card's number (OrderTroopItemVM.CurrentMemberCount, v1.5.7): the player is not counted.</summary>
        public static int CardTroops(int units, bool playerInIt)
        {
            return playerInIt ? units - 1 : units;
        }

        /// <summary>
        /// The selection readout after a change: "Commanding: Infantry 14, Cavalry 11." It
        /// counts as the cards count, and leaves out a formation that has no card (round 134,
        /// the owner's choice: it had counted the player, and named the player's own formation).
        /// </summary>
        public static string Commanding(IEnumerable<(string Name, int Units, bool PlayerInIt)> selected, bool playerSteers)
        {
            List<string> parts = (selected ?? Array.Empty<(string, int, bool)>())
                .Where(formation => HasCard(formation.Units, formation.PlayerInIt, playerSteers))
                .Select(formation => $"{formation.Name} {Number(CardTroops(formation.Units, formation.PlayerInIt))}")
                .ToList();
            return parts.Count == 0 ? "No formation selected." : $"Commanding: {string.Join(", ", parts)}.";
        }

        /// <summary>
        /// An executed order. The game's own message names the formations and the order;
        /// when it has none (no formation was listening), the order alone is said.
        /// </summary>
        public static string Executed(string? gamesOwnLine, string orderName)
        {
            return string.IsNullOrWhiteSpace(gamesOwnLine) ? $"Ordered: {orderName}." : gamesOwnLine!.Trim();
        }

        private static string? SetsSentence(IReadOnlyList<(string Key, string Name)> sets)
        {
            string text = Sets(sets);
            return text.Length == 0 ? null : text + ".";
        }

        private static string JoinSentences(params string?[] sentences)
        {
            return string.Join(" ", sentences.Where(sentence => !string.IsNullOrWhiteSpace(sentence)));
        }

        private static string JoinWithAnd(IReadOnlyList<string> items)
        {
            if (items.Count == 1)
            {
                return items[0];
            }

            return string.Join(", ", items.Take(items.Count - 1)) + " and " + items[items.Count - 1];
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
