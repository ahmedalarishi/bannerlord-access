using System;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The word a key is said with (round 146), as the player's own keyboard has the key (round
    /// 164, stage six of docs/INPUT-SYSTEM.md). The mod's start sets the keyboard's layout to
    /// Windows', once, and that is asked anew for every name. Until then, and in the tests, a key
    /// has its word on a US keyboard, which is the manual's. The layout is one for the whole mod,
    /// as the keyboard is, so a test that sets another one runs alone, after the others.
    /// </summary>
    internal static class KeyNames
    {
        internal const string LineOpening = "The keys are said as the player's keyboard has them. Other than on a US one:";
        internal const string NoLayout = "No keyboard's layout is set: every key is said as a US keyboard has it.";

        /// <summary>A key in words of the mod's, by its place: "{Slash} searches". And whether a sentence begins with it.</summary>
        private static readonly Regex InBraces = new Regex(@"(?<begins>(?:^|[.!?]\s+))?\{(?<key>[A-Z]\w*)\}", RegexOptions.Compiled);

        private static volatile IKeyboardLayout? _layout;

        /// <summary>Sets the keyboard's layout: Windows' at the start, a test's own in a test, and none for the words of a US keyboard.</summary>
        internal static void Use(IKeyboardLayout? layout) => _layout = layout;

        /// <summary>The key's word on the player's keyboard.</summary>
        internal static string Of(Key key) => OnAnotherLayout(key) ?? UsKeyNames.Of(key);

        /// <summary>Whether the key is said as on a US keyboard, and so by the manual's word: words that name it by hand are true then.</summary>
        internal static bool IsTheManuals(Key key) => OnAnotherLayout(key) == null;

        /// <summary>
        /// Words of the mod's with each key they name by its place, such as "{Slash} searches", said
        /// by its word: "Slash searches", and "minus searches" on a German keyboard. A sentence
        /// that begins with one has its capital. For keys that no player can change; words about
        /// the others are a <see cref="KeySentence"/>.
        /// </summary>
        internal static string In(string words) => InBraces.Replace(words, match =>
            !Enum.TryParse(match.Groups["key"].Value, out Key key) ? match.Value
            : match.Groups["begins"].Success ? match.Groups["begins"].Value + KeyChoiceWords.Capitalized(Of(key))
            : Of(key));

        /// <summary>
        /// For the log, whose readers have another keyboard: the keys that are said with another
        /// word than on a US one, each by its place. "None" says that the keyboard was asked, so
        /// where no layout is set the line says that.
        /// </summary>
        internal static string Line()
        {
            if (_layout == null)
            {
                return NoLayout;
            }

            string[] others = Enum.GetValues(typeof(Key)).Cast<Key>().Where(key => !IsTheManuals(key)).Select(key => $"{key} is {Of(key)}").ToArray();
            return LineOpening + " " + (others.Length == 0 ? "none" : string.Join(", ", others)) + ".";
        }

        private static string? OnAnotherLayout(Key key) => _layout is IKeyboardLayout layout ? LayoutKeyNames.Of(key, layout) : null;
    }
}
