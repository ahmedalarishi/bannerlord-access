using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// A kind of scene that the game gives no name, told by a behavior of the game's own that
    /// is in such a scene and in no other (round 147). By the name of the behavior's type, so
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
        /// The tutorial's training field (round 148): a place to fight that the game does not
        /// mark as one. Its mark stays as a town's is. Read from the game's code, v1.5.7:
        /// StoryModeMissions.OpenTrainingFieldMission.
        /// </summary>
        internal static readonly SceneKind TrainingField = new SceneKind("StoryMode.Missions.TrainingFieldMissionController");

        private SceneKind(string behavior)
        {
            Behavior = behavior;
        }

        /// <summary>The full name of the type of the game's behavior.</summary>
        internal string Behavior { get; }

        /// <param name="behaviorTypes">The full names of the types of the scene's behaviors.</param>
        internal bool Is(IEnumerable<string?> behaviorTypes) => behaviorTypes.Contains(Behavior);
    }
}
