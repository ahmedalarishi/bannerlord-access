using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The quest journal and the saved games screen (round 116, step 4 of the plan): every row
    /// each one speaks at both of its levels, and what Space, Left and Right do. The fakes stand
    /// for the game's own view models of v1.5.7, with the game's own kinds of text in them, and
    /// the contract test holds them to the game. Both screens have been in the field since the
    /// early rounds. Since round 117 they follow the screen where round 116 found them apart:
    /// the owner's answers to Q24 to Q27, in docs/DECISIONS.md.
    /// </summary>
    public class JournalSourceTests : ScreenBuilderTests
    {
        private const string Quests = "TaleWorlds.CampaignSystem.ViewModelCollection.Quests.";
        private const string SaveLoad = "SandBox.ViewModelCollection.SaveLoad.";

        [StandsFor(Quests + "QuestsVM")]
        private sealed class FakeJournal
        {
            public List<object> ActiveQuestsList { get; } = new List<object>();

            public List<object> OldQuestsList { get; } = new List<object>();
        }

        [StandsFor(Quests + "QuestItemVM")]
        private sealed class FakeQuest
        {
            public FakeQuest(string? name, string remaining = "")
            {
                Name = name;
                RemainingDaysTextCombined = remaining;
            }

            public string? Name { get; }

            public string RemainingDaysTextCombined { get; }

            public bool IsMainQuest { get; set; }

            public bool IsTracked { get; set; }

            public bool IsCompleted { get; set; }

            public bool IsCompletedSuccessfully { get; set; }

            public bool IsRemainingDaysHidden { get; set; }

            public List<object> Stages { get; } = new List<object>();

            public void ExecuteToggleQuestTrack() => IsTracked = !IsTracked;
        }

        [StandsFor(Quests + "QuestStageVM")]
        private sealed class FakeStage
        {
            public FakeStage(string date, string description)
            {
                DateText = date;
                DescriptionText = description;
            }

            public string DateText { get; }

            public string DescriptionText { get; }

            public bool HasATask { get; set; }

            /// <summary>The game gives every entry a task, an empty one where the entry has none.</summary>
            public FakeStageTask StageTask { get; set; } = new FakeStageTask(string.Empty);
        }

        [StandsFor(Quests + "QuestStageTaskVM")]
        private sealed class FakeStageTask
        {
            /// <summary>The game writes the progress into the name: "{TASK_NAME} {CURRENT_PROGRESS}/{TARGET_PROGRESS}".</summary>
            public FakeStageTask(string name)
            {
                TaskName = name;
            }

            public string TaskName { get; }
        }

        [StandsFor(SaveLoad + "SaveLoadVM")]
        private sealed class FakeSaveScreen
        {
            public bool IsSaving { get; set; }

            public List<object> SaveGroups { get; } = new List<object>();
        }

        [StandsFor(SaveLoad + "SavedGameGroupVM")]
        private sealed class FakeCampaign
        {
            public FakeCampaign(string? identifier)
            {
                IdentifierID = identifier;
            }

            public string? IdentifierID { get; }

            public List<object> SavedGamesList { get; } = new List<object>();
        }

        [StandsFor(SaveLoad + "SavedGameVM")]
        private sealed class FakeSave
        {
            public FakeSave(string hero, string name, int level, int day)
            {
                CharacterNameText = hero;
                NameText = name;
                LevelText = $"Level : {level}";
                GameTimeText = $"Day : {day}";
            }

            public string CharacterNameText { get; }

            public string NameText { get; }

            public string LevelText { get; }

            public string GameTimeText { get; }

            public string RealTimeText1 { get; set; } = "01/02/2026";

            public string RealTimeText2 { get; set; } = "10:00";

            public bool IsCorrupted { get; set; }

            [OnlyInTheFake]
            public int LoadsStarted { get; private set; }

            public void ExecuteSaveLoad() => LoadsStarted++;
        }

        /// <summary>
        /// Three active quests, one of them with five log entries and one whose time the screen
        /// hides, and two old ones, one that succeeded and one that failed.
        /// </summary>
        private static (FakeJournal Journal, FakeQuest Poachers) Journal()
        {
            var journal = new FakeJournal();
            journal.ActiveQuestsList.Add(new FakeQuest("Neretzes' Folly", "18 days") { IsMainQuest = true, IsTracked = true });

            var poachers = new FakeQuest("Army of Poachers", "Less than a day");
            poachers.Stages.Add(new FakeStage("3 days ago", "The headman asked you to deal with the poachers."));
            poachers.Stages.Add(new FakeStage("Yesterday", string.Empty));

            // A name the screen does not show: it shows a task only where the game says the entry has one.
            poachers.Stages.Add(new FakeStage(string.Empty, "You found their camp.") { StageTask = new FakeStageTask("Camp found 1/1") });
            poachers.Stages.Add(new FakeStage("Today", "You swore to hunt them down.")
            {
                HasATask = true,
                StageTask = new FakeStageTask("Poachers defeated 2/5"),
            });
            poachers.Stages.Add(new FakeStage("Today", string.Empty)
            {
                HasATask = true,
                StageTask = new FakeStageTask("Camps burned 1/3"),
            });
            journal.ActiveQuestsList.Add(poachers);

            // Where the screen hides the time, the game still writes one, such as "0 day".
            journal.ActiveQuestsList.Add(new FakeQuest("Rebuild the Mill", "0 day") { IsRemainingDaysHidden = true });

            // The game hides the time of every ended quest. One succeeded, one failed.
            journal.OldQuestsList.Add(new FakeQuest("Deliver Grain")
            {
                IsCompleted = true,
                IsCompletedSuccessfully = true,
                IsRemainingDaysHidden = true,
            });
            journal.OldQuestsList.Add(new FakeQuest("Escort the Caravan") { IsCompleted = true, IsRemainingDaysHidden = true });
            return (journal, poachers);
        }

        /// <summary>One campaign with two saves, the game's group of corrupted saves, and an empty group.</summary>
        private static (FakeSaveScreen Screen, FakeSave Latest, FakeSave Older) Saves()
        {
            var screen = new FakeSaveScreen();
            var latest = new FakeSave("Polmarc", "Before the siege", 12, 40);
            var older = new FakeSave("Polmarc", "saveauto2", 11, 38) { RealTimeText2 = "09:00" };
            var campaign = new FakeCampaign("Campaign 1");
            campaign.SavedGamesList.Add(latest);
            campaign.SavedGamesList.Add(older);
            screen.SaveGroups.Add(campaign);

            var corrupted = new FakeCampaign("Corrupted");
            corrupted.SavedGamesList.Add(new FakeSave(string.Empty, "saveauto1", 3, 5) { IsCorrupted = true });
            screen.SaveGroups.Add(corrupted);

            screen.SaveGroups.Add(new FakeCampaign("Uncategorized"));
            return (screen, latest, older);
        }

        // ---- the quest journal ----

        [Fact]
        public void The_journal_reads_active_quests_then_old_ones_and_names_each_part_once()
        {
            ListSource source = KnownScreens.CreateQuestsSource(Journal().Journal, Log)!;

            Assert.Equal(
                new[]
                {
                    "Active quests: Neretzes' Folly, 18 days, main quest, tracked",
                    "Army of Poachers, Less than a day",

                    // Q24: no time where the screen hides it, though the game writes one.
                    "Rebuild the Mill",

                    // Q25: the screen marks an ended quest with a check mark or a failed mark.
                    "Old quests: Deliver Grain, succeeded",
                    "Escort the Caravan, failed",
                },
                Rows(source));
        }

        [Fact]
        public void Every_quest_opens_its_log_and_the_first_of_each_part_starts_a_section()
        {
            ListSource source = KnownScreens.CreateQuestsSource(Journal().Journal, Log)!;

            Assert.Equal(
                new[]
                {
                    RowMarks.Submenu | RowMarks.SectionStart, RowMarks.Submenu, RowMarks.Submenu,
                    RowMarks.Submenu | RowMarks.SectionStart, RowMarks.Submenu,
                },
                Marks(source));
        }

        [Fact]
        public void Right_opens_a_quests_log_entries_and_Left_comes_back()
        {
            (FakeJournal journal, FakeQuest poachers) = Journal();
            ListSource source = KnownScreens.CreateQuestsSource(journal, Log)!;

            Assert.Same(poachers, source.ItemAt!(1));
            Assert.Equal("Army of Poachers. 5 log entries. Left goes back.", source.AdjustAt!(1, 1));
            Assert.Equal(
                new[]
                {
                    "3 days ago. The headman asked you to deal with the poachers.",
                    "Yesterday. Log entry",
                    "You found their camp.",

                    // Q26: an entry's task, under it on the screen, with the progress the game writes in.
                    "Today. You swore to hunt them down. Poachers defeated 2/5",
                    "Today. Camps burned 1/3",
                },
                Rows(source));
            Assert.Equal(new[] { RowMarks.None, RowMarks.None, RowMarks.None, RowMarks.None, RowMarks.None }, Marks(source));
            Assert.Same(poachers.Stages[2], source.ItemAt!(2));
            Assert.Null(source.AdjustAt!(0, 1));

            Assert.Equal("Quests. 5 total.", source.AdjustAt!(0, -1));
            Assert.Equal("Active quests: Neretzes' Folly, 18 days, main quest, tracked", source.TextAt(0));
            Assert.Null(source.AdjustAt!(0, -1));
        }

        /// <summary>An entry of a log is only there to be heard. Before round 162 Space read it again, as if it had been pressed.</summary>
        [Fact]
        public void Space_on_a_log_entry_says_that_nothing_is_there()
        {
            (FakeJournal journal, FakeQuest poachers) = Journal();
            ListSource source = KnownScreens.CreateQuestsSource(journal, Log)!;

            bool before = poachers.IsTracked;
            Assert.True(new ListNavigator(source).Activate(1).Activated);
            Assert.NotEqual(before, poachers.IsTracked);

            source.AdjustAt!(1, 1);
            ActivationResult pressed = new ListNavigator(source).Activate(0);
            Assert.False(pressed.Activated);
            Assert.Equal("No action here.", pressed.Announcement);
        }

        /// <summary>A row asked for past the end of the quests, or of a quest's log, has a name of the mod's own.</summary>
        [Fact]
        public void A_row_past_the_end_of_the_quests_or_of_a_log_reads_as_an_unnamed_item()
        {
            ListSource source = KnownScreens.CreateQuestsSource(Journal().Journal, Log)!;

            Assert.Equal("Unnamed item", source.TextAt(source.Count()));
            Assert.Equal("Unnamed item", source.TextAt(-1));

            source.AdjustAt!(1, 1);
            Assert.Equal("Unnamed item", source.TextAt(source.Count()));
            Assert.Equal("Unnamed item", source.TextAt(-1));
        }

        /// <summary>
        /// Round 132: an entry that ends in the game's own full stop is a sentence, as one that ends
        /// in a period: its task follows after a space, with no period of the mod's between. The
        /// game's Japanese ends the entry in its own full stop.
        /// </summary>
        [Fact]
        public void An_entry_in_Japanese_ends_in_the_games_own_full_stop_and_its_task_follows()
        {
            var journal = new FakeJournal();
            var folly = new FakeQuest("Neretzes' Folly", "18 days");
            folly.Stages.Add(new FakeStage(string.Empty, CollectedEnoughInformation + FullStop)
            {
                HasATask = true,
                StageTask = new FakeStageTask(CollectedTools),
            });
            journal.ActiveQuestsList.Add(folly);
            ListSource source = KnownScreens.CreateQuestsSource(journal, Log)!;

            source.AdjustAt!(0, 1);

            Assert.Equal(new[] { CollectedEnoughInformation + FullStop + " " + CollectedTools }, Rows(source));
        }

        [Fact]
        public void A_quest_with_one_entry_and_a_quest_without_a_name_still_read()
        {
            var journal = new FakeJournal();
            var nameless = new FakeQuest(null);
            nameless.Stages.Add(new FakeStage(string.Empty, string.Empty));
            journal.OldQuestsList.Add(nameless);
            ListSource source = KnownScreens.CreateQuestsSource(journal, Log)!;

            Assert.Equal(new[] { "Old quests: Quest" }, Rows(source));
            Assert.Equal("Quest. 1 log entry. Left goes back.", source.AdjustAt!(0, 1));
            Assert.Equal(new[] { "Log entry" }, Rows(source));
            Assert.Equal("Quests. 1 total.", source.AdjustAt!(0, -1));
        }

        [Fact]
        public void Space_toggles_tracking_on_a_quest_and_does_nothing_in_its_log()
        {
            (FakeJournal journal, FakeQuest poachers) = Journal();
            var folly = (FakeQuest)journal.ActiveQuestsList[0];
            ListSource source = KnownScreens.CreateQuestsSource(journal, Log)!;

            new ListNavigator(source).Activate(1);
            Assert.Equal("Army of Poachers, Less than a day, tracked", source.TextAt(1));
            Assert.True(folly.IsTracked);

            source.AdjustAt!(1, 1);
            new ListNavigator(source).Activate(0);
            new ListNavigator(source).Activate(1);
            Assert.True(folly.IsTracked);
            Assert.True(poachers.IsTracked);
        }

        /// <summary>
        /// Round 163, the owner's choice: Enter does on a quest what Space does. The game closes the
        /// journal with it, as with Escape (GauntletQuestsScreen, read from its code, v1.5.7).
        /// </summary>
        [Fact]
        public void Enter_toggles_tracking_as_Space_does_and_the_game_never_hears_it()
        {
            (FakeJournal journal, FakeQuest poachers) = Journal();
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            ScreenDescriptor screen = registry.Find(Quests + "QuestsVM")!;
            var play = new ScreenInPlay(screen, journal, Log);
            play.Said(play.Keys.MoveNext);
            play.Said(play.Keys.MoveNext);

            Assert.Equal(new[] { "Army of Poachers, Less than a day, tracked, submenu, 2 of 5" }, play.SaidAtEnter());

            Assert.True(poachers.IsTracked);
            Assert.True(screen.TakesScreenKeys);
            Assert.True(play.Keys.TakesScreenKeys);
        }

        // ---- the saved games ----

        [Fact]
        public void The_saved_games_read_each_campaign_by_its_heading_and_leave_out_empty_ones()
        {
            ListSource source = KnownScreens.CreateSaveLoadSource(Saves().Screen, Log)!;

            // Q27: the screen heads a campaign "Campaign 1", and shows no count.
            Assert.Equal(new[] { "Campaign 1", "Corrupted" }, Rows(source));
            Assert.Equal(new[] { RowMarks.Submenu, RowMarks.Submenu }, Marks(source));
        }

        [Fact]
        public void Right_opens_a_campaigns_saves_and_Left_comes_back()
        {
            (FakeSaveScreen screen, FakeSave latest, FakeSave older) = Saves();
            ListSource source = KnownScreens.CreateSaveLoadSource(screen, Log)!;

            Assert.Equal("Campaign 1. Up and down browse saves, Left goes back.", source.AdjustAt!(0, 1));

            // Q27: the hero, whom the screen shows beside the selected save; browsing selects it.
            Assert.Equal(
                new[]
                {
                    "Before the siege, Polmarc, Level: 12, Day: 40, saved 01/02/2026 10:00",
                    "saveauto2, Polmarc, Level: 11, Day: 38, saved 01/02/2026 09:00",
                },
                Rows(source));
            Assert.Equal(new[] { RowMarks.None, RowMarks.None }, Marks(source));
            Assert.Same(latest, source.ItemAt!(0));
            Assert.Same(older, source.ItemAt!(1));
            Assert.Null(source.AdjustAt!(0, 1));

            Assert.Equal("Campaigns. 2 campaigns.", source.AdjustAt!(0, -1));
            Assert.Same(screen.SaveGroups[1], source.ItemAt!(1));
            Assert.Equal("Corrupted. Up and down browse saves, Left goes back.", source.AdjustAt!(1, 1));
            Assert.Equal(new[] { "saveauto1, Level: 3, Day: 5, saved 01/02/2026 10:00, corrupted" }, Rows(source));
        }

        [Fact]
        public void One_campaign_is_counted_alone_and_a_campaign_without_a_heading_still_reads()
        {
            var screen = new FakeSaveScreen();
            var campaign = new FakeCampaign(null);
            campaign.SavedGamesList.Add(new FakeSave(string.Empty, "Save one", 1, 1));
            screen.SaveGroups.Add(campaign);
            ListSource source = KnownScreens.CreateSaveLoadSource(screen, Log)!;

            Assert.Equal(new[] { "Campaign" }, Rows(source));
            source.AdjustAt!(0, 1);
            Assert.Null(source.AdjustAt!(0, 1));
            Assert.Equal("Campaigns. 1 campaign.", source.AdjustAt!(0, -1));
        }

        /// <summary>A row asked for past the end of the saved games, or before their start, has a name of the mod's own.</summary>
        [Fact]
        public void A_row_past_the_end_of_the_saved_games_reads_as_an_unnamed_item()
        {
            ListSource source = KnownScreens.CreateSaveLoadSource(Saves().Screen, Log)!;

            Assert.Equal("Unnamed item", source.TextAt(source.Count()));
            Assert.Equal("Unnamed item", source.TextAt(-1));
        }

        [Fact]
        public void Space_loads_or_overwrites_only_the_focused_save()
        {
            (FakeSaveScreen screen, FakeSave latest, FakeSave older) = Saves();
            ListSource source = KnownScreens.CreateSaveLoadSource(screen, Log)!;

            // A campaign has nothing to press, and says which key opens it (round 162; silent before).
            Assert.Equal("Right opens its saves.", new ListNavigator(source).Activate(0).Announcement);
            Assert.Equal(0, latest.LoadsStarted + older.LoadsStarted);

            source.AdjustAt!(0, 1);
            new ListNavigator(source).Activate(1);
            Assert.Equal(0, latest.LoadsStarted);
            Assert.Equal(1, older.LoadsStarted);
        }

        [Fact]
        public void The_hint_says_what_Enter_does_when_loading_and_when_saving()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            ScreenDescriptor saved = registry.Find(SaveLoad + "SaveLoadVM")!;
            var screen = new FakeSaveScreen();

            Assert.Equal(
                "Right arrow opens a campaign's saves. Enter loads the selected save. Delete removes it. Escape closes.",
                saved.DynamicAttachHint!(screen, Log));

            screen.IsSaving = true;
            Assert.Equal(
                "Right arrow opens a campaign's saves. Enter overwrites the selected save. Delete removes it. Escape closes.",
                saved.DynamicAttachHint!(screen, Log));
        }
    }
}
