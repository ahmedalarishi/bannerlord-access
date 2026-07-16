using System.Collections.Generic;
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
        public static string ComposeDateTime(int dayOfSeason, string season, int year, string? timeState)
        {
            string composed = $"Day {dayOfSeason} of {season}, year {year}.";
            return string.IsNullOrEmpty(timeState) ? composed : $"{composed} {timeState}.";
        }

        public static string ComposeResources(int gold, int influence, int partyHealthy, int partyTotal, int partyLimit)
        {
            var builder = new StringBuilder();
            builder.Append($"Gold {gold}. Influence {influence}. Party {partyTotal} of {partyLimit}");
            int wounded = partyTotal - partyHealthy;
            if (wounded > 0)
            {
                builder.Append($", {wounded} wounded");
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
