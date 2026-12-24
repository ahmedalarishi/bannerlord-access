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
    /// under Services, with tests. Step 6 of the plan moves the mission behavior's sentences
    /// out. It is a count of a pattern, not a proof: it leaves out log calls and comments,
    /// and it can miss a sentence that starts with a small letter.
    /// </summary>
    public class GameFacingTextTests
    {
        /// <summary>
        /// 47 when round 115 began counting; 45 since round 129, when the two sentences of
        /// the player's fall moved into a builder; 42 since round 131, when the count learned
        /// that a log call which checks the log for null first is a log call: three of the 45
        /// were log lines; 41 since round 132, when the trade rumors' line moved into a
        /// builder, and 37 when the frame and the start's spoken lines moved from the start
        /// into the root; 36 since round 134, when "Commanding:" moved into the order panel's
        /// words; 27 in round 135, when the scene's words for the player's own body moved into
        /// a builder, 22 when those of what the player can interact with followed, 21 with
        /// the camera's, 17 with the key hint a scene begins with, four pieces of one line,
        /// and 16 with the order bar's answer where a scene has no orders. Two of the 16 were
        /// in the scene's code and not spoken: a comment after a line of code, and the label
        /// of a summary for the log. 15 since round 149; 14 since round 154, when that
        /// comment went with its line; 12 since round 158, when the modal host was told the
        /// screen it refuses instead of naming the options in both of its refusals; 10 since
        /// round 169, when the game's actions took "No encyclopedia entry here." from the home
        /// of the engine's sentences in both of their refusals. When a sentence moves out,
        /// lower it here.
        /// </summary>
        private const int SentencesLeft = 10;

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static readonly string[] GameFacing =
        {
            "src/BannerlordAccess/Hooks/", "src/BannerlordAccess/Abstractions/Adapters/", "src/BannerlordAccess/SubModule.cs",
        };

        // ---- the real code ----

        [Fact]
        public void The_sentences_in_game_facing_code_may_only_get_fewer()
        {
            List<string> files = RepositoryTree.Files(Root, ".cs")
                .Where(name => GameFacing.Any(place => name.StartsWith(place, StringComparison.Ordinal)))
                .ToList();
            Assert.True(files.Count >= 20, $"Only {files.Count} game-facing files were found.");

            int count = files.Sum(name => GameFacingText.SentencesIn(File.ReadAllText(RepositoryTree.FullPath(Root, name))).Count);

            Assert.True(
                count <= SentencesLeft,
                $"The game-facing code has {count} texts that read like a sentence, and it had {SentencesLeft}. "
                + "What the player hears is put together by a pure builder under Services, with tests.");
            Assert.True(
                count == SentencesLeft,
                $"The game-facing code has {count} texts that read like a sentence, fewer than the {SentencesLeft} this test allows. "
                + "Lower the number in this test, so that the count cannot climb back.");
        }

        // ---- the count can find one ----

        [Theory]
        [InlineData("            _screenReader.Announce(\"Campaign map. Brackets choose destinations.\", AnnouncementPriority.High);")]
        [InlineData("                Say($\"Orders open for {count} formations\");")]
        [InlineData("            string text = \"No voice was free\";")]
        public void A_sentence_handed_on_or_kept_is_counted(string line)
        {
            Assert.Single(GameFacingText.SentencesIn(line));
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
        [InlineData("            Say($\"{name} at {meters} m\");")]
        [InlineData("            Type? screen = Type.GetType(\"SandBox.View.Map.MapScreen\");")]
        public void A_log_line_a_comment_a_word_or_a_name_is_not(string line)
        {
            Assert.Empty(GameFacingText.SentencesIn(line));
        }

        [Theory]
        [InlineData("            _screenReader.Announce(\"Board.\", AnnouncementPriority.Interrupt);")]
        [InlineData("            _screenReader.Announce(text.Length > 0 ? text : \"closed\", AnnouncementPriority.Interrupt);")]
        [InlineData("                Say($\"{name} closed\");")]
        [InlineData("            AnnounceResult(context, \"nothing here\");")]
        public void A_text_on_a_line_with_a_call_that_speaks_is_handed_to_speech_a_single_word_too(string line)
        {
            Assert.Single(GameFacingText.HandedToSpeech(line));
        }

        [Theory]
        [InlineData("            _screenReader.Announce($\"{name}. {text}\", AnnouncementPriority.Normal);")]
        [InlineData("            _screenReader.Announce(string.Join(\", \", parts), AnnouncementPriority.Normal);")]
        [InlineData("            _screenReader.Announce(EngineWords.NothingToGoBackTo, AnnouncementPriority.Interrupt);")]
        [InlineData("            _screenReader.Announce(ReflectionAccess.Guard<string?>(_log, \"what happened\", null, whatHappened) ?? text, priority);")]
        [InlineData("            // _screenReader.Announce(\"Board.\", AnnouncementPriority.Interrupt);")]
        [InlineData("            _log.Warn(\"Say failed\");")]
        [InlineData("            string label = \"Board.\";")]
        public void A_text_with_no_letter_of_its_own_a_label_for_the_log_or_a_line_that_does_not_speak_is_not(string line)
        {
            Assert.Empty(GameFacingText.HandedToSpeech(line));
        }

        [Fact]
        public void Two_sentences_on_one_line_are_two()
        {
            Assert.Equal(2, GameFacingText.SentencesIn("            Say(ready ? \"Sweep ready\" : \"Sweep not ready\");").Count);
        }
    }
}
