using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.Abstractions;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Services;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The game's keyboard is read in one place, the input seam's adapter (round 135, step 6
    /// of the plan). The mod reads it through the seam, so the rules of its keys run under the
    /// offline tests. Before, the scene's behavior made 54 reads past the seam and the combat
    /// patch 10. Since round 148 a filter can stand in front of the game's keyboard, and the
    /// seam reads beneath it: a read past the seam would see only what the game is told.
    ///
    /// A key is named only where it gets an action (round 146). A key table asks for an action
    /// of the catalog, so a key that moves, moves in one place. The few other files that name
    /// one are listed as well. And every action of the catalog is asked for: one that nobody
    /// asks for would be a key in the manual that does nothing.
    ///
    /// A pattern, not a proof: it finds the game's static Input named in full, which every
    /// file of the mod has to write since the mod has a namespace of the same name; a read
    /// that takes one of the game's own key codes; and the game's hotkey and game key reads.
    /// A key is named by a member of Key.
    /// </summary>
    public class KeyboardReadsTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private const string Adapter = "src/BannerlordAccess/Abstractions/Adapters/GameInputSource.cs";

        /// <summary>The files that may read the game's keyboard themselves, each with its reason.</summary>
        private static readonly IReadOnlyDictionary<string, string> Kept = new Dictionary<string, string>
        {
            [Adapter] = "the seam's adapter: the one place where the mod's reads reach the game",
            ["src/BannerlordAccess/Abstractions/Adapters/FilteredInputManager.cs"] = "the filter itself: it hands the game's own questions on, and reads nothing for the mod",
            ["src/BannerlordAccess/Abstractions/Adapters/EngineConsoleAdapter.cs"] = "asks Windows past the engine, which hides every key from the game while its console is open",
            ["src/BannerlordAccess/Abstractions/Adapters/GameKeyboardFilter.cs"] = "asks about one key some thousand times as the filter comes, to tell the log what a question costs",
        };

        private static readonly Regex GameKeyboard = new Regex(
            @"\bTaleWorlds\.InputSystem\.Input\.\w+|\busing\s+static\s+TaleWorlds\.InputSystem\.Input\s*;|\bIsKey\w*\(\s*InputKey\.|\.(?:IsHotKey|IsGameKey)\w*\(");

        /// <summary>The lines of a piece of code that read the game's keyboard, comments left out.</summary>
        internal static IEnumerable<string> ReadsIn(string code)
        {
            foreach (string line in code.Replace("\r\n", "\n").Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                if (GameKeyboard.IsMatch(line))
                {
                    yield return trimmed;
                }
            }
        }

        [Fact]
        public void The_games_keyboard_is_read_only_through_the_seam()
        {
            List<string> files = RepositoryTree.ModSourceFiles(Root);
            Assert.Contains(Adapter, files);

            var reading = new HashSet<string>();
            var problems = new List<string>();
            foreach (string name in files)
            {
                List<string> reads = ReadsIn(File.ReadAllText(RepositoryTree.FullPath(Root, name))).ToList();
                if (reads.Count == 0)
                {
                    continue;
                }

                reading.Add(name);
                if (!Kept.ContainsKey(name))
                {
                    problems.AddRange(reads.Select(read => $"{name}: {read} reads the game's keyboard past the seam. "
                        + "Ask for an action of the catalog, through KeyReader, in a key table under src/BannerlordAccess/Input."));
                }
            }

            problems.AddRange(Kept.Keys.Where(name => !reading.Contains(name))
                .Select(name => $"{name} is listed as reading the game's keyboard, and no longer does: take it off the list."));
            Problems.AssertNone(problems);
        }

        // ---- who names a key ----

        private const string Services = "src/BannerlordAccess/Services/";

        /// <summary>The catalog: each action with the keys it starts with, in a class for each place.</summary>
        private static readonly IReadOnlyList<string> Catalog =
            KeyPlace.All.Select(place => Services + place.Id + "Actions.cs").ToList();

        /// <summary>The files beside the catalog that name a key, each with its reason.</summary>
        private static readonly IReadOnlyDictionary<string, string> MayNameAKey = new Dictionary<string, string>
        {
            ["src/BannerlordAccess/Abstractions/GameKeyId.cs"] = "the key the game gives each of its keys until a player moves it, as its code registers it",
            ["src/BannerlordAccess/Abstractions/GameHotKey.cs"] = "the keys of the game's hot keys, as its code registers them: the game's options never move them",
            [Services + "UsKeyNames.cs"] = "says each key's word on a US keyboard",
            [Services + "LayoutKeyNames.cs"] = "says by their places which keys write something, and so have another word on another keyboard",
            [Services + "KeyReader.cs"] = "reads Ctrl and Shift, which are held with a key and are no action by themselves",
            [Services + "KeyClaims.cs"] = "names the keys that are never taken from the game",
            [Services + "EngineConsoleWatch.cs"] = "Alt plus Tilde is the engine's own key, and it hides it from the game: the watch asks Windows for the two",
            ["src/BannerlordAccess/Input/SearchTyping.cs"] = "the letters typed into the encyclopedia's search are letters, and no action",
        };

        private static readonly Regex KeyNamed = new Regex(@"\bKey\.(?:" + string.Join("|", Enum.GetNames(typeof(Key))) + @")\b");

        /// <summary>The keys that a piece of code names, outside its comments and its texts.</summary>
        internal static IReadOnlyList<string> KeysNamedIn(string code) =>
            KeyNamed.Matches(FoldersInOrderTests.CodeOf(code)).Cast<Match>().Select(match => match.Value).Distinct().ToList();

        private static Dictionary<string, string> Sources() => RepositoryTree.ModSourceFiles(Root)
            .ToDictionary(name => name, name => File.ReadAllText(RepositoryTree.FullPath(Root, name)), StringComparer.Ordinal);

        [Fact]
        public void A_key_is_named_in_the_catalog_and_hardly_anywhere_else()
        {
            Dictionary<string, IReadOnlyList<string>> naming = Sources()
                .Select(source => (File: source.Key, Keys: KeysNamedIn(source.Value)))
                .Where(source => source.Keys.Count > 0)
                .ToDictionary(source => source.File, source => source.Keys);

            Problems.AssertNone(naming.Where(source => !Catalog.Contains(source.Key) && !MayNameAKey.ContainsKey(source.Key))
                .Select(source => $"{source.Key} names {string.Join(", ", source.Value)}. Give the key an action in the catalog, under {Services}, and ask for that.")
                .Concat(Catalog.Concat(MayNameAKey.Keys).Where(file => !naming.ContainsKey(file))
                    .Select(file => $"{file} is listed as naming keys, and names none: take it off the list.")));
        }

        [Fact]
        public void Every_action_of_the_catalog_is_asked_for()
        {
            List<string> asking = Sources().Where(source => !Catalog.Contains(source.Key)).Select(source => FoldersInOrderTests.CodeOf(source.Value)).ToList();
            IReadOnlyList<(string Where, KeyAction Action)> actions = ModTypes.InStaticFields<KeyAction>();

            Assert.NotEmpty(actions);
            Problems.AssertNone(actions.Where(action => !asking.Any(code => Regex.IsMatch(code, @"\b" + Regex.Escape(action.Where) + @"\b")))
                .Select(action => $"No code asks for {action.Where}, so its key does nothing. Ask for it in a key table, or take it out of the catalog and the manual."));
        }

        [Fact]
        public void A_key_is_named_by_a_member_of_Key_outside_comments_and_texts()
        {
            const string code = "namespace Sample\n{\n    // Key.N is named in a comment.\n    internal sealed class Keys\n    {\n"
                + "        /* Key.O as well */\n        private const string Text = \"Key.P\";\n        private const InputKey Game = InputKey.R;\n"
                + "        private static readonly (Key Key, char Character)[] Typed = { (Key.Q, 'q') };\n"
                + "        internal bool Pressed() => _input.IsKeyPressed(Key.M) || Key.Equals(Key.M, Key.T) || Key.ToString() == null;\n    }\n}\n";

            Assert.Equal(new[] { "Key.Q", "Key.M", "Key.T" }, KeysNamedIn(code));
        }

        // ---- the pattern finds one ----

        [Theory]
        [InlineData("                if (!TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F))")]
        [InlineData("            bool shiftHeld = TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.LeftShift)")]
        [InlineData("                bool enter = TaleWorlds.InputSystem.Input.IsKeyReleased(InputKey.Enter)")]
        [InlineData("                List<string> pressed = Keys.Where(TaleWorlds.InputSystem.Input.IsKeyPressed).ToList();")]
        [InlineData("using static TaleWorlds.InputSystem.Input;")]
        [InlineData("            if (layer.Input.IsKeyPressed(InputKey.Enter))")]
        [InlineData("            if (context.IsHotKeyReleased(\"Confirm\"))")]
        [InlineData("            bool exit = screen.Input.IsGameKeyPressed(4);")]
        public void A_read_of_the_games_keyboard_is_found(string line)
        {
            Assert.Single(ReadsIn(line));
        }

        [Theory]
        [InlineData("            if (_input.IsKeyPressed(Key.F))")]
        [InlineData("                bool enter = PatchContext.Input.IsKeyReleased(Key.Enter)")]
        [InlineData("using TaleWorlds.InputSystem;")]
        [InlineData("            // TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F) was read here before round 135.")]
        [InlineData("            InputKey? bound = HotKeyManager.GetCategory(\"MissionOrderHotkeyCategory\")?.GetGameKey(68)?.KeyboardKey?.InputKey;")]
        [InlineData("        Equals = (int)TaleWorlds.InputSystem.InputKey.Equals,")]
        public void A_read_through_the_seam_a_comment_or_a_key_code_is_not(string line)
        {
            Assert.Empty(ReadsIn(line));
        }
    }
}
