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
        /// Maps a CampaignTimeControlMode NAME to a spoken word, for F1 and for the answer to a
        /// time key. Exact names matter: "StoppablePlay" is the normal PLAY mode and contains the
        /// word "Stop" — a substring check reported "Paused" during normal play (field-found bug).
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
        /// The main party's state on the map, from the game's raw values. A running time mode
        /// says nothing about who moves the party: the Unstoppable modes only keep time running
        /// while the party stands still (Campaign.TickMapTime, read from the game's code, v1.5.7),
        /// and the game's Space pauses them. A party in another lord's army is held in the army's
        /// menu (DefaultEncounterGameMenuModel), where the map's keys are quiet.
        /// </summary>
        /// <param name="timeModeName">The game's own mode: only a true stop makes an order wait for a time key.</param>
        /// <param name="shownTimeModeName">
        /// The mode as the map bar shows it: a stop also where the clock waits for a party with
        /// nothing to do, after a lost chase or at the end of a way (round 158).
        /// </param>
        public static Abstractions.MapPartyState PartyStateOf(
            float x, float y, float speedPerHour, string timeModeName, string shownTimeModeName, bool isTimeLocked)
        {
            return new Abstractions.MapPartyState(
                x, y, speedPerHour, IsPausedMode(timeModeName), DescribeTimeMode(shownTimeModeName), isTimeLocked);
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

        /// <summary>Where the party is, for F3.</summary>
        /// <param name="heldWhere">
        /// Where the game says a prisoner is held, in the clan screen's words, such as "Prisoner
        /// of Deserters" (round 152); null for a free hero. A prisoner's party neither travels
        /// nor holds a position of its own.
        /// </param>
        public static string ComposeLocation(string? settlementName, bool isMoving, string? heldWhere = null)
        {
            if (!string.IsNullOrEmpty(heldWhere))
            {
                return Sentences.Finish(heldWhere!);
            }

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
