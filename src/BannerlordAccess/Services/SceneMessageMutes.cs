using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Lines of the game's message log that the mod leaves unspoken while the player is
    /// in a scene (round 98, the user's word).
    ///
    /// There is one: the fleet panel's refusal. In a scene U is two keys. It is the
    /// weapon mode key, which the mod answers ("Two Handed Sword mode.", "No weapon in
    /// hand."), and it is the campaign's fleet panel key, which SandBox's
    /// MissionSingleplayerViewHandler answers with str_cannot_open_fleet on every press
    /// in every campaign mission, because the fleet panel is a map screen (round 70).
    /// A sighted player sees that line in the log and reads past it; spoken after every
    /// U it only costs time.
    ///
    /// A deviation from what the screen shows, so it is revertible:
    /// SpeakFleetRefusalInScenes=true in settings.txt speaks it again.
    ///
    /// TO REVISIT WITH WAR SAILS: when ships, fleets and naval missions are made
    /// accessible, U and this line need a second look. A mission in which the fleet
    /// panel can open, or in which the refusal tells the player something, must not be
    /// muted by this rule.
    /// </summary>
    internal static class SceneMessageMutes
    {
        /// <summary>The game text behind "Can't access fleet menu right now!".</summary>
        public const string FleetRefusalTextId = "str_cannot_open_fleet";

        /// <param name="text">The message as the game logged it.</param>
        /// <param name="inScene">True while a mission is running; on the map the line is a real answer.</param>
        /// <param name="speakFleetRefusal">The settings file's switch.</param>
        /// <param name="resolve">The current text of a game text id; null when the game has none.</param>
        public static bool IsMuted(string? text, bool inScene, bool speakFleetRefusal, Func<string, string?> resolve)
        {
            if (!inScene || speakFleetRefusal || string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string? refusal = resolve(FleetRefusalTextId);
            return !string.IsNullOrWhiteSpace(refusal)
                && string.Equals(text!.Trim(), refusal!.Trim(), StringComparison.Ordinal);
        }
    }
}
