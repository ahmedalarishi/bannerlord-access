using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The manual's key reference, "Every key, by where you are" at the end of PLAYING.md, is
    /// held to the catalog of the mod's keys, both ways and key with modifier (round 146). A key
    /// of the catalog that its place in the reference does not name fails here, and so does a
    /// key that the reference names where no action of that place has it. Each problem names the
    /// key and its place. Whose a key is, the mod's or the game's, the reference does not say:
    /// a player has no use for it (round 176). The game's keys that the mod does not read and a
    /// player looks up all the same stand in <see cref="GamesAlone"/>.
    ///
    /// How the reference is read (KeyReference):
    /// - Each heading right under it is a place: a KeyPlace, by its name. Its lines are items,
    ///   and an item is cut into sentences at its full stops.
    /// - These words name keys, with their capitals as written: a key's own name, such as
    ///   Escape or PageUp, and Backspace, Semicolon and Equals; a capital letter that stands
    ///   alone; F and a number; a digit; "1 to 9" and "F1 to F9" for each key from the first to
    ///   the last; "the digits" for all ten; "right bracket" and "left bracket", and "Right and
    ///   left bracket" for both; "the arrow keys", "an arrow" and "the arrows" for Up, Down,
    ///   Left and Right. A small "tab" or "left" is no key. The numpad's Enter is named Enter.
    ///   A key that the mod has no word for, as Backslash, is not read and not looked for.
    /// - "Ctrl plus", "Shift plus" or both right before a key are held with it, and with that
    ///   one alone: "Tab and Shift plus Tab" names Tab twice. Before a word for several keys
    ///   they are held with each: "Ctrl plus an arrow".
    /// - "With Shift:" at the start of a sentence means the keys of the sentence before it in
    ///   the same item, with Shift. So does "With Ctrl:". Of two such sentences in a row, the
    ///   second means the same keys as the first.
    /// - A Ctrl or a Shift that stands with no key is a mistake.
    /// - In a sentence that names the numpad, a digit is the numpad's: "Numpad 5", and "On the
    ///   numpad: 7, 9".
    /// - What stands in quotation marks is what is said, and names no key.
    ///
    /// A place may also name the keys of a place it lies within: the smithy is a screen.
    /// </summary>
    public class KeyReferenceTests
    {
        private const string NarrationFolder = "src/BannerlordAccess/Narration/";

        private static readonly string Root = RepositoryTree.Root;

        /// <summary>
        /// The game's keys that the mod does not read and the reference names all the same, by
        /// their place (docs/KEYS.md has where each was read). A key that the reference names,
        /// and that stands neither here nor in the catalog, is one that nobody has.
        /// </summary>
        private static readonly IReadOnlyDictionary<KeyPlace, string[]> GamesAlone = new Dictionary<KeyPlace, string[]>
        {
            // The two together open the engine's own console.
            [KeyPlace.Anywhere] = new[] { "Alt", "Tilde" },

            // Everything at once: in a trade, on the party screen and as you recruit. Q and E also turn the smithy's tabs.
            [KeyPlace.Screen] = new[] { "A", "D", "E", "Q" },

            // The panels, the quick save, the steering of the party, and the event log.
            [KeyPlace.Map] = new[] { "I", "C", "P", "L", "K", "J", "N", "B", "V", "F5", "Up", "Down", "Left", "Right", "T", "Y", "Enter" },

            // The weapon in a slot, who gets a battle's orders and their panel, the scoreboard and the way out, and the event log.
            [KeyPlace.Scene] = new[]
            {
                "Numpad 1", "Numpad 2", "Numpad 3", "Numpad 4", "0", "1", "2", "3", "4", "5", "6", "7", "8", "Backspace", "Tab", "T", "Y", "Enter",
            },

            // The game closes the box in which a command is typed.
            [KeyPlace.Console] = new[] { "Escape" },
        };

        // ---- the real manual and the real catalog ----

        [Fact]
        public void The_key_reference_names_the_keys_of_the_catalog_and_none_that_nobody_has()
        {
            Problems.AssertNone(KeyReference.ProblemsOf(File.ReadAllText(Path.Combine(Root, "PLAYING.md")), KeyPlace.All, KeyActions.All, GamesAlone));
        }

        /// <summary>
        /// Every key the mod can read has a word that the reference is read for, but for Ctrl
        /// and Shift, which are only held with another. A key that comes into Key without one
        /// fails here, before an action has it and its word is looked for in vain.
        /// </summary>
        [Fact]
        public void Every_key_the_mod_can_read_has_a_word_that_the_reference_is_read_for()
        {
            Key[] held = { Key.LeftControl, Key.RightControl, Key.LeftShift, Key.RightShift };

            Problems.AssertNone(Enum.GetValues(typeof(Key)).Cast<Key>().Except(held).Select(key => (Key: key, Word: KeyReference.WordOf(key)))
                .Where(each => !Read(each.Word + ": a key.").Chords.Contains(each.Word))
                .Select(each => $"Key.{each.Key} is named \"{each.Word}\" for the key reference, and a sentence that begins with that word is not read as naming it."));
        }

        /// <summary>
        /// The key tables ask for a screen's summary and for its main row on every screen. The
        /// catalog has F1 as a key of every screen, and the manual names the screens that give
        /// it something to read: the smithy, character creation with its panel of the choices
        /// (round 150), a child's education with a panel like it, an offer of marriage with its
        /// two people (round 160), and the party screen with what the changes do (round 164).
        /// Shift plus Enter is the smithy's in both, because the smithy's screens alone have a
        /// main row. A summary or a main row on a screen of another family makes the key a key of
        /// that screen too, which the manual does not say, and a screen named without one leaves
        /// the key nothing to do there. Either fails here.
        /// </summary>
        [Fact]
        public void Only_the_screens_the_manual_names_give_a_summary_and_the_smithy_alone_a_main_row()
        {
            string[] smithys = { NarrationFolder + "KnownScreens.Smithy.cs", NarrationFolder + "SmithyResult.cs", NarrationFolder + "SmithyScreen.cs" };
            Dictionary<string, string> sources = RepositoryTree.ModSourceFiles(Root)
                .ToDictionary(name => name, name => File.ReadAllText(RepositoryTree.FullPath(Root, name)), StringComparer.Ordinal);

            Assert.Equal(
                new[]
                {
                    NarrationFolder + "KnownScreens.CharacterCreation.cs", NarrationFolder + "KnownScreens.Dynasty.cs",
                    NarrationFolder + "KnownScreens.Education.cs", NarrationFolder + "KnownScreens.Party.cs", smithys[0],
                },
                KeyReference.FilesWithASummary(sources));
            Assert.Equal(new[] { smithys[1], smithys[2] }, KeyReference.FilesWithAMainRow(sources));
        }

        // ---- how a sentence of the reference is read ----

        private static NamedChords Read(params string[] item) => KeyReference.ChordsNamedIn(item).Last();

        [Theory]
        [InlineData("Right and left bracket: the next and the previous destination.", "right bracket, left bracket")]
        [InlineData("Left and Right: change a value.", "Left, Right")]
        [InlineData("J, L, I and K: swing left, swing right, overhead, thrust.", "J, L, I, K")]
        [InlineData("The arrow keys: turn and tilt your view.", "Up, Down, Left, Right")]
        [InlineData("PageUp and PageDown: zoom.", "PageUp, PageDown")]
        [InlineData("Apostrophe and Semicolon: the next thing nearby that F can act on.", "Apostrophe, Semicolon, F")]
        [InlineData("Backspace, Equals, Minus and CapsLock: four keys.", "Backspace, Equals, Minus, CapsLock")]
        [InlineData("1 to 9: choose that answer in a conversation.", "1, 2, 3, 4, 5, 6, 7, 8, 9")]
        [InlineData("On the numpad, with NumLock on: 7, 9, 8, 5, and 0 to block.", "Numpad 7, Numpad 9, Numpad 8, Numpad 5, Numpad 0")]
        [InlineData("Numpad 8, 9 and 7: where the sound came from, as on a compass with 8 ahead.", "Numpad 8, Numpad 9, Numpad 7")]
        [InlineData("Numpad 1 to 4: the weapon in that slot.", "Numpad 1, Numpad 2, Numpad 3, Numpad 4")]
        [InlineData("Period: says \"Up 10 degrees.\" for a look up.", "Period")]
        [InlineData("Space: stops and starts time.", "Space")]
        [InlineData("F1 to F9 and the digits: the orders.", "F1, F2, F3, F4, F5, F6, F7, F8, F9, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9")]
        [InlineData("On a town's menu Tab leaves it.", "Tab")]
        [InlineData("Tab, or Q and E: the Smelt, Forge and Refine tabs.", "Tab, Q, E")]
        public void A_sentence_names_its_keys_in_the_words_of_the_reference(string sentence, string keys)
        {
            NamedChords named = Read(sentence);

            Assert.Equal(keys, string.Join(", ", named.Chords));
            Assert.Empty(named.Alone);
        }

        [Theory]
        [InlineData("Shift plus right bracket: the next category.", "Shift plus right bracket")]
        [InlineData("Tab and Shift plus Tab: the next and the previous tab or category.", "Tab, Shift plus Tab")]
        [InlineData("Ctrl plus Shift plus F11, at the main menu: the hearing quiz.", "Ctrl plus Shift plus F11")]
        [InlineData("Shift plus Ctrl plus F11: the same.", "Ctrl plus Shift plus F11")]
        [InlineData("Ctrl plus Space, or U: the row's second action.", "Ctrl plus Space, U")]
        [InlineData("Ctrl plus an arrow: levels the view.", "Ctrl plus Up, Ctrl plus Down, Ctrl plus Left, Ctrl plus Right")]
        [InlineData("Shift plus F1 to F3: three keys.", "Shift plus F1, Shift plus F2, Shift plus F3")]
        [InlineData("Shift plus right and left bracket, and M: three keys.", "Shift plus right bracket, Shift plus left bracket, M")]
        public void What_is_held_belongs_to_the_key_right_after_it(string sentence, string keys)
        {
            NamedChords named = Read(sentence);

            Assert.Equal(keys, string.Join(", ", named.Chords));
            Assert.Empty(named.Alone);
        }

        [Fact]
        public void With_Shift_means_the_keys_of_the_sentence_before_it()
        {
            Assert.Equal(
                new[] { "Shift plus Left", "Shift plus Right" },
                Read("Home: the first.", "Left and Right: change a value.", "With Shift: a bigger step.").Chords);

            // The second of two means the same keys, and Shift is not held with it.
            Assert.Equal(
                new[] { "Ctrl plus Left", "Ctrl plus Right" },
                Read("Left and Right: change a value.", "With Shift: a bigger step.", "With Ctrl: the biggest.").Chords);

            Assert.Equal(
                new[] { "Ctrl plus Shift plus M" },
                Read("M: one thing.", "With Ctrl and Shift: another.").Chords);

            // Of a key that has something held already, both are.
            Assert.Equal(new[] { "Ctrl plus Shift plus M" }, Read("Ctrl plus M: one thing.", "With Shift: another.").Chords);
        }

        [Theory]
        [InlineData("Shift: something.", "Shift")]
        [InlineData("M, with Ctrl: something.", "Ctrl")]
        [InlineData("Ctrl and Shift plus M: something.", "Ctrl")]
        [InlineData("With Shift: no key before it.", "Shift")]
        [InlineData("While Ctrl is held, M does more.", "Ctrl")]
        public void A_Ctrl_or_a_Shift_with_no_key_is_told(string sentence, string alone)
        {
            Assert.Equal(new[] { alone }, Read(sentence).Alone);
        }

        [Fact]
        public void An_item_and_a_full_stop_outside_quotation_marks_end_a_sentence()
        {
            const string text = "### A place\n\n- Home: the screen's own text. End: the last row.\n"
                + "- Escape: says \"Options closed. Bye.\" Then more,\n  on a second line.\n  - A nested item.\nA line of its own.\n\n#### A smaller heading\n";

            Assert.Equal(
                new[]
                {
                    "Home: the screen's own text. | End: the last row.",
                    "Escape: says \"Options closed. Bye.\" | Then more, on a second line.",
                    "A nested item.",
                    "A line of its own.",
                },
                KeyReference.ItemsIn(text).Select(item => string.Join(" | ", item)));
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

        // ---- what gives a screen a summary or a main row ----

        private static Dictionary<string, string> Sample(string name, string inside) => new Dictionary<string, string>
        {
            ["src/Sample/" + name + ".cs"] = "namespace Sample\n{\n    internal static class " + name + "\n    {\n        " + inside + "\n    }\n}\n",
        };

        [Theory]
        [InlineData("internal static readonly ScreenDescriptor Screen = new ScreenDescriptor { ScreenSummary = (screen, log) => null };", true)]
        [InlineData("internal static bool Has(ScreenDescriptor screen) => screen.ScreenSummary != null && !(screen.ScreenSummary == null);", false)]
        [InlineData("private const string Text = \"ScreenSummary = in a string\"; // ScreenSummary = in a comment.", false)]
        [InlineData("public System.Func<object, object, string?>? ScreenSummary { get; set; }", false)]
        public void A_file_gives_a_summary_where_its_code_sets_ScreenSummary(string inside, bool gives)
        {
            Assert.Equal(gives ? new[] { "src/Sample/Given.cs" } : Array.Empty<string>(), KeyReference.FilesWithASummary(Sample("Given", inside)));
        }

        [Theory]
        [InlineData("private static PanelRow Row() => new PanelRow(() => \"Forge\", marks: RowMarks.MainAction);", true)]
        [InlineData("private static PanelRow Row() => new PanelRow(() => \"Forge\", marks: RowMarks.Heading | RowMarks.MainAction);", true)]
        [InlineData("private static PanelRow Row() => new PanelRow(() => \"Forge\", marks: RowMarks.Heading);", false)]
        [InlineData("internal bool IsMainRow(int index) => IsMarked(index, RowMarks.MainAction);", false)]
        [InlineData("private const string Text = \"marks: RowMarks.MainAction\"; // marks: RowMarks.MainAction", false)]
        public void A_file_gives_a_main_row_where_its_code_marks_one(string inside, bool gives)
        {
            Assert.Equal(gives ? new[] { "src/Sample/Given.cs" } : Array.Empty<string>(), KeyReference.FilesWithAMainRow(Sample("Given", inside)));
        }

        // ---- the checks can fail ----

        private const string SceneLines = "- M: the path. Comma: faces it. With Shift: the way back.\n- G: drops the weapon.";

        /// <summary>A sample manual whose key reference has two places: Anywhere with F11, and a scene with the given lines.</summary>
        private static string ManualWith(string scene, string more = "")
        {
            return "# Guide\n\n## Keys to avoid\n\n- N: a key named before the reference.\n\n## " + KeyReference.Heading + "\n\nA short reference.\n\n"
                + "### Anywhere\n\n- F11: the sound check.\n\n### In a scene\n\n" + scene + "\n" + more + "\n## After the reference\n\n- P: a key named after it.\n";
        }

        private static KeyAction An(KeyPlace place, string id, KeyOwner owner, params KeyChord[] keys) =>
            new KeyAction(place, id, "a sample", "A sample.", owner, KeyReads.WentDown, keys);

        /// <summary>The problems of a sample manual, held to the actions its lines name and to more of them, in the places given.</summary>
        private static IReadOnlyList<string> ProblemsWith(string manual, IEnumerable<KeyAction> more, params KeyPlace[] places) =>
            ProblemsWith(manual, more, new Dictionary<KeyPlace, string[]>(), places);

        /// <summary>The same with a list of the game's keys that no action reads.</summary>
        private static IReadOnlyList<string> ProblemsWith(
            string manual, IEnumerable<KeyAction> more, IReadOnlyDictionary<KeyPlace, string[]> gamesAlone, params KeyPlace[] places)
        {
            var actions = new List<KeyAction>
            {
                An(KeyPlace.Anywhere, "Check", KeyOwner.Mod, KeyChord.Only(Key.F11)),
                An(KeyPlace.Scene, "Path", KeyOwner.Mod, Key.M),
                An(KeyPlace.Scene, "Face", KeyOwner.Mod, Key.Comma),
                An(KeyPlace.Scene, "Back", KeyOwner.Mod, KeyChord.Shift(Key.Comma)),
                An(KeyPlace.Scene, "Drop", KeyOwner.Game, Key.G),
            };
            actions.AddRange(more);
            return KeyReference.ProblemsOf(manual, new[] { KeyPlace.Anywhere, KeyPlace.Scene }.Concat(places).ToArray(), actions, gamesAlone);
        }

        private static readonly KeyAction[] NoMore = Array.Empty<KeyAction>();

        [Fact]
        public void A_sample_where_the_reference_and_the_catalog_agree_has_no_problem()
        {
            Assert.Empty(ProblemsWith(ManualWith(SceneLines), NoMore));
        }

        [Fact]
        public void A_key_of_an_action_that_its_place_does_not_name_is_found_with_the_action_and_the_place()
        {
            Assert.Equal(
                new[]
                {
                    "Scene.Pick has B, and PLAYING.md's key reference does not name B under \"In a scene\". Name it there.",
                    "Scene.Far has Ctrl plus M, and PLAYING.md's key reference does not name Ctrl plus M under \"In a scene\". Name it there.",
                },
                ProblemsWith(ManualWith(SceneLines), new[]
                {
                    An(KeyPlace.Scene, "Pick", KeyOwner.Mod, Key.B, Key.M),
                    An(KeyPlace.Scene, "Far", KeyOwner.Mod, KeyChord.Ctrl(Key.M)),
                }));
        }

        [Fact]
        public void A_key_named_only_under_another_place_or_outside_the_reference_is_missed()
        {
            IReadOnlyList<string> problems = ProblemsWith(ManualWith(SceneLines), new[]
            {
                An(KeyPlace.Anywhere, "Path", KeyOwner.Mod, Key.M),
                An(KeyPlace.Scene, "Before", KeyOwner.Mod, Key.N),
                An(KeyPlace.Scene, "After", KeyOwner.Mod, Key.P),
            });

            Assert.Equal(3, problems.Count);
            Assert.StartsWith("Anywhere.Path has M, and PLAYING.md's key reference does not name M under \"Anywhere\"", problems[0]);
            Assert.StartsWith("Scene.Before has N, ", problems[1]);
            Assert.StartsWith("Scene.After has P, ", problems[2]);
        }

        [Fact]
        public void A_key_the_reference_names_where_nobody_has_it_is_found_with_the_key_and_the_place()
        {
            Assert.Equal(
                new[]
                {
                    "PLAYING.md's key reference names N under \"In a scene\", and no action of that place has it. "
                        + "Take it out. A key of the game's that the mod does not read goes on the list of those.",
                    "PLAYING.md's key reference names Shift plus M under \"In a scene\", and no action of that place has it. "
                        + "Take it out. A key of the game's that the mod does not read goes on the list of those.",
                },
                ProblemsWith(ManualWith(SceneLines + "\n- N: the next thing. Shift plus M: the last."), NoMore));
        }

        [Fact]
        public void A_key_of_the_games_that_the_mod_reads_has_to_be_named_like_one_of_the_mods()
        {
            KeyAction[] walk = { An(KeyPlace.Scene, "Walk", KeyOwner.Game, Key.W) };

            Assert.Empty(ProblemsWith(ManualWith(SceneLines + "\n- W: walks."), walk));
            Assert.Equal(
                "Scene.Walk has W, and PLAYING.md's key reference does not name W under \"In a scene\". Name it there.",
                Assert.Single(ProblemsWith(ManualWith(SceneLines), walk)));
        }

        // ---- the list of the game's keys that the mod does not read ----

        private static readonly IReadOnlyDictionary<KeyPlace, string[]> TheEventLog = new Dictionary<KeyPlace, string[]> { [KeyPlace.Scene] = new[] { "T", "Y" } };

        [Fact]
        public void A_key_on_the_list_of_the_games_may_be_named_in_its_place_and_in_no_other()
        {
            Assert.Empty(ProblemsWith(ManualWith(SceneLines + "\n- T or Y: the event log."), NoMore, TheEventLog));

            string problem = Assert.Single(ProblemsWith(
                ManualWith(SceneLines + "\n- T or Y: the event log.", "\n### On the campaign map\n\n- T: the event log.\n"), NoMore, TheEventLog, KeyPlace.Map));
            Assert.StartsWith("PLAYING.md's key reference names T under \"On the campaign map\", and no action of that place has it.", problem);
        }

        [Fact]
        public void A_key_on_that_list_which_the_reference_does_not_name_is_found()
        {
            Assert.Equal(
                "The list of the game's keys has Y under \"In a scene\", and PLAYING.md's key reference does not name it there. Name it, or take it off the list.",
                Assert.Single(ProblemsWith(ManualWith(SceneLines + "\n- T: the event log."), NoMore, TheEventLog)));
        }

        /// <summary>Once the mod reads such a key it is the catalog's, and the list would let it be named after the mod has let it go.</summary>
        [Fact]
        public void A_key_on_that_list_which_an_action_reads_is_found_with_the_action()
        {
            Assert.Equal(
                "The list of the game's keys has T under \"In a scene\", and Scene.Log reads it. Take it off the list.",
                Assert.Single(ProblemsWith(
                    ManualWith(SceneLines + "\n- T or Y: the event log."), new[] { An(KeyPlace.Scene, "Log", KeyOwner.Game, Key.T) }, TheEventLog)));
        }

        [Fact]
        public void A_place_within_another_may_name_that_places_keys_and_no_others()
        {
            string smithy = ManualWith(SceneLines, "\n### On any menu or screen\n\n- End: the last row.\n\n### In the smithy\n\n- End: the last row. F11: the sound check.\n");
            KeyAction[] lastRow = { An(KeyPlace.Screen, "Last", KeyOwner.Mod, Key.End) };
            Assert.Empty(ProblemsWith(smithy, lastRow, KeyPlace.Screen, KeyPlace.Smithy));

            string map = ManualWith(SceneLines, "\n### On any menu or screen\n\n- End: the last row.\n\n### On the campaign map\n\n- End: the last row.\n");
            string problem = Assert.Single(ProblemsWith(map, lastRow, KeyPlace.Screen, KeyPlace.Map));
            Assert.StartsWith("PLAYING.md's key reference names End under \"On the campaign map\", and no action of that place has it.", problem);
        }

        [Fact]
        public void The_numpads_Enter_is_named_Enter()
        {
            Assert.Equal("Enter", KeyReference.WordOf(Key.NumpadEnter));
            Assert.Equal("Shift plus Enter", KeyReference.WordOf(KeyChord.Shift(Key.NumpadEnter)));
            Assert.Equal("Numpad 5", KeyReference.WordOf(Key.Numpad5));
        }

        [Fact]
        public void A_place_the_catalog_does_not_know_and_one_the_reference_lacks_or_has_twice_are_found()
        {
            Assert.Equal(
                new[]
                {
                    "PLAYING.md has the place \"In a scene\" twice in its key reference.",
                    "PLAYING.md has a place \"On a horse\" in its key reference, and no KeyPlace has that name.",
                    "PLAYING.md has no place \"On the campaign map\" in its key reference, and a KeyPlace has that name.",
                },
                ProblemsWith(ManualWith(SceneLines, "\n### In a scene\n\n- M: the path.\n\n### On a horse\n\n- F11: the sound check.\n"), NoMore, KeyPlace.Map));
        }

        [Fact]
        public void A_Ctrl_or_a_Shift_with_no_key_is_found_with_its_sentence()
        {
            Assert.Equal(
                new[] { "PLAYING.md's key reference names Shift with no key under \"In a scene\", in \"Shift: runs.\" Say the key it is held with, as in \"Shift plus G\"." },
                ProblemsWith(ManualWith(SceneLines + "\n- Shift: runs."), NoMore));
        }

        [Fact]
        public void A_manual_without_the_reference_is_told_so_once()
        {
            string problem = Assert.Single(ProblemsWith("# Guide\n\n## Keys\n\n- M: the path.\n", NoMore));

            Assert.Equal("PLAYING.md has no heading \"Every key, by where you are\" with places under it.", problem);
        }
    }
}
