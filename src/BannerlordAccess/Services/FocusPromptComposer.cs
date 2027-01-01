using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The game's own interaction prompt as speech (round 92, user-approved): the two
    /// lines a sighted player sees over what the crosshair is on — what it is, and what
    /// F does — built by the game's MissionFocusableObjectInformationProvider
    /// (decompile-verified v1.5.7). The game writes an action as str_key_action ("{KEY}
    /// {ACTION}") or str_hold_key_action ("Hold {KEY} {ACTION}") with the key as an icon
    /// (HyperlinkTexts.GetKeyHyperlinkText), and an item's lines joined by its newline.
    /// Spoken name first, then the mod's status, then each action line, then the mod's
    /// note. The user's choices: the bare action ("Chair, Sit"; F is the key every prompt
    /// uses, so its icon is dropped where it leads a line — another key, or a held F,
    /// still says something and stays); ", busy" kept for people; the game's reason
    /// spoken where it gives one. A part already said is not repeated: a door's action
    /// is its destination, which the mod's door name already leads with.
    /// </summary>
    public static class FocusPromptComposer
    {
        /// <summary>The note for a thing the game offers no action on right now.</summary>
        public const string NotAvailable = "not available";

        /// <summary>F with nothing in focus and no seat within reach (round 79).</summary>
        public const string NothingToInteract = "Nothing to interact.";

        /// <summary>What a thing is called after F did nothing on it, where neither the mod nor the game names it.</summary>
        public const string UnnamedThing = "That";

        private const string PartSeparator = ", ";

        private static readonly Regex LineBreak = new Regex(@"\r?\n|\{newline\}", RegexOptions.Compiled);

        private static readonly Regex AnyKeyIcon = new Regex(
            "<img[^>]*src=\"[^\"]*InputKeys[\\\\/][^\"]*\"[^>]*/?>", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>The full line: what it is, the mod's status, what F does, the mod's note.</summary>
        public static string? Compose(string? identity, string? status, string? action, string? interactKeyIcon, string? note)
        {
            string? name = Clean(identity);
            var parts = new List<string?> { name, Clean(status) };
            parts.AddRange(LinesBeside(name, action, interactKeyIcon));
            parts.Add(Clean(note));
            return JoinParts(parts);
        }

        /// <summary>One game text as speech: markup and keys spoken, counts as "N of M", no trailing period; null when empty.</summary>
        public static string? Speech(string? text) => Clean(text);

        /// <summary>
        /// What a thing is called: its description, or what F does there where it has none
        /// ("Call Troops" at a hideout's campfire); null where the game has no words for either.
        /// </summary>
        public static string? NameOf(string? description, string? action, string? interactKeyIcon) =>
            Speech(description) ?? JoinParts(ParseLines(action, interactKeyIcon).Select(line => line.Bare));

        /// <summary>The action part alone (the interactables ring), without what the name already says; null when nothing remains.</summary>
        public static string? Action(string? action, string? interactKeyIcon, string? identity)
        {
            string? name = Clean(identity);
            return JoinParts(LinesBeside(name, action, interactKeyIcon), Split(name));
        }

        /// <summary>Whether the prompt offers an F action at all: a line carrying the interact key (any key, when it is unknown).</summary>
        public static bool OffersAction(string? action, string? interactKeyIcon)
        {
            Regex key = InteractKeyAnywhere(interactKeyIcon) ?? AnyKeyIcon;
            return !string.IsNullOrWhiteSpace(action) && LineBreak.Split(action!).Any(line => key.IsMatch(line));
        }

        /// <summary>
        /// The line after F did nothing: what it is and the game's reason (a line with no
        /// key — "Quiver is empty", "Riding Skill Not Adequate To Mount"); an action the
        /// game offered but did not run, or no action at all, reads "not available".
        /// </summary>
        public static string? Refusal(string? identity, string? action, string? interactKeyIcon)
        {
            List<string> reasons = ParseLines(action, interactKeyIcon)
                .Where(line => !line.CarriesKey)
                .Select(line => line.Text)
                .ToList();
            var parts = new List<string?> { Clean(identity) };
            parts.AddRange(reasons);
            if (reasons.Count == 0)
            {
                parts.Add(NotAvailable);
            }

            return JoinParts(parts);
        }

        /// <summary>
        /// The browsing line of a thing within reach (round 87): "Game Host, sitting, Talk",
        /// each part said once; its name alone when nothing else is known. Put together here
        /// since round 132, so that the seam's data type uses nothing of the folders after it.
        /// </summary>
        public static string BrowsingLine(NearbyInteractable nearby) =>
            JoinParts(new[] { nearby.Name, nearby.Status, nearby.Action }) ?? nearby.Name;

        /// <summary>
        /// Parts joined with commas, each said once (case-insensitive, per comma-separated
        /// piece): "Tavern Keeper", "busy", "busy, come around to face them" reads one
        /// "busy". Null when nothing is left.
        /// </summary>
        public static string? JoinParts(IEnumerable<string?> parts)
        {
            return JoinParts(parts, Enumerable.Empty<string>());
        }

        private static string? JoinParts(IEnumerable<string?> parts, IEnumerable<string> alreadySaid)
        {
            var said = new HashSet<string>(alreadySaid, StringComparer.OrdinalIgnoreCase);
            var spoken = new List<string>();
            foreach (string? part in parts)
            {
                foreach (string piece in Split(part))
                {
                    if (said.Add(piece))
                    {
                        spoken.Add(piece);
                    }
                }
            }

            return spoken.Count == 0 ? null : string.Join(PartSeparator, spoken);
        }

        private static IEnumerable<string> Split(string? part)
        {
            if (string.IsNullOrWhiteSpace(part))
            {
                return Enumerable.Empty<string>();
            }

            return part!.Split(new[] { PartSeparator }, StringSplitOptions.RemoveEmptyEntries)
                .Select(piece => piece.Trim())
                .Where(piece => piece.Length > 0);
        }

        /// <summary>
        /// What the action's lines add to the name. One that says the name and the interact key and
        /// nothing more adds nothing: "Call Troops F" at a thing that goes by "Call Troops".
        /// </summary>
        private static IEnumerable<string?> LinesBeside(string? name, string? action, string? interactKeyIcon)
        {
            return ParseLines(action, interactKeyIcon)
                .Where(line => name == null || !string.Equals(line.Bare, name, StringComparison.OrdinalIgnoreCase))
                .Select(line => (string?)line.Text);
        }

        /// <summary>
        /// Each line of an action as it is said; its bare words, without the interact key wherever
        /// that stands; and whether it names a key at all.
        /// </summary>
        private static List<(string Text, string? Bare, bool CarriesKey)> ParseLines(string? action, string? interactKeyIcon)
        {
            var lines = new List<(string Text, string? Bare, bool CarriesKey)>();
            if (string.IsNullOrWhiteSpace(action))
            {
                return lines;
            }

            Regex? leadingInteractKey = LeadingInteractKey(interactKeyIcon);
            Regex? anyInteractKey = InteractKeyAnywhere(interactKeyIcon);
            foreach (string raw in LineBreak.Split(action!))
            {
                string? text = Clean(leadingInteractKey == null ? raw : leadingInteractKey.Replace(raw, string.Empty, 1));
                if (text != null)
                {
                    string? bare = anyInteractKey == null ? text : Clean(anyInteractKey.Replace(raw, string.Empty));
                    lines.Add((text, bare, AnyKeyIcon.IsMatch(raw)));
                }
            }

            return lines;
        }

        private static Regex? LeadingInteractKey(string? interactKeyIcon)
        {
            return string.IsNullOrWhiteSpace(interactKeyIcon)
                ? null
                : new Regex(
                    "^\\s*<img[^>]*src=\"[^\"]*InputKeys[\\\\/]" + Regex.Escape(interactKeyIcon!.Trim()) + "\"[^>]*/?>\\s*",
                    RegexOptions.IgnoreCase);
        }

        private static Regex? InteractKeyAnywhere(string? interactKeyIcon)
        {
            return string.IsNullOrWhiteSpace(interactKeyIcon)
                ? null
                : new Regex(
                    "<img[^>]*src=\"[^\"]*InputKeys[\\\\/]" + Regex.Escape(interactKeyIcon!.Trim()) + "\"[^>]*/?>",
                    RegexOptions.IgnoreCase);
        }

        /// <summary>
        /// Game text as speech: markup and keys spoken by the sanitizer, counts as "N of M", no
        /// full stop at the end, the game's own in Japanese and Chinese too (round 132).
        /// </summary>
        private static string? Clean(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            string spoken = SentenceMarks.TrimFullStops(SpokenCount.Speak(TextSanitizer.Sanitize(text)).Trim(), ',', ' ');
            return spoken.Length == 0 ? null : spoken;
        }
    }
}
