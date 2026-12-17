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
    /// had used up the start in first person. A fight that the game does not mark as one (round
    /// 148): the tutorial's training field, and the duels in an arena that a quest asks for.
    /// </summary>
    public sealed class SceneKindTests
    {
        private const string Campaign = "SandBox.Missions.MissionLogics.CampaignMissionComponent";

        /// <summary>In every scene where people can be talked to, the taverns and streets too: nearly the same name.</summary>
        private const string TalkingAllowed = "SandBox.Conversation.MissionLogics.MissionConversationLogic";

        private static readonly SceneKind[] Kinds = { SceneKind.OneTalk, SceneKind.UnmarkedFight };

        [Fact]
        public void A_scene_with_a_behavior_of_a_kind_is_of_that_kind_and_of_no_other()
        {
            foreach (SceneKind kind in Kinds)
            {
                foreach (string behavior in kind.Behaviors)
                {
                    string[] behaviors = { Campaign, TalkingAllowed, behavior };

                    Assert.Equal(new[] { kind }, Kinds.Where(each => each.Is(behaviors)));
                }
            }
        }

        /// <summary>Read from the game's code, v1.5.7: every scene it opens was gone through, and these are the fights whose mark stays as a town's is.</summary>
        [Theory]
        [InlineData("StoryMode.Missions.TrainingFieldMissionController")]
        [InlineData("SandBox.Missions.MissionLogics.Arena.ArenaDuelMissionController")]
        [InlineData("SandBox.Missions.MissionLogics.Arena.ArenaDuelMissionBehavior")]
        public void The_training_field_and_an_arenas_duels_are_fights_that_the_game_does_not_mark(string behavior)
        {
            Assert.True(SceneKind.UnmarkedFight.Is(new[] { Campaign, behavior }));
        }

        /// <summary>An arena's practice round and a tournament are marked by the game while they are fought, and an arena is also a place to walk in.</summary>
        [Theory]
        [InlineData("SandBox.Missions.MissionLogics.Arena.ArenaPracticeFightMissionController")]
        [InlineData("SandBox.Tournaments.MissionLogics.TournamentBehavior")]
        public void A_scene_whose_fights_the_game_marks_is_none(string behavior)
        {
            Assert.False(SceneKind.UnmarkedFight.Is(new[] { Campaign, behavior }));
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
                foreach (string behavior in Kinds.SelectMany(kind => kind.Behaviors).Append(TalkingAllowed))
                {
                    Assert.Contains(game.Assemblies, assembly => assembly.GetType(behavior) != null);
                    Assert.DoesNotContain(game.Assemblies, assembly => assembly.GetType(behavior + "s") != null);
                }
            }
        }
    }
}
