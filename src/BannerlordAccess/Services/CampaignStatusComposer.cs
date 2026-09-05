using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Pure formatting of campaign status announcements — the game adapter gathers raw
    /// values, this composes speech. Concise per the announcement rules: distinguishing
    /// information first, no filler.
    /// </summary>
    public static class CampaignStatusComposer
    {
        /// <summary>
        /// Maps a CampaignTimeControlMode NAME to a spoken word. Exact names matter:
        /// "StoppablePlay" is the normal PLAY mode and contains the word "Stop" — a
        /// substring check reported "Paused" during normal play (field-found bug).
        /// Only "Stop" and "FastForwardStop" are actually paused.
        /// </summary>
        public static string DescribeTimeMode(string modeName)
        {
            if (IsPausedMode(modeName))
            {
                return "Paused";
            }

            return modeName.IndexOf("FastForward", StringComparison.Ordinal) >= 0
                ? "Fast forward"
                : "Playing";
        }

        public static bool IsPausedMode(string modeName)
        {
            return modeName == "Stop" || modeName == "FastForwardStop";
        }

        /// <summary>
        /// The Unstoppable modes mean the game is driving the party (post-battle escape,
        /// army movement): time cannot be paused and player move commands are overridden
        /// every tick — field-diagnosed from the frozen-party logs.
        /// </summary>
        public static bool IsForcedTimeMode(string modeName)
        {
            return modeName.StartsWith("Unstoppable", StringComparison.Ordinal);
        }

        public static string ComposeDateTime(int dayOfSeason, string season, int year, string? timeState)
        {
            string composed = $"Day {dayOfSeason} of {season}, year {year}.";
            return string.IsNullOrEmpty(timeState) ? composed : $"{composed} {timeState}.";
        }

        public static string ComposeResources(
            int gold, int influence, int partyHealthy, int partyTotal, int partyLimit,
            int morale = -1, float speed = -1f)
        {
            var builder = new StringBuilder();
            builder.Append($"Gold {gold}. Influence {influence}. Party {partyTotal} of {partyLimit}");
            int wounded = partyTotal - partyHealthy;
            if (wounded > 0)
            {
                builder.Append($", {wounded} wounded");
            }

            if (morale >= 0)
            {
                builder.Append($". Morale {morale}");
            }

            if (speed >= 0f && !float.IsNaN(speed))
            {
                // The map bar's own number (one decimal, CampaignUIHelper.FloatToString).
                builder.Append($". Speed {speed.ToString("F1", CultureInfo.InvariantCulture)}");
            }

            builder.Append('.');
            return builder.ToString();
        }

        public static string ComposeLocation(string? settlementName, bool isMoving)
        {
            if (!string.IsNullOrEmpty(settlementName))
            {
                return $"At {settlementName}.";
            }

            return isMoving ? "Traveling." : "Holding position.";
        }

        public static string ComposeCharacterStats(
            string heroName,
            int level,
            IReadOnlyList<KeyValuePair<string, int>> attributes,
            IReadOnlyList<KeyValuePair<string, int>> topSkills)
        {
            var builder = new StringBuilder();
            builder.Append($"{heroName}, level {level}.");
            if (attributes.Count > 0)
            {
                builder.Append(" Attributes:");
                for (int i = 0; i < attributes.Count; i++)
                {
                    builder.Append(i == 0 ? " " : ", ");
                    builder.Append($"{attributes[i].Key} {attributes[i].Value}");
                }

                builder.Append('.');
            }

            if (topSkills.Count > 0)
            {
                builder.Append(" Top skills:");
                for (int i = 0; i < topSkills.Count; i++)
                {
                    builder.Append(i == 0 ? " " : ", ");
                    builder.Append($"{topSkills[i].Key} {topSkills[i].Value}");
                }

                builder.Append('.');
            }

            return builder.ToString();
        }
    }
}
