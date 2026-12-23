using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The word of a key on the player's own keyboard (round 164, stage six of
    /// docs/INPUT-SYSTEM.md). A key stays where it is, for the mod as for the game, and is said by
    /// what the keyboard has there: "Ü" on a German one, where a US one has its left bracket. A
    /// letter is said by its capital, a sign by the mod's word for it.
    ///
    /// The word of the US keyboard stands for a digit that the key has at all; on a keyboard of
    /// another script, such as a Russian one, which has the Latin letters printed beside its own;
    /// and where the key writes nothing the mod can name.
    /// </summary>
    internal static class LayoutKeyNames
    {
        /// <summary>The key's word on the layout; none where its word on a US keyboard stands.</summary>
        internal static string? Of(Key key, IKeyboardLayout layout)
        {
            if (!CanWrite(key) || !IsLatin(layout) || !layout.TryRead(key, out KeyWriting writing) || !(writing.Alone is char alone))
            {
                return null;
            }

            string onAUsKeyboard = UsKeyNames.Of(key);
            if (char.IsDigit(onAUsKeyboard[0]) && writing.Has(onAUsKeyboard[0]))
            {
                return null;
            }

            // The US key's own pair. On a British keyboard the tilde is elsewhere.
            if (key == Key.Tilde && alone == '`' && writing.WithShift == '~')
            {
                return null;
            }

            string? word = IsLatinLetter(alone) ? Capital(alone, writing.WithShift).ToString()
                : char.IsDigit(alone) ? alone.ToString()
                : WordOf(alone, writing.IsDead);
            if (word != null && key == Key.NumpadPeriod)
            {
                word = UsKeyNames.Numpad + " " + word;
            }

            return string.Equals(word, onAUsKeyboard, StringComparison.OrdinalIgnoreCase) ? null : word;
        }

        /// <summary>Whether the key writes something on a keyboard: the four rows, by their places, and the numpad's decimal key. The others are the same everywhere.</summary>
        private static bool CanWrite(Key key) =>
            key is (>= Key.D1 and <= Key.EqualsSign) or (>= Key.Q and <= Key.CloseBraces) or (>= Key.A and <= Key.Tilde) or (>= Key.Z and <= Key.Slash)
                or Key.NumpadPeriod;

        /// <summary>Whether the layout is one of the Latin script: the key at F's place, a letter on every keyboard, writes a Latin one.</summary>
        private static bool IsLatin(IKeyboardLayout layout) =>
            layout.TryRead(Key.F, out KeyWriting writing) && writing.Alone is char letter && IsLatinLetter(letter);

        /// <summary>A letter of the Latin script: A to Z, and the ranges of Unicode that hold those of other languages.</summary>
        private static bool IsLatinLetter(char character) =>
            char.IsLetter(character)
            && character is (>= 'A' and <= 'z') or (>= '\u00C0' and <= '\u02AF') or (>= '\u1E00' and <= '\u1EFF');

        /// <summary>
        /// The capital of the letter a key writes alone. It is not always what Shift gives: a Swiss
        /// key has ü and è. The Turkish i without a dot has the capital I, and the one with it keeps
        /// the dot, where the key has that capital.
        /// </summary>
        private static char Capital(char letter, char? withShift) => letter switch
        {
            'ı' => 'I',
            'i' when withShift == 'İ' => 'İ',
            _ => char.ToUpperInvariant(letter),
        };

        /// <summary>
        /// The word of a sign as a key: the signs that only other keyboards have on a key alone, the
        /// circumflex that waits for a letter, and the minus, which is a dash where it is typed; the
        /// rest by the mod's words for the signs of a US keyboard. None for a sign without one.
        /// </summary>
        internal static string? WordOf(char sign, bool isDead) => sign switch
        {
            '-' => "minus",
            '^' when isDead => "circumflex",
            '§' => "section sign",
            '°' => "degree",
            '²' => "squared",
            '½' => "one half",
            '÷' => "division sign",
            'º' => "ordinal sign",
            '¡' => "inverted exclamation mark",
            '¿' => "inverted question mark",
            '«' => "left angle quote",
            '»' => "right angle quote",
            '‘' => "left single quote",
            '’' => "right single quote",
            '‚' => "low single quote",
            '“' => "left double quote",
            '„' => "low double quote",
            '´' => "acute",
            '¨' => "diaeresis",
            '¸' => "cedilla",
            'ˇ' => "caron",
            '˛' => "ogonek",
            _ => SignWords.Of(sign),
        };
    }
}
