using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The comments of the source tell no history, but for those that are listed, and the list
    /// can only get shorter (round 169). Nobody sweeps them: a file's comments are mended when it
    /// is opened for another reason, and its number goes down with them. The words by which a
    /// comment is found, and what they do not see, stand at <see cref="HistoryInComments"/>. The
    /// comments of the tests and of the tools are not looked at.
    /// </summary>
    public class HistoryInCommentsTests
    {
        /// <summary>
        /// How many comments of a file tell history. It is a number for each file and not a line
        /// or a text for each comment, so that it holds while the code around them moves; one
        /// mended and one added in the same file look the same to it. Only ever lower a number,
        /// or take a file out.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, int> StillTelling = new Dictionary<string, int>
        {
            ["src/BannerlordAccess.Setup/EmbeddedNatives.cs"] = 1,
            ["src/BannerlordAccess.Setup/GameInstall.cs"] = 2,
            ["src/BannerlordAccess/Abstractions/Adapters/AgentStatusReader.cs"] = 2,
            ["src/BannerlordAccess/Abstractions/Adapters/ChairNavTargetSource.cs"] = 1,
            ["src/BannerlordAccess/Abstractions/Adapters/CharacterNavTargetSource.cs"] = 2,
            ["src/BannerlordAccess/Abstractions/Adapters/GameScreens.cs"] = 1,
            ["src/BannerlordAccess/Abstractions/Adapters/MapTravelAdapter.cs"] = 2,
            ["src/BannerlordAccess/Abstractions/Adapters/MountNavTargetSource.cs"] = 1,
            ["src/BannerlordAccess/Abstractions/Adapters/NearbyInteractableSource.cs"] = 2,
            ["src/BannerlordAccess/Abstractions/Adapters/OpenAlDevice.cs"] = 1,
            ["src/BannerlordAccess/Abstractions/Adapters/ScenePathSource.cs"] = 1,
            ["src/BannerlordAccess/Abstractions/IMapLookupProvider.cs"] = 1,
            ["src/BannerlordAccess/Abstractions/IMapTravelProvider.cs"] = 1,
            ["src/BannerlordAccess/Abstractions/IMissionNavTargetSource.cs"] = 3,
            ["src/BannerlordAccess/Abstractions/IMissionPathSource.cs"] = 2,
            ["src/BannerlordAccess/Audio/CueCoding.cs"] = 2,
            ["src/BannerlordAccess/Audio/CueSounds.cs"] = 2,
            ["src/BannerlordAccess/Audio/CueSupply.cs"] = 1,
            ["src/BannerlordAccess/Audio/CueVersions.cs"] = 1,
            ["src/BannerlordAccess/Audio/LibraryFiles.cs"] = 1,
            ["src/BannerlordAccess/Audio/OutputWait.cs"] = 1,
            ["src/BannerlordAccess/Audio/PathBeacon.cs"] = 2,
            ["src/BannerlordAccess/Audio/PulseBeat.cs"] = 1,
            ["src/BannerlordAccess/Audio/PulseChoice.cs"] = 1,
            ["src/BannerlordAccess/Audio/PulsePace.cs"] = 2,
            ["src/BannerlordAccess/Audio/Pulses.cs"] = 1,
            ["src/BannerlordAccess/Audio/SoundCheck.cs"] = 1,
            ["src/BannerlordAccess/Audio/SoundDirector.cs"] = 1,
            ["src/BannerlordAccess/Audio/SoundRendering.cs"] = 1,
            ["src/BannerlordAccess/Audio/SurroundSweep.cs"] = 1,
            ["src/BannerlordAccess/Audio/ThingChoice.cs"] = 1,
            ["src/BannerlordAccess/Hooks/EncyclopediaSearchFieldFocus.cs"] = 2,
            ["src/BannerlordAccess/Hooks/GameActions.cs"] = 2,
            ["src/BannerlordAccess/Hooks/KeyPressTiming.cs"] = 1,
            ["src/BannerlordAccess/Hooks/OrderPanelNarrator.cs"] = 1,
            ["src/BannerlordAccess/Hooks/PortraitLockSentry.cs"] = 1,
            ["src/BannerlordAccess/Hooks/RiderSteering.cs"] = 1,
            ["src/BannerlordAccess/Hooks/SceneAttackTiming.cs"] = 1,
            ["src/BannerlordAccess/Hooks/SceneCamera.cs"] = 1,
            ["src/BannerlordAccess/Hooks/SceneInteraction.cs"] = 4,
            ["src/BannerlordAccess/Hooks/SceneNavigation.cs"] = 1,
            ["src/BannerlordAccess/Hooks/SceneOrders.cs"] = 2,
            ["src/BannerlordAccess/Hooks/ScenePlayerBody.cs"] = 1,
            ["src/BannerlordAccess/Hooks/SceneSounds.cs"] = 1,
            ["src/BannerlordAccess/Input/CombatHotkeys.cs"] = 1,
            ["src/BannerlordAccess/Input/MapTimeHotkeys.cs"] = 1,
            ["src/BannerlordAccess/Input/NavigationHotkeys.cs"] = 1,
            ["src/BannerlordAccess/Input/SceneHotkeys.cs"] = 2,
            ["src/BannerlordAccess/Input/SearchTyping.cs"] = 1,
            ["src/BannerlordAccess/ModRoot.cs"] = 1,
            ["src/BannerlordAccess/Narration/ActivationResult.cs"] = 1,
            ["src/BannerlordAccess/Narration/AnimalSlaughter.cs"] = 1,
            ["src/BannerlordAccess/Narration/BarterList.cs"] = 1,
            ["src/BannerlordAccess/Narration/BoardGameNarration.cs"] = 2,
            ["src/BannerlordAccess/Narration/KeyQuestion.cs"] = 1,
            ["src/BannerlordAccess/Narration/KnownScreens.Appearance.cs"] = 1,
            ["src/BannerlordAccess/Narration/KnownScreens.Campaign.cs"] = 6,
            ["src/BannerlordAccess/Narration/KnownScreens.CharacterSheet.cs"] = 3,
            ["src/BannerlordAccess/Narration/KnownScreens.Clan.cs"] = 3,
            ["src/BannerlordAccess/Narration/KnownScreens.Conversations.cs"] = 1,
            ["src/BannerlordAccess/Narration/KnownScreens.Encyclopedia.cs"] = 3,
            ["src/BannerlordAccess/Narration/KnownScreens.Journal.cs"] = 1,
            ["src/BannerlordAccess/Narration/KnownScreens.Kingdom.cs"] = 1,
            ["src/BannerlordAccess/Narration/KnownScreens.Missions.cs"] = 2,
            ["src/BannerlordAccess/Narration/KnownScreens.Settlement.cs"] = 1,
            ["src/BannerlordAccess/Narration/KnownScreens.Trade.cs"] = 3,
            ["src/BannerlordAccess/Narration/ListInAListsPlace.cs"] = 1,
            ["src/BannerlordAccess/Narration/ListNavigator.cs"] = 1,
            ["src/BannerlordAccess/Narration/ListSource.cs"] = 1,
            ["src/BannerlordAccess/Narration/MissionNavigator.cs"] = 6,
            ["src/BannerlordAccess/Narration/NarrationCoordinator.Activation.cs"] = 1,
            ["src/BannerlordAccess/Narration/NarrationCoordinator.Navigation.cs"] = 1,
            ["src/BannerlordAccess/Narration/NarrationCoordinator.Search.cs"] = 2,
            ["src/BannerlordAccess/Narration/NarrationCoordinator.cs"] = 6,
            ["src/BannerlordAccess/Narration/NearbyInteractableRing.cs"] = 1,
            ["src/BannerlordAccess/Narration/OwnScreen.cs"] = 1,
            ["src/BannerlordAccess/Narration/PartyList.cs"] = 1,
            ["src/BannerlordAccess/Narration/PartyUpgrades.cs"] = 1,
            ["src/BannerlordAccess/Narration/PortraitPopup.cs"] = 1,
            ["src/BannerlordAccess/Narration/ScreenDescriptor.cs"] = 8,
            ["src/BannerlordAccess/Narration/ScreenDescriptorRegistry.cs"] = 1,
            ["src/BannerlordAccess/Narration/TradeList.cs"] = 3,
            ["src/BannerlordAccess/Services/AgentActivityWords.cs"] = 4,
            ["src/BannerlordAccess/Services/AnimationActivityWords.cs"] = 1,
            ["src/BannerlordAccess/Services/AnywhereActions.cs"] = 2,
            ["src/BannerlordAccess/Services/ArrowTurn.cs"] = 1,
            ["src/BannerlordAccess/Services/AttackTimingTracker.cs"] = 1,
            ["src/BannerlordAccess/Services/BoardGameComposer.cs"] = 1,
            ["src/BannerlordAccess/Services/CameraPan.cs"] = 1,
            ["src/BannerlordAccess/Services/CameraViewWords.cs"] = 2,
            ["src/BannerlordAccess/Services/CampaignStatusComposer.cs"] = 1,
            ["src/BannerlordAccess/Services/EncounterRule.cs"] = 1,
            ["src/BannerlordAccess/Services/EncyclopediaKindWords.cs"] = 1,
            ["src/BannerlordAccess/Services/EngineConsoleWatch.cs"] = 1,
            ["src/BannerlordAccess/Services/FileLogSink.cs"] = 1,
            ["src/BannerlordAccess/Services/FocusPromptComposer.cs"] = 1,
            ["src/BannerlordAccess/Services/GameKeyNames.cs"] = 1,
            ["src/BannerlordAccess/Services/KeyBindings.cs"] = 2,
            ["src/BannerlordAccess/Services/KeyClaims.cs"] = 1,
            ["src/BannerlordAccess/Services/KeyModes.cs"] = 1,
            ["src/BannerlordAccess/Services/ListedPeople.cs"] = 2,
            ["src/BannerlordAccess/Services/LogFolder.cs"] = 1,
            ["src/BannerlordAccess/Services/LogOnce.cs"] = 1,
            ["src/BannerlordAccess/Services/MapActions.cs"] = 2,
            ["src/BannerlordAccess/Services/MapHint.cs"] = 1,
            ["src/BannerlordAccess/Services/MapLookupComposer.cs"] = 1,
            ["src/BannerlordAccess/Services/ModSettings.cs"] = 4,
            ["src/BannerlordAccess/Services/OrderPanelWords.cs"] = 1,
            ["src/BannerlordAccess/Services/OutputCost.cs"] = 1,
            ["src/BannerlordAccess/Services/PathWidthNote.cs"] = 1,
            ["src/BannerlordAccess/Services/PersonRelation.cs"] = 1,
            ["src/BannerlordAccess/Services/PlayerBodyWords.cs"] = 1,
            ["src/BannerlordAccess/Services/PlayerFallWords.cs"] = 1,
            ["src/BannerlordAccess/Services/RowWords.cs"] = 1,
            ["src/BannerlordAccess/Services/SceneObjectWords.cs"] = 1,
            ["src/BannerlordAccess/Services/ScreenActions.cs"] = 1,
            ["src/BannerlordAccess/Services/SeatedMoveNotice.cs"] = 1,
            ["src/BannerlordAccess/Services/Sentences.cs"] = 1,
            ["src/BannerlordAccess/Services/SettingsStore.cs"] = 1,
            ["src/BannerlordAccess/Services/SignWords.cs"] = 1,
            ["src/BannerlordAccess/Services/SlowestSoFar.cs"] = 1,
            ["src/BannerlordAccess/Services/SmithyActions.cs"] = 1,
            ["src/BannerlordAccess/Services/StandUpGrace.cs"] = 1,
            ["src/BannerlordAccess/Services/TalkRule.cs"] = 1,
            ["src/BannerlordAccess/Services/TextEchoComposer.cs"] = 1,
            ["src/BannerlordAccess/Services/TolkSpeechProvider.cs"] = 1,
        };

        /// <summary>
        /// Pieces of comments in which words of history say what is so now: what the code does as
        /// it runs, or where a value that still holds was measured. Each is for one find.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, string[]> SaidOfNow = new Dictionary<string, string[]>
        {
            ["src/BannerlordAccess/Abstractions/Adapters/FocusPromptReader.cs"] = new[] { "the field log shows exactly what the game wrote" },
            ["src/BannerlordAccess/Audio/LibrarySettings.cs"] = new[] { "the number of voices the mod had asked for" },
            ["src/BannerlordAccess/Hooks/AccessMissionBehavior.cs"] = new[] { "an unnamed object can be identified from the field log" },
            ["src/BannerlordAccess/Hooks/HarmonyPatches/AchievementPatches.cs"] = new[] { "still judged by the game exactly as before" },
            ["src/BannerlordAccess/Hooks/SceneInteraction.cs"] = new[] { "the field log showed twenty alternations in one second" },
            ["src/BannerlordAccess/Input/OwnScreenHotkeys.cs"] = new[] { "round 96 found this for Enter and the event log" },
            ["src/BannerlordAccess/ModRoot.cs"] = new[] { "a session's log says at which one it was heard" },
            ["src/BannerlordAccess/Narration/KnownScreens.Menus.cs"] = new[] { "from a session's log and the game's code" },
            ["src/BannerlordAccess/Narration/KnownScreens.Settlement.cs"] = new[] { "movie 'EncounterOverlay', field-found" },
            ["src/BannerlordAccess/Narration/ScreenDescriptor.cs"] = new[] { "the second time still the one before" },
            ["src/BannerlordAccess/Narration/ScreenEscape.cs"] = new[] { "the key there is the game's as before" },
            ["src/BannerlordAccess/Services/AnimationActivityWords.cs"] = new[]
            {
                "from the field log: the blacksmith at a town's forge",
                "at a standing spot shifts through (round 96, from the field log",
            },
            ["src/BannerlordAccess/Services/CameraPan.cs"] = new[] { "is gone again, and was read before" },
            ["src/BannerlordAccess/Services/EngineConsoleWatch.cs"] = new[] { "a key that is still down was pressed before" },
            ["src/BannerlordAccess/Services/MainHandNotice.cs"] = new[] { "From one weapon to the next a session's log has" },
            ["src/BannerlordAccess/Services/PanelLinesWatch.cs"] = new[] { "the opponents remaining and what was earned" },
        };

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static readonly Lazy<IReadOnlyDictionary<string, IReadOnlyList<HistoryInComments.Find>>> InTheSource =
            new Lazy<IReadOnlyDictionary<string, IReadOnlyList<HistoryInComments.Find>>>(ReadTheSource);

        // ---- the real comments ----

        [Fact]
        public void No_file_has_more_comments_that_tell_history_than_the_list_has()
        {
            Problems.AssertNone(HistoryInComments.MoreThanListed(InTheSource.Value, StillTelling, SaidOfNow));
        }

        [Fact]
        public void The_lists_have_nothing_that_the_comments_do_not()
        {
            Problems.AssertNone(HistoryInComments.ListedInVain(InTheSource.Value, StillTelling, SaidOfNow));
        }

        // ---- the words of history are found ----

        [Theory]
        [InlineData("It used to be said twice.", "used to")]
        [InlineData("Formerly a list of its own.", "Formerly")]
        [InlineData("Originally a key of the map.", "Originally")]
        [InlineData("The answer is no longer a plain yes or no.", "no longer a")]
        [InlineData("Cut from the behavior whole.", "Cut from")]
        [InlineData("The rows moved here with their words.", "moved here")]
        [InlineData("Before, each row had a key.", "Before")]
        [InlineData("Space answers as before.", "as before")]
        [InlineData("The owner's choice; it was F6 before.", "was F6 before")]
        [InlineData("They were silent before this.", "were silent before")]
        [InlineData("A count (round 150; \"1 troops.\" until then).", "until then")]
        [InlineData("Until then the row was read twice.", "Until then")]
        [InlineData("Since round 90 the title is said once.", "Since round 90")]
        [InlineData("The way until field round 43.", "until field round 43")]
        [InlineData("Heard twice until this round.", "until this round")]
        [InlineData("In round 145's session there were 254 of them.", "round 145's session")]
        [InlineData("Round 61 had moved it.", "Round 61 had")]
        [InlineData("The rule moved to a builder in round 92.", "moved to a builder in round 92")]
        [InlineData("The field log read it as a chair.", "field log")]
        [InlineData("A field-found gap.", "field-found")]
        [InlineData("Round 97, from the field: nothing to say.", "from the field")]
        [InlineData("Heard in the field (round 40).", "in the field")]
        [InlineData("Two sessions in the field went so.", "sessions in the field")]
        [InlineData("The owner's log has it 14 times.", "owner's log")]
        [InlineData("Round 90 (user report): one title.", "user report")]
        [InlineData("One press a second (log-proven).", "log-proven")]
        [InlineData("It turned out to be the scene's.", "turned out")]
        [InlineData("It is read first (round 88: the row was silent).", "was")]
        public void Words_that_tell_history_are_found(string comment, string words)
        {
            HistoryInComments.Find find = Assert.Single(HistoryInComments.FindsIn("// " + comment));

            Assert.True(find.IsIn(words), find.Words);
        }

        [Theory]
        [InlineData("The pace of a beat (round 145).")]
        [InlineData("None is said, by the owner's word in round 145.")]
        [InlineData("It took a second (measured in round 100, v1.5.7).")]
        [InlineData("What the players of the mods studied in round 99 found by ear.")]
        [InlineData("A row that is no longer there is passed over.")]
        [InlineData("Until then, and in the tests, the words are English.")]
        [InlineData("As before a fight, nothing is said.")]
        [InlineData("What was asked before it closed is answered first.")]
        public void A_pointer_and_what_is_so_now_are_not(string comment)
        {
            Assert.Empty(HistoryInComments.FindsIn("// " + comment));
        }

        [Theory]
        [InlineData("/// <summary>One title since\n/// round 90.</summary>\nvoid Say();")]
        [InlineData("    // One title since\r\n    // round 90.\r\n")]
        [InlineData("/* One title since\n   round 90. */")]
        [InlineData("Say(); // One title since round 90.")]
        public void They_are_found_in_every_kind_of_comment_and_over_the_end_of_a_line(string code)
        {
            Assert.Single(HistoryInComments.FindsIn(code));
        }

        [Fact]
        public void A_text_is_no_comment()
        {
            Assert.Empty(HistoryInComments.FindsIn("Say(\"// It used to be open.\");"));
        }

        [Fact]
        public void Lines_that_follow_each_other_are_one_comment()
        {
            IReadOnlyList<HistoryInComments.Find> finds = HistoryInComments.FindsIn(
                "\n// It used to be long,\n// and it used to be loud.\n\n// It used to be slow.\nSay(); // It used to be late.");

            Assert.Equal(new[] { 2, 2, 5, 6 }, finds.Select(find => find.Line));
        }

        // ---- the list can only get shorter ----

        private const string Told = "// It used to be said twice.\nSay();\n";
        private const string Plain = "// It is said once (round 90).\nSay();\n";

        [Fact]
        public void A_file_that_is_not_listed_may_have_none()
        {
            Assert.Empty(HistoryInComments.MoreThanListed(Found(Plain), Listed(0), Excused()));

            string problem = Assert.Single(HistoryInComments.MoreThanListed(Found(Plain + Told), Listed(0), Excused()));

            Assert.Contains("Line 3: \"It used to be said twice.\"", problem);
        }

        [Fact]
        public void A_listed_file_may_not_have_one_more()
        {
            Assert.Empty(HistoryInComments.MoreThanListed(Found(Told + Plain + Told), Listed(2), Excused()));
            Assert.Single(HistoryInComments.MoreThanListed(Found(Told + Told + Plain + Told), Listed(2), Excused()));
        }

        [Fact]
        public void One_that_is_mended_asks_for_a_shorter_list()
        {
            Assert.Empty(HistoryInComments.ListedInVain(Found(Told + Told), Listed(2), Excused()));
            Assert.Empty(HistoryInComments.MoreThanListed(Found(Told + Plain), Listed(2), Excused()));
            Assert.Contains("Lower its number", Assert.Single(HistoryInComments.ListedInVain(Found(Told + Plain), Listed(2), Excused())));
            Assert.Contains("Take the file out", Assert.Single(HistoryInComments.ListedInVain(Found(Plain + Plain), Listed(2), Excused())));
            Assert.Contains("Take the file out", Assert.Single(HistoryInComments.ListedInVain(Found(null), Listed(2), Excused())));
        }

        [Fact]
        public void An_excuse_is_for_its_own_words_and_not_for_the_comment()
        {
            const string both = "// Judged by the game as before. It used to be the mod.\n";

            Assert.Empty(HistoryInComments.MoreThanListed(Found("// Judged by the game as before.\n"), Listed(0), Excused("by the game as before")));
            Assert.Single(HistoryInComments.MoreThanListed(Found(both), Listed(0), Excused("by the game as before")));
            Assert.Single(HistoryInComments.MoreThanListed(Found("// Judged by the mod as before.\n"), Listed(0), Excused("by the game as before")));
        }

        [Fact]
        public void An_excuse_is_for_one_find()
        {
            Assert.Empty(HistoryInComments.ListedInVain(Found(Told), Listed(0), Excused("It used to be said")));
            Assert.Contains("covers 0 finds", Assert.Single(HistoryInComments.ListedInVain(Found(Plain), Listed(0), Excused("It is said once"))));
            Assert.Contains("covers 2 finds", Assert.Single(HistoryInComments.ListedInVain(Found(Told + Told), Listed(0), Excused("It used to be said"))));
        }

        private static IReadOnlyDictionary<string, IReadOnlyList<HistoryInComments.Find>> ReadTheSource()
        {
            List<string> files = RepositoryTree.Files(Root, ".cs").Where(name => name.StartsWith("src/", StringComparison.Ordinal)).ToList();
            Assert.True(files.Count >= 400, $"Only {files.Count} source files were found.");
            return files.ToDictionary(name => name, name => HistoryInComments.FindsIn(File.ReadAllText(RepositoryTree.FullPath(Root, name))));
        }

        /// <summary>One file with this code; none at all where there is no code.</summary>
        private static IReadOnlyDictionary<string, IReadOnlyList<HistoryInComments.Find>> Found(string? code)
        {
            var found = new Dictionary<string, IReadOnlyList<HistoryInComments.Find>>();
            if (code != null)
            {
                found["File.cs"] = HistoryInComments.FindsIn(code);
            }

            return found;
        }

        /// <summary>The list with this number for the file; without the file where it is 0.</summary>
        private static IReadOnlyDictionary<string, int> Listed(int count)
        {
            var listed = new Dictionary<string, int>();
            if (count > 0)
            {
                listed["File.cs"] = count;
            }

            return listed;
        }

        private static IReadOnlyDictionary<string, string[]> Excused(params string[] pieces) =>
            new Dictionary<string, string[]> { ["File.cs"] = pieces };
    }
}
