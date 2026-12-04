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
        public static List<string> DescribeAll(IEnumerable<int> flags)
        {
            var wordings = new List<string>();
            foreach (int flag in flags)
            {
                string? wording = Describe(flag);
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
