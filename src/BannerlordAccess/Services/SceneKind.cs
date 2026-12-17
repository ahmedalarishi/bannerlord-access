using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// A kind of scene that the game gives no name, told by the behaviors of the game's own that
    /// are in such scenes and in no others (round 147). By the names of the behaviors' types, so
    /// the mod keeps no reference to the libraries those types lie in.
    /// </summary>
    internal sealed class SceneKind
    {
        /// <summary>
        /// A scene that is there for one talk only (round 147): a talk that begins on the clan
        /// or the party screen, or with a party met on the map. The game builds a small scene
        /// for it, shows it in first person by itself, and closes it with the talk. Nobody
        /// walks there, so the hint of the scene's keys is not said, and the start in first
        /// person passes it over. A talk in a tavern or on a street is a mode of the scene the
        /// player walks in: that is no such scene. Read from the game's code, v1.5.7:
        /// SandBoxMissions.OpenConversationMission.
        /// </summary>
        internal static readonly SceneKind OneTalk = new SceneKind("SandBox.Conversation.MissionLogics.ConversationMissionLogic");

        /// <summary>
        /// A fight from end to end that the game does not mark as one (round 148): its mark stays
        /// as a town's is. The tutorial's training field, and the duels in an arena that a quest
        /// asks for: the first of the two with the suspect of the spy quest, the second for any
        /// quest that asks with the game's ArenaDuelQuestTask, which none of v1.5.7 does. Read
        /// from the game's code, v1.5.7, by going through every scene it opens: each other fight
        /// is marked, by Mission.SetMissionMode. A town entered in disguise has no mark either and
        /// is no fight: its guards cannot be killed.
        /// </summary>
        internal static readonly SceneKind UnmarkedFight = new SceneKind(
            "StoryMode.Missions.TrainingFieldMissionController",
            "SandBox.Missions.MissionLogics.Arena.ArenaDuelMissionController",
            "SandBox.Missions.MissionLogics.Arena.ArenaDuelMissionBehavior");

        private SceneKind(params string[] behaviors)
        {
            Behaviors = behaviors;
        }

        /// <summary>The full names of the types of the game's behaviors: one of them makes a scene of this kind.</summary>
        internal IReadOnlyList<string> Behaviors { get; }

        /// <param name="behaviorTypes">The full names of the types of the scene's behaviors.</param>
        internal bool Is(IEnumerable<string?> behaviorTypes) => behaviorTypes.Any(type => Behaviors.Contains(type));
    }
}
