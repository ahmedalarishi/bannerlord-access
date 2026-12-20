using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the Controls tab of the mod's options says (round 153, stage two of
    /// docs/INPUT-SYSTEM.md): a row with the key it has now, what Period reads of it, and what
    /// is said while a key is chosen. A key is said in the manual's words
    /// (<see cref="KeyChord.Spoken"/>); a key of the game's by the game's own name for it, which
    /// the caller reads, and where that cannot be read by its name in the game's code.
    /// </summary>
    internal static class KeyChoiceWords
    {
        internal const string NoKey = "no key";

        /// <summary>For a key that is none of the members of <see cref="Abstractions.Key"/>.</summary>
        internal const string NoName = "The mod has no name for that key, and cannot take it.";

        /// <summary>When a key could not be chosen for a reason of the mod's own, which the log has.</summary>
        internal const string Failed = "The key could not be chosen.";

        /// <summary>The row before Close, which puts every key back.</summary>
        internal const string PutAllKeysBack = "Put all keys back";

        internal const string PutAllQuestion = "Enter puts every key back to its default. Escape cancels.";

        internal const string AllPutBack = "Every key has its default again.";

        internal const string AllAtTheirDefaults = "Every key has its default already.";

        /// <summary>Said after the answer when keys.txt could not be written.</summary>
        internal const string NotSaved = "keys.txt could not be saved; this holds until the game closes.";

        /// <summary>Escape at the question of the row that puts every key back.</summary>
        internal const string NothingPutBack = "Cancelled.";

        private static readonly Regex WordBoundary = new Regex("(?<=[a-z0-9])(?=[A-Z])", RegexOptions.Compiled);

        /// <summary>A row: "Next target: right bracket", or "Turn to the path: no key".</summary>
        internal static string Row(KeySlot slot, IReadOnlyList<KeyChord> keys) => slot.Action.Name + ": " + Keys(keys);

        /// <summary>What Period reads on a row: what the action does, and the key it starts with.</summary>
        internal static string Explain(KeySlot slot) => $"{slot.Action.Explanation} The default is {Keys(slot.Defaults)}.";

        /// <summary>Keys that do the same, as one says them: "Shift plus Enter or Shift plus Numpad Enter".</summary>
        internal static string Keys(IReadOnlyList<KeyChord> keys) =>
            keys.Count == 0 ? NoKey : string.Join(" or ", keys.Select(key => key.Spoken));

        /// <summary>What Enter on a row says: "Press the new key for Thrust, in the combat mode. Escape cancels."</summary>
        internal static string Prompt(KeySlot slot) => $"Press the new key for {NameWithItsMode(slot)}. Escape cancels.";

        /// <summary>Backspace on a row whose key is its default.</summary>
        internal static string HasItsDefault(KeySlot slot) => $"{slot.Action.Name} has its default already.";

        /// <summary>Escape while a key was chosen: the row as it stays.</summary>
        internal static string Cancelled(KeySlot slot, IReadOnlyList<KeyChord> keys) => $"Cancelled. {Row(slot, keys)}.";

        /// <summary>A key the rules refuse, and why.</summary>
        internal static string Refusal(KeyChoiceVerdict verdict)
        {
            string key = verdict.Chord.Spoken;
            if (verdict.Refusal == KeyChoiceRefusal.Fixed && verdict.FixedFor is KeyAction owner)
            {
                return $"{Capitalized(key)} stays the key of {owner.Name}, {Lower(owner.Place.Name)}.";
            }

            return $"{Capitalized(key)} cannot be chosen: the mod never keeps it from the game.";
        }

        /// <summary>
        /// What is said before a key that others lose holds: "M is Turn to the path's. Enter gives
        /// it to Next target, and Turn to the path then has no key. Escape cancels." A key of the
        /// game's is named with the place where the game reads it; it has no key there after the
        /// choice, or none in the mode of a slot that acts only in one, until the game's own
        /// options give it another.
        /// </summary>
        /// <param name="gameName">The game's name for what one of its reads does.</param>
        internal static string Question(KeyChoiceVerdict verdict, Func<GameKeyRead, string> gameName)
        {
            KeySlot slot = verdict.Slot;
            var whose = new List<string>();
            var losers = new List<string>();
            foreach (KeySlot loser in verdict.Losing)
            {
                whose.Add(loser.Action.Name + "'s" + Where(loser, slot));
                losers.Add(loser.Action.Name);
            }

            IReadOnlyList<GameKeyRead> game = verdict.PutsTheKeysBack ? Array.Empty<GameKeyRead>() : verdict.GameLoses;
            foreach (IGrouping<KeyPlace, GameKeyRead> place in game.GroupBy(read => read.Place))
            {
                string[] names = place.Select(gameName).Distinct().ToArray();
                whose.Add($"the game's {Lower(place.Key.Name)}, for {Join(names)}");
                losers.AddRange(names.Select(name => "the game's " + name));
            }

            string then = losers.Count == 1 ? "then has no key" : "then have no key";
            string there = game.Count == 0 ? string.Empty
                : slot.OnlyIn is KeyMode mode ? " " + Lower(KeyModeNames.Heading(mode)) + ", until the game's own options give it one"
                : " there, until the game's own options give it one";
            return $"{Capitalized(verdict.Chord.Spoken)} is {Join(whose)}. Enter gives it to {slot.Action.Name}, and {Join(losers)} {then}{there}. Escape cancels.";
        }

        /// <summary>
        /// What is said before a slot's own keys come back where another action has one of them
        /// now: "Right bracket is Turn to the path's. Enter gives it back to Next target, and Turn
        /// to the path then has no key. Escape cancels." Each that loses a key is named with the
        /// one it has now, which a player gave it. The game's reads are not named: the slot's own
        /// keys take from the game what the catalog gives them.
        /// </summary>
        /// <param name="keysOf">The keys a slot has now.</param>
        internal static string PutBackQuestion(KeyChoiceVerdict verdict, Func<KeySlot, IReadOnlyList<KeyChord>> keysOf)
        {
            KeySlot slot = verdict.Slot;
            string[] whose = verdict.Losing.Select(loser => $"{Keys(keysOf(loser))} is {loser.Action.Name}'s{Where(loser, slot)}").ToArray();
            string[] losers = verdict.Losing.Select(loser => loser.Action.Name).ToArray();
            string them = losers.Length == 1 ? "it" : "them";
            string then = losers.Length == 1 ? "then has no key" : "then have no key";
            return $"{Capitalized(Join(whose))}. Enter gives {them} back to {slot.Action.Name}, and {Join(losers)} {then}. Escape cancels.";
        }

        /// <summary>The game's name for what a read does, where its own words cannot be read: "Drop Weapon" for "DropWeapon".</summary>
        internal static string NameInTheCode(GameKeyRead read) => NameInTheCode(read.Name);

        /// <summary>A name of the game's code in words: "Drop Weapon" for "DropWeapon", "Action Category" for "ActionCategory".</summary>
        internal static string NameInTheCode(string name) => WordBoundary.Replace(name, " ");

        private static string NameWithItsMode(KeySlot slot) =>
            slot.OnlyIn is KeyMode mode ? slot.Action.Name + ", " + Lower(KeyModeNames.Heading(mode)) : slot.Action.Name;

        /// <summary>Where a slot that loses a key works, where that is not where the chosen one does: ", in the combat mode".</summary>
        private static string Where(KeySlot loser, KeySlot slot) => loser.Heading == slot.Heading ? string.Empty : ", " + Lower(loser.Heading);

        /// <summary>A sentence that begins with a sign begins with a capital all the same: "Right bracket is ...".</summary>
        internal static string Capitalized(string sentence) => char.ToUpperInvariant(sentence[0]) + sentence.Substring(1);

        /// <summary>A heading inside a sentence: "in a scene".</summary>
        internal static string Lower(string heading) => char.ToLowerInvariant(heading[0]) + heading.Substring(1);

        /// <summary>"A", "A and B", "A, B and C".</summary>
        internal static string Join(IReadOnlyList<string> parts) =>
            parts.Count <= 1 ? string.Concat(parts) : string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[parts.Count - 1];
    }
}
