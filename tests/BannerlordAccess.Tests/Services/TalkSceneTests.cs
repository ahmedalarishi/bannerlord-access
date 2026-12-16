using System;
using System.Linq;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// A scene the game builds for one talk only, told by the game's own behavior in it
    /// (round 147): a talk from the clan screen had named the keys of walking, and had used up
    /// the start in first person.
    /// </summary>
    public sealed class TalkSceneTests
    {
        private const string Campaign = "SandBox.Missions.MissionLogics.CampaignMissionComponent";

        /// <summary>In every scene where people can be talked to, the taverns and streets too: nearly the same name.</summary>
        private const string TalkingAllowed = "SandBox.Conversation.MissionLogics.MissionConversationLogic";

        [Fact]
        public void ASceneWithTheGamesTalkBehavior_IsThereForOneTalk()
        {
            Assert.True(TalkScene.IsOne(new[] { Campaign, TalkingAllowed, TalkScene.Behavior }));
        }

        [Fact]
        public void APlaceWherePeopleCanBeTalkedTo_IsNot()
        {
            Assert.False(TalkScene.IsOne(new[] { Campaign, TalkingAllowed }));
            Assert.False(TalkScene.IsOne(new string?[] { null }));
            Assert.False(TalkScene.IsOne(Array.Empty<string>()));
        }

        /// <summary>A name written as text is invisible to the compiler: a game update that takes it away fails here.</summary>
        [Fact]
        public void TheBehavior_IsOneOfTheGames()
        {
            using (var game = new GameMetadata())
            {
                Assert.Contains(game.Assemblies, assembly => assembly.GetType(TalkScene.Behavior) != null);
                Assert.Contains(game.Assemblies, assembly => assembly.GetType(TalkingAllowed) != null);
                Assert.DoesNotContain(game.Assemblies, assembly => assembly.GetType(TalkScene.Behavior + "s") != null);
            }
        }
    }
}
