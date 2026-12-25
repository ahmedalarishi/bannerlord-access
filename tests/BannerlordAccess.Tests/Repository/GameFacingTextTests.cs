using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The texts that read like a sentence in the code that needs the running game may only
    /// get fewer (round 115). No offline test reaches that code, so a sentence spoken from
    /// there is a sentence no test checks: what the player hears belongs in a pure builder
    /// under Services, with tests. It is a count of a pattern, not a proof: a text that begins
    /// with a small letter or with a value is not counted, and neither is a single word. What the
    /// search leaves out, and why, stands at GameFacingText. Its own tests are here too.
    /// </summary>
    public class GameFacingTextTests
    {
        /// <summary>
        /// Seven of the eight are spoken: three answers where no page of the encyclopedia opens
        /// (GameActions), the reason where the sound library does not load (OpenAlDevice), and three
        /// names for a place where the game gives none (QuestMarkerNavTargetSource and
        /// TrainingFieldNavTargetSource). The eighth is the label of a summary for the log
        /// (SceneSounds). When a sentence moves out, lower the number.
        /// </summary>
        private const int SentencesLeft = 8;

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        // ---- the real code ----

        [Fact]
        public void The_sentences_in_game_facing_code_may_only_get_fewer()
        {
            List<string> files = RepositoryTree.Files(Root, ".cs").Where(RepositoryTree.NeedsTheGame).ToList();
            Assert.True(files.Count >= 20, $"Only {files.Count} game-facing files were found.");

            List<string> found = files
                .SelectMany(name => GameFacingText.SentencesIn(File.ReadAllText(RepositoryTree.FullPath(Root, name))).Select(text => $"{name}: {text}"))
                .ToList();

            Assert.True(
                found.Count <= SentencesLeft,
                $"The game-facing code has {found.Count} texts that read like a sentence, and this test allows {SentencesLeft}. "
                + "What the player hears is put together by a pure builder under Services, with tests:\n" + string.Join("\n", found));
            Assert.True(
                found.Count == SentencesLeft,
                $"The game-facing code has {found.Count} texts that read like a sentence, fewer than the {SentencesLeft} this test allows. "
                + "Lower the number in this test, so that the count cannot climb back.");
        }

        /// <summary>A text whose end the search missed would hide the code behind it, and what is said there.</summary>
        [Fact]
        public void The_search_finds_its_way_through_every_file_of_the_mod()
        {
            Assert.DoesNotContain(
                RepositoryTree.ModSourceFiles(Root),
                name => !GameFacingText.EveryBracketCloses(File.ReadAllText(RepositoryTree.FullPath(Root, name))));

            Assert.False(GameFacingText.EveryBracketCloses("Say(\"Board.\";"));
        }

        // ---- the count can find one ----

        [Theory]
        [InlineData("            _screenReader.Announce(\"Campaign map. Brackets choose destinations.\", AnnouncementPriority.High);")]
        [InlineData("                Say($\"Orders open for {count} formations\");")]
        [InlineData("            string text = \"No voice was free\";")]
        [InlineData("            _screenReader.Announce(\"No more headings in this dialog.\", AnnouncementPriority.Interrupt);")]
        [InlineData("            _screenReader.Announce(\"No more headings for \" + nameof(NarrationCoordinator) + \".\", AnnouncementPriority.Interrupt);")]
        [InlineData("            _dialog.Ask(NameKind.Amount, \"How much gold do you give?\", string.Empty, Take);")]
        [InlineData("            _dialog.Warn(\"That name is taken.\");")]
        [InlineData("            Show(_dialog, \"That name is taken.\");")]
        [InlineData("            _log.Debug(line); return \"No encyclopedia page for this entry.\";")]
        [InlineData("            [\"tutorial_npc_basic_melee\"] = \"Melee trainer\",")]
        [InlineData("            () => $\"{(owner.Length > 0 ? owner : \"The other side\")}: {count}\",")]
        [InlineData("            Say(\"\\nThe \\\"Done\\\" button is off.\");")]
        [InlineData("            Say(@\"The \"\"Done\"\" button is off.\");")]
        public void A_sentence_handed_on_or_kept_is_counted(string code)
        {
            Assert.Single(GameFacingText.SentencesIn(code));
        }

        [Theory]
        [InlineData("                Log.Info(\"Services wired and Harmony patches applied.\");")]
        [InlineData("                _log.Warn($\"Type {name} has no property or field\");")]
        [InlineData("            log.WarnOnce(\"Timing a key press failed: \" + text);")]
        [InlineData("            _log?.Error($\"Tour: the game asked to {what}; the belt refused it.\");")]
        [InlineData("                    Log?.Info(\"Clearing a stuck portrait time lock.\");")]
        [InlineData("                _once.Error(\"Mission navigation tick failed (further failures suppressed).\", exception);")]
        [InlineData("            // \"A sentence in a comment\" is no text of the program.")]
        [InlineData("            /// <summary>Says \"Orders open\" when the panel opens.</summary>")]
        [InlineData("            throw new InvalidOperationException(\"The library could not open a device\");")]
        [InlineData("            string cue = \"Ping\";")]
        [InlineData("            string field = \"_selectedAgent\";")]
        [InlineData("            string sprite = \"ItemIcons\\\\Mount\";")]
        [InlineData("            string sprite = @\"ItemIcons\\Mount\";")]
        [InlineData("            Say($\"{name} at {meters} m\");")]
        [InlineData("            Type? screen = Type.GetType(\"SandBox.View.Map.MapScreen\");")]
        [InlineData("            _log.Info(\n                $\"The keyboard is taken from '{before}'\"\n                + (paused ? \"The game is paused.\" : \"Nothing was paused.\"));")]
        [InlineData("            throw new ArgumentException(\n                \"The layout is for rendering into memory.\");")]
        [InlineData("            ReflectionAccess.Guard(_log,\n                \"Reading the order panel\", false, read);")]
        [InlineData("            DoneButton = WayOn(\"Description\"), // \"Choose your culture:\"")]
        [InlineData("            /* Says \"Orders open\"\n               when the panel opens. */")]
        [InlineData("            [Obsolete(\"Say it in another way.\")]")]
        public void A_log_line_a_comment_a_word_or_a_name_is_not(string code)
        {
            Assert.Empty(GameFacingText.SentencesIn(code));
        }

        [Theory]
        [InlineData("            _screenReader.Announce(\"Board.\", AnnouncementPriority.Interrupt);")]
        [InlineData("            _screenReader.Announce(text.Length > 0 ? text : \"closed\", AnnouncementPriority.Interrupt);")]
        [InlineData("                Say($\"{name} closed\");")]
        [InlineData("            AnnounceResult(context, \"nothing here\");")]
        [InlineData("            _screenReader.Announce(\n                \"Grid.\", AnnouncementPriority.Interrupt);")]
        [InlineData("            Say(_log, \"Board.\");")]
        [InlineData("            _screenReader.Announce(Sentences.Finish(\"closed\"), AnnouncementPriority.Interrupt);")]
        [InlineData("            Say(\"\\u672a\\u627e\");")]
        [InlineData("            Say($\"{{V{index}}}\");")]
        public void A_text_in_a_call_that_speaks_is_handed_to_speech_a_single_word_too(string code)
        {
            Assert.True(Assert.Single(GameFacingText.TextsIn(code)).IsSpoken);
        }

        [Theory]
        [InlineData("            _screenReader.Announce($\"{name}. {text}\", AnnouncementPriority.Normal);")]
        [InlineData("            _screenReader.Announce(string.Join(\", \", parts), AnnouncementPriority.Normal);")]
        [InlineData("            _screenReader.Announce(string.Join(\"\\n\", parts) + \"\\u00a0\", AnnouncementPriority.Normal);")]
        [InlineData("            _screenReader.Announce(EngineWords.NothingToGoBackTo, AnnouncementPriority.Interrupt);")]
        [InlineData("            _screenReader.Announce(ReflectionAccess.Guard<string?>(_log, \"what happened\", null, whatHappened) ?? text, priority);")]
        [InlineData("            // _screenReader.Announce(\"Board.\", AnnouncementPriority.Interrupt);")]
        [InlineData("            _log.Warn(\"Say failed\");")]
        [InlineData("            string label = \"Board.\";")]
        [InlineData("            _screenReader.Announce(text, priority); string label = \"Board.\";")]
        public void A_text_with_no_letter_of_its_own_a_label_for_the_log_or_one_outside_such_a_call_is_not(string code)
        {
            Assert.DoesNotContain(GameFacingText.TextsIn(code), text => text.IsSpoken);
        }

        /// <summary>
        /// Every way to write a text: with an @, where a backslash is no mark in front of a quote;
        /// with holes, and with texts of their own in them; and a quote that is a letter and no text.
        /// </summary>
        [Fact]
        public void Each_text_is_found_from_its_beginning_to_its_end_with_its_line()
        {
            const string Code = "Say(@\"a folder\\\", \"a \\\"quote\\\" in it\");\n"
                + "// \"in a comment\"\n"
                + "Say($\"{{kept}} {(first ? \"one\" : $\"two of {Of(\"three\")}\")} and {width:F1}\");\n"
                + "char quote = '\"'; Say(\"behind it\");\n"
                + "Say($@\"{folder}\\\" + @$\"a \"\"quote\"\" of {name}\"); Say(\"last\");\n";

            Assert.Equal(
                new[]
                {
                    "1: @\"a folder\\\"",
                    "1: \"a \\\"quote\\\" in it\"",
                    "3: $\"{{kept}} {(first ? \"one\" : $\"two of {Of(\"three\")}\")} and {width:F1}\"",
                    "3: \"one\"",
                    "3: $\"two of {Of(\"three\")}\"",
                    "3: \"three\"",
                    "4: \"behind it\"",
                    "5: @$\"a \"\"quote\"\" of {name}\"",
                    "5: \"last\"",
                },
                GameFacingText.TextsIn(Code).Select(text => $"{text.Line}: {text.Written}"));
        }

        [Fact]
        public void Two_sentences_on_one_line_are_two()
        {
            Assert.Equal(2, GameFacingText.SentencesIn("            Say(ready ? \"Sweep ready\" : \"Sweep not ready\");").Count);
        }
    }
}
