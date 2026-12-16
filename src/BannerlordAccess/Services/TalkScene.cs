using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// A scene that is there for one talk only (round 147): a talk that begins on the clan or
    /// the party screen, or with a party met on the map. The game builds a small scene for it,
    /// shows it in first person by itself, and closes it with the talk. Nobody walks there, so
    /// the hint of the scene's keys is not said, and the start in first person passes it over.
    ///
    /// It is told by the game's own behavior that runs such a talk and is in no other scene
    /// (SandBoxMissions.OpenConversationMission, read from the game's code, v1.5.7). A talk in
    /// a tavern or on a street is a mode of the scene the player walks in: that is no such scene.
    /// </summary>
    internal static class TalkScene
    {
        /// <summary>The full name of that behavior's type: by name, so the mod keeps no reference to the game's SandBox library.</summary>
        internal const string Behavior = "SandBox.Conversation.MissionLogics.ConversationMissionLogic";

        /// <param name="behaviorTypes">The full names of the types of the scene's behaviors.</param>
        public static bool IsOne(IEnumerable<string?> behaviorTypes) => behaviorTypes.Contains(Behavior);
    }
}
