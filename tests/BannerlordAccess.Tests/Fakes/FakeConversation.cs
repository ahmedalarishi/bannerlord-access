using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A conversation as its screen keeps it, in a scene: the answers to choose from, and beside
    /// them the panel of a persuasion attempt.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Conversation.MissionConversationVM")]
    internal sealed class FakeConversation
    {
        public FakeConversation(params string[] answers)
        {
            AnswerList = answers.Select(words => new FakeAnswer { ItemText = words }).ToList();
        }

        public List<FakeAnswer> AnswerList { get; }

        public FakePersuasion Persuasion { get; } = new FakePersuasion();
    }

    /// <summary>One answer of a conversation: its words.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Conversation.ConversationItemVM")]
    internal sealed class FakeAnswer
    {
        public string ItemText { get; set; } = string.Empty;
    }

    /// <summary>The panel of a persuasion attempt: whether there is one, and what came of the last argument.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Conversation.PersuasionVM")]
    internal sealed class FakePersuasion
    {
        public bool IsPersuasionActive { get; set; }

        /// <summary>Empty until an argument was made, and then its verdict in the game's markup.</summary>
        public string ProgressText { get; set; } = string.Empty;
    }

    /// <summary>A conversation on the campaign map: a screen of its own, with the scene's conversation inside it.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Map.MapConversation.MapConversationVM")]
    internal sealed class FakeMapConversation
    {
        public FakeMapConversation(FakeConversation conversation)
        {
            DialogController = conversation;
        }

        public FakeConversation DialogController { get; }
    }
}
