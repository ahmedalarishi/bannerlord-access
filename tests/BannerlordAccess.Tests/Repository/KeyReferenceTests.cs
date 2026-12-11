using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.Input;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The manual's key reference, "Every key, by where you are" at the end of PLAYING.md, is
    /// held to the files that read keys, both ways (round 140; round 113 checked it once, with a
    /// script). A key that a file reads and that its place in the reference does not name fails
    /// here, and so does a key that the reference names as the mod's where no file of that
    /// place reads it. Each problem names the key and its place.
    ///
    /// How the reference is read (KeyReference):
    /// - Each heading right under it is a place. Its lines are items, and an item is cut into
    ///   sentences at its full stops.
    /// - These words name keys, with their capitals as written: a key's own name, such as
    ///   Escape or PageUp, and Backspace, Semicolon and Equals; Ctrl and Shift; a capital letter
    ///   that stands alone; F and a number; a digit; "1 to 9" and "F1 to F9" for each key from
    ///   the first to the last; "the digits" for all ten; "right bracket" and "left bracket",
    ///   and "Right and left bracket" for both; "the arrow keys", "an arrow" and "the arrows" for
    ///   Up, Down, Left and Right. A small "tab" or "left" is no key. The numpad's Enter is named
    ///   Enter.
    /// - In a sentence that names the numpad, a digit is the numpad's: "Numpad 5", and "On the
    ///   numpad: 7, 9".
    /// - What stands in quotation marks is what is said, and names no key.
    /// - A key is the game's where its sentence says "the game's": the keys before those words,
    ///   or, where they stand before the sentence's colon, the keys between them and the colon.
    ///   A key of the game's needs no file to read it. Where a file does read it, it counts as
    ///   named.
    ///
    /// How a file is read: its keys are the members of Key that its code names, outside comments
    /// and strings. A member that it names only beside a character, as in (Key.A, 'a'), it types
    /// into a text field: a letter, not a key of its own. Every file of the mod that reads a key
    /// has a place below.
    ///
    /// Where the keys are named: each file's keys under the file's place. A place that lies
    /// within another, such as the smithy within any screen, may name that place's keys too.
    /// The few keys that the reference names under another place, leaves out, or names with no
    /// file to read them stand below, each with its reason. An entry that nothing needs any more
    /// fails until it is taken off.
    /// </summary>
    public class KeyReferenceTests
    {
        private const string Anywhere = "Anywhere";
        private const string AnyScreen = "On any menu or screen";
        private const string Smithy = "In the smithy";
        private const string Map = "On the campaign map";
        private const string Scene = "In a scene";
        private const string Quiz = "In the hearing quiz";

        private const string Input = "src/BannerlordAccess/Input/";
        private const string Navigation = Input + "NavigationHotkeys.cs";
        private const string ModOptions = Input + "ModOptionsHotkeys.cs";
        private const string SceneKeys = Input + "SceneHotkeys.cs";
        private const string SmithyScreens = "src/BannerlordAccess/Narration/KnownScreens.Smithy.cs";

        private const string Walking = "the game's keys to walk. The scene reads them beside the game's own movement input only to say "
            + "\"You are sitting. F stands you up.\" when one is pressed in a seat, which the manual tells under \"Missions: items and equipment\". "
            + "The reference has left them out since it was written, in round 113";

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        /// <summary>Where the real reference names the keys of the files that read them.</summary>
        private static readonly KeyLayout Layout = new KeyLayout
        {
            Places = { Anywhere, AnyScreen, Smithy, Map, Scene, Quiz },
            Within =
            {
                // The smithy and the hearing quiz are screens: the keys of every screen work there too.
                [Smithy] = AnyScreen,
                [Quiz] = AnyScreen,
            },
            Readers =
            {
                [Input + "SoundCheckHotkeys.cs"] = Anywhere,
                [Navigation] = AnyScreen,
                [ModOptions] = AnyScreen,
                [Input + "HearingQuizHotkeys.cs"] = Quiz,
                [Input + "MapTravelHotkeys.cs"] = Map,
                [Input + "MapStatusHotkeys.cs"] = Map,
                [Input + "MapLookupHotkeys.cs"] = Map,
                [SceneKeys] = Scene,
                [Input + "CombatHotkeys.cs"] = Scene,
                ["src/BannerlordAccess/Hooks/HarmonyPatches/SmithyEnterPatch.cs"] = Smithy,
            },
            Moved =
            {
                [(Navigation, "O")] = (Anywhere, "Ctrl plus O is read before the keys of a screen, so it answers in a scene and on the map as well"),
                [(Navigation, "F1")] = (Smithy, "F1 reads a screen's summary, and only the smithy's screens have one, in KnownScreens.Smithy.cs. "
                    + "A test below holds that"),
                [(ModOptions, "F11")] = (Anywhere, "Ctrl plus F11 opens the options from anywhere in the game"),
            },
            LeftOut =
            {
                [(Navigation, "BackSpace")] = "Backspace takes back a letter typed into the encyclopedia's search, where the game's own search box cannot take "
                    + "the typing. It is typing, as the letters are, and the manual says so under \"The encyclopedia\"",
                [(SceneKeys, "W")] = Walking,
                [(SceneKeys, "A")] = Walking,
                [(SceneKeys, "S")] = Walking,
                [(SceneKeys, "D")] = Walking,
            },
            NoTable =
            {
                [(Scene, "Backspace")] = ("src/BannerlordAccess/Hooks/OrderPanelNarrator.cs", "Backspace is the game's own key of the battle order panel. "
                    + "The mod reads the panel aloud on whatever key the game binds to it, and reads that binding itself, past the key tables"),
            },
        };

        // ---- the real manual and the real files ----

        [Fact]
        public void The_key_reference_names_the_keys_the_files_read_and_no_other_key_of_the_mods()
        {
            Problems.AssertNone(KeyReference.ProblemsOf(File.ReadAllText(Path.Combine(Root, "PLAYING.md")), ModSources(), Layout));
        }

        /// <summary>
        /// Every key the mod can read has a word that the reference is read for. A key that
        /// comes into Key without one fails here, before a file reads it and its word is looked
        /// for in vain.
        /// </summary>
        [Fact]
        public void Every_key_the_mod_can_read_has_a_word_that_the_reference_is_read_for()
        {
            Problems.AssertNone(Enum.GetNames(typeof(Key))
                .Where(member => !KeyReference.KeysNamedIn(KeyReference.WordOf(member) + ": a key of the mod's.").Mods.Contains(KeyReference.WordOf(member)))
                .Select(member => $"Key.{member} is named \"{KeyReference.WordOf(member)}\" for the key reference, and a sentence that begins with that word is not read as naming it."));
        }

        /// <summary>
        /// F1 reads a screen's summary, and the layout names it under the smithy because the
        /// smithy's screens alone have one. A summary on a screen of another family makes F1 a
        /// key of that screen too, and a smithy without one leaves F1 nothing to read there.
        /// Either fails here, so that the reference and the layout's entry for F1 are mended
        /// together.
        /// </summary>
        [Fact]
        public void F1_is_named_under_the_smithy_while_the_smithy_alone_gives_a_summary()
        {
            IReadOnlyList<string> files = KeyReference.FilesWithASummary(ModSources());

            Problems.AssertNone(files
                .Where(file => file != SmithyScreens)
                .Select(file => $"{file} gives a screen a summary, which F1 reads, and the key reference names F1 under \"{Smithy}\" alone. "
                    + "Name F1 where that screen is, and mend the entry for F1 in KeyReferenceTests.")
                .Concat(files.Contains(SmithyScreens) ? Array.Empty<string>() : new[]
                {
                    $"{SmithyScreens} gives no screen a summary any more, and the key reference names F1 under \"{Smithy}\" for one. "
                        + "Mend the reference and the entry for F1 in KeyReferenceTests.",
                }));
        }

        private static Dictionary<string, string> ModSources()
        {
            return RepositoryTree.ModSourceFiles(Root).ToDictionary(name => name, name => File.ReadAllText(RepositoryTree.FullPath(Root, name)), StringComparer.Ordinal);
        }

        // ---- how a sentence of the reference is read ----

        [Theory]
        [InlineData("Right and left bracket: the next and the previous destination.", "right bracket, left bracket", "")]
        [InlineData("Shift plus right bracket: the next category.", "Shift, right bracket", "")]
        [InlineData("Left and Right: change a value.", "Left, Right", "")]
        [InlineData("J, L, I and K: swing left, swing right, overhead, thrust.", "J, L, I, K", "")]
        [InlineData("The arrow keys: turn and tilt your view.", "Up, Down, Left, Right", "")]
        [InlineData("Ctrl plus an arrow: levels the view.", "Ctrl, Up, Down, Left, Right", "")]
        [InlineData("Ctrl plus Shift plus F11, at the main menu: the hearing quiz.", "Ctrl, Shift, F11", "")]
        [InlineData("PageUp and PageDown: zoom.", "PageUp, PageDown", "")]
        [InlineData("Apostrophe and Semicolon: the next thing nearby that F can act on.", "Apostrophe, Semicolon, F", "")]
        [InlineData("Backspace, Equals, Minus and CapsLock: four keys.", "Backspace, Equals, Minus, CapsLock", "")]
        [InlineData("Tab and Shift plus Tab: the next and the previous tab or category.", "Tab, Shift", "")]
        [InlineData("1 to 9: choose that answer in a conversation.", "1, 2, 3, 4, 5, 6, 7, 8, 9", "")]
        [InlineData("On the numpad, with NumLock on: 7, 9, 8, 5, and 0 to block.", "Numpad 7, Numpad 9, Numpad 8, Numpad 5, Numpad 0", "")]
        [InlineData("Numpad 8, 9 and 7: where the sound came from, as on a compass with 8 ahead.", "Numpad 8, Numpad 9, Numpad 7", "")]
        [InlineData("Period: says \"Up 10 degrees.\" for a look up.", "Period", "")]
        [InlineData("Space and 1, 2, 3: the game's time keys.", "", "Space, 1, 2, 3")]
        [InlineData("F1 to F9 and the digits are the game's order keys.", "", "F1, F2, F3, F4, F5, F6, F7, F8, F9, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9")]
        [InlineData("G, Z and CapsLock: the game's own keys to drop, to crouch and to walk.", "", "G, Z, CapsLock")]
        [InlineData("On a settlement's menu Tab is the game's own \"leave\".", "", "Tab")]
        [InlineData("Escape: the game's own \"back\" or \"cancel\".", "", "Escape")]
        [InlineData("F: the game's action key, on what Apostrophe chose.", "Apostrophe", "F")]
        [InlineData("Tab and Shift plus Tab, or the game's Q and E: the Smelt, Forge and Refine tabs.", "Tab, Shift", "Q, E")]
        public void A_sentence_names_its_keys_in_the_words_of_the_reference(string sentence, string mods, string games)
        {
            (IReadOnlyList<string> modKeys, IReadOnlyList<string> gameKeys) = KeyReference.KeysNamedIn(sentence);

            Assert.Equal(mods, string.Join(", ", modKeys));
            Assert.Equal(games, string.Join(", ", gameKeys));
        }

        [Fact]
        public void An_item_and_a_full_stop_outside_quotation_marks_end_a_sentence()
        {
            const string text = "### A place\n\n- Home: the screen's own text. End: the last row.\n"
                + "- Escape: says \"Options closed. Bye.\" Then more,\n  on a second line.\n  - A nested item.\nA line of its own.\n\n#### A smaller heading\n";

            Assert.Equal(
                new[] { "Home: the screen's own text.", "End: the last row.", "Escape: says \"Options closed. Bye.\"", "Then more, on a second line.", "A nested item.", "A line of its own." },
                KeyReference.SentencesIn(text));
        }

        [Fact]
        public void The_places_are_the_headings_right_under_the_reference_with_their_smaller_headings()
        {
            string manual = "# Guide\n\n## Before\n\n### Not a place\n\n## " + KeyReference.Heading + "\n\nA short reference.\n\n"
                + "### One\n\n- M: one.\n\n#### Part of one\n\n- G: also one.\n\n### Two\n\n- B: two.\n\n## After\n\n### Not a place either\n";

            IReadOnlyList<KeyValuePair<string, string>> places = KeyReference.PlacesIn(manual);

            Assert.Equal(new[] { "One", "Two" }, places.Select(place => place.Key));
            Assert.Contains("- G: also one.", places[0].Value);
            Assert.DoesNotContain("- B: two.", places[0].Value);
        }

        // ---- how a file is read ----

        [Fact]
        public void A_file_reads_the_members_of_Key_that_its_code_names_and_types_the_ones_it_only_pairs_with_a_character()
        {
            const string code = "namespace Sample\n{\n    // Key.N is named in a comment.\n    internal sealed class Keys\n    {\n"
                + "        /* Key.O as well */\n        private const string Text = \"Key.P\";\n"
                + "        private static readonly (Key Key, char Character)[] Typed = { (Key.Q, 'q'), (Key.H, 'h'), (Key.Apostrophe, '\\'') };\n"
                + "        private const InputKey Game = InputKey.R;\n"
                + "        internal void Tick()\n        {\n            if (_input.IsKeyPressed(Key.M) || _input.IsKeyPressed(Key.H) || Key.Equals(Key.T, Key.T))\n"
                + "            {\n            }\n        }\n    }\n}\n";

            Assert.Equal(new[] { "H", "M", "T" }, KeyReference.KeysReadIn(code));
        }

        [Fact]
        public void A_file_gives_a_summary_where_its_code_sets_ScreenSummary()
        {
            var sources = new Dictionary<string, string>
            {
                ["src/Sample/Given.cs"] = "namespace Sample\n{\n    internal static class Given\n    {\n"
                    + "        internal static readonly ScreenDescriptor Screen = new ScreenDescriptor { ScreenSummary = (screen, log) => null };\n    }\n}\n",
                ["src/Sample/Compared.cs"] = "namespace Sample\n{\n    internal static class Compared\n    {\n"
                    + "        internal static bool Has(ScreenDescriptor screen) => screen.ScreenSummary != null && !(screen.ScreenSummary == null);\n    }\n}\n",
                ["src/Sample/Named.cs"] = "namespace Sample\n{\n    // ScreenSummary = in a comment.\n    internal static class Named\n    {\n"
                    + "        private const string Text = \"ScreenSummary = in a string\";\n    }\n}\n",
                ["src/Sample/Declared.cs"] = "namespace Sample\n{\n    internal sealed class ScreenDescriptor\n    {\n"
                    + "        public System.Func<object, object, string?>? ScreenSummary { get; set; }\n    }\n}\n",
            };

            Assert.Equal(new[] { "src/Sample/Given.cs" }, KeyReference.FilesWithASummary(sources));
        }

        [Theory]
        [InlineData("BackSpace", "Backspace")]
        [InlineData("SemiColon", "Semicolon")]
        [InlineData("EqualsSign", "Equals")]
        [InlineData("OpenBraces", "left bracket")]
        [InlineData("CloseBraces", "right bracket")]
        [InlineData("RightControl", "Ctrl")]
        [InlineData("LeftShift", "Shift")]
        [InlineData("NumpadEnter", "Enter")]
        [InlineData("D7", "7")]
        [InlineData("Numpad7", "Numpad 7")]
        [InlineData("F11", "F11")]
        [InlineData("PageUp", "PageUp")]
        public void A_key_is_named_by_the_word_of_the_reference(string member, string word)
        {
            Assert.Equal(word, KeyReference.WordOf(member));
        }

        // ---- the checks can fail ----

        private const string SampleAnywhere = "src/Sample/AnywhereKeys.cs";
        private const string SampleScene = "src/Sample/SceneKeys.cs";
        private const string SceneLines = "- M: the path. Comma: faces it.\n- G: the game's own key to drop.";

        /// <summary>A sample manual whose key reference has two places: Anywhere with F11, and a scene with the given lines.</summary>
        private static string ManualWith(string scene, string more = "")
        {
            return "# Guide\n\n## Keys to avoid\n\n- N: a key named before the reference.\n\n## " + KeyReference.Heading + "\n\nA short reference.\n\n"
                + "### Anywhere\n\n- F11: the sound check.\n\n### In a scene\n\n" + scene + "\n" + more + "\n## After the reference\n\n- P: a key named after it.\n";
        }

        /// <summary>A sample file that reads the given keys, as a key table does.</summary>
        private static string Reading(string keys)
        {
            return "namespace Sample\n{\n    internal sealed class Keys\n    {\n        internal void Tick()\n        {\n"
                + string.Concat(keys.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries).Select(key => "            if (_input.IsKeyPressed(Key." + key + "))\n            {\n            }\n"))
                + "        }\n    }\n}\n";
        }

        /// <summary>Two sample files, one whose keys are named anywhere and one whose keys are named in a scene, and a file that reads no key.</summary>
        private static Dictionary<string, string> Files(string anywhere, string scene)
        {
            return new Dictionary<string, string>
            {
                [SampleAnywhere] = Reading(anywhere),
                [SampleScene] = Reading(scene),
                ["src/Sample/NoKeys.cs"] = "namespace Sample\n{\n    // Key.V is named in a comment only.\n    internal sealed class NoKeys\n    {\n    }\n}\n",
            };
        }

        private static KeyLayout SampleLayout()
        {
            return new KeyLayout
            {
                Places = { "Anywhere", "In a scene" },
                Readers = { [SampleAnywhere] = "Anywhere", [SampleScene] = "In a scene" },
            };
        }

        [Fact]
        public void A_sample_where_the_reference_and_the_files_agree_has_no_problem()
        {
            Assert.Empty(KeyReference.ProblemsOf(ManualWith(SceneLines), Files("F11", "M, Comma, G"), SampleLayout()));
        }

        [Fact]
        public void A_key_that_a_file_reads_and_its_place_does_not_name_is_found_with_the_key_and_the_place()
        {
            string problem = Assert.Single(KeyReference.ProblemsOf(ManualWith(SceneLines), Files("F11", "M, Comma, G, B"), SampleLayout()));

            Assert.StartsWith("src/Sample/SceneKeys.cs reads B (Key.B), and PLAYING.md's key reference does not name B under \"In a scene\".", problem);
        }

        [Fact]
        public void A_key_named_only_under_another_place_or_outside_the_reference_is_missed()
        {
            IReadOnlyList<string> problems = KeyReference.ProblemsOf(ManualWith(SceneLines), Files("F11, M", "M, Comma, G, N, P"), SampleLayout());

            Assert.Equal(3, problems.Count);
            Assert.StartsWith("src/Sample/AnywhereKeys.cs reads M (Key.M), and PLAYING.md's key reference does not name M under \"Anywhere\".", problems[0]);
            Assert.StartsWith("src/Sample/SceneKeys.cs reads N (Key.N), and PLAYING.md's key reference does not name N under \"In a scene\".", problems[1]);
            Assert.StartsWith("src/Sample/SceneKeys.cs reads P (Key.P), and PLAYING.md's key reference does not name P under \"In a scene\".", problems[2]);
        }

        [Fact]
        public void A_key_the_reference_names_as_the_mods_where_no_file_reads_it_is_found_with_the_key_and_the_place()
        {
            string problem = Assert.Single(KeyReference.ProblemsOf(ManualWith(SceneLines + "\n- N: the next thing."), Files("F11", "M, Comma, G"), SampleLayout()));

            Assert.StartsWith("PLAYING.md's key reference names N under \"In a scene\" as a key of the mod's, and no file whose keys are named there reads it.", problem);
        }

        [Fact]
        public void A_key_given_to_the_game_needs_no_file_and_still_names_a_key_that_a_file_reads()
        {
            string withTheGames = ManualWith(SceneLines + "\n- T, Y or Enter: the game's event log.");
            Assert.Empty(KeyReference.ProblemsOf(withTheGames, Files("F11", "M, Comma, G"), SampleLayout()));
            Assert.Empty(KeyReference.ProblemsOf(withTheGames, Files("F11", "M, Comma, G, T"), SampleLayout()));

            IReadOnlyList<string> problems = KeyReference.ProblemsOf(ManualWith(SceneLines + "\n- T, Y or Enter: the event log."), Files("F11", "M, Comma, G"), SampleLayout());
            Assert.Equal(3, problems.Count);
            Assert.All(problems, problem => Assert.Contains("under \"In a scene\" as a key of the mod's", problem));
        }

        [Fact]
        public void A_place_within_another_may_name_that_places_keys_and_no_others()
        {
            string manual = ManualWith(SceneLines, "\n### On horseback\n\n- M: turns the horse as well.\n");
            KeyLayout layout = SampleLayout();
            layout.Places.Add("On horseback");

            string problem = Assert.Single(KeyReference.ProblemsOf(manual, Files("F11", "M, Comma, G"), layout));
            Assert.StartsWith("PLAYING.md's key reference names M under \"On horseback\" as a key of the mod's", problem);

            layout.Within["On horseback"] = "In a scene";
            Assert.Empty(KeyReference.ProblemsOf(manual, Files("F11", "M, Comma, G"), layout));

            string other = ManualWith(SceneLines, "\n### On horseback\n\n- F11: the sound check.\n");
            problem = Assert.Single(KeyReference.ProblemsOf(other, Files("F11", "M, Comma, G"), layout));
            Assert.StartsWith("PLAYING.md's key reference names F11 under \"On horseback\" as a key of the mod's", problem);
        }

        [Fact]
        public void A_key_moved_to_another_place_is_looked_for_there_and_only_there()
        {
            KeyLayout layout = SampleLayout();
            layout.Moved[(SampleAnywhere, "M")] = ("In a scene", "a sample");

            Assert.Empty(KeyReference.ProblemsOf(ManualWith(SceneLines), Files("F11, M", "Comma, G"), layout));

            IReadOnlyList<string> problems = KeyReference.ProblemsOf(ManualWith(SceneLines, "\n### On horseback\n\n- M: turns the horse.\n"), Files("F11, M", "Comma, G"), layout);
            Assert.Contains(problems, problem => problem.StartsWith("PLAYING.md has a place \"On horseback\"", StringComparison.Ordinal));

            string problem = Assert.Single(KeyReference.ProblemsOf(ManualWith("- Comma: faces it.\n- G: the game's own key to drop."), Files("F11, M", "Comma, G"), layout));
            Assert.StartsWith("src/Sample/AnywhereKeys.cs reads M (Key.M), and PLAYING.md's key reference does not name M under \"In a scene\".", problem);
        }

        [Fact]
        public void A_key_left_out_passes_until_the_reference_names_it()
        {
            KeyLayout layout = SampleLayout();
            layout.LeftOut[(SampleScene, "W")] = "a sample";

            Assert.Empty(KeyReference.ProblemsOf(ManualWith(SceneLines), Files("F11", "M, Comma, G, W"), layout));

            string problem = Assert.Single(KeyReference.ProblemsOf(ManualWith(SceneLines + "\n- W: walks."), Files("F11", "M, Comma, G, W"), layout));
            Assert.Equal(
                "KeyReferenceTests says the key reference leaves out Key.W of src/Sample/SceneKeys.cs, and it names W under \"In a scene\" now. Take it off the list.",
                problem);
        }

        [Fact]
        public void A_key_named_with_no_file_to_read_it_passes_while_the_file_it_names_reads_the_games_code_for_it()
        {
            const string narrator = "src/Sample/PanelNarrator.cs";
            KeyLayout layout = SampleLayout();
            layout.NoTable[("In a scene", "Backspace")] = (narrator, "a sample");
            string manual = ManualWith(SceneLines + "\n- In a battle, Backspace: the order panel, read aloud.");
            Dictionary<string, string> files = Files("F11", "M, Comma, G");

            files[narrator] = "namespace Sample\n{\n    internal sealed class PanelNarrator\n    {\n        private InputKey _key = InputKey.BackSpace;\n    }\n}\n";
            Assert.Empty(KeyReference.ProblemsOf(manual, files, layout));

            files[narrator] = "namespace Sample\n{\n    // InputKey.BackSpace was read here once.\n    internal sealed class PanelNarrator\n    {\n    }\n}\n";
            string problem = Assert.Single(KeyReference.ProblemsOf(manual, files, layout));
            Assert.Equal("KeyReferenceTests says src/Sample/PanelNarrator.cs reads Backspace by the game's own code for it, and the file does not name that code. Take it off the list.", problem);
        }

        [Fact]
        public void An_entry_that_nothing_needs_any_more_is_found()
        {
            KeyLayout layout = SampleLayout();
            layout.Moved[(SampleAnywhere, "M")] = ("In a scene", "a sample");
            layout.LeftOut[(SampleScene, "W")] = "a sample";
            layout.NoTable[("In a scene", "N")] = (SampleScene, "a sample");
            layout.NoTable[("In a scene", "Comma")] = (SampleScene, "a sample");

            IReadOnlyList<string> problems = KeyReference.ProblemsOf(ManualWith(SceneLines), Files("F11", "M, Comma, G"), layout);

            Assert.Equal(
                new[]
                {
                    "KeyReferenceTests says no file reads Comma under \"In a scene\", and one does now. Take it off the list.",
                    "KeyReferenceTests says the key reference names Key.M of src/Sample/AnywhereKeys.cs under \"In a scene\", and the file does not read it. Take it off the list.",
                    "KeyReferenceTests says the key reference leaves out Key.W of src/Sample/SceneKeys.cs, and the file does not read it. Take it off the list.",
                    "KeyReferenceTests says no file reads N under \"In a scene\", and the key reference does not name it there as the mod's. Take it off the list.",
                    "KeyReferenceTests says src/Sample/SceneKeys.cs reads N by the game's own code for it, and the file does not name that code. Take it off the list.",
                    "KeyReferenceTests says src/Sample/SceneKeys.cs reads Comma by the game's own code for it, and the file does not name that code. Take it off the list.",
                },
                problems);
        }

        [Fact]
        public void A_file_that_reads_keys_with_no_place_and_a_listed_file_that_reads_none_are_found()
        {
            Dictionary<string, string> files = Files("F11", "M, Comma, G");
            files["src/Sample/OtherKeys.cs"] = Reading("V, B");
            KeyLayout layout = SampleLayout();
            layout.Readers["src/Sample/NoKeys.cs"] = "In a scene";

            Assert.Equal(
                new[]
                {
                    "src/Sample/OtherKeys.cs reads keys (B, V), and KeyReferenceTests does not say under which place of the key reference they are named.",
                    "src/Sample/NoKeys.cs is listed in KeyReferenceTests as reading keys, and reads none. Take it off the list.",
                },
                KeyReference.ProblemsOf(ManualWith(SceneLines), files, layout));
        }

        [Fact]
        public void A_place_that_the_layout_does_not_know_and_a_place_that_the_reference_lacks_are_found()
        {
            KeyLayout layout = SampleLayout();
            layout.Places.Add("On the campaign map");
            layout.Within["In a scene"] = "On a horse";

            Assert.Equal(
                new[]
                {
                    "PLAYING.md has a place \"In the smithy\" in its key reference that KeyReferenceTests does not know. Say there whose keys are named under it.",
                    "PLAYING.md has no place \"On the campaign map\" in its key reference, and KeyReferenceTests names keys under it.",
                    "KeyReferenceTests names keys under \"On a horse\", which is not among its places.",
                },
                KeyReference.ProblemsOf(ManualWith(SceneLines, "\n### In the smithy\n\n- F11: the sound check.\n"), Files("F11", "M, Comma, G"), layout));
        }

        [Fact]
        public void A_manual_without_the_reference_is_told_so_once()
        {
            string problem = Assert.Single(KeyReference.ProblemsOf("# Guide\n\n## Keys\n\n- M: the path.\n", Files("F11", "M"), SampleLayout()));

            Assert.Equal("PLAYING.md has no heading \"Every key, by where you are\" with places under it.", problem);
        }
    }
}
