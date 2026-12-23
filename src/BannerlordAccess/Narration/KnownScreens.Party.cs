using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The party screen: four rosters, transfers, upgrade previews, prisoner recruitment, and
    /// what a hero's card offers.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>The list of the party screen: <see cref="PartyList"/>, made anew at each read of the screen.</summary>
        internal static ListSource CreatePartyRosterSource(object viewModel, LogService log, RowToComeBackTo? left = null) =>
            PanelRow.ToSource(new PartyList(viewModel, log, left).BuildRows);

        /// <summary>The party screen: four rosters, transfers, upgrade previews, prisoner recruitment, and what a hero's card offers.</summary>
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
                        + KeyNames.In("Up and down browse all rosters. Space moves one to the other side. "
                            + "Left and Right go through a troop's upgrade paths or what you can do "
                            + "with a hero, {U} does the one you heard, or recruits one prisoner when "
                            + "the row says recruitable now. {Period} reads details, "
                            + "Ctrl and {Period} opens the encyclopedia page. "
                            + "Enter confirms, Escape cancels."),
                    CustomListSource = (viewModel, log) => CreatePartyRosterSource(viewModel, log, left),
                    RowToBeginAt = (viewModel, log) => left.Take(ReflectionAccess.ReadProperty<object>(viewModel, "PartyScreenLogic", log)),
                    ItemEncyclopediaLink = ScreenRows.ReadPage,
                    ItemInspect = ScreenRows.ReadDetails,
                    // F1: what the changes do, and how many of each kind of troop there are (round 164).
                    ScreenSummary = (viewModel, log) => new PartyList(viewModel, log).Summary(),
                    SuppressEnterActivation = true,
                    CtrlSpaceMovesTheStack = true,
                    BulkMoves = PartyList.BulkMoves,
                    DoneButton = new DoneButton
                    {
                        DisabledProperty = "IsDoneDisabled", CoveredProperty = "IsAnyPopUpOpen", TextProperty = "DoneLbl",
                    },
                });
        }
    }
}
