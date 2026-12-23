using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Words of the mod's that name a key a player can change (round 153, stage two of
    /// docs/INPUT-SYSTEM.md): every hint that names such a key names the player's. While each
    /// key it names is the one it came with, it is said as written, in the words the player
    /// knows. Otherwise it is said with the player's keys: a sentence about one action puts its
    /// key in the place of {0}, and a sentence about several says the row of each on the
    /// Controls tab instead, such as "Next target: F10.", after its lead where it has one. An
    /// action without a key is left out, and so is a sentence about one.
    ///
    /// Words as written name a key as a US keyboard has it. Where the player's keyboard has
    /// another one at that place, they give way as for a key that moved (round 164,
    /// <see cref="KeyNames"/>): "Brackets cycle targets" is not true of a German one.
    ///
    /// Words about keys of the game's (round 156) stand as written while the game binds each
    /// to the key it starts with. Otherwise the other words are said, each key in its own
    /// place, {0} for the first and {1} for the second, as the game says it
    /// (<see cref="TheGamesKeys"/>). Where the game binds none to a key that has a place in
    /// them, they say nothing.
    /// </summary>
    internal sealed class KeySentence
    {
        private readonly string? _asWritten;
        private readonly string? _withTheKey;
        private readonly string? _lead;
        private readonly IReadOnlyList<KeyAction> _actions;
        private readonly IReadOnlyList<GameKeyId> _gameKeys;

        private KeySentence(string? asWritten, string? withTheKey, string? lead, IReadOnlyList<KeyAction> actions, IReadOnlyList<GameKeyId>? gameKeys = null)
        {
            if (actions.Any(action => action == null || action.Slots.Count == 0))
            {
                throw new ArgumentException("A key sentence names only keys a player can change.", nameof(actions));
            }

            _asWritten = asWritten;
            _withTheKey = withTheKey;
            _lead = lead;
            _actions = actions;
            _gameKeys = gameKeys ?? Array.Empty<GameKeyId>();
        }

        /// <summary>Words that name no key a player can change. One that stays is named by its place, "{H} jumps between parts" (<see cref="KeyNames.In"/>).</summary>
        internal static KeySentence Plain(string words) =>
            new KeySentence(words ?? throw new ArgumentNullException(nameof(words)), null, null, Array.Empty<KeyAction>());

        /// <summary>
        /// A sentence about one action: {0} is its key. Where <paramref name="asWritten"/> is
        /// given, it stands while the key is the one it came with: for words that name the key
        /// in a way of their own, as "Shift plus Enter" for both of the smithy's.
        /// </summary>
        internal static KeySentence Of(KeyAction action, string withTheKey, string? asWritten = null) =>
            new KeySentence(
                asWritten,
                withTheKey ?? throw new ArgumentNullException(nameof(withTheKey)),
                null,
                new[] { action ?? throw new ArgumentNullException(nameof(action)) });

        /// <summary>
        /// A sentence about several actions: as written while each key is the one it came with;
        /// otherwise the lead, where there is one, and the row of each action that has a key.
        /// </summary>
        internal static KeySentence OfEach(string asWritten, string? lead, params KeyAction[] actions) =>
            new KeySentence(asWritten ?? throw new ArgumentNullException(nameof(asWritten)), null, lead, actions);

        /// <summary>
        /// Words about keys of the game's: as written while the game binds each to the key it
        /// starts with; otherwise <paramref name="withTheKey"/>, with the first one's key, as the
        /// game says it, in the place of {0}, the second one's in the place of {1}, and so on.
        /// </summary>
        internal static KeySentence OfTheGames(string asWritten, string withTheKey, params GameKeyId[] gameKeys) =>
            gameKeys == null || gameKeys.Length == 0
                ? throw new ArgumentException("Words about the game's keys name at least one.", nameof(gameKeys))
                : new KeySentence(
                    asWritten ?? throw new ArgumentNullException(nameof(asWritten)),
                    withTheKey ?? throw new ArgumentNullException(nameof(withTheKey)),
                    null,
                    Array.Empty<KeyAction>(),
                    gameKeys);

        /// <summary>The sentences one after another, those that say nothing left out.</summary>
        internal static string Say(KeyBindings keys, IEnumerable<KeySentence> sentences) =>
            string.Join(" ", sentences.Select(sentence => sentence.In(keys)).Where(said => said.Length > 0));

        /// <summary>The sentence for the keys the player has now: empty where it names only keys that are not there.</summary>
        internal string In(KeyBindings keys)
        {
            if (keys == null)
            {
                throw new ArgumentNullException(nameof(keys));
            }

            if (_gameKeys.Count > 0)
            {
                return OfTheGamesIn(keys);
            }

            KeySlot[] slots = _actions.Select(OutsideAMode).ToArray();
            if (_asWritten != null && slots.All(slot => !keys.Choices.TryGet(slot, out _) && keys.Of(slot).All(chord => KeyNames.IsTheManuals(chord.Key))))
            {
                return KeyNames.In(_asWritten);
            }

            if (_withTheKey != null)
            {
                IReadOnlyList<KeyChord> theKey = keys.Of(slots[0]);
                return theKey.Count == 0
                    ? string.Empty
                    : KeyChoiceWords.Capitalized(string.Format(CultureInfo.InvariantCulture, _withTheKey, KeyChoiceWords.Keys(theKey)));
            }

            IEnumerable<string> rows = slots
                .Where(slot => keys.Of(slot).Count > 0)
                .Select(slot => KeyChoiceWords.Row(slot, keys.Of(slot)) + ".");
            return string.Join(" ", _lead == null ? rows : new[] { _lead }.Concat(rows));
        }

        /// <summary>Words about keys of the game's, for the keys the game binds now.</summary>
        private string OfTheGamesIn(KeyBindings keys)
        {
            if (_gameKeys.All(gameKey => keys.KeyOfTheGames(gameKey) == gameKey.AtStart && (gameKey.AtStart is not Key key || KeyNames.IsTheManuals(key))))
            {
                return _asWritten!;
            }

            string?[] said = _gameKeys.Select(gameKey => TheGamesKeys.SaidNow(keys.Game, gameKey)).ToArray();
            bool hasAHole = said.Where((key, place) => key == null && _withTheKey!.Contains("{" + place + "}")).Any();
            return hasAHole ? string.Empty : KeyChoiceWords.Capitalized(string.Format(CultureInfo.InvariantCulture, _withTheKey!, said));
        }

        /// <summary>The slot a hint names: the one outside a mode, for no hint is said in one. An action with keys in a mode alone has that one.</summary>
        private static KeySlot OutsideAMode(KeyAction action) => action.Slots.FirstOrDefault(slot => slot.OnlyIn == null) ?? action.Slots[0];
    }
}
