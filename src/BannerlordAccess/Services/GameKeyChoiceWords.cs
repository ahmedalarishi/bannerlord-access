using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the Controls tab says on a row of the game's own keys (round 156, stage three of
    /// docs/INPUT-SYSTEM.md), in the words of the mod's own rows (<see cref="KeyChoiceWords"/>).
    /// The names are the game's, as its own key tab shows them; the tab reads them and hands
    /// them in. A key is said as the game's tab says it, by the keyboard's layout, and a sign by
    /// its name, as every sign said alone is (round 154): alone, or beside a word, as "Numpad -".
    /// </summary>
    internal static class GameKeyChoiceWords
    {
        /// <summary>A sign with nothing right beside it. The game's German text for the numpad's minus has an empty character behind it, which goes with it.</summary>
        private static readonly Regex SignByItself = new Regex(@"(?<!\S)(?<sign>[\p{P}\p{S}])\u200B?(?!\S)", RegexOptions.Compiled);

        internal const string TheGamesScreenIsOpen = "Close the game's own options first: their Done puts back every key they show.";

        internal const string NotTaken = "The game did not take the key.";

        internal const string TheGamesKeysStay = "The mod's keys have their defaults again. The game's keys stay as they are: its own options are open.";

        /// <summary>A group's heading, after the mod's places: "Action, the game's keys".</summary>
        internal static string Heading(string group) => group + ", the game's keys";

        /// <summary>"Drop Weapon: G".</summary>
        internal static string Row(string name, string key) => name + ": " + key;

        /// <summary>A key that neither the game's texts nor the mod name, by its number.</summary>
        internal static string KeyNumber(int code) => "key " + code;

        internal static string Prompt(string name) => $"Press the new key for {name}. Escape cancels.";

        internal static string HasItsDefault(string name) => $"{name} has its default already.";

        internal static string Cancelled(string row) => $"Cancelled. {row}.";

        /// <summary>Period on a row: the game's own explanation, where it has one, and the default.</summary>
        internal static string Explain(string description, string atStart) =>
            Sentences.Join(new[] { description.Trim(), $"The default is {atStart}." });

        /// <summary>"Ctrl plus V cannot be chosen: ...".</summary>
        internal static string HeldWith(string chord) => $"{KeyChoiceWords.Capitalized(chord)} cannot be chosen: the game's keys take no notice of Shift or Ctrl.";

        /// <summary>
        /// A fixed key of the mod's would meet it: "Up stays the key of Tilt up, in a scene.", and
        /// where the fixed key is held with more, "F11 cannot be chosen: Ctrl plus F11 stays ...".
        /// </summary>
        internal static string Fixed(string key, string chord, KeyAction owner)
        {
            string stays = $"{chord} stays the key of {owner.Name}, {KeyChoiceWords.Lower(owner.Place.Name)}.";
            return key == chord ? KeyChoiceWords.Capitalized(stays) : $"{KeyChoiceWords.Capitalized(key)} cannot be chosen: {stays}";
        }

        /// <summary>
        /// The question before a key of the same group is swapped, keys of the mod's lose theirs,
        /// or a Shift or a Ctrl alone is set off by them: "E is Kick's. Enter gives E to Drop
        /// Weapon, and Kick then has G. Escape cancels." A key of the mod's is said with where it
        /// works: "M is Turn to the path's in a scene."
        /// </summary>
        /// <param name="key">The key chosen, as it is said.</param>
        /// <param name="name">The game's name of the key it is chosen for.</param>
        /// <param name="back">Whether it is that key's default, put back.</param>
        /// <param name="partner">The game's name of the key of the same group that has it now; none for none.</param>
        /// <param name="partnersNext">What the swapped key has then, as it is said.</param>
        /// <param name="losing">The mod's keys that lose theirs.</param>
        /// <param name="said">A key of the mod's as it is said here: by the game's word for it, as the row says it.</param>
        /// <param name="setOff">What a Shift or a Ctrl alone would set off, each said by <see cref="SetOff"/>.</param>
        internal static string Question(
            string key, string name, bool back, string? partner, string partnersNext, IReadOnlyList<GameKeyLoss> losing, Func<KeyChord, string> said,
            IReadOnlyList<string> setOff)
        {
            var whose = new List<string>();
            var then = new List<string>();
            if (partner != null)
            {
                whose.Add($"{KeyChoiceWords.Capitalized(key)} is {partner}'s.");
                then.Add($"{partner} then has {partnersNext}");
            }

            foreach (GameKeyLoss loss in losing)
            {
                whose.Add($"{KeyChoiceWords.Capitalized(said(loss.Chord))} is {loss.Slot.Action.Name}'s {KeyChoiceWords.Lower(loss.Slot.Heading)}.");
            }

            if (losing.Count > 0)
            {
                string[] losers = losing.Select(loss => loss.Slot.Action.Name).Distinct().ToArray();
                then.Add(KeyChoiceWords.Join(losers) + (losers.Length == 1 ? " then has no key" : " then have no key"));
            }

            whose.AddRange(setOff);
            string after = then.Count == 0 ? string.Empty : ", and " + KeyChoiceWords.Join(then);
            return $"{string.Join(" ", whose)} Enter gives {key}{(back ? " back" : string.Empty)} to {name}{after}. Escape cancels.";
        }

        /// <summary>
        /// A key of the game's on a Shift or a Ctrl alone, which the mod's keys hold where the game
        /// reads it (Q97, round 157): "Left Shift is held for the mod's keys with Shift in a scene,
        /// such as Shift plus right bracket: Drop Weapon then acts with them, and Right Shift leaves
        /// it alone." The example is the first that holds nothing else.
        /// </summary>
        /// <param name="key">The Shift or the Ctrl, as it is said.</param>
        /// <param name="otherSide">The one of the other side, as it is said.</param>
        /// <param name="name">The game's name of the key it sets off.</param>
        /// <param name="setOffBy">The mod's keys that hold it, in the catalog's order.</param>
        internal static string SetOff(string key, string otherSide, string name, IReadOnlyList<GameKeyClash> setOffBy)
        {
            KeyModifiers held = KeyReader.ModifierOf(setOffBy[0].ReadOn);
            string[] places = setOffBy.Select(clash => clash.Read.Place).Distinct().Select(place => KeyChoiceWords.Lower(place.Name)).ToArray();
            GameKeyClash example = setOffBy.FirstOrDefault(clash => clash.Chord.Modifiers == held) ?? setOffBy[0];
            return $"{KeyChoiceWords.Capitalized(key)} is held for the mod's keys with {held} {KeyChoiceWords.Join(places)}, such as {example.Chord.Spoken}: "
                + $"{name} then acts with them, and {otherSide} leaves it alone.";
        }

        /// <summary>
        /// A key as the game's tab says it, from the game's text for it: a sign by its name as a
        /// key, such as "backslash", and "Numpad minus" for "Numpad -". Where the game's texts
        /// have nothing, the mod's own name for it; none where neither has one.
        /// </summary>
        internal static string? KeyName(Key key, string? gamesText)
        {
            string text = SignByItself.Replace(
                gamesText?.Trim() ?? string.Empty,
                match => LayoutKeyNames.WordOf(match.Groups["sign"].Value[0], isDead: false) ?? match.Value);
            return text.Length > 0 ? text : Enum.IsDefined(typeof(Key), key) ? KeyNames.Of(key) : null;
        }
    }
}
