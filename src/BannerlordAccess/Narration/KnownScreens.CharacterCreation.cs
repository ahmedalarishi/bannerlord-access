using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Campaign character creation: the culture, story, clan naming, review, and options stages.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>
        /// What F1 and F4 read on the steps of the story and on the review (round 150): the panel
        /// that adds up the choices. Read from the game's code, v1.5.7
        /// (CharacterCreationGainedPropertiesVM and its items, with the prefab
        /// CharacterCreationGainedProperties): an attribute's text is the game's own, its name
        /// and its sum; a skill shows one mark under its icon for each focus point; the skills
        /// of no attribute stand after the others.
        /// </summary>
        private static string? ChoicesPanel(object stage, Services.LogService log)
        {
            object? panel = ReflectionAccess.ReadProperty<object>(stage, "GainedPropertiesController", log);
            if (panel == null)
            {
                return null;
            }

            var attributes = new List<string>();
            var skills = new List<object>();
            foreach (object group in ReflectionAccess.ReadList(panel, "GainGroups", log))
            {
                attributes.Add(ReflectionAccess.ReadPropertyAsText(group, "Attribute.NameText", log) ?? string.Empty);
                skills.AddRange(ReflectionAccess.ReadList(group, "Skills", log));
            }

            skills.AddRange(ReflectionAccess.ReadList(panel, "OtherSkills", log));
            return Services.ChoicesPanelWords.Compose(
                attributes,
                skills.Select(skill => (
                        ReflectionAccess.ReadPropertyAsText(skill, "SkillObj.Name", log) ?? string.Empty,
                        ReflectionAccess.ReadList(skill, "FocusPointGainList", log).Count))
                    .ToList());
        }

        /// <summary>Campaign character creation: the culture, story, clan naming, review, and options stages.</summary>
        /// <param name="names">The game's dialog for a name: the hero's on the review, the clan's on its stage (round 150).</param>
        private static void RegisterCharacterCreation(ScreenDescriptorRegistry registry, Abstractions.INameDialog names)
        {
            // Campaign character creation, culture stage (movie 'CharacterCreationCultureStage').
            // The stage view's own tick maps Enter->OnNextStage (gated on CanAdvance) and
            // Escape->OnPreviousStage (verified) — so Enter/Escape stay native and selection
            // lives on Space, consistent with the Options keymap. Selecting announces the
            // culture's description.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.CharacterCreationCultureStageVM",
                new ScreenDescriptor("Character creation")
                {
                    AnnounceProperties = new[] { "Title", "Description" },
                    DynamicAttachHint = (viewModel, log) =>
                    {
                        int index = ReflectionAccess.ReadProperty<int>(viewModel, "CurrentStageIndex", log);
                        int total = ReflectionAccess.ReadProperty<int>(viewModel, "TotalStageCount", log);
                        string position = total > 0 && index >= 0 && index < total
                            ? $"Stage {index + 1} of {total}. "
                            : string.Empty;
                        return position + "Up and down browse, Space selects, Enter continues, Escape goes back.";
                    },
                    ListPropertyName = "Cultures",
                    ItemTextProperty = "NameText",
                    ItemSelectedProperty = "IsSelected",
                    ItemActivateMethod = "ExecuteSelectCulture",
                    ItemDetailProperties = new[] { "DescriptionText" },
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                });

            // Narrative/background stages of character creation — same interaction pattern
            // as the culture stage (verified: SelectionList/ActionText/IsSelected/
            // DescriptionText/ExecuteSelect; the stage views map Enter/Escape natively).
            // ONE ViewModel hosts every story step: RefreshMenu fills SelectionList anew, then
            // sets Title, then Description, and the change of the two re-announces the step
            // ("Early Childhood...", "Adolescence..."), read from the first answer on. Selecting
            // a choice reads its story text and its skill effects.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.CharacterCreationNarrativeStageVM",
                new ScreenDescriptor("Character creation")
                {
                    AnnounceProperties = new[] { "Title", "Description" },
                    AttachHint = "Up and down browse, Space selects, Enter continues, Escape goes back.",
                    ReannounceOnPropertyChange = new[] { "Title", "Description" },
                    SpeaksOncePerFrame = true,
                    ReannounceRestartsList = true,
                    ListPropertyName = "SelectionList",
                    ItemTextProperty = "ActionText",
                    ItemSelectedProperty = "IsSelected",
                    ItemActivateMethod = "ExecuteSelect",
                    ItemDetailProperties = new[] { "DescriptionText", "PositiveEffectText", "NegativeEffectText" },
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                    ScreenSummary = ChoicesPanel,
                });

            // Clan naming stage: the clan's name is a row, and Space on it opens the game's
            // dialog for a name (CreationNames, round 150). The stage's own text box takes no
            // key until it is clicked. Enter and Escape are the stage's: the next stage and the
            // one before (CharacterCreationClanNamingStageView, read from the game's code, v1.5.7).
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.CharacterCreationClanNamingStageVM",
                new ScreenDescriptor("Clan naming")
                {
                    AnnounceProperties = new[] { "Title", "Description", "ClanName" },
                    AttachHint = "Space on the name opens a dialog to type a new one. Enter continues, Escape goes back.",
                    CustomListSource = (stage, log) => CreationNames.Clan(stage, names, log),
                    SuppressEnterActivation = true,
                });

            // Review stage: the hero's name and the dice beside it as rows (CreationNames, round
            // 150), then everything chosen so far as "label: value" rows; Space reads a choice
            // with its full description. It opens as the screen shows its top (round 152, the
            // owner's note): the game's title, then the page's words under it. The question and
            // the name over the box are the first row's; the opening said them too before.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.CharacterCreationReviewStageVM",
                new ScreenDescriptor("Review")
                {
                    AnnounceProperties = new[] { "Title", "Description" },
                    ScreenNameSpeech = ScreenNameSpeech.Never,
                    AttachHint = "Up and down browse the name and your choices. Space on the name opens a dialog to type a new one, "
                        + "on Randomize draws one, on a choice reads its details. Enter continues, Escape goes back.",
                    CustomListSource = (stage, log) => CreationNames.Review(stage, names, log),
                    ItemActivateAnnounceProperties = new[] { "Description" },
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                    ScreenSummary = ChoicesPanel,
                });

            // The campaign options stage, the last of character creation (round 133): the same
            // rows as the pause menu's campaign options (CampaignOptionsList). Read from the
            // game's code, v1.5.7 (CharacterCreationOptionsStageView): Enter goes on to the next
            // stage and Escape back to the one before; it reads no other key but the mouse's.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.OptionsStage.CharacterCreationOptionsStageVM",
                new ScreenDescriptor("Campaign options")
                {
                    AnnounceProperties = new[] { "Title", "Description" },
                    AttachHint = CampaignOptionsList.Keys + " Enter continues, Escape goes back.",
                    CustomListSource = CampaignOptionsList.Create,
                    ItemInspect = CampaignOptionsList.Inspect,
                    SuppressEnterActivation = true,
                });
        }
    }
}
