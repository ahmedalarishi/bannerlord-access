using System;
using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Spoken wording for the game's quest marker flags (IssueQuestFlags, decompile-
    /// verified v1.4.8 and again v1.5.7): 1 an issue is available here, 2 and 4 this person gave you an
    /// active quest, 8 and 16 involved in (tracked by) one of your quests. The same
    /// icons sighted players see on portraits, map nameplates and in-scene name
    /// markers — one vocabulary for all of them.
    /// </summary>
    public static class QuestMarkerWords
    {
        public const string Available = "quest available";
        public const string Giver = "your quest giver";
        public const string PartOfQuest = "part of your quest";

        /// <summary>Of a place, and of a menu's option: the giver of a quest you have is there, or the option is a part of the quest.</summary>
        public const string Here = "your quest here";

        public static string? Describe(int flag)
        {
            switch (flag)
            {
                case 1: return Available;
                case 2:
                case 4: return Giver;
                case 8:
                case 16: return PartOfQuest;
                default: return null;
            }
        }

        /// <summary>Distinct wordings for a set of flags, in the order first seen.</summary>
        public static List<string> DescribeAll(IEnumerable<int> flags) => Distinct(flags, Describe);

        /// <summary>
        /// The same for the markers at the end of a menu's option (round 164). An option is no
        /// person: the marker of an active quest means that the option leads to its giver, or is
        /// itself a part of the quest, as "Enter smithy" is while an order of a quest waits there
        /// (MenuHelper.SetIssueAndQuestDataForLocations and PlayerTownVisitCampaignBehavior,
        /// read from the game's code, v1.5.7). A place on the map says the same of it.
        /// </summary>
        public static List<string> BesideAnOption(IEnumerable<int> flags) =>
            Distinct(flags, flag => Describe(flag) == Giver ? Here : Describe(flag));

        private static List<string> Distinct(IEnumerable<int> flags, Func<int, string?> describe)
        {
            var wordings = new List<string>();
            foreach (int flag in flags)
            {
                string? wording = describe(flag);
                if (wording != null && !wordings.Contains(wording))
                {
                    wordings.Add(wording);
                }
            }

            return wordings;
        }

        /// <summary>
        /// Each marker's wording with the title of its quest, as a person's popup lists them
        /// (round 117): "quest available: Army of Poachers". A marker without a title says its
        /// wording alone, and a line said twice is said once.
        /// </summary>
        public static List<string> DescribeWithTitles(IEnumerable<(int Flag, string? Title)> markers)
        {
            var lines = new List<string>();
            foreach ((int flag, string? title) in markers)
            {
                string? wording = Describe(flag);
                if (wording == null)
                {
                    continue;
                }

                string line = string.IsNullOrWhiteSpace(title) ? wording : $"{wording}: {title!.Trim()}";
                if (!lines.Contains(line))
                {
                    lines.Add(line);
                }
            }

            return lines;
        }
    }
}
