using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// NPC conversations in scenes and on the map, with digit answers and persuasion odds.
    /// </summary>
    public static partial class KnownScreens
    {
        private static string ConversationHint(System.Collections.IList? answers, string? persuasion)
        {
            string hint = answers == null || answers.Count == 0
                ? "Press Enter to continue."
                : "Up and down browse answers, press the answer's number to choose it.";
            return persuasion == null ? hint : $"{persuasion} {hint}";
        }

        /// <summary>
        /// The persuasion panel's state while an attempt is active (PersuasionVM,
        /// decompile-verified): IsPersuasionActive gates it; ProgressText is the last
        /// argument's verdict ("Ineffective!" and its kin, marked up — the sanitizer
        /// strips the markup). Null outside persuasion.
        /// </summary>
        private static string? DescribePersuasion(object viewModel, string persuasionPath, Services.LogService log)
        {
            if (!ReflectionAccess.ReadProperty<bool>(viewModel, persuasionPath + ".IsPersuasionActive", log))
            {
                return null;
            }

            string? verdict = ReflectionAccess.ReadProperty<string>(viewModel, persuasionPath + ".ProgressText", log);
            return string.IsNullOrWhiteSpace(verdict)
                ? "Persuasion in progress."
                : $"Persuasion in progress, last argument: {verdict!.Trim()}";
        }

        /// <summary>
        /// Round 91 (field log and the user's ask): each line is read once the game has
        /// finished building it. MissionConversationVM.Refresh sets IsLoadingOver false,
        /// then the speaker and DialogText, then the answer list, then IsLoadingOver true
        /// (decompile-verified, v1.5.7) — so a re-read on DialogText came BEFORE the
        /// answers existed. The speaker and line are gated on IsLoadingOver and read when
        /// it turns true; the hint then describes the line's real answers. The screen's
        /// name is said once, when the conversation opens: every line after that starts
        /// with the speaker's name.
        /// </summary>
        private static readonly string[] SceneConversationLine =
        {
            "IsLoadingOver?CurrentCharacterNameLbl", "IsLoadingOver?DialogText",
        };

        private static readonly string[] MapConversationLine =
        {
            "DialogController.IsLoadingOver?DialogController.CurrentCharacterNameLbl",
            "DialogController.IsLoadingOver?DialogController.DialogText",
        };

        /// <summary>NPC conversations in scenes and on the map, with digit answers and persuasion odds.</summary>
        private static void RegisterConversations(ScreenDescriptorRegistry registry)
        {
            // NPC conversations (movie 'SPConversation', in missions and on the map).
            // DialogText/CurrentCharacterNameLbl swap in place as the dialog advances —
            // the property-change subscription re-reads each line. Answers are browsable;
            // persuasion-locked answers carry IsEnabled=false. Enter stays native (the
            // game's own continue/select), Space selects a focused answer.
            // Conversations ON THE CAMPAIGN MAP (movie 'MapConversation'): rescued
            // prisoners, emissaries, on-map encounters. The host wraps the very same
            // MissionConversationVM as scene conversations (DialogController), so this
            // mirrors that registration through dotted paths; DialogText changes fire on
            // the inner VM and route via the child subscription. Registering it also
            // gates the map travel keys while the dialog is up.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Map.MapConversation.MapConversationVM",
                new ScreenDescriptor("Conversation")
                {
                    AnnounceProperties = MapConversationLine,
                    ChildViewModelProperties = new[] { "DialogController" },
                    ReannounceOnPropertyChange = new[] { "IsLoadingOver" },
                    ScreenNameSpeech = ScreenNameSpeech.OnOpenOnly,
                    IntroductionWaitsForContent = true,
                    DynamicAttachHint = (viewModel, log) =>
                    {
                        var answers = ReflectionAccess.ReadProperty<object>(
                                viewModel, "DialogController.AnswerList", log)
                            as System.Collections.IList;
                        return ConversationHint(
                            answers, DescribePersuasion(viewModel, "DialogController.Persuasion", log));
                    },
                    ListPropertyName = "DialogController.AnswerList",
                    ItemTextProperty = "ItemText",
                    ItemEnabledProperty = "IsEnabled",
                    // The sighted hover hint: WHY an option is locked ("You don't have
                    // 200 denars" on bribes, persuasion locks). Verified: the answer row
                    // renders only ItemText plus this hint — gold costs are in the texts.
                    ItemDisabledDetailProperty = "OptionHint.HintText",
                    // Persuasion attempts (round 68): the four chance numbers the sighted
                    // panel shows per argument — PersuasionOptionVM's *ChanceText read
                    // "N%" while an attempt is active and empty otherwise (decompile-
                    // verified), so ordinary answers stay untouched.
                    ItemTextExtraParts = new[]
                    {
                        ("success", "PersuasionItem.SuccessChanceText", false),
                        ("critical success", "PersuasionItem.CritSuccessChanceText", false),
                        ("failure", "PersuasionItem.FailChanceText", false),
                        ("critical failure", "PersuasionItem.CritFailChanceText", false),
                    },
                    ItemActivateMethod = "ExecuteAction",
                    SuppressEnterActivation = true,
                    SuppressBareSpaceActivation = true,
                    DigitItemActivation = true,
                    // Map encounters load the conversation FIRST and the encounter menu
                    // OVER it while the conversation stays the interactive surface —
                    // priority keeps the conversation on top of our stack until it ends.
                    StackPriority = 10,
                });

            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Conversation.MissionConversationVM",
                new ScreenDescriptor("Conversation")
                {
                    AnnounceProperties = SceneConversationLine,
                    ReannounceOnPropertyChange = new[] { "IsLoadingOver" },
                    ScreenNameSpeech = ScreenNameSpeech.OnOpenOnly,
                    IntroductionWaitsForContent = true,
                    // Lines without choices just continue; Space AND Enter are both the
                    // game's continue keys (verified: ConversationHotKeyCategory), so answers
                    // are chosen by number — activating on Space would skip the voiced reply.
                    DynamicAttachHint = (viewModel, log) =>
                    {
                        var answers = ReflectionAccess.ReadProperty<object>(viewModel, "AnswerList", log)
                            as System.Collections.IList;
                        return ConversationHint(answers, DescribePersuasion(viewModel, "Persuasion", log));
                    },
                    ListPropertyName = "AnswerList",
                    ItemTextProperty = "ItemText",
                    ItemEnabledProperty = "IsEnabled",
                    // The sighted hover hint on locked options (see the map conversation
                    // registration above).
                    ItemDisabledDetailProperty = "OptionHint.HintText",
                    // Persuasion attempts (round 68): the four chance numbers the sighted
                    // panel shows per argument — PersuasionOptionVM's *ChanceText read
                    // "N%" while an attempt is active and empty otherwise (decompile-
                    // verified), so ordinary answers stay untouched.
                    ItemTextExtraParts = new[]
                    {
                        ("success", "PersuasionItem.SuccessChanceText", false),
                        ("critical success", "PersuasionItem.CritSuccessChanceText", false),
                        ("failure", "PersuasionItem.FailChanceText", false),
                        ("critical failure", "PersuasionItem.CritFailChanceText", false),
                    },
                    ItemActivateMethod = "ExecuteAction",
                    SuppressEnterActivation = true,
                    SuppressBareSpaceActivation = true,
                    DigitItemActivation = true,
                    // Map encounters load the conversation FIRST and the encounter menu
                    // OVER it while the conversation stays the interactive surface —
                    // priority keeps the conversation on top of our stack until it ends.
                    StackPriority = 10,
                });
        }
    }
}
