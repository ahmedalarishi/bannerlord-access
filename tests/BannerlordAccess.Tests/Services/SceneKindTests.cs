using System;
using System.Linq;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The kinds of scene that are told by the game's own behavior in them. A scene for one
    /// talk only (round 147): a talk from the clan screen had named the keys of walking, and
    /// had used up the start in first person. The tutorial's training field (round 148): a
    /// place to fight that the game does not mark as one.
    /// </summary>
    public sealed class SceneKindTests
    {
        private const string Campaign = "SandBox.Missions.MissionLogics.CampaignMissionComponent";

        /// <summary>In every scene where people can be talked to, the taverns and streets too: nearly the same name.</summary>
        private const string TalkingAllowed = "SandBox.Conversation.MissionLogics.MissionConversationLogic";

        private static readonly SceneKind[] Kinds = { SceneKind.OneTalk, SceneKind.TrainingField };

        [Fact]
        public void A_scene_with_the_behavior_of_a_kind_is_of_that_kind_and_of_no_other()
        {
            foreach (SceneKind kind in Kinds)
            {
                string[] behaviors = { Campaign, TalkingAllowed, kind.Behavior };

                Assert.Equal(new[] { kind }, Kinds.Where(each => each.Is(behaviors)));
            }
        }

        [Fact]
        public void A_place_where_people_can_be_talked_to_is_of_none()
        {
            foreach (SceneKind kind in Kinds)
            {
                Assert.False(kind.Is(new[] { Campaign, TalkingAllowed }));
                Assert.False(kind.Is(new string?[] { null }));
                Assert.False(kind.Is(Array.Empty<string>()));
            }
        }

        /// <summary>A name written as text is invisible to the compiler: a game update that takes it away fails here.</summary>
        [Fact]
        public void Each_behavior_is_one_of_the_games()
        {
            using (var game = new GameMetadata())
            {
                foreach (string behavior in Kinds.Select(kind => kind.Behavior).Append(TalkingAllowed))
                {
                    Assert.Contains(game.Assemblies, assembly => assembly.GetType(behavior) != null);
                    Assert.DoesNotContain(game.Assemblies, assembly => assembly.GetType(behavior + "s") != null);
                }
            }
        }
    }
}
