namespace BannerlordAccess.Narration
{
    /// <summary>
    /// A child's education: what the player chooses for a child of their clan at a certain age.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>
        /// The pages of one stage of a child's life (movie 'EducationScreen', round 160), much
        /// like the steps of the story in character creation. Read from the game's code, v1.5.7
        /// (EducationVM.InitWithStageIndex, GauntletEducationScreen.OnFrameTick): at the next page
        /// the game clears the texts and sets them anew, all in one call, so the page is said once,
        /// as the frame ends. Every page of a stage has the same title. Enter is the game's, and
        /// goes on once an option is chosen.
        /// </summary>
        private static void RegisterEducation(ScreenDescriptorRegistry registry)
        {
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Education.EducationVM",
                new ScreenDescriptor("Education")
                {
                    ScreenNameSpeech = ScreenNameSpeech.Never,
                    AnnounceProperties = new[] { "StageTitleText", "PageDescriptionText" },
                    AnnounceBody = (education, log) => new EducationScreen(education, log).WhereItStands(),
                    AttachHintParts = (education, log) => new EducationScreen(education, log).Keys(),
                    ReannounceOnPropertyChange = new[] { "StageTitleText", "PageDescriptionText" },
                    SpeaksOncePerFrame = true,
                    ReannounceRestartsList = true,
                    CustomListSource = (education, log) => new EducationScreen(education, log).Rows(),
                    ItemSelectedProperty = "IsSelected",
                    ItemDetailProperties = new[] { "OptionDescription", "OptionEffect" },
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                    DoneButton = new DoneButton { EnabledProperty = "CanAdvance", TextProperty = "NextText", ReasonProperty = "ChooseText" },
                    ScreenSummary = ChoicesPanel.OfTheChild,
                });
        }
    }
}
