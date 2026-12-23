using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The quest journal and the save/load screen: the Left/Right drill design.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>
        /// The quest journal's two levels: quests (active, then old, with section labels)
        /// and a quest's log entries (stages). Right drills into the log, Left returns;
        /// browsing selects the quest in the game; Space toggles tracking.
        /// </summary>
        internal static ListSource? CreateQuestsSource(object viewModel, Services.LogService log)
        {
            object? currentQuest = null;

            List<object> ListOf(object host, string property)
            {
                var items = new List<object>();
                if (ReflectionAccess.ReadProperty<object>(host, property, log)
                    is System.Collections.IList list)
                {
                    foreach (object? item in list)
                    {
                        if (item != null)
                        {
                            items.Add(item);
                        }
                    }
                }

                return items;
            }

            List<(object Quest, string Section, bool First)> QuestsFlat()
            {
                var flat = new List<(object, string, bool)>();
                bool first = true;
                foreach (object quest in ListOf(viewModel, "ActiveQuestsList"))
                {
                    flat.Add((quest, "Active quests", first));
                    first = false;
                }

                first = true;
                foreach (object quest in ListOf(viewModel, "OldQuestsList"))
                {
                    flat.Add((quest, "Old quests", first));
                    first = false;
                }

                return flat;
            }

            string QuestText((object Quest, string Section, bool First) entry)
            {
                var parts = new List<string>();
                parts.Add(ReflectionAccess.ReadProperty<string>(entry.Quest, "Name", log) ?? "Quest");

                // The screen hides the time where the game says so, though the game still
                // writes one there, such as "0 day" (QuestItemVM and QuestsScreen, read from
                // the game's code and prefab, v1.5.7).
                if (!ReflectionAccess.ReadProperty<bool>(entry.Quest, "IsRemainingDaysHidden", log))
                {
                    string? remaining =
                        ReflectionAccess.ReadProperty<string>(entry.Quest, "RemainingDaysTextCombined", log);
                    if (!string.IsNullOrWhiteSpace(remaining))
                    {
                        parts.Add(remaining!);
                    }
                }

                if (ReflectionAccess.ReadProperty<bool>(entry.Quest, "IsMainQuest", log))
                {
                    parts.Add("main quest");
                }

                if (ReflectionAccess.ReadProperty<bool>(entry.Quest, "IsTracked", log))
                {
                    parts.Add("tracked");
                }

                // An ended quest shows a check mark where it succeeded and a failed mark where
                // it did not; the game's "completed" means only that it ended (QuestItemVM and
                // QuestsScreen, read from the game's code and prefab, v1.5.7).
                if (ReflectionAccess.ReadProperty<bool>(entry.Quest, "IsCompleted", log))
                {
                    parts.Add(ReflectionAccess.ReadProperty<bool>(entry.Quest, "IsCompletedSuccessfully", log)
                        ? "succeeded"
                        : "failed");
                }

                string text = string.Join(", ", parts);
                return entry.First ? $"{entry.Section}: {text}" : text;
            }

            string StageText(object stage)
            {
                string? date = ReflectionAccess.ReadProperty<string>(stage, "DateText", log);
                string? description = ReflectionAccess.ReadProperty<string>(stage, "DescriptionText", log);

                // An entry's task stands under it, with the progress the game writes into its
                // name, as in "Poachers defeated 2/5", where the game says the entry has one
                // (QuestStageVM, QuestStageTaskVM and QuestsStageItem, read from the game's
                // code and prefab, v1.5.7).
                string? task = ReflectionAccess.ReadProperty<bool>(stage, "HasATask", log)
                    ? ReflectionAccess.ReadProperty<string>(stage, "StageTask.TaskName", log)
                    : null;
                string text = Sentences(description, task);
                return Sentences(date, text.Length == 0 ? "Log entry" : text);
            }

            // Joins the parts that have words, each a sentence of its own. A part that ends one
            // already, in the game's own marks too (round 132), gets no period after it.
            string Sentences(params string?[] parts)
            {
                var text = new System.Text.StringBuilder();
                foreach (string? part in parts)
                {
                    if (string.IsNullOrWhiteSpace(part))
                    {
                        continue;
                    }

                    if (text.Length > 0)
                    {
                        char last = text[text.Length - 1];
                        text.Append(Services.SentenceMarks.EndsASentence(last) ? " " : ". ");
                    }

                    text.Append(part!.Trim());
                }

                return text.ToString();
            }

            return new ListSource(
                count: () => currentQuest == null ? QuestsFlat().Count : ListOf(currentQuest, "Stages").Count,
                textAt: index =>
                {
                    if (currentQuest == null)
                    {
                        var quests = QuestsFlat();
                        return index >= 0 && index < quests.Count ? QuestText(quests[index]) : Services.FallbackNames.UnnamedItem();
                    }

                    var stages = ListOf(currentQuest, "Stages");
                    return index >= 0 && index < stages.Count ? StageText(stages[index]) : Services.FallbackNames.UnnamedItem();
                },
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                // Round 95: a quest opens its log on Right ("submenu"), and the first
                // quest of each part names the part, a stop for the heading key.
                marksAt: index =>
                {
                    if (currentQuest != null)
                    {
                        return RowMarks.None;
                    }

                    var quests = QuestsFlat();
                    if (index < 0 || index >= quests.Count)
                    {
                        return RowMarks.None;
                    }

                    return quests[index].First ? RowMarks.Submenu | RowMarks.SectionStart : RowMarks.Submenu;
                },
                activationRefusalAt: _ => currentQuest == null ? null : ListNavigator.NoActionHere,
                activateAt: index =>
                {
                    var quests = QuestsFlat();
                    if (index >= 0 && index < quests.Count)
                    {
                        ReflectionAccess.InvokeParameterlessMethod(
                            quests[index].Quest, "ExecuteToggleQuestTrack", log);
                    }
                },
                itemAt: index =>
                {
                    if (currentQuest == null)
                    {
                        var quests = QuestsFlat();
                        return index >= 0 && index < quests.Count ? quests[index].Quest : null;
                    }

                    var stages = ListOf(currentQuest, "Stages");
                    return index >= 0 && index < stages.Count ? stages[index] : null;
                },
                adjustAt: (index, direction) =>
                {
                    if (direction > 0 && currentQuest == null)
                    {
                        var quests = QuestsFlat();
                        if (index >= 0 && index < quests.Count)
                        {
                            currentQuest = quests[index].Quest;
                            int entries = ListOf(currentQuest, "Stages").Count;
                            string name = ReflectionAccess.ReadProperty<string>(currentQuest, "Name", log)
                                ?? "Quest";
                            string noun = entries == 1 ? "log entry" : "log entries";
                            return $"{name}. {entries} {noun}. Left goes back.";
                        }
                    }
                    else if (direction < 0 && currentQuest != null)
                    {
                        currentQuest = null;
                        return $"Quests. {QuestsFlat().Count} total.";
                    }

                    return null;
                });
        }

        /// <summary>
        /// The save/load screen's two levels: campaigns (save groups) and their saves.
        /// The pilot of the Left/Right drill design: Right opens the focused campaign,
        /// Left returns to the campaign list. Browsing a save invokes its
        /// ExecuteSelection (via ItemFocusMethod), so the game's own Enter (load or
        /// overwrite) and Delete keys act on the focused save.
        /// </summary>
        internal static ListSource? CreateSaveLoadSource(object viewModel, Services.LogService log)
        {
            object? currentGroup = null;

            List<object> SavesOf(object group)
            {
                var saves = new List<object>();
                if (ReflectionAccess.ReadProperty<object>(group, "SavedGamesList", log)
                    is System.Collections.IList list)
                {
                    foreach (object? save in list)
                    {
                        if (save != null)
                        {
                            saves.Add(save);
                        }
                    }
                }

                return saves;
            }

            List<object> Groups()
            {
                var groups = new List<object>();
                if (ReflectionAccess.ReadProperty<object>(viewModel, "SaveGroups", log)
                    is System.Collections.IList list)
                {
                    foreach (object? group in list)
                    {
                        if (group != null && SavesOf(group).Count > 0)
                        {
                            groups.Add(group);
                        }
                    }
                }

                return groups;
            }

            List<object> Items() => currentGroup == null ? Groups() : SavesOf(currentGroup);

            // The group's heading as the screen shows it, "Campaign 1", "Uncategorized" or
            // "Corrupted", with no count (SaveLoadVM and SavedGameGroup, read from the game's
            // code and prefab, v1.5.7).
            string GroupText(object group)
            {
                string? heading = ReflectionAccess.ReadProperty<string>(group, "IdentifierID", log);
                return string.IsNullOrWhiteSpace(heading) ? "Campaign" : heading!.Trim();
            }

            string SaveText(object save)
            {
                return ComposeSaveLine(
                    ReflectionAccess.ReadProperty<string>(save, "NameText", log),
                    ReflectionAccess.ReadProperty<string>(save, "CharacterNameText", log),
                    ReflectionAccess.ReadProperty<string>(save, "LevelText", log),
                    ReflectionAccess.ReadProperty<string>(save, "GameTimeText", log),
                    $"{ReflectionAccess.ReadProperty<string>(save, "RealTimeText1", log)} "
                        + $"{ReflectionAccess.ReadProperty<string>(save, "RealTimeText2", log)}",
                    ReflectionAccess.ReadProperty<bool>(save, "IsCorrupted", log));
            }

            return new ListSource(
                count: () => Items().Count,
                textAt: index =>
                {
                    var items = Items();
                    if (index < 0 || index >= items.Count)
                    {
                        return Services.FallbackNames.UnnamedItem();
                    }

                    return currentGroup == null ? GroupText(items[index]) : SaveText(items[index]);
                },
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                // Round 95: a campaign opens its saves on Right ("submenu").
                marksAt: _ => currentGroup == null ? RowMarks.Submenu : RowMarks.None,
                activationRefusalAt: _ => currentGroup == null ? "Right opens its saves." : null,
                activateAt: index =>
                {
                    // Space on a save: the row's own load/overwrite flow (it shows the
                    // game's confirmation inquiries itself).
                    var items = Items();
                    if (index >= 0 && index < items.Count)
                    {
                        ReflectionAccess.InvokeParameterlessMethod(items[index], "ExecuteSaveLoad", log);
                    }
                },
                itemAt: index =>
                {
                    var items = Items();
                    return index >= 0 && index < items.Count ? items[index] : null;
                },
                adjustAt: (index, direction) =>
                {
                    if (direction > 0 && currentGroup == null)
                    {
                        var groups = Groups();
                        if (index >= 0 && index < groups.Count)
                        {
                            currentGroup = groups[index];
                            return $"{GroupText(currentGroup)}. Up and down browse saves, Left goes back.";
                        }
                    }
                    else if (direction < 0 && currentGroup != null)
                    {
                        currentGroup = null;
                        int count = Groups().Count;
                        string noun = count == 1 ? "campaign" : "campaigns";
                        return $"Campaigns. {count} {noun}.";
                    }

                    return null;
                });
        }

        /// <summary>
        /// One save's row: its name, its hero, the game's own level and day texts, when it
        /// was saved, and a corrupted flag. The screen shows the hero, level and day beside
        /// the selected save, and browsing selects it (round 117, Q27). SavedGameVM builds
        /// "Level : {PLAYER_LEVEL}" and "Day : {DAY}" itself (decompile-verified v1.5.7), so
        /// they are read as they are, tidied (round 89, from the field log: "level Level : 2").
        /// </summary>
        internal static string ComposeSaveLine(string? name, string? hero, string? level, string? gameTime, string? realTime, bool corrupted)
        {
            var parts = new List<string> { string.IsNullOrWhiteSpace(name) ? "Save" : name!.Trim() };
            if (!string.IsNullOrWhiteSpace(hero))
            {
                parts.Add(hero!.Trim());
            }

            foreach (string? text in new[] { level, gameTime })
            {
                string tidy = Services.LabelValue.Tidy(text);
                if (tidy.Length > 0)
                {
                    parts.Add(tidy);
                }
            }

            if (!string.IsNullOrWhiteSpace(realTime))
            {
                parts.Add($"saved {realTime!.Trim()}");
            }

            if (corrupted)
            {
                parts.Add("corrupted");
            }

            return string.Join(", ", parts);
        }

        /// <summary>The quest journal and the save/load screen: the Left/Right drill design.</summary>
        private static void RegisterJournal(ScreenDescriptorRegistry registry)
        {
            // The quest journal (movie 'QuestsScreen', J on the map): active and old
            // quests with time remaining and tracking state; Right opens a quest's log
            // entries, Left returns. Space toggles tracking on the focused quest;
            // browsing selects it in the game's own detail panel. The game closes the
            // journal with Enter as with Escape; Enter is taken from it for the row, by the
            // owner's word (round 163).
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Quests.QuestsVM",
                new ScreenDescriptor("Quests")
                {
                    AttachHint = "Up and down browse quests. Right opens a quest's log, Left goes back. "
                        + "Space toggles tracking. Escape closes.",
                    CustomListSource = CreateQuestsSource,
                    AdjustRebuildsList = true,
                    ItemFocusMethod = "ExecuteSelection",
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                    TakesScreenKeys = true,
                });

            // The save/load screen (movie 'SaveLoadScreen'; main menu Saved Games, and
            // in-game Save/Save As/Load). Campaigns drill open with Right (the tree
            // design's pilot); browsing a save selects it in the game, so the native
            // Enter (load, or overwrite when saving) and Delete keys act on it — both
            // flows confirm through already-narrated inquiries.
            registry.Register(
                "SandBox.ViewModelCollection.SaveLoad.SaveLoadVM",
                new ScreenDescriptor("Saved games")
                {
                    AnnounceProperties = new[] { "TitleText" },
                    DynamicAttachHint = (viewModel, log) =>
                    {
                        bool saving = ReflectionAccess.ReadProperty<bool>(viewModel, "IsSaving", log);
                        string enterAction = saving
                            ? "Enter overwrites the selected save"
                            : "Enter loads the selected save";
                        return "Right arrow opens a campaign's saves. "
                            + $"{enterAction}. Delete removes it. Escape closes.";
                    },
                    CustomListSource = CreateSaveLoadSource,
                    AdjustRebuildsList = true,
                    ItemFocusMethod = "ExecuteSelection",
                    SuppressEnterActivation = true, // the game's own Confirm acts on the selection
                });
        }
    }
}
