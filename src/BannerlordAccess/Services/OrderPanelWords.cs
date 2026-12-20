using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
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

        /// <summary>A count of troops: "1 troop", "24 troops" (round 150; "1 troops" until then).</summary>
        public static string Troops(int count) => count == 1 ? "1 troop" : $"{Number(count)} troops";

        /// <summary>One card: the digit, the troops by kind, then what its bars and portrait show.</summary>
        public static string Card(FormationCard card)
        {
            if (card == null)
            {
                throw new ArgumentNullException(nameof(card));
            }

            var parts = new List<string>();
            if (card.Kinds.Count > 0)
            {
                parts.AddRange(card.Kinds.Select(kind => $"{kind.Kind} {Number(kind.Count)}"));
            }
            else
            {
                parts.Add(Troops(card.Troops));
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

        /// <summary>The place of Return among the order keys: the game's Select Order Return, after the eight orders.</summary>
        internal const int ReturnIndex = 8;

        /// <summary>The panel's own keys, said after the overview: as written while the game binds each as it starts (round 156).</summary>
        internal static readonly KeySentence[] PanelKeys =
        {
            KeySentence.OfTheGames("Backspace opens and closes the order panel.", "{0} opens and closes the order panel.", GameKeyId.ViewOrders),
            KeySentence.OfTheGames("Digits select formations.", "Each formation's key selects it.", GameKeyId.Hearers),
            KeySentence.OfTheGames("F9 goes back inside a set.", "{0} goes back inside a set.", GameKeyId.Orders[ReturnIndex]),
        };

        /// <summary>
        /// A formation's key on its card: its Select Group key, as the game binds it now and says
        /// it (OrderTroopItemVM, read from the game's code, v1.5.7). Its number where the game
        /// binds none, and past the eighth formation, which has no such key.
        /// </summary>
        internal static string FormationKey(IGameKeyBindings? game, int formationIndex)
        {
            GameKeyId[] hearers = GameKeyId.Hearers;
            string number = Number(formationIndex + 1);
            return formationIndex >= 0 && formationIndex + 1 < hearers.Length
                ? TheGamesKeys.SaidNow(game, hearers[formationIndex + 1]) ?? number
                : number;
        }

        /// <summary>
        /// A set's or an order's key: the one the game's panel shows, said as the game says it
        /// (round 156). Where the panel shows none, the key the game binds to its place in the
        /// list, Select Order 1 to 8 and Return after them; none where it binds none.
        /// </summary>
        /// <param name="shown">The key the panel shows, read from its own item; null for none.</param>
        internal static string KeyNow(IGameKeyBindings? game, Key? shown, int index)
        {
            if (shown is Key key)
            {
                return TheGamesKeys.SaidOrItsNumber(game, key);
            }

            GameKeyId[] orders = GameKeyId.Orders;
            return index >= 0 && index < orders.Length ? TheGamesKeys.SaidNow(game, orders[index]) ?? string.Empty : string.Empty;
        }

        /// <summary>The sets with their keys: "F1 Charge, F2 Line".</summary>
        public static string Sets(IReadOnlyList<(string Key, string Name)> sets)
        {
            return sets == null ? string.Empty : string.Join(", ", sets.Select(set => WithItsKey(set.Key, set.Name)));
        }

        /// <summary>An opened set: its name, then its orders with their keys and their marks.</summary>
        public static string SetOpened(string setName, IReadOnlyList<(string Key, string Name, string State)> orders)
        {
            IEnumerable<string> parts = (orders ?? Array.Empty<(string, string, string)>())
                .Select(order => WithItsKey(order.Key, order.Name) + StateMark(order.State));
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
        /// <param name="keys">The keys the game binds now: the panel's own are named as it binds them (round 156). Left out, as they start.</param>
        public static string Overview(IReadOnlyList<FormationCard> cards, IReadOnlyList<(string Key, string Name)> sets, KeyBindings? keys = null)
        {
            return JoinSentences(
                "Battle orders.",
                Cards(cards),
                SetsSentence(sets),
                KeySentence.Say(keys ?? new KeyBindings(KeyActions.All), PanelKeys));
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

        /// <summary>
        /// The selection readout after a change: "Commanding: Infantry 14, Cavalry 12." It
        /// counts as the cards count, the player among the troops of their own formation, and
        /// leaves out a formation that has no card (the owner's choices, rounds 134 and 149).
        /// </summary>
        public static string Commanding(IEnumerable<(string Name, int Units, bool PlayerInIt)> selected, bool playerSteers)
        {
            List<string> parts = (selected ?? Array.Empty<(string, int, bool)>())
                .Where(formation => HasCard(formation.Units, formation.PlayerInIt, playerSteers))
                .Select(formation => $"{formation.Name} {Number(formation.Units)}")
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

        /// <summary>"F1 Charge"; the name alone where the game binds no key to it.</summary>
        private static string WithItsKey(string? key, string name) => string.IsNullOrEmpty(key) ? name : $"{key} {name}";
    }
}
