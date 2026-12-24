using System;
using System.Collections.Generic;
using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A descriptor is data, and half-configured data used to be silently inert: a
    /// detail property without a selected-property, a popup descriptor without its
    /// property, a back method without a companion. Validation names every dead or
    /// contradictory combination, and the registry refuses such a descriptor at
    /// registration time — which the catalog test runs on every build, so an invalid
    /// screen can never reach the game.
    /// </summary>
    public class ScreenDescriptorValidationTests
    {
        private static IReadOnlyList<string> Problems(ScreenDescriptor descriptor) => descriptor.Validate();

        private static ScreenDescriptor ListScreen() => new ScreenDescriptor("List")
        {
            ListPropertyName = "Items",
            ItemTextProperty = "Name",
        };

        [Fact]
        public void AWellFormedListScreenHasNoProblems()
        {
            var descriptor = new ScreenDescriptor("Menu")
            {
                AnnounceProperties = new[] { "Title" },
                AttachHint = "Up and down browse.",
                ListPropertyName = "MenuItems",
                ItemTextProperty = "ActionText",
                ItemDisabledProperty = "IsDisabled",
                ItemActivateMethod = "ExecuteAction",
                ItemSelectedProperty = "IsSelected",
                ItemDetailProperties = new[] { "DescriptionText" },
                AnnounceCurrentAfterActivate = true,
            };

            Assert.Empty(Problems(descriptor));
        }

        [Fact]
        public void AWellFormedPopupAndOverlayHaveNoProblems()
        {
            var popup = new ScreenDescriptor("Notice")
            {
                AnnounceProperties = new[] { "NoticeContentText" },
                ActivateMethod = "ExecuteCloseNotice",
                PopContextOnActivate = true,
            };
            var overlay = new ScreenDescriptor("Objective")
            {
                IsOverlay = true,
                ReannounceOnPropertyChange = new[] { "Text" },
                OverlayComposer = (vm, log) => "Objective.",
                OverlayModalProperty = "IsShown",
                OverlayActivateMethod = "ExecuteClose",
            };
            var companion = new ScreenDescriptor("Bar") { CompanionName = "Bar" };

            Assert.Empty(Problems(popup));
            Assert.Empty(Problems(overlay));
            Assert.Empty(Problems(companion));
        }

        [Fact]
        public void DetailPropertiesNeedASelectedProperty()
        {
            var descriptor = ListScreen();
            descriptor.ItemDetailProperties = new[] { "DescriptionText" };
            Assert.Contains(Problems(descriptor), p => p.Contains("ItemDetailProperties") && p.Contains("ItemSelectedProperty"));

            var withAList = ListScreen();
            withAList.ItemDetailList = ("Feats", "Description");
            Assert.Contains(Problems(withAList), p => p.Contains("ItemDetailList") && p.Contains("ItemSelectedProperty"));
        }

        [Fact]
        public void AnActivationPopupNeedsBothItsPropertyAndItsDescriptor()
        {
            var propertyOnly = ListScreen();
            propertyOnly.ActivationPopupProperty = "CardSelectionPopup";
            var descriptorOnly = ListScreen();
            descriptorOnly.ActivationPopupDescriptor = new ScreenDescriptor("Selection") { ListPropertyName = "Items", ItemTextProperty = "Title" };

            Assert.Contains(Problems(propertyOnly), p => p.Contains("ActivationPopupDescriptor"));
            Assert.Contains(Problems(descriptorOnly), p => p.Contains("ActivationPopupProperty"));
        }

        [Fact]
        public void BackNeedsACompanion_AndTheCompanionNeedsAMethod()
        {
            var methodOnly = ListScreen();
            methodOnly.BackMethod = "ExecuteBack";
            var companionOnly = ListScreen();
            companionOnly.BackCompanionName = "Bar";
            var enabledOnly = ListScreen();
            enabledOnly.BackEnabledProperty = "IsBackEnabled";

            Assert.Contains(Problems(methodOnly), p => p.Contains("BackCompanionName"));
            Assert.Contains(Problems(companionOnly), p => p.Contains("BackMethod"));
            Assert.Contains(Problems(enabledOnly), p => p.Contains("BackEnabledProperty"));
        }

        [Fact]
        public void OverlayOptionsBelongToOverlays()
        {
            var composerOnNonOverlay = new ScreenDescriptor("X") { OverlayComposer = (vm, log) => null };
            var modalHalf = new ScreenDescriptor("X") { IsOverlay = true, OverlayComposer = (vm, log) => null, OverlayModalProperty = "IsShown" };
            var mute = new ScreenDescriptor("X") { IsOverlay = true };
            var overlayWithList = new ScreenDescriptor("X") { IsOverlay = true, OverlayComposer = (vm, log) => null, ListPropertyName = "Items" };
            var auxiliaryOverlay = new ScreenDescriptor("X") { IsOverlay = true, SidePanelOf = "Menu", OverlayComposer = (vm, log) => null };
            var overlayWithSummary = new ScreenDescriptor("X") { IsOverlay = true, OverlayComposer = (vm, log) => null, ScreenSummary = (vm, log) => null };

            Assert.Contains(Problems(composerOnNonOverlay), p => p.Contains("IsOverlay"));
            Assert.Contains(Problems(modalHalf), p => p.Contains("OverlayActivateMethod"));
            Assert.Contains(Problems(mute), p => p.Contains("composer"));
            Assert.Contains(Problems(overlayWithList), p => p.Contains("ListPropertyName"));
            Assert.Contains(Problems(auxiliaryOverlay), p => p.Contains("SidePanelOf"));
            Assert.Contains(Problems(overlayWithSummary), p => p.Contains("ScreenSummary"));
        }

        [Fact]
        public void TabMethodsComeInPairs_AndExcludeTheOptionsHost()
        {
            var nextOnly = ListScreen();
            nextOnly.TabNextMethod = "SelectNextTab";
            var announceOnly = ListScreen();
            announceOnly.TabAnnounce = (vm, log) => "Body";
            var both = ListScreen();
            both.TabbedOptions = new TabbedOptionsDescriptor();
            both.TabNextMethod = "SelectNextTab";
            both.TabPreviousMethod = "SelectPreviousTab";

            Assert.Contains(Problems(nextOnly), p => p.Contains("TabPreviousMethod"));
            Assert.Contains(Problems(announceOnly), p => p.Contains("TabAnnounce"));
            Assert.Contains(Problems(both), p => p.Contains("TabbedOptions"));
        }

        /// <summary>The options host names the change that tells a turned tab itself (round 147): a second name beside it would be read by nobody.</summary>
        [Fact]
        public void AnOptionsHostNamesItsOwnTabChange()
        {
            var twice = new ScreenDescriptor("X")
            {
                TabbedOptions = new TabbedOptionsDescriptor(),
                TabAnnounce = (vm, log) => "Video",
                TabChangeProperty = "CategoryIndex",
            };

            Assert.Contains(Problems(twice), p => p.Contains("TabChangeProperty is dead beside TabbedOptions"));
        }

        /// <summary>Round 122: a function in place of the two methods, and a property that says the tab turned.</summary>
        [Fact]
        public void ATabFunctionStandsInForTheTwoMethods_AndATurnedTabNeedsItsWords()
        {
            var function = ListScreen();
            function.TabSwitch = (vm, log, direction) => true;
            function.TabAnnounce = (vm, log) => "Forge tab, 2 of 3";
            function.TabSound = (vm, log) => "event:/ui/crafting/craft_tab";
            function.TabChangeProperty = "MainActionText";
            function.TabShown = (vm, log) => { };
            var functionAndMethods = ListScreen();
            functionAndMethods.TabSwitch = (vm, log, direction) => true;
            functionAndMethods.TabNextMethod = "SelectNextTab";
            functionAndMethods.TabPreviousMethod = "SelectPreviousTab";
            var soundOnly = ListScreen();
            soundOnly.TabSound = (vm, log) => null;
            var changeWithoutWords = ListScreen();
            changeWithoutWords.TabSwitch = (vm, log, direction) => true;
            changeWithoutWords.TabChangeProperty = "MainActionText";
            var shownWithoutChange = ListScreen();
            shownWithoutChange.TabShown = (vm, log) => { };

            Assert.Empty(Problems(function));
            Assert.Contains(Problems(functionAndMethods), p => p.Contains("exclusive"));
            Assert.Contains(Problems(soundOnly), p => p.Contains("TabSound"));
            Assert.Contains(Problems(changeWithoutWords), p => p.Contains("TabAnnounce"));
            Assert.Contains(Problems(shownWithoutChange), p => p.Contains("TabShown"));
        }

        /// <summary>A turn sets the cursor on the tab row (rounds 122 and 146), so the tab that came up needs its words, however it is turned.</summary>
        [Fact]
        public void TabsNeedTheWordsOfTheTabThatCameUp()
        {
            var function = ListScreen();
            function.TabSwitch = (vm, log, direction) => true;
            var methods = ListScreen();
            methods.TabNextMethod = "SelectNextTab";
            methods.TabPreviousMethod = "SelectPreviousTab";
            var change = ListScreen();
            change.TabChangeProperty = "MainActionText";

            Assert.Contains("need TabAnnounce", Assert.Single(Problems(function)));
            Assert.Contains("need TabAnnounce", Assert.Single(Problems(methods)));
            Assert.Contains("need TabAnnounce", Assert.Single(Problems(change)));
        }

        [Fact]
        public void EchoModifiersNeedAnEchoProperty()
        {
            var descriptor = new ScreenDescriptor("Dialog") { TextEchoObfuscatedProperty = "IsInputObfuscated" };

            Assert.Contains(Problems(descriptor), p => p.Contains("TextEchoProperty"));
        }

        [Fact]
        public void AStandIn_IsValidatedLikeAnyOther_AndHasNoneItself()
        {
            static ScreenDescriptor With(ScreenDescriptor standIn) => new ScreenDescriptor("Dialog")
            {
                StandIns = new[] { ((Func<object, BannerlordAccess.Services.LogService, bool>)((vm, log) => true), standIn) },
            };

            Assert.Empty(Problems(With(new ScreenDescriptor("Console"))));
            Assert.Contains(
                Problems(With(new ScreenDescriptor("Console") { TextEchoObfuscatedProperty = "IsInputObfuscated" })),
                p => p.Contains("StandIns: ") && p.Contains("TextEchoProperty"));
            Assert.Contains(Problems(With(With(new ScreenDescriptor("Console")))), p => p.Contains("asked of the registered declaration alone"));
            ScreenDescriptor overlay = With(new ScreenDescriptor("Console"));
            overlay.IsOverlay = true;
            overlay.OverlayComposer = (vm, log) => "Objective.";
            overlay.ReannounceOnPropertyChange = new[] { "Text" };
            Assert.Contains(Problems(overlay), p => p.Contains("StandIns") && p.Contains("overlay"));
        }

        [Fact]
        public void AScreenWithItsOwnKeys_HasNothingThatTheScreensKeysWork()
        {
            var list = ListScreen();
            list.HasItsOwnKeys = true;
            var pressed = new ScreenDescriptor("Notice") { ActivateMethod = "ExecuteClose", HasItsOwnKeys = true };
            var overlay = new ScreenDescriptor("Hint") { IsOverlay = true, OverlayComposer = (vm, log) => "Hint.", HasItsOwnKeys = true };

            Assert.Empty(Problems(new ScreenDescriptor("Console") { HasItsOwnKeys = true, TextEchoProperty = "InputText" }));
            Assert.Contains(Problems(list), p => p.Contains("HasItsOwnKeys"));
            Assert.Contains(Problems(pressed), p => p.Contains("HasItsOwnKeys"));
            Assert.Contains(Problems(overlay), p => p.Contains("HasItsOwnKeys"));
        }

        [Fact]
        public void APopupThatSaysWhatItsCloseLeft_HasNoOtherCloseWords()
        {
            var closedText = ListScreen();
            closedText.PopupClosedText = (vm, log) => "Dagger";
            var both = ListScreen();
            both.PopupClosedText = (vm, log) => "Dagger";
            both.PopupCanceledAnnouncement = "Canceled.";
            var silentMove = ListScreen();
            silentMove.PopupClosedRow = "work";

            Assert.Empty(Problems(closedText));
            Assert.Contains(Problems(both), p => p.Contains("PopupClosedText"));
            Assert.Contains(Problems(silentMove), p => p.Contains("PopupClosedRow"));
        }

        /// <summary>The row a screen begins at is told by its identity, which only a hand-built list gives its rows.</summary>
        [Fact]
        public void ARowToBeginAt_NeedsAListOfTheScreensOwn()
        {
            var built = new ScreenDescriptor("X") { CustomListSource = (vm, log) => null, RowToBeginAt = (vm, log) => null };
            var declared = ListScreen();
            declared.RowToBeginAt = (vm, log) => null;

            Assert.Empty(Problems(built));
            Assert.Contains(Problems(declared), p => p.Contains("RowToBeginAt"));
        }

        [Fact]
        public void APopupsListSource_IsItsOnlyList()
        {
            var popup = new ScreenDescriptor("X") { PopupListSource = (vm, opener, log) => null, EnterPressesMainRow = true };
            var both = ListScreen();
            both.PopupListSource = (vm, opener, log) => null;

            Assert.Empty(Problems(popup));
            Assert.Contains(Problems(both), p => p.Contains("PopupListSource"));
        }

        /// <summary>Round 122: a window whose Enter presses its main row has a list of its own making, and its Enter is the mod's.</summary>
        [Fact]
        public void EnterForTheMainRow_NeedsTheModsEnterAndAHandBuiltList()
        {
            var result = new ScreenDescriptor("X") { CustomListSource = (vm, log) => null, EnterPressesMainRow = true };
            var gamesEnter = new ScreenDescriptor("X")
            {
                CustomListSource = (vm, log) => null,
                EnterPressesMainRow = true,
                SuppressEnterActivation = true,
            };
            var declaredList = ListScreen();
            declaredList.EnterPressesMainRow = true;

            Assert.Empty(Problems(result));
            Assert.Contains(Problems(gamesEnter), p => p.Contains("SuppressEnterActivation"));
            Assert.Contains(Problems(declaredList), p => p.Contains("CustomListSource"));
        }

        /// <summary>
        /// Round 153: a screen with a main row has a list of its own making, whose rows can be
        /// marked. A window whose Enter presses its main row has one without saying so.
        /// </summary>
        [Fact]
        public void AMainRow_NeedsAHandBuiltList_AndEnterForItSaysThereIsOne()
        {
            var smithy = new ScreenDescriptor("X") { CustomListSource = (vm, log) => null, HasMainRow = true };
            var popup = new ScreenDescriptor("X") { PopupListSource = (vm, opener, log) => null, HasMainRow = true };
            var declaredList = ListScreen();
            declaredList.HasMainRow = true;
            var result = new ScreenDescriptor("X") { CustomListSource = (vm, log) => null, EnterPressesMainRow = true };

            Assert.Empty(Problems(smithy));
            Assert.Empty(Problems(popup));
            Assert.Contains(Problems(declaredList), p => p.Contains("HasMainRow"));
            Assert.True(result.HasMainRow);
            Assert.False(ListScreen().HasMainRow);
        }

        /// <summary>
        /// Round 147: where Ctrl plus Space moves a whole stack there are rows to move, and the
        /// second action is left with one key, the letter, which the game must not have.
        /// </summary>
        [Fact]
        public void AStackThatCtrlSpaceMoves_NeedsAList_AndLeavesTheSecondActionItsLetter()
        {
            ScreenDescriptor list = ListScreen();
            list.CtrlSpaceMovesTheStack = true;
            ScreenDescriptor withoutTheLetter = ListScreen();
            withoutTheLetter.CtrlSpaceMovesTheStack = true;
            withoutTheLetter.SuppressBareAlternateAction = true;
            var withoutAList = new ScreenDescriptor("X") { CtrlSpaceMovesTheStack = true };

            Assert.Empty(Problems(list));
            Assert.Contains(
                Problems(withoutTheLetter), p => p.Contains("CtrlSpaceMovesTheStack") && p.Contains("SuppressBareAlternateAction"));
            Assert.Contains(Problems(withoutAList), p => p.Contains("has no list"));
        }

        /// <summary>
        /// Round 147: the Done button is what the game's own Enter presses. Where Enter is the
        /// mod's there is none to speak of, and an overlay and a companion have no Enter.
        /// </summary>
        [Fact]
        public void ADoneButton_NeedsTheGamesEnter()
        {
            ScreenDescriptor game = ListScreen();
            game.SuppressEnterActivation = true;
            game.DoneButton = new DoneButton { EnabledProperty = "IsDoneEnabled" };
            ScreenDescriptor mod = ListScreen();
            mod.DoneButton = new DoneButton { EnabledProperty = "IsDoneEnabled" };
            var overlay = new ScreenDescriptor("X")
            {
                IsOverlay = true,
                OverlayComposer = (vm, log) => null,
                SuppressEnterActivation = true,
                DoneButton = new DoneButton { EnabledProperty = "IsDoneEnabled" },
            };
            var companion = new ScreenDescriptor("Bar")
            {
                CompanionName = "Bar", DoneButton = new DoneButton { EnabledProperty = "IsDoneEnabled" },
            };

            Assert.Empty(Problems(game));
            Assert.Contains(Problems(mod), p => p.Contains("DoneButton") && p.Contains("SuppressEnterActivation"));
            Assert.Contains(Problems(overlay), p => p.Contains("DoneButton") && p.Contains("overlay"));
            Assert.Contains(Problems(companion), p => p.Contains("CompanionName"));
        }

        /// <summary>
        /// Round 147: what one of the game's methods moved is said over the screen it belongs to.
        /// An overlay and a companion are none, and of two watches on one method only the first
        /// would ever be asked.
        /// </summary>
        [Fact]
        public void ABulkMove_NeedsAScreen_AndIsDeclaredOnce()
        {
            var giveAll = new BulkMove("ExecuteGiveAll", (viewModel, log) => () => "All given.");
            ScreenDescriptor screen = ListScreen();
            screen.BulkMoves = new[] { giveAll };
            ScreenDescriptor twice = ListScreen();
            twice.BulkMoves = new[] { giveAll, giveAll };
            var overlay = new ScreenDescriptor("X")
            {
                IsOverlay = true, OverlayComposer = (vm, log) => null, BulkMoves = new[] { giveAll },
            };
            var companion = new ScreenDescriptor("Bar") { CompanionName = "Bar", BulkMoves = new[] { giveAll } };

            Assert.Empty(Problems(screen));
            Assert.Contains(Problems(twice), p => p.Contains("BulkMoves") && p.Contains("ExecuteGiveAll"));
            Assert.Contains(Problems(overlay), p => p.Contains("BulkMoves") && p.Contains("overlay"));
            Assert.Contains(Problems(companion), p => p.Contains("CompanionName"));
        }

        /// <summary>The game says it one way or the other: that the button can be pressed, or that it cannot.</summary>
        [Fact]
        public void ADoneButton_HasOneFlag()
        {
            ScreenDescriptor screen = ListScreen();
            screen.SuppressEnterActivation = true;

            screen.DoneButton = new DoneButton();
            Assert.Contains(Problems(screen), p => p.Contains("EnabledProperty") && p.Contains("DisabledProperty"));

            screen.DoneButton = new DoneButton { EnabledProperty = "IsDoneEnabled", DisabledProperty = "IsDoneDisabled" };
            Assert.Contains(Problems(screen), p => p.Contains("EnabledProperty") && p.Contains("DisabledProperty"));

            screen.DoneButton = new DoneButton { DisabledProperty = "IsDoneDisabled" };
            Assert.Empty(Problems(screen));
        }

        [Fact]
        public void ContradictoryPairsAreRefused()
        {
            var twoActivations = ListScreen();
            twoActivations.ItemActivateMethod = "Execute";
            twoActivations.ItemActivateToggleProperty = "IsSelected";
            var twoSources = ListScreen();
            twoSources.CustomListSource = (vm, log) => null;
            var twoFlags = ListScreen();
            twoFlags.ItemDisabledProperty = "IsDisabled";
            twoFlags.ItemEnabledProperty = "IsEnabled";
            var twoHints = ListScreen();
            twoHints.AttachHint = "Fixed.";
            twoHints.DynamicAttachHint = (vm, log) => "Live.";

            Assert.Contains(Problems(twoActivations), p => p.Contains("ItemActivateToggleProperty"));
            Assert.Contains(Problems(twoSources), p => p.Contains("CustomListSource"));
            Assert.Contains(Problems(twoFlags), p => p.Contains("ItemEnabledProperty"));
            Assert.Contains(Problems(twoHints), p => p.Contains("DynamicAttachHint"));
        }

        /// <summary>Round 155: a hint in parts is the screen's one hint, and its parts matter only where the game changes the screen in place.</summary>
        [Fact]
        public void AHintInPartsNeedsAChangeInPlace_AndIsTheOnlyHint()
        {
            ScreenDescriptor screen = ListScreen();
            screen.AttachHintParts = (vm, log) => new[] { "Up and down browse." };
            screen.ReannounceOnPropertyChange = new[] { "Title" };
            Assert.Empty(Problems(screen));

            screen.AttachHint = "Fixed.";
            Assert.Contains(Problems(screen), p => p.Contains("AttachHintParts") && p.Contains("AttachHint "));

            screen.AttachHint = null;
            screen.DynamicAttachHint = (vm, log) => "Live.";
            Assert.Contains(Problems(screen), p => p.Contains("AttachHintParts") && p.Contains("DynamicAttachHint"));

            screen.DynamicAttachHint = null;
            screen.ReannounceOnPropertyChange = new string[0];
            Assert.Contains(Problems(screen), p => p.Contains("AttachHintParts") && p.Contains("ReannounceOnPropertyChange"));

            screen.ReannounceOnPropertyChange = new[] { "Title" };
            screen.ReannounceRestartsScreen = true;
            Assert.Contains(Problems(screen), p => p.Contains("AttachHintParts") && p.Contains("ReannounceRestartsScreen"));
        }

        /// <summary>Round 158: a row can only go from a list.</summary>
        [Fact]
        public void GoingOnFromARowThatWentNeedsAList()
        {
            var without = new ScreenDescriptor("X") { GoesOnWhenItsRowGoes = true };
            ScreenDescriptor with = ListScreen();
            with.GoesOnWhenItsRowGoes = true;

            Assert.Contains(Problems(without), p => p.Contains("GoesOnWhenItsRowGoes"));
            Assert.Empty(Problems(with));
        }

        /// <summary>Round 158: the list behind the panels is the screen's, and the panels stand beside that screen.</summary>
        [Fact]
        public void AFurtherListBelongsToAScreen_AndNotToItsPanelOrToAnOverlay()
        {
            var further = new FurtherList(() => "notices", () => { });
            ScreenDescriptor panel = ListScreen();
            panel.SidePanelOf = "Menu";
            panel.FurtherList = further;
            var overlay = new ScreenDescriptor("X") { IsOverlay = true, OverlayComposer = (vm, log) => null, FurtherList = further };
            ScreenDescriptor screen = ListScreen();
            screen.FurtherList = further;

            Assert.Contains(Problems(panel), p => p.Contains("FurtherList"));
            Assert.Contains(Problems(overlay), p => p.Contains("FurtherList"));
            Assert.Empty(Problems(screen));
        }

        /// <summary>
        /// Round 158: the turn to the map is the screen's too. What is said on the map, and what the
        /// game's time keys do there, depends on whether the game runs time in the screen, so the
        /// screen has to tell (round 159). And it has to tell what it shows: the turn ends with that.
        /// </summary>
        [Fact]
        public void ATurnToTheMapBelongsToAScreenThatTellsWhetherTimeRuns()
        {
            var toTheMap = new MapTurn((vm, log) => null, _ => "Map.", () => "On the map.", (vm, log) => null);
            ScreenDescriptor AMenu()
            {
                ScreenDescriptor menu = ListScreen();
                menu.MapTurn = toTheMap;
                menu.GameTimeKeys = (vm, log) => false;
                menu.Shows = (vm, log) => "a menu";
                return menu;
            }

            ScreenDescriptor panel = AMenu();
            panel.SidePanelOf = "Menu";
            ScreenDescriptor tellsNothingOfTime = AMenu();
            tellsNothingOfTime.GameTimeKeys = null;
            ScreenDescriptor tellsNotWhatItShows = AMenu();
            tellsNotWhatItShows.Shows = null;
            var overlay = new ScreenDescriptor("X") { IsOverlay = true, OverlayComposer = (vm, log) => null, MapTurn = toTheMap };
            var companion = new ScreenDescriptor("X") { CompanionName = "Bar", MapTurn = toTheMap };

            Assert.Contains(Problems(panel), p => p.Contains("MapTurn is the screen's"));
            Assert.Contains(Problems(overlay), p => p.Contains("MapTurn is the screen's"));
            Assert.Contains(Problems(tellsNothingOfTime), p => p.Contains("MapTurn") && p.Contains("GameTimeKeys"));
            Assert.Contains(Problems(tellsNotWhatItShows), p => p.Contains("MapTurn") && p.Contains("needs Shows"));
            Assert.Contains(Problems(companion), p => p.Contains("CompanionName"));
            Assert.Empty(Problems(AMenu()));
        }

        /// <summary>
        /// Round 163: what a screen shows tells one of its lists from the next, and what a turn to the
        /// map began in. A list built by hand names its own (ListSource.WhichList), so on such a screen
        /// without a turn nobody would ask.
        /// </summary>
        [Fact]
        public void WhatAScreenShows_IsAskedOfAListByName_OrOfATurnToTheMap()
        {
            ScreenDescriptor byName = ListScreen();
            byName.Shows = (vm, log) => "a menu";
            var byHand = new ScreenDescriptor("X") { CustomListSource = (vm, log) => null, Shows = (vm, log) => "a menu" };

            Assert.Empty(Problems(byName));
            Assert.Contains(Problems(byHand), p => p.Contains("Shows") && p.Contains("ListPropertyName"));

            byHand.GameTimeKeys = (vm, log) => false;
            byHand.MapTurn = new MapTurn((vm, log) => null, _ => "Map.", () => "On the map.", (vm, log) => null);
            Assert.Empty(Problems(byHand));
        }

        /// <summary>Round 163: who an item is, is asked by the cursor of a list by name.</summary>
        [Fact]
        public void WhoAnItemIs_IsAskedWhereThereIsAList()
        {
            ScreenDescriptor list = ListScreen();
            list.ItemIdentity = (item, log) => item;
            var noList = new ScreenDescriptor("X") { ItemIdentity = (item, log) => item };

            Assert.Empty(Problems(list));
            Assert.Contains(Problems(noList), p => p.Contains("no list"));
        }

        /// <summary>Round 163: a row of the mod's own stands behind the list of a screen, and nowhere else is it put there.</summary>
        [Fact]
        public void AnAddedRowBelongsBehindTheListOfAScreen()
        {
            ScreenDescriptor With(ScreenDescriptor screen)
            {
                screen.AddedRow = new AddedRow((vm, log) => "Siege engines", () => { });
                return screen;
            }

            ScreenDescriptor drills = With(ListScreen());
            drills.AdjustRebuildsList = true;
            ScreenDescriptor turns = With(ListScreen());
            turns.ActivateRebuildsList = true;
            ScreenDescriptor opens = ListScreen();
            opens.ActivationPopupProperty = "Popup";
            opens.ActivationPopupDescriptor = With(ListScreen());
            var overlay = new ScreenDescriptor("X") { IsOverlay = true, OverlayComposer = (vm, log) => null };
            ScreenDescriptor tabs = With(ListScreen());
            tabs.TabbedOptions = new TabbedOptionsDescriptor();

            foreach (ScreenDescriptor descriptor in new[] { drills, turns, opens, tabs, With(overlay), With(new ScreenDescriptor("X")) })
            {
                Assert.Contains(Problems(descriptor), p => p.Contains("AddedRow"));
            }

            Assert.Contains(Problems(With(new ScreenDescriptor("X") { CompanionName = "Bar" })), p => p.Contains("CompanionName"));
            Assert.Empty(Problems(With(ListScreen())));
            Assert.Empty(Problems(With(new ScreenDescriptor("X") { CustomListSource = (vm, log) => null })));
        }

        [Fact]
        public void ItemOptionsNeedAList()
        {
            var textOnly = new ScreenDescriptor("X") { ItemTextProperty = "Name" };
            var digits = new ScreenDescriptor("X") { DigitItemActivation = true };
            var right = new ScreenDescriptor("X") { RightActivatesItem = true };
            var focus = new ScreenDescriptor("X") { ItemFocusMethod = "ExecuteSelection" };
            var inspect = new ScreenDescriptor("X") { ItemInspect = (item, log) => null };
            var reread = new ScreenDescriptor("X") { AnnounceCurrentAfterActivate = true };
            var rebuild = new ScreenDescriptor("X") { ActivateRebuildsList = true };

            foreach (ScreenDescriptor descriptor in new[] { textOnly, digits, right, focus, inspect, reread, rebuild })
            {
                Assert.Contains(Problems(descriptor), p => p.Contains("no list"));
            }
        }

        [Fact]
        public void ListsSatisfyTheItemOptions_ThroughEveryListShape()
        {
            var custom = new ScreenDescriptor("X") { CustomListSource = (vm, log) => null, ItemFocusMethod = "OnSelect" };
            var companions = new ScreenDescriptor("X")
            {
                CompanionListEntries = new[] { ("Forward", "Bar", "ExecuteForward", (string?)"IsForwardEnabled") },
                RightActivatesItem = true,
            };
            var tabbed = new ScreenDescriptor("X") { TabbedOptions = new TabbedOptionsDescriptor(), AnnounceCurrentAfterActivate = true };

            Assert.Empty(Problems(custom));
            Assert.Empty(Problems(companions));
            Assert.Empty(Problems(tabbed));
        }

        [Fact]
        public void ScreenLevelActivationAndListsAreExclusive()
        {
            var popWithoutMethod = new ScreenDescriptor("X") { PopContextOnActivate = true };
            var methodWithList = ListScreen();
            methodWithList.ActivateMethod = "ExecuteClose";

            Assert.Contains(Problems(popWithoutMethod), p => p.Contains("ActivateMethod"));
            Assert.Contains(Problems(methodWithList), p => p.Contains("ActivateMethod"));
        }

        /// <summary>Round 155: an overlay and a companion are never open in the sense that the scene's Escape asks for.</summary>
        [Fact]
        public void OnlyAScreenKeepsEscapeFromTheScene()
        {
            ScreenDescriptor screen = ListScreen();
            screen.KeepsEscapeFromTheScene = true;
            var overlay = new ScreenDescriptor("X") { IsOverlay = true, OverlayComposer = (vm, log) => null, KeepsEscapeFromTheScene = true };
            var companion = new ScreenDescriptor("Bar") { CompanionName = "Bar", KeepsEscapeFromTheScene = true };

            Assert.Empty(Problems(screen));
            Assert.Contains(Problems(overlay), p => p.Contains("KeepsEscapeFromTheScene") && p.Contains("overlay"));
            Assert.Contains(Problems(companion), p => p.Contains("CompanionName"));
        }

        /// <summary>Round 160: Escape is asked of the screen in front, and held for what the catalog registers.</summary>
        [Fact]
        public void OnlyARegisteredScreenHasAnEscapeOfItsOwn_AndItNamesWhereTheGameHearsTheKey()
        {
            ScreenEscape Declines() => new ScreenEscape("ExecuteDecline") { HeardIn = new[] { ("A.View", "HandleInput") } };
            ScreenDescriptor screen = ListScreen();
            screen.Escape = Declines();
            ScreenDescriptor unheard = ListScreen();
            unheard.Escape = new ScreenEscape("ExecuteDecline");
            ScreenDescriptor withAPopup = ListScreen();
            withAPopup.AutoPopups = new[] { ("Popup", "IsShown", new ScreenDescriptor("Popup") { Escape = Declines() }) };
            var overlay = new ScreenDescriptor("X") { IsOverlay = true, OverlayComposer = (vm, log) => null, Escape = Declines() };
            var companion = new ScreenDescriptor("Bar") { CompanionName = "Bar", Escape = Declines() };
            var withItsOwnKeys = new ScreenDescriptor("X") { HasItsOwnKeys = true, Escape = Declines() };

            Assert.Empty(Problems(screen));
            Assert.Contains(Problems(withItsOwnKeys), p => p.Contains("Escape") && p.Contains("HasItsOwnKeys"));
            Assert.Contains(Problems(unheard), p => p.Contains("HeardIn"));
            Assert.Contains(Problems(withAPopup), p => p.Contains("Escape") && p.Contains("registered"));
            Assert.Contains(Problems(overlay), p => p.Contains("Escape") && p.Contains("overlay"));
            Assert.Contains(Problems(companion), p => p.Contains("CompanionName"));
        }

        [Fact]
        public void ACompanionCarriesNothingElse()
        {
            var descriptor = new ScreenDescriptor("Bar") { CompanionName = "Bar", AttachHint = "Never spoken." };
            var withKeys = new ScreenDescriptor("Bar") { CompanionName = "Bar", HasItsOwnKeys = true };
            var withAStandIn = new ScreenDescriptor("Bar")
            {
                CompanionName = "Bar",
                StandIns = new[] { ((Func<object, BannerlordAccess.Services.LogService, bool>)((vm, log) => true), new ScreenDescriptor("Console")) },
            };

            Assert.Contains(Problems(descriptor), p => p.Contains("CompanionName"));
            Assert.Contains(Problems(withKeys), p => p.Contains("CompanionName"));
            Assert.Contains(Problems(withAStandIn), p => p.Contains("CompanionName"));
        }

        [Fact]
        public void ChildRoutingNeedsAConsumer()
        {
            var descriptor = ListScreen();
            descriptor.ChildViewModelProperties = new[] { "DialogController" };

            Assert.Contains(Problems(descriptor), p => p.Contains("ChildViewModelProperties"));

            descriptor.ReannounceOnPropertyChange = new[] { "DialogText" };
            Assert.Empty(Problems(descriptor));
        }

        /// <summary>
        /// A popup that shows by a flag of its own raises that change on itself alone. Without a route
        /// to the screen it would open for the eye and stay silent (round 165, found by taking the
        /// party screen's route away on purpose). A flag on the screen needs none.
        /// </summary>
        [Fact]
        public void APopupWithAFlagOfItsOwn_NeedsARouteToTheScreen()
        {
            ScreenDescriptor screen = ListScreen();
            screen.AutoPopups = new[] { ("Popup", "IsOpen", new ScreenDescriptor("Popup")) };
            Assert.Contains(Problems(screen), p => p.Contains("'Popup'") && p.Contains("ChildViewModelProperties"));

            screen.ChildViewModelProperties = new[] { "Popup" };
            Assert.Empty(Problems(screen));

            ScreenDescriptor town = ListScreen();
            town.AutoPopups = new[] { ("Popup", "IsChoosing", new ScreenDescriptor("Popup") { PopupFlagOnHost = true }) };
            Assert.Empty(Problems(town));
        }

        [Fact]
        public void RoutedChildChanges_AreConsumedByAnOverlaySession()
        {
            // The order panel's transfer popup raises its flag on a child view model (round 111).
            var overlay = new ScreenDescriptor("Orders")
            {
                IsOverlay = true,
                ChildViewModelProperties = new[] { "TroopController" },
                OverlaySession = ("TroopController.IsTransferActive", new ScreenDescriptor("Transfer troops") { AttachHint = "Choose." }),
            };

            Assert.DoesNotContain(Problems(overlay), p => p.Contains("ChildViewModelProperties"));
        }

        [Fact]
        public void RestartingOnAChangeNeedsDeclaredChanges()
        {
            var descriptor = ListScreen();
            descriptor.ReannounceRestartsScreen = true;

            Assert.Contains(Problems(descriptor), p => p.Contains("ReannounceRestartsScreen"));

            descriptor.ReannounceOnPropertyChange = new[] { "IsASOShown" };
            Assert.Empty(Problems(descriptor));
        }

        [Fact]
        public void RestartingTheListOnAChangeNeedsDeclaredChangesAndAList_AndIsPartOfRestartingTheScreen()
        {
            var descriptor = ListScreen();
            descriptor.ReannounceRestartsList = true;
            Assert.Contains(Problems(descriptor), p => p.Contains("ReannounceRestartsList") && p.Contains("ReannounceOnPropertyChange"));

            descriptor.ReannounceOnPropertyChange = new[] { "Title" };
            Assert.Empty(Problems(descriptor));

            descriptor.ReannounceRestartsScreen = true;
            Assert.Contains(Problems(descriptor), p => p.Contains("ReannounceRestartsList") && p.Contains("ReannounceRestartsScreen"));

            var withoutAList = new ScreenDescriptor("Page")
            {
                ReannounceOnPropertyChange = new[] { "Title" },
                ReannounceRestartsList = true,
            };
            Assert.Contains(Problems(withoutAList), p => p.Contains("ReannounceRestartsList") && p.Contains("list"));
        }

        [Fact]
        public void OmittingTheNameOnChangesNeedsDeclaredChanges_AndContradictsARestart()
        {
            var descriptor = ListScreen();
            descriptor.ScreenNameSpeech = ScreenNameSpeech.NotOnChanges;

            Assert.Contains(Problems(descriptor), p => p.Contains("ScreenNameSpeech"));

            descriptor.ReannounceOnPropertyChange = new[] { "TurnOwnerText" };
            Assert.Empty(Problems(descriptor));

            // A restart re-announces the whole screen as at attach, name included.
            descriptor.ReannounceRestartsScreen = true;
            Assert.Contains(Problems(descriptor), p => p.Contains("ScreenNameSpeech"));
        }

        [Fact]
        public void SpeakingTheNameOnlyOnOpening_ContradictsARestart()
        {
            var descriptor = ListScreen();
            descriptor.ScreenNameSpeech = ScreenNameSpeech.OnOpenOnly;
            Assert.Empty(Problems(descriptor)); // re-reads drop the name too, changes or not

            descriptor.ReannounceOnPropertyChange = new[] { "DialogText" };
            descriptor.ReannounceRestartsScreen = true;
            Assert.Contains(Problems(descriptor), p => p.Contains("ScreenNameSpeech"));
        }

        [Fact]
        public void AnIntroductionThatWaitsForContent_NeedsDeclaredChangesAndContent_AndContradictsARestart()
        {
            var descriptor = ListScreen();
            descriptor.IntroductionWaitsForContent = true;
            Assert.Contains(Problems(descriptor), p => p.Contains("IntroductionWaitsForContent"));

            descriptor.ReannounceOnPropertyChange = new[] { "DialogText" };
            Assert.Contains(Problems(descriptor), p => p.Contains("IntroductionWaitsForContent")); // no content declared

            descriptor.AnnounceProperties = new[] { "DialogText" };
            Assert.Empty(Problems(descriptor));

            descriptor.ReannounceRestartsScreen = true;
            Assert.Contains(Problems(descriptor), p => p.Contains("IntroductionWaitsForContent"));
        }

        [Fact]
        public void APopupsConfirmedAnnouncement_NeedsEnterLeftToTheGame()
        {
            var descriptor = ListScreen();
            descriptor.PopupConfirmedAnnouncement = "Done.";
            Assert.Contains(Problems(descriptor), p => p.Contains("PopupConfirmedAnnouncement"));

            descriptor.SuppressEnterActivation = true;
            Assert.Empty(Problems(descriptor));

            descriptor.PopupCanceledAnnouncement = "Canceled.";
            Assert.Empty(Problems(descriptor)); // Escape is always the game's
        }

        /// <summary>
        /// Round 96: an overlay session is the screen an overlay becomes while one of its
        /// flags is up (the game's event log, opened in full), so it belongs to an
        /// overlay, is validated like any screen, and lets the overlay itself go without
        /// a composer.
        /// </summary>
        [Fact]
        public void AnOverlaySessionBelongsToAnOverlay_AndIsValidatedItself()
        {
            var session = new ScreenDescriptor("Event log") { SessionClosedAnnouncement = "Event log closed." };
            var overlay = new ScreenDescriptor("Chat log")
            {
                IsOverlay = true,
                OverlaySession = ("IsInspectingMessages", session),
            };
            Assert.Empty(Problems(overlay));

            var notAnOverlay = ListScreen();
            notAnOverlay.OverlaySession = ("IsInspectingMessages", session);
            Assert.Contains(Problems(notAnOverlay), p => p.Contains("OverlaySession"));

            var broken = new ScreenDescriptor("Chat log")
            {
                IsOverlay = true,
                OverlaySession = ("IsInspectingMessages", new ScreenDescriptor("Event log") { ItemTextProperty = "ChatLine" }),
            };
            Assert.Contains(Problems(broken), p => p.StartsWith("OverlaySession: "));
        }

        [Fact]
        public void ASessionCloseLineBelongsToTheSessionsOwnDescriptor()
        {
            var overlay = new ScreenDescriptor("Hint") { IsOverlay = true, OverlayComposer = (vm, log) => "Hint." };
            overlay.SessionClosedAnnouncement = "Closed.";
            Assert.Contains(Problems(overlay), p => p.Contains("SessionClosedAnnouncement"));
        }

        /// <summary>
        /// Round 94: a screen without a spoken name is named by its own text, so it must
        /// declare some; and message muting belongs to the screens on the stack.
        /// </summary>
        [Fact]
        public void AScreenWithoutASpokenName_NeedsTextOfItsOwn()
        {
            var descriptor = ListScreen();
            descriptor.ScreenNameSpeech = ScreenNameSpeech.Never;
            descriptor.AnnounceLead = (vm, log) => "Opponent moved.";
            Assert.Contains(Problems(descriptor), p => p.Contains("AnnounceLead"));
            descriptor.AnnounceLead = null;
            descriptor.AnnounceProperties = new string[0];
            Assert.Contains(Problems(descriptor), p => p.Contains("ScreenNameSpeech.Never"));

            descriptor.AnnounceProperties = new[] { "TitleText" };
            Assert.Empty(Problems(descriptor));
        }

        /// <summary>The name inside is for a page of something that stays while its pages change: the bar tells that it does.</summary>
        [Fact]
        public void ANameForInside_NeedsTheBarOfWhatThePageBelongsTo()
        {
            var descriptor = ListScreen();
            descriptor.ScreenNameInside = "Hero";
            Assert.Contains(Problems(descriptor), p => p.Contains("ScreenNameInside"));

            descriptor.BackCompanionName = "EncyclopediaBar";
            descriptor.BackMethod = "ExecuteBack";
            Assert.Empty(Problems(descriptor));

            // With no name of its own, such a page is named by its text, and there has to be one.
            descriptor.ScreenNameInside = string.Empty;
            Assert.Contains(Problems(descriptor), p => p.Contains("ScreenNameInside"));
            descriptor.AnnounceBody = (viewModel, log) => "Settlements";
            Assert.Empty(Problems(descriptor));

            // A screen that says its name only at times has its own rule for a re-read.
            descriptor.ScreenNameSpeech = ScreenNameSpeech.OnOpenOnly;
            Assert.Contains(Problems(descriptor), p => p.Contains("ScreenNameInside"));
        }

        [Fact]
        public void MessageMutingBelongsToStackedScreens()
        {
            var overlay = new ScreenDescriptor("Hint")
            {
                IsOverlay = true,
                OverlayComposer = (viewModel, log) => null,
                MutedMessageTextIds = new[] { "str_boardgame_move_piece_player" },
            };
            Assert.Contains(Problems(overlay), p => p.Contains("MutedMessageTextIds"));

            var screen = ListScreen();
            screen.MutedMessageTextIds = new[] { "str_boardgame_move_piece_player" };
            Assert.Empty(Problems(screen));
        }

        /// <summary>
        /// Round 159: the buttons of a story notice belong to an overlay that Enter closes, and
        /// begin anew with each notice, which only the change of its flag tells. Escape has one of
        /// them, and no two are found by the same Id.
        /// </summary>
        [Fact]
        public void AQuestionWithButtonsNeedsAnOverlayThatEnterCloses_AndOneButtonForEscape()
        {
            StoryNoticeQuestion.Button Button(string id, bool isEscapes = false) =>
                new StoryNoticeQuestion.Button(id, "IsButtonShown", "Label", "Note", "ExecuteProcess", isEscapes: isEscapes);
            StoryNoticeQuestion Question(params StoryNoticeQuestion.Button[] buttons) =>
                new StoryNoticeQuestion("Title", "Description", "AnsweredTitle", "Scene", buttons);
            ScreenDescriptor Notice(StoryNoticeQuestion question, params string[] changes) => new ScreenDescriptor("Notice")
            {
                IsOverlay = true,
                ReannounceOnPropertyChange = changes,
                OverlayComposer = (vm, log) => null,
                OverlayModalProperty = "IsShown",
                OverlayActivateMethod = "ExecuteClose",
                OverlayQuestion = question,
            };
            StoryNoticeQuestion sound = Question(Button("No", isEscapes: true), Button("Yes"));
            Assert.Empty(Problems(Notice(sound, "IsShown")));

            ScreenDescriptor screen = ListScreen();
            ScreenDescriptor thatIsNotUp = Notice(sound, "IsShown");
            ScreenDescriptor thatNothingCloses = Notice(sound, "IsShown");
            screen.OverlayQuestion = sound;
            thatIsNotUp.OverlayModalProperty = null;
            thatNothingCloses.OverlayActivateMethod = null;
            Assert.All(
                new[] { screen, thatIsNotUp, thatNothingCloses },
                notice => Assert.Contains(Problems(notice), p => p.Contains("OverlayQuestion needs an overlay that Enter closes")));
            Assert.Contains(Problems(Notice(sound, "TitleText")), p => p.Contains("OverlayQuestion") && p.Contains("ReannounceOnPropertyChange"));
            Assert.Contains(Problems(Notice(Question(), "IsShown")), p => p.Contains("OverlayQuestion needs a button"));
            Assert.Contains(
                Problems(Notice(Question(Button("No", isEscapes: true), Button("Yes", isEscapes: true)), "IsShown")), p => p.Contains("Escape"));
            Assert.Contains(Problems(Notice(Question(Button("Yes"), Button("Yes")), "IsShown")), p => p.Contains("'Yes' twice"));
            Assert.Contains(
                Problems(new ScreenDescriptor("Bar") { CompanionName = "Bar", OverlayQuestion = sound }), p => p.Contains("CompanionName"));
        }

        [Fact]
        public void QuietOnRepeatIsAnOverlayOption()
        {
            var descriptor = ListScreen();
            descriptor.OverlayQuietOnRepeat = true;

            Assert.Contains(Problems(descriptor), p => p.Contains("OverlayQuietOnRepeat"));
        }

        [Fact]
        public void ALineOfTheMomentIsAnOverlayOption()
        {
            var descriptor = ListScreen();
            descriptor.OverlayNotSaidAgain = true;

            Assert.Contains(Problems(descriptor), p => p.Contains("OverlayNotSaidAgain"));
        }

        [Fact]
        public void TheFlagOfAPanelThatComesAndGoesIsAnOverlayOption_AndOneOfTheChangesItSpeaksOn()
        {
            ScreenDescriptor Board(params string[] changes) => new ScreenDescriptor("Board")
            {
                IsOverlay = true,
                ReannounceOnPropertyChange = changes,
                OverlayShownProperty = "IsShown",
                OverlayComposer = (viewModel, log) => null,
            };
            Assert.Empty(Problems(Board("IsOver", "IsShown")));
            Assert.Contains(
                Problems(Board("IsOver")), p => p.Contains("OverlayShownProperty") && p.Contains("ReannounceOnPropertyChange"));

            ScreenDescriptor screen = ListScreen();
            screen.ReannounceOnPropertyChange = new[] { "IsShown" };
            screen.OverlayShownProperty = "IsShown";
            Assert.Contains(Problems(screen), p => p.Contains("OverlayShownProperty needs IsOverlay"));
        }

        [Fact]
        public void TheFlagUnderWhichAScreenIsShownIsAScreensOption()
        {
            ScreenDescriptor screen = ListScreen();
            screen.ShownProperty = "IsEnabled";
            Assert.Empty(Problems(screen));

            var overlay = new ScreenDescriptor("Panel")
            {
                IsOverlay = true,
                OverlayComposer = (viewModel, log) => null,
                ShownProperty = "IsEnabled",
            };
            Assert.Contains(Problems(overlay), p => p.Contains("ShownProperty") && p.Contains("OverlayShownProperty"));

            var companion = new ScreenDescriptor("Bar") { CompanionName = "Bar", ShownProperty = "IsEnabled" };
            Assert.Contains(Problems(companion), p => p.Contains("CompanionName"));
        }

        [Fact]
        public void NestedPopupDescriptorsAreValidatedToo()
        {
            var host = ListScreen();
            host.ActivationPopupProperty = "Popup";
            host.ActivationPopupDescriptor = new ScreenDescriptor("Popup") { ItemTextProperty = "Title" };
            var kingdom = ListScreen();
            kingdom.AutoPopups = new[] { ("Decision", "IsActive", new ScreenDescriptor("Decision") { BackMethod = "ExecuteBack" }) };
            kingdom.ChildViewModelProperties = new[] { "Decision" };

            Assert.Contains(Problems(host), p => p.Contains("ActivationPopupDescriptor") && p.Contains("no list"));
            Assert.Contains(Problems(kingdom), p => p.Contains("AutoPopups") && p.Contains("BackCompanionName"));
        }

        [Fact]
        public void TheRegistryRefusesAnInvalidDescriptor_NamingTheScreen()
        {
            var registry = new ScreenDescriptorRegistry();
            var invalid = new ScreenDescriptor("Broken") { ItemTextProperty = "Name" };

            var error = Assert.Throws<InvalidOperationException>(
                () => registry.Register("Game.BrokenVM", invalid));

            Assert.Contains("Game.BrokenVM", error.Message);
            Assert.Contains("no list", error.Message);
        }

        [Fact]
        public void APanelOfLinesIsAnOverlayOption_NeedsAChange_AndTakesThePlaceOfTheComposers()
        {
            static ScreenDescriptor Panel() => new ScreenDescriptor("Panel")
            {
                IsOverlay = true,
                ReannounceOnPropertyChange = new[] { "Text" },
                OverlayLines = (viewModel, log) => null,
                OverlayLinesSaidAtFirst = true,
                OverlayLinesGone = (viewModel, log) => null,
                OverlayLinesCutIn = true,
            };
            Assert.Empty(Problems(Panel()));

            var screen = ListScreen();
            screen.OverlayLines = (viewModel, log) => null;
            Assert.Contains(Problems(screen), p => p.Contains("Overlay options need IsOverlay"));

            ScreenDescriptor nothingToWaitFor = Panel();
            nothingToWaitFor.ReannounceOnPropertyChange = new string[0];
            Assert.Contains(Problems(nothingToWaitFor), p => p.Contains("OverlayLines") && p.Contains("ReannounceOnPropertyChange"));

            ScreenDescriptor withAComposer = Panel();
            withAComposer.OverlayComposer = (viewModel, log) => null;
            Assert.Contains(Problems(withAComposer), p => p.Contains("OverlayLines") && p.Contains("OverlayComposer"));

            ScreenDescriptor withAnotherForTheKey = Panel();
            withAnotherForTheKey.OverlayReview = (viewModel, log) => null;
            Assert.Contains(Problems(withAnotherForTheKey), p => p.Contains("OverlayLines") && p.Contains("OverlayReview"));

            ScreenDescriptor noLines = Panel();
            noLines.OverlayLines = null;
            noLines.OverlayComposer = (viewModel, log) => null;
            Assert.Contains(Problems(noLines), p => p.Contains("OverlayLinesSaidAtFirst needs OverlayLines"));
            Assert.Contains(Problems(noLines), p => p.Contains("OverlayLinesGone needs OverlayLines"));
            Assert.Contains(Problems(noLines), p => p.Contains("OverlayLinesCutIn needs OverlayLines"));
        }

        [Fact]
        public void WhatTheKeyForTheObjectivesReadsIsAnOverlayOption_BesideWhatTheOverlaySaysItself()
        {
            var screen = ListScreen();
            screen.OverlayReview = (viewModel, log) => null;
            Assert.Contains(Problems(screen), p => p.Contains("Overlay options need IsOverlay"));

            var silent = new ScreenDescriptor("Panel")
            {
                IsOverlay = true,
                OverlayReview = (viewModel, log) => null,
            };
            Assert.Contains(Problems(silent), p => p.Contains("OverlayReview") && p.Contains("OverlayComposer"));

            silent.OverlayComposer = (viewModel, log) => null;
            Assert.Empty(Problems(silent));
        }

        [Fact]
        public void SpeakingOncePerFrameNeedsAChangeToWaitFor_AndOnAnOverlayAComposerForIt()
        {
            var screen = ListScreen();
            screen.SpeaksOncePerFrame = true;
            Assert.Contains(Problems(screen), p => p.Contains("SpeaksOncePerFrame") && p.Contains("ReannounceOnPropertyChange"));
            screen.ReannounceOnPropertyChange = new[] { "Title" };
            Assert.Empty(Problems(screen));

            // It holds what the properties are now against what was said: on its own view model, and not on a part's.
            screen.ChildViewModelProperties = new[] { "Part" };
            Assert.Contains(Problems(screen), p => p.Contains("SpeaksOncePerFrame") && p.Contains("ChildViewModelProperties"));

            var nothingToWaitFor = new ScreenDescriptor("Panel")
            {
                IsOverlay = true,
                SpeaksOncePerFrame = true,
                OverlayComposer = (viewModel, log) => null,
            };
            Assert.Contains(Problems(nothingToWaitFor), p => p.Contains("ReannounceOnPropertyChange"));

            var nothingToSay = new ScreenDescriptor("Panel")
            {
                IsOverlay = true,
                SpeaksOncePerFrame = true,
                ReannounceOnPropertyChange = new[] { "Text" },
                OverlaySession = ("IsOpen", ListScreen()),
            };
            Assert.Contains(Problems(nothingToSay), p => p.Contains("SpeaksOncePerFrame") && p.Contains("OverlayComposer"));

            var whole = new ScreenDescriptor("Panel")
            {
                IsOverlay = true,
                SpeaksOncePerFrame = true,
                ReannounceOnPropertyChange = new[] { "Text" },
                OverlayComposer = (viewModel, log) => null,
            };
            Assert.Empty(Problems(whole));
        }
    }
}
