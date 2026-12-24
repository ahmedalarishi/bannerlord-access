using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The party screen: four rosters, transfers, upgrade previews, prisoner recruitment, what a
    /// hero's card offers, and the two popups of everybody who is ready.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>The list of the party screen: <see cref="PartyList"/>, made anew at each read of the screen.</summary>
        internal static ListSource CreatePartyRosterSource(object viewModel, LogService log, RowToComeBackTo? left = null) =>
            PanelRow.ToSource(new PartyList(viewModel, log, left).BuildRows);

        /// <summary>
        /// One of the party screen's popups (round 165). Its flag goes down before the screen has
        /// counted anew; the closing words come after that, at the frame's upkeep, and are the row
        /// of the button that opened it.
        /// </summary>
        private static ScreenDescriptor PartyPopup(PartyPopups.Kind kind, string name, string hint) => new ScreenDescriptor(name)
        {
            ScreenNameSpeech = ScreenNameSpeech.Never,
            AnnounceProperties = new[] { "TitleText" },
            AttachHint = hint + " Enter confirms, Escape cancels.",
            PopupListSource = (_, party, log) =>
            {
                var popups = new PartyPopups(party, log);
                return PanelRow.ToSource(() => popups.BuildRows(kind));
            },
            ItemInspect = ScreenRows.ReadDetails,
            ItemEncyclopediaLink = ScreenRows.ReadPage,
            ScreenSummary = (popup, log) => new PartyChanges(log).InAPopup(popup),
            SuppressEnterActivation = true,
            CtrlSpaceMovesTheStack = true,
            PopupClosedText = (party, log) => new PartyPopups(party, log).ButtonNow(kind),
        };

        /// <summary>
        /// The party screen: four rosters, transfers, upgrade previews, prisoner recruitment, what a
        /// hero's card offers, and the two popups of everybody who is ready.
        /// </summary>
        private static void RegisterParty(ScreenDescriptorRegistry registry)
        {
            // A talk covers the screen, and the game makes it anew after it: the cursor is then
            // on the row the talk began on (round 164).
            var left = new RowToComeBackTo();

            // The party screen (movie 'PartyScreen'): troop and prisoner management,
            // including the post-battle "take prisoners and rescued troops" flow. All
            // four rosters browse as one list, the other side's under the name the screen
            // writes over it (round 158); Space moves one of the focused stack across,
            // five with Shift and all of it with Ctrl. U upgrades one of the focused
            // troop (or recruits a recruitable prisoner), with the same two modifiers;
            // Period reads the upgrade paths. On a hero's row Left, Right and U are the
            // card's buttons, Talk and Execute Prisoner, and Period reads their tooltips
            // (round 159).
            // Enter (Done) and Escape (Cancel) stay native — the leave-behind
            // confirmation dialog already narrates.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyVM",
                new ScreenDescriptor("Party")
                {
                    // Whose the other side is leads, as in a trade.
                    DynamicAttachHint = (viewModel, log) =>
                        (new PartyList(viewModel, log).OtherSide() is { Length: > 0 } side ? $"{side}. " : string.Empty)
                        + "Up and down browse all rosters. Space moves one to the other side. "
                        + "Left and Right go through a troop's upgrade paths or what you can do "
                        + "with a hero, {U} does the one you heard, or recruits one prisoner when "
                        + "the row says recruitable now. {Period} reads details, "
                        + "Ctrl and {Period} opens the encyclopedia page. "
                        + "Enter confirms, Escape cancels.",
                    CustomListSource = (viewModel, log) => CreatePartyRosterSource(viewModel, log, left),
                    RowToBeginAt = (viewModel, log) => left.Take(ReflectionAccess.ReadProperty<object>(viewModel, "PartyScreenLogic", log)),
                    ItemEncyclopediaLink = ScreenRows.ReadPage,
                    ItemInspect = ScreenRows.ReadDetails,
                    // F1: what the changes do, and how many of each kind of troop there are (round 164).
                    ScreenSummary = (viewModel, log) => new PartyList(viewModel, log).Summary(),
                    SuppressEnterActivation = true,
                    CtrlSpaceMovesTheStack = true,
                    BulkMoves = PartyList.BulkMoves,
                    ChildViewModelProperties = new[] { PartyPopups.Upgrade.Popup, PartyPopups.Recruit.Popup },
                    AutoPopups = new[]
                    {
                        (PartyPopups.Upgrade.Popup, "IsOpen", PartyPopup(
                            PartyPopups.Upgrade, "Upgrade Troops",
                            "Up and down browse. Left and Right go through a troop's upgrade paths, Space upgrades one "
                                + "along the path you heard. {Period} reads the costs, F1 what has changed.")),
                        (PartyPopups.Recruit.Popup, "IsOpen", PartyPopup(
                            PartyPopups.Recruit, "Recruit Prisoners",
                            "Up and down browse. Space recruits one, and on the last row everybody. F1 says what has changed.")),
                    },
                    DoneButton = new DoneButton
                    {
                        DisabledProperty = "IsDoneDisabled", TextProperty = "DoneLbl",
                    },
                });
        }
    }
}
