using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.Abstractions;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The mod's words name a key by its place, "{Slash} searches", and KeyNames puts in the word
    /// that the player's keyboard has there (round 164). A key named by hand is wrong on a keyboard
    /// that has another one at that place: a German one has its minus where a US one has the slash.
    /// A string that names by hand a key whose word follows the keyboard fails here, and so does a
    /// name in braces that is no key.
    ///
    /// Words as written of a KeySentence may name keys by hand: they give way where the keyboard
    /// has others. The digits and the keys that write nothing, such as Enter, are the same
    /// everywhere. A pattern, not a proof: it reads the strings of a line, and takes "A" and "I" for
    /// words.
    /// </summary>
    public class KeysInWordsTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private const string Log = "a line of the log";
        private const string TheWordItself = "the word that a sign is said with";
        private const string Settings = "a comment of a file that is written once and read on any keyboard: as the manual has it";

        /// <summary>The strings that name a key by hand and may, each by a part of it, with the reason.</summary>
        private static readonly (string File, string Part, string Reason)[] Kept =
        {
            ("Narration/OptionsCheck.cs", "and Period on it", Log),
            ("Abstractions/Adapters/MapTravelAdapter.cs", "a row of the map's brackets failed", Log),
            ("Abstractions/Adapters/OpenAlDevice.cs", "The C runtime refused", Log + ", and no key"),
            ("Hooks/SceneInteraction.cs", "F acts on the ", Log),
            ("Hooks/SceneInteraction.cs", "Sitting via F on ", Log),
            ("Hooks/HarmonyPatches/InteractionFocusPatches.cs", "handed to the game's F", Log),
            ("Services/SignWords.cs", "left bracket", TheWordItself),
            ("Services/SignWords.cs", "right bracket", TheWordItself),
            ("Services/UsKeyNames.cs", "left bracket", TheWordItself),
            ("Services/UsKeyNames.cs", "right bracket", TheWordItself),
            ("Services/KeyFile.cs", "such as Ctrl+K or Shift+F10", Settings),
            ("Services/ModSettings.cs", "after every U press in a scene", Settings),
            ("Services/ModSettings.cs", "Ctrl plus M in a scene", Settings),
            ("Services/ModSettings.cs", "(Slash in a scene)", Settings),
            ("Services/ModSettings.cs", "leaves Alt plus Tilde to", Settings),
        };

        private static readonly Regex Comment = new Regex(@"^\s*(//|\*)");
        private static readonly Regex Literal = new Regex("(?<inserts>\\$?)@?\"(?<text>(?:[^\"\\\\]|\\\\.)*)\"");
        private static readonly Regex AsWritten = new Regex(
            "(?:KeySentence\\.(?:OfEach|OfTheGames)\\(|asWritten:)\\s*(?<text>\"(?:[^\"\\\\]|\\\\.)*\")");

        /// <summary>A sign's word, or a capital that stands alone and is no word of English.</summary>
        private static readonly Regex ByHand = new Regex(
            @"(?<![\w'.\\{])(?:Period|Comma|Slash|Minus|Equals|Semicolon|Apostrophe|Tilde|[Bb]rackets?|[B-HJ-Z])(?![\w'}])");

        private static readonly Regex InBraces = new Regex(@"(?<!\{)\{(?<name>[A-Z]\w*)\}(?!\})");
        private static readonly Regex InDoubleBraces = new Regex(@"\{\{(?<name>[A-Z]\w*)\}\}");

        /// <summary>A slot of the translator's words, such as {REASON}: capitals alone.</summary>
        private static readonly Regex Slot = new Regex("^[A-Z][A-Z0-9]+$");

        /// <summary>The strings of a piece of code that name a key by hand, or in braces something that is no key.</summary>
        internal static IEnumerable<string> ProblemsIn(string code)
        {
            string withoutAsWritten = AsWritten.Replace(code.Replace("\r\n", "\n"), match => match.Value.Replace(match.Groups["text"].Value, "\"\""));
            foreach (string line in withoutAsWritten.Split('\n').Where(line => !Comment.IsMatch(line)))
            {
                foreach (Match literal in Literal.Matches(line))
                {
                    string text = literal.Groups["text"].Value;
                    if (text.Contains(" ") && ByHand.Match(text) is { Success: true } named)
                    {
                        yield return $"\"{text}\" names {named.Value} by hand: name the key by its place, such as {{Period}}. A screen's hint puts in its word by itself; other words go through KeyNames.In.";
                    }

                    foreach (Match name in (literal.Groups["inserts"].Length > 0 ? InDoubleBraces : InBraces).Matches(text))
                    {
                        string said = name.Groups["name"].Value;
                        if (!Slot.IsMatch(said) && !Enum.IsDefined(typeof(Key), said))
                        {
                            yield return $"\"{text}\" has {said} in braces, and Key has no such key.";
                        }
                    }
                }
            }
        }

        [Fact]
        public void No_words_of_the_mods_name_a_key_by_hand()
        {
            var used = new HashSet<string>();
            var problems = new List<string>();
            foreach (string name in RepositoryTree.ModSourceFiles(Root))
            {
                string file = name.Substring(RepositoryTree.ModSource.Length);
                foreach (string problem in ProblemsIn(File.ReadAllText(RepositoryTree.FullPath(Root, name))))
                {
                    string? part = Kept.Where(kept => kept.File == file && problem.Contains(kept.Part)).Select(kept => kept.Part).FirstOrDefault();
                    if (part == null)
                    {
                        problems.Add($"{name}: {problem}");
                    }
                    else
                    {
                        used.Add(file + part);
                    }
                }
            }

            problems.AddRange(Kept.Where(kept => !used.Contains(kept.File + kept.Part))
                .Select(kept => $"{kept.File} is listed for \"{kept.Part}\", and no longer names a key there: take it off the list."));
            Problems.AssertNone(problems);
        }

        [Theory]
        [InlineData("AttachHint = \"Left goes back, Slash searches.\"", "Slash")]
        [InlineData("return $\"{warning}Period reads an item's stats.\";", "Period")]
        [InlineData("\"Tab switches tabs, H jumps between parts.\"", "H")]
        [InlineData("\"Choose a target with the brackets first.\"", "brackets")]
        [InlineData("KeySentence.OfEach(\"Brackets cycle targets.\", \"Slash first.\", Next)", "Slash")]
        [InlineData("KeySentence.Plain(\"Slash searches.\")", "Slash")]
        [InlineData("KeyNames.In(\"{Slahs} searches.\")", "Slahs")]
        [InlineData("$\"{place}{{Slahs}} searches.\"", "Slahs")]
        [InlineData("KeyNames.In(\"{Slash} searches, {H} jumps.\")", null)]
        [InlineData("$\"{place}{{Slash}} searches.\"", null)]
        [InlineData("KeySentence.OfEach(\n    \"Brackets choose destinations, G travels.\", null, Next)", null)]
        [InlineData("KeySentence.Of(Row, \"{0} forges.\", asWritten: \"The H key forges.\")", null)]
        [InlineData("// \"Slash searches.\"", null)]
        [InlineData("\"I am a text with a word like A.\"", null)]
        [InlineData("\"Period\"", null)]
        [InlineData("$\"{pawn.X} moved, disabled: {REASON}\"", null)]
        [InlineData("\"Enter or Space, Tab, F1, 7, Escape, PageUp and Ctrl.\"", null)]
        public void The_search_finds_a_key_named_by_hand_and_nothing_else(string code, string? named)
        {
            string[] problems = ProblemsIn(code).ToArray();

            Assert.Equal(named == null ? 0 : 1, problems.Length);
            Assert.All(problems, problem => Assert.Contains(named!, problem));
        }
    }
}
