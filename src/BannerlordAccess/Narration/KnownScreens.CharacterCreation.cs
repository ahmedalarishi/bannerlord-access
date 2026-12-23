namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Campaign character creation: the culture, story, clan naming, review, and options stages.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>
        /// The button at the bottom of a stage, which Enter presses. It is grey until the stage has
        /// what it asks for, and a text of the stage says what that is (round 164). Read from the
        /// game's code and the stages' prefabs, v1.5.7 (CharacterCreationStageBaseVM.CanAdvance).
        /// </summary>
        private static DoneButton WayOn(string reason) =>
            new DoneButton { EnabledProperty = "CanAdvance", TextProperty = "NextStageText", ReasonProperty = reason };

        /// <summary>Campaign character creation: the culture, story, clan naming, review, and options stages.</summary>
        /// <param name="names">The game's dialog for a name: the hero's on the review, the clan's on its stage (round 150).</param>
        private static void RegisterCharacterCreation(ScreenDescriptorRegistry registry, Abstractions.INameDialog names)
        {
            // Campaign character creation, culture stage (movie 'CharacterCreationCultureStage').
            // The stage view's own tick maps Enter->OnNextStage (gated on CanAdvance) and
            // Escape->OnPreviousStage (verified) — so Enter/Escape stay native and selection
            // lives on Space, consistent with the Options keymap. Selecting announces what the
            // screen shows of the culture: its description, and its strengths and weaknesses.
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
                    ItemDetailList = ("Feats", "Description"), // what the culture is good at, then what it is bad at
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                    DoneButton = WayOn("Description"), // "Choose your character's culture:"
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
                    DoneButton = WayOn("SelectionText"), // beside the answers until one is chosen: "Choose your Family"
                    ScreenSummary = ChoicesPanel.OfTheHero,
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
                    DoneButton = WayOn("ClanNameNotApplicableReason"),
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
                    DoneButton = WayOn("CannotAdvanceReasonHint.HintText"),
                    ScreenSummary = ChoicesPanel.OfTheHero,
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
