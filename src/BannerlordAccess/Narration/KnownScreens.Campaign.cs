using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Campaign ambience: game menus, the map's view of a siege, the Manage Troops popup, map incidents, story and news
    /// notifications, tutorial hints, and training objectives.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>The map's view of the player's siege, for the mod's own list of its engines (SiegeEnginesScreen, round 163).</summary>
        internal const string SiegeViewCompanion = "SiegeView";

        private static readonly string[] TutorialSlotProperties =
        {
            "CenterItem", "LeftItem", "RightItem", "TopItem", "BottomItem",
            "LeftBottomItem", "LeftTopItem", "RightBottomItem", "RightTopItem",
        };

        /// <summary>
        /// A shown scene notification must NEVER stay silent: it freezes the map until
        /// dismissed, and not every type fills TitleText (the met-a-notable one doesn't —
        /// from the field: an invisible modal froze the map until a mouse click).
        /// Whatever texts the active type carries are read; with none, the generic line
        /// still tells the player a notice is up and Enter clears it.
        /// </summary>
        internal static string? ComposeSceneNotification(object viewModel, Services.LogService log)
        {
            if (!ReflectionAccess.ReadProperty<bool>(viewModel, "IsShown", log))
            {
                return null;
            }

            var parts = new List<string> { "Notice" };
            foreach (string property in new[] { "TitleText", "AffirmativeDescription", "CancelDescription" })
            {
                string? value = ReflectionAccess.ReadProperty<string>(viewModel, property, log);
                if (!string.IsNullOrWhiteSpace(value))
                {
                    parts.Add(value!);
                }
            }

            if (parts.Count == 1)
            {
                log.Debug("Scene notification shown with no readable text; announcing generically.");
            }

            parts.Add("Press Enter to continue.");
            return Services.Sentences.Join(parts);
        }

        /// <summary>
        /// The campaign's quick-information banners (movie 'GameNotificationUI'): met
        /// characters, quest outcomes, towns falling. The host seeds a literal "NULL"
        /// placeholder item at construction (decompile-verified) — filtered here.
        /// Announcer-voiced banners lead with the speaker's name, unless the text names them
        /// itself (round 150: "Your relation is increased by 7 to 8 with" the same person).
        /// </summary>
        internal static string? ComposeGameNotification(object viewModel, Services.LogService log)
        {
            if (!ReflectionAccess.ReadProperty<bool>(viewModel, "GotNotification", log))
            {
                return null;
            }

            string? text = ReflectionAccess.ReadProperty<string>(
                viewModel, "CurrentNotification.GameNotificationText", log);
            if (string.IsNullOrWhiteSpace(text) || string.Equals(text, "NULL", StringComparison.Ordinal))
            {
                return null;
            }

            string? speaker = ReflectionAccess.ReadProperty<string>(
                viewModel, "CurrentNotification.CharacterNameText", log);
            return string.IsNullOrWhiteSpace(speaker) || Services.NameMention.IsIn(text, speaker!) ? text : $"{speaker}: {text}";
        }

        /// <summary>Reads the first enabled tutorial slot's title, description, and step count.</summary>
        private static string? ComposeTutorialHint(object viewModel, Services.LogService log)
        {
            if (!ReflectionAccess.ReadProperty<bool>(viewModel, "IsVisible", log))
            {
                return null;
            }

            foreach (string slot in TutorialSlotProperties)
            {
                object? item = ReflectionAccess.ReadProperty<object>(viewModel, slot, log);
                if (item == null || !ReflectionAccess.ReadProperty<bool>(item, "IsEnabled", log))
                {
                    continue;
                }

                string? title = ReflectionAccess.ReadProperty<string>(item, "TitleText", log);
                string? description = ReflectionAccess.ReadProperty<string>(item, "DescriptionText", log);
                string? step = ReflectionAccess.ReadProperty<string>(item, "StepCountText", log);
                if (string.Equals(step, "DISABLED", StringComparison.Ordinal))
                {
                    step = null; // The game's own placeholder for single-step hints (never rendered).
                }
                var parts = new System.Collections.Generic.List<string> { "Hint" };
                if (!string.IsNullOrEmpty(title))
                {
                    parts.Add(title!);
                }

                if (!string.IsNullOrEmpty(description))
                {
                    parts.Add(description!);
                }

                if (!string.IsNullOrEmpty(step))
                {
                    parts.Add(step!);
                }

                return parts.Count > 1 ? Services.Sentences.Join(parts) : null;
            }

            return null;
        }

        /// <summary>
        /// The "Manage Troops" popup a game menu opens when only part of the party may
        /// come along — a hideout assault takes a handful, and the game pre-selects the
        /// strongest (MobilePartyHelper.GetStrongestAndPriorTroops, decompile-verified
        /// v1.4.8; round 86). One row per troop stack reading "{name}, chosen of
        /// available"; Right/Space add one, Left removes one, through the rows' own
        /// ExecuteAdd/ExecuteRemove, which honour the game's own Shift (five) and Ctrl
        /// (the whole stack) modifiers. Every change re-reads the crew total against
        /// the limit; the limits themselves live in the ViewModel's private fields.
        /// A "Clear Selection" control row leads, with the game's own label.
        /// </summary>
        internal static ListSource? CreateTroopSelectionSource(object viewModel, Services.LogService log)
        {
            int Total() => ReflectionAccess.ReadProperty<int>(viewModel, "_currentTotalSelectedTroopCount", log);
            int Limit() => ReflectionAccess.ReadProperty<int>(viewModel, "_maxSelectableTroopCount", log);
            string Crew() => $"Chosen crew {Total()} of {Limit()}";

            PanelRow TroopRow(object troop)
            {
                string Name() => ReflectionAccess.ReadProperty<string>(troop, "Name", log) ?? "Troop";
                int Current() => ReflectionAccess.ReadProperty<int>(troop, "CurrentAmount", log);
                int Max() => ReflectionAccess.ReadProperty<int>(troop, "MaxAmount", log);
                bool Locked() => ReflectionAccess.ReadProperty<bool>(troop, "IsLocked", log);

                string Line()
                {
                    string text = $"{Name()}, {Current()} of {Max()}";
                    if (ReflectionAccess.ReadProperty<bool>(troop, "IsTroopHero", log))
                    {
                        int health = ReflectionAccess.ReadProperty<int>(troop, "HeroHealthPercent", log);
                        text += $", health {health} percent";
                    }

                    return text;
                }

                string? Change(int direction)
                {
                    if (Locked())
                    {
                        return $"{Name()} cannot be changed.";
                    }

                    int before = Current();
                    ReflectionAccess.InvokeParameterlessMethod(
                        troop, direction > 0 ? "ExecuteAdd" : "ExecuteRemove", log);
                    if (Current() == before)
                    {
                        if (direction < 0)
                        {
                            return $"None chosen. {Crew()}.";
                        }

                        return before >= Max()
                            ? $"All {Max()} chosen already. {Crew()}."
                            : $"The crew is full. {Crew()}.";
                    }

                    return $"{Line()}. {Crew()}.";
                }

                return new PanelRow(
                    text: Line,
                    adjust: Change,
                    activateForResult: () => Change(+1),
                    disabled: Locked,
                    disabledReason: Services.StateWords.TroopLocked,
                    item: () => troop,
                    marks: RowMarks.Scale);
            }

            List<PanelRow> Rows()
            {
                var rows = new List<PanelRow>();
                string clearLabel = ReflectionAccess.ReadProperty<string>(viewModel, "ClearSelectionText", log)
                    ?? "Clear Selection";
                rows.Add(new PanelRow(
                    text: () => clearLabel,
                    activateForResult: () =>
                    {
                        ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteClearSelection", log);
                        return $"Selection cleared. {Crew()}.";
                    }));
                foreach (object troop in ReflectionAccess.ReadList(viewModel, "Troops", log))
                {
                    rows.Add(TroopRow(troop));
                }

                return rows;
            }

            return PanelRow.ToSource(Rows);
        }

        /// <summary>Campaign ambience: game menus, map incidents, notifications, tutorial hints, and training objectives.</summary>
        /// <summary>
        /// The traveling-event choices (v1.5.7): an option's Hint is no longer a string but
        /// a MapIncidentHintVM tree (Text with a bullet, ChanceText beside select branches,
        /// ChildHints; decompile-verified), read through IncidentHintWords in the order the
        /// hint panel draws it. A row leads with the choice and its selection, then the
        /// outcomes; Space selects through the option's own ExecuteSelect.
        /// </summary>
        internal static ListSource? CreateIncidentSource(object viewModel, Services.LogService log)
        {
            List<object> Options() => ReflectionAccess.ReadList(viewModel, "Options", log);

            Services.IncidentHintLine? ReadHint(object? hint)
            {
                if (hint == null)
                {
                    return null;
                }

                var children = new List<Services.IncidentHintLine>();
                foreach (object child in ReflectionAccess.ReadList(hint, "ChildHints", log))
                {
                    Services.IncidentHintLine? line = ReadHint(child);
                    if (line != null)
                    {
                        children.Add(line);
                    }
                }

                return new Services.IncidentHintLine(
                    ReflectionAccess.ReadProperty<string>(hint, "Text", log),
                    ReflectionAccess.ReadProperty<string>(hint, "ChanceText", log),
                    children);
            }

            object? OptionAt(int index)
            {
                List<object> options = Options();
                return index >= 0 && index < options.Count ? options[index] : null;
            }

            string TextAt(int index)
            {
                object? option = OptionAt(index);
                if (option == null)
                {
                    return Services.RowWords.UnnamedChoice();
                }

                string text = Services.SentenceMarks.TrimFullStops(
                    (ReflectionAccess.ReadProperty<string>(option, "Description", log) ?? string.Empty).Trim(), ' ');
                if (ReflectionAccess.ReadProperty<bool>(option, "IsSelected", log))
                {
                    text += ", " + Services.RowWords.Selected();
                }

                string outcomes = Services.IncidentHintWords.Describe(
                    ReadHint(ReflectionAccess.ReadProperty<object>(option, "Hint", log)));
                return outcomes.Length == 0 ? text : $"{text}. {outcomes}";
            }

            return new ListSource(
                count: () => Options().Count,
                textAt: TextAt,
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: index => ReflectionAccess.InvokeParameterlessMethod(OptionAt(index), "ExecuteSelect", log),
                itemAt: OptionAt);
        }

        /// <summary>The "Manage Troops" popup's Done: the view maps Enter to it only while the selection is within the limits.</summary>
        private static readonly DoneButton TroopSelectionDone = new DoneButton { EnabledProperty = "IsDoneEnabled" };

        /// <summary>The text of the menu's option that carries the leave key's sign: the one the game marks as leaving (GameMenuVM.Refresh, v1.5.7). Null where the menu has none.</summary>
        private static string? LeaveOptionOf(object viewModel, Services.LogService log)
        {
            foreach (object item in ReflectionAccess.ReadList(viewModel, "ItemList", log))
            {
                if (ReflectionAccess.ReadProperty<object>(item, "ShortcutKey", log) != null)
                {
                    return ReflectionAccess.ReadProperty<string>(item, "Item", log);
                }
            }

            return null;
        }

        /// <summary>
        /// Whether the menu is a wait the game runs time in: one whose wait has started
        /// (GameMenu.IsWaitActive, set by StartWait, read from the game's code, v1.5.7). The game
        /// reads its time keys there, Space among them (MapScreen.BeforeTick).
        /// </summary>
        private static bool WaitRunsTime(object viewModel, Services.LogService log) =>
            ReflectionAccess.ReadProperty<bool>(viewModel, "MenuContext.GameMenu.IsWaitActive", log);

        private static bool HasOptions(object viewModel, Services.LogService log) => ReflectionAccess.ReadList(viewModel, "ItemList", log).Count > 0;

        /// <summary>Whether the menu leaves the map its keys as it is: a wait with nothing to choose, such as captivity's (<see cref="MapKeysReach.TimeAndLook"/>).</summary>
        private static bool LeavesTheMapItsKeys(object viewModel, Services.LogService log) =>
            WaitRunsTime(viewModel, log) && !HasOptions(viewModel, log);

        /// <summary>
        /// Why the player cannot turn from the menu to the map's keys now, for the log; null where
        /// they can: in every menu, also in one that does not wait (round 159, the owner's answer
        /// to Q101), for a sighted player's mouse reads the map under each (MapScreen, read from
        /// the game's code, v1.5.7). One that leaves the map its keys has nothing to turn from. And
        /// no turn is offered on a key that the game acts on there too and that cannot be kept from
        /// it, for the press would do both (round 158).
        /// </summary>
        private static string? WhyNotToTheMap(object viewModel, Func<bool>? mapTurnActsAlone, Services.LogService log) =>
            LeavesTheMapItsKeys(viewModel, log) ? "the wait has nothing to choose, and leaves the map its keys"
            : mapTurnActsAlone?.Invoke() != true ? "the turn has no key that the mod alone would act on"
            : null;

        /// <summary>Which of the game's menus is up, by the game's own name for it. The game puts one in the place of another in the same view model (GameMenuVM.Refresh, v1.5.7).</summary>
        private static string? MenuShown(object viewModel, Services.LogService log) => ReflectionAccess.ReadProperty<string>(viewModel, "MenuId", log);

        /// <summary>
        /// Who an option of a menu is: the game's own object for it. The row that shows it does not
        /// tell, for the game takes its rows from a pool and uses them again (GameMenuVM.Refresh,
        /// v1.5.7). An option that has a row for each of several people, such as those the player can
        /// ask to meet, goes by the person's name as well.
        /// </summary>
        private static object OptionBehind(object row, Services.LogService log) => (
            ReflectionAccess.ReadProperty<object>(row, "GameMenuOption", log),
            ReflectionAccess.ReadProperty<bool>(row, "GameMenuOption.IsRepeatable", log) ? ReflectionAccess.ReadProperty<string>(row, "Item", log) : null);

        /// <summary>The menu of a siege the player is in, on either side of it (SiegeEventCampaignBehavior, v1.5.7).</summary>
        private const string SiegeMenu = "menu_siege_strategies";

        private static bool IsTheSiegesMenu(object viewModel, Services.LogService log) =>
            MenuShown(viewModel, log) == SiegeMenu;

        /// <summary>
        /// What the siege menu's text ends with while the camp is being built (round 158): how far
        /// it is, which the map draws over the siege and the menu does not write. The game fills
        /// the menu's text after the menu itself (round 91), and the camp waits for it.
        /// </summary>
        private static string? CampBeingBuilt(object viewModel, Func<PlayerSiegeState?>? readSiege, Services.LogService log) =>
            IsTheSiegesMenu(viewModel, log)
            && !string.IsNullOrWhiteSpace(ReflectionAccess.ReadProperty<string>(viewModel, "ContextText", log))
            && readSiege?.Invoke()?.Camp is SiegeCampState camp
            && !camp.IsReady
                ? Services.SiegeWords.CampBeingBuilt(camp.Title, camp.Progress)
                : null;

        /// <summary>What the mouse shows over a menu's option, whether it can be chosen or not (GameMenuItem.xml, v1.5.7).</summary>
        private const string MenuOptionHint = "ItemHint.HintText";

        /// <summary>The quests' markers at the end of a menu's option (GameMenuItem.xml, v1.5.7), by their flag alone: there the game gives them no title.</summary>
        private static IEnumerable<string> QuestsBesideTheOption(object option, Services.LogService log) =>
            Services.QuestMarkerWords.BesideAnOption(QuestMarkersOf(option, log).Select(marker => marker.Flag));

        private static void RegisterCampaign(
            ScreenDescriptorRegistry registry, Services.KeyBindings keys, Func<PlayerSiegeState?>? readSiege, FurtherList? notices,
            Func<bool>? mapTurnActsAlone, FurtherList? siegeEngines)
        {
            // The view the map draws over the player's siege (movie 'MapSiegeOverlay'): the
            // engines on their places and the walls, for the mouse alone. A silent companion,
            // as the name markers of a scene are: the mod's own list reads it.
            registry.Register(
                "SandBox.ViewModelCollection.MapSiege.MapSiegeVM",
                new ScreenDescriptor("Siege view")
                {
                    CompanionName = SiegeViewCompanion,
                });

            // The "Manage Troops" popup (movie 'GameMenuTroopSelection'): who comes along
            // when a mission takes only part of the party — the hideout assault. Enter
            // (TroopSelectionDone) and Escape, which cancels, both stay native.
            // The game pre-selects the strongest troops, which is why Enter alone has
            // always worked; browsing shows what that choice is and changes it.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TroopSelection.GameMenuTroopSelectionVM",
                new ScreenDescriptor("Manage troops")
                {
                    DynamicAttachHint = (vm, log) =>
                    {
                        int total = ReflectionAccess.ReadProperty<int>(vm, "_currentTotalSelectedTroopCount", log);
                        int limit = ReflectionAccess.ReadProperty<int>(vm, "_maxSelectableTroopCount", log);
                        return TroopSelectionDone.HintWithReason(
                            $"Chosen crew {total} of {limit}. Up and down browse your troops. "
                            + "Right adds one of a troop, Left removes one, Space adds one; hold Shift for "
                            + "five at a time or Ctrl for the whole stack. Enter confirms, Escape cancels.",
                            vm, log);
                    },
                    CustomListSource = CreateTroopSelectionSource,
                    // The game's Ctrl counts here as on the party screen (GauntletMenuTroopSelectionView,
                    // read from the game's code, v1.5.7; round 164).
                    CtrlSpaceMovesTheStack = true,
                    ItemEncyclopediaMethod = "ExecuteLink",
                    SuppressEnterActivation = true,
                    DoneButton = TroopSelectionDone,
                });

            // Settlement/encounter text menus (movie 'GameMenu') — the campaign's main
            // interaction surface (villages, towns, encounters, waiting). One VM swaps
            // TitleText/ContextText/ItemList in place as menus change; the display text
            // property on items is literally named "Item" (verified). Enter stays native,
            // Space activates the focused option.
            // Round 94 (the user's decision): the word "Menu" is gone. It was the mod's
            // own name for the screen type; the sighted panel shows the game's title where
            // a menu has one (GameMenu.MenuTitle, set by the menu's init callback: Town
            // Center, Keep, Dungeon, Backstreet, Arena, Village, Castle, a settlement's
            // name outside its walls, the army waited in) and only the description where
            // it has none (encounters, sieges, waiting). The name below is for the logs.
            var toTheMap = new MapTurn(
                whyNot: (viewModel, log) => WhyNotToTheMap(viewModel, mapTurnActsAlone, log),
                onTheMap: timeRuns => Services.MenuHint.OnTheMap(keys, timeRuns),
                atRest: () => Services.MenuHint.AtRestOnTheMap(keys),
                noTurn: (viewModel, log) => LeavesTheMapItsKeys(viewModel, log) ? Services.MenuHint.TheMapHasItsKeys : null);
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM",
                new ScreenDescriptor("Menu")
                {
                    AnnounceProperties = new[] { "TitleText", "ContextText" },
                    // Read with the text and never a reason to say it again: only the text's
                    // own change is one.
                    AnnounceBody = (viewModel, log) => CampBeingBuilt(viewModel, readSiege, log),
                    ReannounceOnPropertyChange = new[] { "ContextText" },
                    ScreenNameSpeech = ScreenNameSpeech.Never,
                    // Round 91, from the field log: the menu loads before its text, so the
                    // opening read the hint and then the text. The introduction waits for
                    // the text (26 to 366 ms in the log), then: title, description, hint.
                    IntroductionWaitsForContent = true,
                    // Round 150: the hint names only what the menu has. Slash reaches the
                    // panel beside it, and Tab, the game's key (Generic game key 4), runs the
                    // option the game marks as leaving, the one with the key's sign.
                    // Round 152, captivity: a menu says to browse only where it has options.
                    // The game fills them before its text (GameMenuVM.Refresh, read from the
                    // game's code, v1.5.7), so the hint finds them there.
                    // Round 155: the game changes the menu in place, as from a town into its
                    // keep, and the parts of the hint that changed follow the new text.
                    AttachHintParts = (viewModel, log) => Services.MenuHint.Parts(
                        Services.MenuHint.PanelOf(ReflectionAccess.ReadProperty<object>(viewModel, "MenuContext.GameMenu.OverlayType", log)?.ToString()),
                        LeaveOptionOf(viewModel, log),
                        hasOptions: HasOptions(viewModel, log),
                        timeRuns: WaitRunsTime(viewModel, log),
                        keys: keys,
                        then: notices?.NameNow,
                        turnsToTheMap: toTheMap.WhyNot(viewModel, log) == null),
                    FurtherList = notices,
                    // Round 163, the owner's choice: the engines of a siege, which the map shows
                    // for the mouse alone, are one row more in the siege's menu.
                    AddedRow = siegeEngines == null ? null : new AddedRow(
                        (viewModel, log) => IsTheSiegesMenu(viewModel, log) ? siegeEngines.NameNow : null, siegeEngines.Open),
                    MapTurn = toTheMap,
                    // Round 163: another menu is another list, and the cursor is on an option of
                    // it only once an arrow has named one.
                    Shows = MenuShown,
                    GameTimeKeys = WaitRunsTime,
                    // Field round: our Tab focus-cycle double-acted and the town closed. The
                    // game keeps Tab; the panel lives on Slash.
                    SuppressTabFocusCycle = true,
                    ListPropertyName = "ItemList",
                    ItemTextProperty = "Item",
                    ItemIdentity = OptionBehind,
                    ItemEnabledProperty = "IsEnabled",
                    // The game refreshes the option's hint with the live tooltip — the
                    // WHY behind a disabled option ("You are not strong enough to
                    // attack..."), which a blind player cannot hover for.
                    ItemDisabledDetailProperty = MenuOptionHint,
                    // Round 164: an option that can be chosen has one too, such as which
                    // troops fare better in the fight that "Send troops" sends them to.
                    ItemInspect = (option, log) => TooltipReader.ReadHint(option, MenuOptionHint, log),
                    ItemPictures = QuestsBesideTheOption,
                    ItemActivateMethod = "ExecuteAction",
                    SuppressEnterActivation = true,
                    // The game loads its menu under the surface that keeps the input: a
                    // map encounter's conversation, a map incident (rounds 56 and 66). The
                    // menu steps aside for them; every other screen takes the top.
                    YieldsToHigherPriority = true,
                });

            // Training field objectives (StoryMode tutorial): overlay — each new instruction
            // announces itself as CurrentObjectiveExplanationText swaps.
            registry.Register(
                "StoryMode.ViewModelCollection.Missions.TrainingFieldObjectivesVM",
                new ScreenDescriptor("Objective")
                {
                    IsOverlay = true,
                    ReannounceOnPropertyChange = new[] { "CurrentObjectiveExplanationText" },
                    OverlayLines = (viewModel, log) => new[]
                    {
                        Objective(ReflectionAccess.ReadProperty<string>(viewModel, "CurrentObjectiveExplanationText", log)),
                        // How to leave. It never changes.
                        new Services.PanelLine(ReflectionAccess.ReadProperty<string>(viewModel, "LeaveAnyTimeText", log)),
                    },
                    OverlayLinesSaidAtFirst = true,
                });

            // Tutorial hint panels (SandBox): a host VM with nine positional TutorialItemVM
            // slots; the active hint announces when a slot or visibility changes. Hints are
            // read verbatim (including mouse-phrased ones) so the player knows what the game
            // expects; keyboard translations get documented as discovered.
            registry.Register(
                "SandBox.ViewModelCollection.Tutorial.TutorialVM",
                new ScreenDescriptor("Hint")
                {
                    IsOverlay = true,
                    // The nine slot items are created once and mutated in place, so their own
                    // change events are subscribed too (routed as the host's).
                    ChildViewModelProperties = TutorialSlotProperties,
                    ReannounceOnPropertyChange = new[]
                    {
                        "IsVisible", "CenterItem", "LeftItem", "RightItem", "TopItem", "BottomItem",
                        "LeftBottomItem", "LeftTopItem", "RightBottomItem", "RightTopItem",
                        "IsEnabled", "TitleText", "DescriptionText", "StepCountText",
                    },
                    OverlayComposer = ComposeTutorialHint,
                    // The game hides a hint on every screen change and shows it again on
                    // return; a hint already spoken stays quiet until another one speaks
                    // (round 89: "Overburdened" seven times, the search hint eight).
                    OverlayQuietOnRepeat = true,
                });

            // Full-screen story notifications ("You found the artifact... Click to
            // continue"): the host loads once at boot and swaps content in place;
            // IsShown gates visibility, and the game wants a mouse click to proceed, for
            // which the mod's Enter stands. Movie 'SceneNotification'.
            registry.Register(
                "TaleWorlds.Core.ViewModelCollection.Information.SceneNotificationVM",
                new ScreenDescriptor("Notice")
                {
                    IsOverlay = true,
                    // Its words are there as it is shown, over the black that its picture fades
                    // in from; the picture's IsReady comes later and changes no word (round 154:
                    // a notice was said twice).
                    ReannounceOnPropertyChange = new[] { "IsShown", "TitleText" },
                    OverlayModalProperty = "IsShown",
                    // ExecuteClose is the method that actually closes (decompile: it calls
                    // _closeNotification; ExecuteAffirmativeProcess only fires the positive
                    // callback and leaves the screen up — field-proven by three Enter
                    // presses doing nothing visible).
                    OverlayActivateMethod = "ExecuteClose",
                    OverlayComposer = ComposeSceneNotification,
                    // Four notices of v1.5.7 have buttons (round 159): the question before the
                    // player executes a lord has both, and the executions of the family quest and
                    // the banner's third piece the right one alone. What that one means is done
                    // as the notice closes, and only where it was pressed. The Ids are the
                    // prefab's.
                    OverlayQuestion = new StoryNoticeQuestion(
                        "TitleText",
                        "DescriptionText",
                        answeredTitle: "AffirmativeTitleText",
                        picture: "Scene",
                        new StoryNoticeQuestion.Button(
                            "CancelButton", "IsButtonCancelShown", "ButtonCancelLabel", "CancelDescription", "ExecuteNegativeProcess", isEscapes: true),
                        new StoryNoticeQuestion.Button(
                            "AffirmativeButton", "IsButtonOkShown", "ButtonOkLabel", "AffirmativeDescription", "ExecuteAffirmativeProcess",
                            tooltip: "AffirmativeHint")),
                });

            // Random map incidents (movie 'MapIncident', one LoadMovie per event): the
            // traveling-event popups — a sick traveler, spoiling food, strange dreams —
            // with a choice list that MUST be answered (no cancel path; the view locks
            // campaign time and blocks the escape menu while up, decompile-verified in
            // GauntletMapIncidentView). Field round 59: one sat invisible over the map
            // (the game got stuck after 100 gold were paid). Each option reads its outcomes
            // (since v1.5.7 a hint TREE, read by CreateIncidentSource); Space selects
            // (ExecuteSelect), and the view's own tick maps Enter to ExecuteConfirm once a
            // choice is selected, so Enter stays native. Outcome texts arrive through the
            // already-narrated banner and message channels.
            registry.Register(
                "SandBox.ViewModelCollection.Map.Incidents.MapIncidentVM",
                new ScreenDescriptor("Event")
                {
                    AnnounceProperties = new[] { "Title", "Description" },
                    AttachHint = "Up and down browse the choices. "
                        + "Space chooses one, then Enter confirms.",
                    // The option, its selection, then its outcomes ("Lose 100
                    // denars", chances, "one of the following happens") — the panel the
                    // sighted player sees for the hovered option.
                    CustomListSource = CreateIncidentSource,
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                    DoneButton = new DoneButton
                    {
                        EnabledProperty = "CanConfirm", HintProperty = "ConfirmHint", TextProperty = "ConfirmText",
                    },
                    // An incident's layer takes real input focus and must be answered;
                    // the settlement menu that opens on arrival must not out-stack it
                    // (field round 66: the user had to close the menu to reach the
                    // event). Above conversations (10) and barter (20).
                    StackPriority = 30,
                });

            // The quick-information banner queue (movie 'GameNotificationUI', reloaded
            // per game state): "you have met X", quest outcomes, towns falling to
            // factions — transient center-screen news that field rounds proved carries
            // real information. An overlay: CurrentNotification swaps fire the typed
            // change events (decompile-verified), each banner speaks once at Normal
            // priority (the dedup window absorbs the multi-event storm per swap), and
            // navigation is never disturbed.
            registry.Register(
                "TaleWorlds.Core.ViewModelCollection.Information.GameNotificationVM",
                new ScreenDescriptor("News")
                {
                    IsOverlay = true,
                    OverlayComposer = ComposeGameNotification,
                    ReannounceOnPropertyChange = new[]
                    {
                        "CurrentNotification", "GotNotification", "NotificationId",
                    },
                });
        }
    }
}
