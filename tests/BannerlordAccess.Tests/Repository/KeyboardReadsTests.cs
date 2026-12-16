using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The game's keyboard is read in one place, the input seam's adapter (round 135, step 6
    /// of the plan). A key table reads it through the seam, so the rules of its keys run
    /// under the offline tests. Before, the scene's behavior made 54 reads past the seam and
    /// the combat patch 10. The few other places are listed, each with its reason.
    ///
    /// A pattern, not a proof: it finds the game's static Input named in full, which every
    /// file of the mod has to write since the mod has a namespace of the same name; a read
    /// that takes one of the game's own key codes; and the game's hotkey and game key reads.
    /// </summary>
    public class KeyboardReadsTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private const string Adapter = "src/BannerlordAccess/Abstractions/Adapters/GameInputSource.cs";

        /// <summary>The files that may read the game's keyboard themselves, each with its reason.</summary>
        private static readonly IReadOnlyDictionary<string, string> Kept = new Dictionary<string, string>
        {
            [Adapter] = "the seam's adapter: the one place where a key table's reads reach the game",
            ["src/BannerlordAccess/Hooks/KeyPressTiming.cs"] = "names in the log every key of the game's that went down in a slow frame, by the game's own names; the seam knows the mod's keys only",
            ["src/BannerlordAccess/Hooks/OrderPanelNarrator.cs"] = "reads the key the game binds to its order panel, which a player can move to any key",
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
                        + "Read it through IInputSource, in a key table under src/BannerlordAccess/Input."));
                }
            }

            problems.AddRange(Kept.Keys.Where(name => !reading.Contains(name))
                .Select(name => $"{name} is listed as reading the game's keyboard, and no longer does: take it off the list."));
            Problems.AssertNone(problems);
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
