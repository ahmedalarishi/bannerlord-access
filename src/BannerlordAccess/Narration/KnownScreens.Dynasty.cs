namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The windows over the map about the player's own family (round 160): an offer of marriage for
    /// someone of the clan.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>The game's view of an offer of marriage, which hears its Enter and its Escape.</summary>
        private const string MarriageOfferView = "SandBox.GauntletUI.Map.GauntletMarriageOfferPopupView";

        private static void RegisterDynasty(ScreenDescriptorRegistry registry)
        {
            // An offer of marriage (movie 'MarriageOfferPopup'), opened from its notice on the
            // map. Its title names it. The game accepts at any Enter and declines at once on
            // Escape: Enter is the mod's here, for the row the player is on, and Escape opens the
            // pause menu, as on the open map. That is the owner's word: only the row "Decline" declines.
            // TakesScreenKeys keeps Enter from the map behind too, whose event log would open as
            // the key comes up once the window has gone.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Map.MarriageOfferPopup.MarriageOfferPopupVM",
                new ScreenDescriptor("Marriage offer")
                {
                    ScreenNameSpeech = ScreenNameSpeech.Never,
                    AnnounceProperties = new[] { "TitleText" },
                    AttachHint = "Up and down read, H goes to the next person. The last two rows decline and accept.",
                    CustomListSource = (offer, log) => PanelRow.ToSource(new MarriageOfferList(offer, log).BuildRows),
                    ScreenSummary = (offer, log) => new MarriageOfferList(offer, log).Summary(),
                    ItemInspect = ScreenRows.ReadDetails,
                    ItemEncyclopediaLink = ScreenRows.ReadPage,
                    TakesScreenKeys = true,
                    Escape = ScreenEscape.OpensTheGamesMenu((MarriageOfferView, "HandleInput"), (MarriageOfferView, "IsEscaped")),
                });
        }
    }
}
