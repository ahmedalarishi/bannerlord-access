using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Pure typed-text echo for game text fields (family name, save name). The game's
    /// text popup rewrites its whole InputText property per keystroke; diffing the old
    /// and new values recovers what a screen reader user expects to hear — the typed
    /// character, the deleted character, or the pasted text — instead of the whole
    /// field on every key.
    /// </summary>
    public static class TextEchoComposer
    {
        /// <summary>
        /// What to speak for a text change, or null to stay silent. Single inserted
        /// characters speak by name ("space", "period", the letter itself); deletions
        /// speak the removed text plus "deleted"; replacements speak the new content.
        /// Obfuscated (password-style) fields are never echoed.
        /// </summary>
        public static string? ComposeChange(string? oldText, string? newText, bool isObfuscated)
        {
            string before = oldText ?? string.Empty;
            string after = newText ?? string.Empty;
            if (string.Equals(before, after, StringComparison.Ordinal))
            {
                return null;
            }

            if (isObfuscated)
            {
                return null; // The masked text is in the VM, but speaking it would defeat the masking.
            }

            // Strip the common prefix and suffix; what remains is the edit itself
            // (works for caret-in-the-middle edits too).
            int prefix = 0;
            int sharedMax = Math.Min(before.Length, after.Length);
            while (prefix < sharedMax && before[prefix] == after[prefix])
            {
                prefix++;
            }

            int suffix = 0;
            int suffixMax = sharedMax - prefix;
            while (suffix < suffixMax
                && before[before.Length - 1 - suffix] == after[after.Length - 1 - suffix])
            {
                suffix++;
            }

            string inserted = after.Substring(prefix, after.Length - suffix - prefix);
            string removed = before.Substring(prefix, before.Length - suffix - prefix);

            if (inserted.Length > 0)
            {
                return Describe(inserted); // insertion, or replacement: speak what is there now
            }

            return $"{Describe(removed)} deleted.";
        }

        /// <summary>
        /// The validator's failure reason, spoken only when it appears or changes —
        /// repeating it on every keystroke would bury the echo.
        /// </summary>
        public static string? ComposeValidationChange(string? oldReason, string? newReason)
        {
            string current = (newReason ?? string.Empty).Trim();
            if (current.Length == 0)
            {
                return null; // becoming valid again is conveyed by silence
            }

            string previous = (oldReason ?? string.Empty).Trim();
            return string.Equals(previous, current, StringComparison.Ordinal) ? null : current;
        }

        /// <summary>
        /// A single character by its name where it is a sign (Services/SignWords, round 150: every
        /// sign of the keyboard, where six had one); letters, digits and other scripts as themselves.
        /// </summary>
        private static string Describe(string text)
        {
            return text.Length == 1 ? SignWords.Of(text[0]) ?? text : text;
        }
    }
}
