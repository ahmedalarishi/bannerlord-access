using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What a conversation says after its line: how to answer, or that Enter goes on, and during a
    /// persuasion attempt what came of the last argument. A conversation on the campaign map is a
    /// screen of its own that carries the scene's conversation inside it, so both registrations run
    /// here, over fakes of the game's view models. The verdicts are the game's own, with its markup
    /// (PersuasionVM.OnPersuasionProgress, read from the game's code, v1.5.7).
    /// </summary>
    public class ConversationHintTests : ScreenBuilderTests
    {
        private const string Browse = "Up and down browse answers, press the answer's number to choose it.";

        private string? Hint(FakeConversation conversation, bool onTheMap)
        {
            var screens = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(screens);
            object screen = onTheMap ? new FakeMapConversation(conversation) : (object)conversation;
            string type = onTheMap
                ? "TaleWorlds.CampaignSystem.ViewModelCollection.Map.MapConversation.MapConversationVM"
                : "TaleWorlds.CampaignSystem.ViewModelCollection.Conversation.MissionConversationVM";
            string? hint = screens.Find(type)!.DynamicAttachHint!(screen, Log);
            return hint == null ? null : TextSanitizer.Sanitize(hint);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ALineWithAnswers_SaysHowToChooseOne(bool onTheMap)
        {
            Assert.Equal(Browse, Hint(new FakeConversation("I'll pay.", "I won't pay."), onTheMap));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ALineWithoutAnswers_SaysThatEnterGoesOn(bool onTheMap)
        {
            Assert.Equal("Press Enter to continue.", Hint(new FakeConversation(), onTheMap));
        }

        [Theory]
        [InlineData("", "Persuasion in progress. " + Browse)]
        [InlineData(
            "<a style=\"Conversation.Persuasion.Neutral\"><b>Ineffective!</b></a>",
            "Persuasion in progress, last argument: Ineffective! " + Browse)]
        public void APersuasionAttempt_SaysWhatCameOfTheLastArgument(string verdict, string said)
        {
            foreach (bool onTheMap in new[] { false, true })
            {
                var conversation = new FakeConversation("Trust me.");
                conversation.Persuasion.IsPersuasionActive = true;
                conversation.Persuasion.ProgressText = verdict;

                Assert.Equal(said, Hint(conversation, onTheMap));
            }
        }
    }
}
