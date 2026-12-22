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
        /// goes on once an option is chosen. Escape goes back a page, the owner's word, as the
        /// screen's button without a word does, which no key of the keyboard reaches: the game
        /// opens its menu with Escape there. From the first page that button leaves the screen,
        /// gives the child nothing and keeps the notice.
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
                    Escape = new ScreenEscape("ExecutePreviousStage")
                    {
                        WhenGone = "Left for later. Its notice stays on the map.",
                        HeardIn = new[] { ("SandBox.GauntletUI.GauntletEducationScreen", "ToggleEscapeMenu") },
                    },
                    ScreenSummary = ChoicesPanel.OfTheChild,
                });
        }
    }
}
