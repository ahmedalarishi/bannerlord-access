using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Main menu, the campaign start screen, notices, the options screen, the pause menu, campaign options, the banner editor,
    /// the standard dialogs, the game's event log, and its loading screen.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>
        /// The hint reflects the dialog's actual buttons: confirm-only dialogs (e.g.
        /// "requires restart") must not promise an Escape that does nothing. Shared by the
        /// inquiry base registration and the text-input registration.
        /// </summary>
        private static string? BuildPopUpButtonsHint(object viewModel, Services.LogService log)
        {
            bool okShown = ReflectionAccess.ReadProperty<bool>(viewModel, "IsButtonOkShown", log);
            bool cancelShown = ReflectionAccess.ReadProperty<bool>(viewModel, "IsButtonCancelShown", log);
            string? okLabel = ReflectionAccess.ReadProperty<string>(viewModel, "ButtonOkLabel", log);
            string? cancelLabel = ReflectionAccess.ReadProperty<string>(viewModel, "ButtonCancelLabel", log);
            string ok = string.IsNullOrEmpty(okLabel) ? "confirm" : okLabel!;
            string cancel = string.IsNullOrEmpty(cancelLabel) ? "cancel" : cancelLabel!;
            if (okShown && cancelShown)
            {
                return $"Press Enter for {ok}, or Escape for {cancel}.";
            }

            if (okShown)
            {
                return $"Press Enter for {ok}.";
            }

            return cancelShown ? $"Press Escape for {cancel}." : null;
        }

        /// <summary>
        /// The campaign start screen (v1.5.7; SandBox's CampaignStartingOptionsVM, movie
        /// 'CampaignStartingOptionsScreen', a focus-taking global layer the main menu's
        /// Sandbox entry opens — SandBoxViewSubModule.StartGame, decompile-verified). Two
        /// stages on one ViewModel: choosing the default or the advanced start (neither is
        /// chosen at first, so the game's Enter does nothing until Space picks one), then,
        /// for the advanced start, the option list by category. Options read per type
        /// (StartingOptionVM.OptionType: 0 toggle, 1 slider, 2 selector, 3 number), worded
        /// like the Options screen; hidden options are skipped as the panel skips them.
        /// </summary>
        internal static ListSource? CreateStartingOptionsSource(object viewModel, Services.LogService log)
        {
            bool Advanced() => ReflectionAccess.ReadProperty<bool>(viewModel, "IsASOShown", log);

            string Text(object? target, string property) =>
                (ReflectionAccess.ReadProperty<string>(target, property, log) ?? string.Empty).Trim();

            // Stage two: each category's header row, then its visible options.
            List<(object Category, object? Option)> Rows()
            {
                var rows = new List<(object, object?)>();
                foreach (object category in ReflectionAccess.ReadList(viewModel, "Categories", log))
                {
                    rows.Add((category, null));
                    foreach (object option in ReflectionAccess.ReadList(category, "Options", log))
                    {
                        if (!ReflectionAccess.ReadProperty<bool>(option, "IsHidden", log))
                        {
                            rows.Add((category, option));
                        }
                    }
                }

                return rows;
            }

            object? OptionAt(int index)
            {
                if (!Advanced())
                {
                    return null;
                }

                var rows = Rows();
                return index >= 0 && index < rows.Count ? rows[index].Option : null;
            }

            string StartText(string titleProperty, string selectedProperty, params string[] descriptionProperties)
            {
                string text = Text(viewModel, titleProperty);
                if (ReflectionAccess.ReadProperty<bool>(viewModel, selectedProperty, log))
                {
                    text += ", selected";
                }

                var description = new List<string>();
                foreach (string property in descriptionProperties)
                {
                    string part = Text(viewModel, property);
                    if (part.Length > 0)
                    {
                        description.Add(part);
                    }
                }

                return description.Count == 0 ? text : $"{text}. {string.Join(" ", description)}";
            }

            string SelectorValue(object option)
            {
                object? selector = ReflectionAccess.ReadProperty<object>(option, "Selector", log);
                string chosen = Text(ReflectionAccess.ReadProperty<object>(selector, "SelectedItem", log), "StringItem");
                int index = ReflectionAccess.ReadProperty<int>(selector, "SelectedIndex", log);
                int count = ReflectionAccess.ReadList(selector, "ItemList", log).Count;
                return count > 0 ? $"{chosen}, {index + 1} of {count}" : chosen;
            }

            string OptionText(object option)
            {
                string name = Text(option, "Name");
                switch (ReflectionAccess.ReadProperty<int>(option, "OptionType", log))
                {
                    case 0:
                        return $"{name}, toggle, {(ReflectionAccess.ReadProperty<bool>(option, "ValueAsBoolean", log) ? "on" : "off")}";
                    case 1:
                        return $"{name}, slider, {Text(option, "ValueAsString")}";
                    case 2:
                        return $"{name}, selector, {SelectorValue(option)}";
                    case 3:
                        return $"{name}, number, {ReflectionAccess.ReadProperty<int>(option, "ValueAsInt", log)}";
                    default:
                        return name;
                }
            }

            string TextAt(int index)
            {
                if (!Advanced())
                {
                    return index == 0
                        ? StartText("DefaultStartTitle", "IsDefaultStartSelected", "DefaultStartDescription")
                        : StartText("AdvancedStartTitle", "IsAdvancedStartSelected",
                            "AdvancedStartDescription", "AdvancedStartSecondaryDescription");
                }

                var rows = Rows();
                if (index < 0 || index >= rows.Count)
                {
                    return "Unnamed option";
                }

                return rows[index].Option == null ? Text(rows[index].Category, "Name") : OptionText(rows[index].Option!);
            }

            // Left and Right through the option's own setters (each commits to the staged
            // options and refreshes every option's state, as the widgets do); the slider
            // steps a tenth of its range, like the Options screen, or one when discrete.
            string? Adjust(int index, int direction)
            {
                object? option = OptionAt(index);
                if (option == null)
                {
                    return null;
                }

                if (ReflectionAccess.ReadProperty<bool>(option, "IsDisabled", log))
                {
                    return "Not available right now.";
                }

                switch (ReflectionAccess.ReadProperty<int>(option, "OptionType", log))
                {
                    case 0:
                    {
                        bool value = !ReflectionAccess.ReadProperty<bool>(option, "ValueAsBoolean", log);
                        ReflectionAccess.WriteProperty(option, "ValueAsBoolean", value, log);
                        return value ? "on" : "off";
                    }

                    case 1:
                    {
                        float value = ReflectionAccess.ReadProperty<float>(option, "ValueAsFloat", log);
                        float min = ReflectionAccess.ReadProperty<float>(option, "MinRange", log);
                        float max = ReflectionAccess.ReadProperty<float>(option, "MaxRange", log);
                        bool discrete = ReflectionAccess.ReadProperty<bool>(option, "IsDiscrete", log);
                        float target = value + direction * (discrete ? 1f : (max - min) / 10f);
                        if (discrete)
                        {
                            target = (float)Math.Round(target);
                        }

                        target = Math.Max(min, Math.Min(max, target));
                        ReflectionAccess.WriteProperty(option, "ValueAsFloat", target, log);
                        return Text(option, "ValueAsString");
                    }

                    case 2:
                    {
                        object? selector = ReflectionAccess.ReadProperty<object>(option, "Selector", log);
                        ReflectionAccess.InvokeParameterlessMethod(
                            selector, direction > 0 ? "ExecuteSelectNextItem" : "ExecuteSelectPreviousItem", log);
                        string value = SelectorValue(option);
                        string? description = ComposedStartingOptionDescription(option, log);
                        return string.IsNullOrWhiteSpace(description) ? value : $"{value}. {description}";
                    }

                    case 3:
                        // The game sets randomization only on the world seed; typing a
                        // number into the field is not narrated yet.
                        return ReflectionAccess.ReadProperty<bool>(option, "AllowRandomization", log)
                            ? "Space picks a random seed."
                            : null;

                    default:
                        return null;
                }
            }

            void Activate(int index)
            {
                if (!Advanced())
                {
                    ReflectionAccess.InvokeParameterlessMethod(
                        viewModel, index == 0 ? "ExecuteSelectDefaultStart" : "ExecuteSelectAdvancedStart", log);
                    return;
                }

                object? option = OptionAt(index);
                if (option == null)
                {
                    return;
                }

                int type = ReflectionAccess.ReadProperty<int>(option, "OptionType", log);
                if (type == 0)
                {
                    bool value = !ReflectionAccess.ReadProperty<bool>(option, "ValueAsBoolean", log);
                    ReflectionAccess.WriteProperty(option, "ValueAsBoolean", value, log);
                }
                else if (type == 3 && ReflectionAccess.ReadProperty<bool>(option, "AllowRandomization", log))
                {
                    ReflectionAccess.InvokeParameterlessMethod(option, "ExecuteRandomize", log);
                }
            }

            return new ListSource(
                count: () => Advanced() ? Rows().Count : 2,
                textAt: TextAt,
                isDisabledAt: index => ReflectionAccess.ReadProperty<bool>(OptionAt(index), "IsDisabled", log),
                isHiddenAt: _ => false,
                // Round 95: each group's name row is a heading.
                marksAt: index =>
                {
                    if (!Advanced())
                    {
                        return RowMarks.None;
                    }

                    var rows = Rows();
                    return index >= 0 && index < rows.Count && rows[index].Option == null
                        ? RowMarks.Heading
                        : RowMarks.None;
                },
                activateAt: Activate,
                itemAt: index =>
                {
                    if (!Advanced())
                    {
                        return null;
                    }

                    var rows = Rows();
                    return index >= 0 && index < rows.Count ? rows[index].Option ?? rows[index].Category : null;
                },
                adjustAt: Adjust);
        }

        /// <summary>The selected choice's description of a selector option (the panel's summary text), or null.</summary>
        private static string? ComposedStartingOptionDescription(object option, Services.LogService log)
        {
            string? text = ReflectionAccess.InvokeParameterlessFunction(option, "GetComposedDescription", log)?.ToString();
            return string.IsNullOrWhiteSpace(text) ? null : text!.Trim();
        }

        /// <summary>
        /// The choices of a selector that cannot be chosen, each with the game's reason
        /// where it gives one (round 129). The game's dropdown lists every choice and
        /// greys these; the pointer on one shows the reason (v1.5.7: SelectorItemVM's
        /// CanBeSelected and Hint, the prefab Standard.DropdownWithHorizontalControl).
        /// Its arrows step over them, as Left and Right do here, so they are named on
        /// Period, in the words of a row that is disabled.
        /// </summary>
        private static List<string> ChoicesThatCannotBeChosen(object option, Services.LogService log)
        {
            var named = new List<string>();
            object? selector = ReflectionAccess.ReadProperty<object>(option, "Selector", log);
            foreach (object choice in ReflectionAccess.ReadList(selector, "ItemList", log))
            {
                if (ReflectionAccess.ReadProperty<bool>(choice, "CanBeSelected", log))
                {
                    continue;
                }

                string name = (ReflectionAccess.ReadProperty<string>(choice, "StringItem", log) ?? string.Empty).Trim();
                if (name.Length > 0)
                {
                    named.Add(name + ListNavigator.DisabledWords(
                        ReflectionAccess.ReadPropertyAsText(choice, "Hint.HintText", log)));
                }
            }

            return named;
        }

        /// <summary>
        /// Period on the campaign start screen: a selector reads its chosen item's
        /// description and then the choices that cannot be chosen, other options their
        /// hover hint, and a category header the game's summary of what it currently
        /// changes (the sighted side panel's text).
        /// </summary>
        internal static string? InspectStartingOption(object item, Services.LogService log)
        {
            if (item.GetType().GetProperty("OptionType") == null)
            {
                string summary = JoinLines(ReflectionAccess.ReadProperty<string>(item, "DescriptionText", log));
                return summary.Length == 0 ? null : summary;
            }

            if (ReflectionAccess.ReadProperty<int>(item, "OptionType", log) != 2)
            {
                return ReflectionAccess.ReadPropertyAsText(item, "DescriptionHint.HintText", log);
            }

            var parts = new List<string>();
            string? description = ComposedStartingOptionDescription(item, log)
                ?? ReflectionAccess.ReadPropertyAsText(item, "DescriptionHint.HintText", log);
            if (description != null)
            {
                parts.Add(description);
            }

            List<string> closed = ChoicesThatCannotBeChosen(item, log);
            if (closed.Count == 0)
            {
                // Nothing to add: the description as the game wrote it, its own ending included.
                return description;
            }

            parts.AddRange(closed);
            return Services.Sentences.Join(parts);
        }

        /// <summary>The keys of the campaign start screen's current stage.</summary>
        private static string? DescribeStartingOptionsKeys(object viewModel, Services.LogService log)
        {
            if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsASOShown", log))
            {
                return "Up and down browse the options by category. Left and Right change the focused option, "
                    + "Space switches a toggle or picks a random seed, Period reads its description. "
                    + "Enter starts the game, Escape goes back to choosing a start.";
            }

            string next = ReflectionAccess.ReadProperty<bool>(viewModel, "IsDefaultStartSelected", log)
                ? "Enter starts the game."
                : ReflectionAccess.ReadProperty<bool>(viewModel, "IsAdvancedStartSelected", log)
                    ? "Enter opens the advanced options."
                    : "Then Enter continues.";
            return $"Up and down browse the two ways to start. Space chooses one. {next} Escape returns to the main menu.";
        }

        /// <summary>Main menu, the campaign start screen, notices, the options screen, the pause menu, campaign options, the banner editor, and the standard dialogs.</summary>
        /// <summary>What the event log says after its name when it opens in full.</summary>
        internal const string EventLogHint = "Down reads the messages, newest first. Enter or Escape closes.";

        /// <summary>
        /// The event log opened in full (MPChatVM over the single-player prefab
        /// SPChatLog, decompile- and prefab-verified v1.5.7), in the order a sighted
        /// player reads it. First the "Combat Log" checkbox the panel shows above the
        /// messages while the view model's typing flag is up (ToggleCombatLogText,
        /// IncludeCombatLog, ToggleIncludeCombatLog; its setter also writes the game's
        /// Report Damage option). Then the message history (MessageHistory of
        /// MPChatLineVM, up to 250 lines of the bottom-left log), which is read from the
        /// bottom up on screen, so the newest message comes first here. All read live.
        /// </summary>
        internal static ListSource? CreateEventLogSource(object viewModel, Services.LogService log)
        {
            string CombatLogLine() => Services.LabelValue.Join(
                ReflectionAccess.ReadProperty<string>(viewModel, "ToggleCombatLogText", log),
                ReflectionAccess.ReadProperty<bool>(viewModel, "IncludeCombatLog", log) ? "on" : "off");

            List<PanelRow> Rows()
            {
                var rows = new List<PanelRow>();
                if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsTypingText", log))
                {
                    rows.Add(new PanelRow(
                        CombatLogLine,
                        activateForResult: () =>
                        {
                            ReflectionAccess.TryInvokeParameterlessMethod(viewModel, "ToggleIncludeCombatLog", log);
                            return CombatLogLine();
                        }));
                }

                List<object> lines = ReflectionAccess.ReadList(viewModel, "MessageHistory", log);
                for (int i = lines.Count - 1; i >= 0; i--)
                {
                    object line = lines[i];
                    rows.Add(new PanelRow(
                        () => ReflectionAccess.ReadProperty<string>(line, "ChatLine", log) ?? string.Empty,
                        refusal: () => NoActionHere));
                }

                return rows;
            }

            return PanelRow.ToSource(Rows);
        }

        /// <summary>
        /// The loading screen (movie 'LoadingWindow' over LoadingWindowViewModel, a global
        /// layer the game loads once at start; GauntletDefaultLoadingWindowManager switches
        /// it with the view model's Enabled flag; decompile- and prefab-verified v1.5.7).
        /// In single player it shows a picture, a decorative band and the game's logo:
        /// SetForEmpty blanks its three texts (they are the multiplayer map name, mode and
        /// explainer), there is no progress bar, and its one animated widget shows in
        /// development mode only. So nothing on it can be read; what can be said is that
        /// it is up (round 96, the user's ask). Only its start is spoken: the game gives
        /// no progress to report, and whatever follows a load announces itself (a menu's
        /// title, "Campaign map", a scene's navigation line).
        /// </summary>
        internal static ScreenDescriptor LoadingWindow => new ScreenDescriptor("Loading")
        {
            IsOverlay = true,
            OverlayComposer = (viewModel, log) =>
                ReflectionAccess.ReadProperty<bool>(viewModel, "Enabled", log) ? "Loading." : null,
            ReannounceOnPropertyChange = new[] { "Enabled" },
        };

        private static void RegisterMenus(ScreenDescriptorRegistry registry)
        {
            registry.Register("TaleWorlds.MountAndBlade.GauntletUI.LoadingWindowViewModel", LoadingWindow);

            // The game's event log (movie 'SPChatLog' over MPChatVM, a global layer the game
            // loads once at start; GauntletChatLogView, decompile- and prefab-verified
            // v1.5.7). It is the bottom-left message log, whose lines the mod speaks as
            // they arrive. T ("all chat"), Y ("team chat") and a plain Enter open it in
            // full on the campaign map and in every mission: the whole history on a dark
            // panel with a scrollbar and a "Combat Log" checkbox, and on the map the note
            // "Press 'Enter' to hide". Enter or Escape closes it. The two letters differ
            // only in multiplayer, where the same view model drives a real typing box
            // (movie 'MPChatLog'); the single-player prefab has no text field at all, so
            // nothing can be typed there. Opened, the layer takes the whole keyboard
            // without a sound, which trapped blind players (the character stopped
            // moving). Round 96 (the user's ask): the overlay becomes a screen while it
            // is open (IsInspectingMessages, the game's own "is it open" test). It says
            // what it is, reads the messages on the arrows, keeps the mission and map
            // keys quiet meanwhile, and says when it has closed. Its name is the game's
            // own, from the option that switches it off ("Enable Event Log").
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.Multiplayer.MPChatVM",
                new ScreenDescriptor("Chat log")
                {
                    IsOverlay = true,
                    OverlaySession = ("IsInspectingMessages", new ScreenDescriptor("Event log")
                    {
                        AttachHint = EventLogHint,
                        CustomListSource = CreateEventLogSource,
                        SuppressEnterActivation = true,
                        SessionClosedAnnouncement = "Event log closed.",
                    }),
                });

            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.InitialMenu.InitialMenuVM",
                new ScreenDescriptor("Main menu")
                {
                    ListPropertyName = "MenuOptions",
                    ItemTextProperty = "NameText",
                    ItemDisabledProperty = "IsDisabled",
                    ItemHiddenProperty = "IsHidden",
                    ItemActivateMethod = "ExecuteAction",
                    // The game can put the campaign start screen up before this menu
                    // (see there): the menu then lies behind it.
                    YieldsToHigherPriority = true,
                });

            // The campaign start screen (v1.5.7): the main menu's Sandbox entry opens it
            // over the menu as a focus-taking global layer (torn down without
            // ReleaseMovie; the dead-layer purge drops our context). Enter and Escape stay
            // the view's own: Confirm runs ExecuteConfirm once a start is chosen (always
            // on the advanced stage) and Exit runs ExecuteCancel (back a stage, or close);
            // R randomizes only the mouse-hovered option, so Space does it here.
            registry.Register(
                "SandBox.ViewModelCollection.CampaignStartingOptions.CampaignStartingOptionsVM",
                new ScreenDescriptor("Campaign start")
                {
                    // The advanced stage's own title; the first stage shows none.
                    AnnounceProperties = new[] { "IsASOShown?TitleLabel" },
                    DynamicAttachHint = DescribeStartingOptionsKeys,
                    CustomListSource = CreateStartingOptionsSource,
                    ItemInspect = InspectStartingOption,
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                    // The two stages share one ViewModel: the flip restarts the screen.
                    ReannounceOnPropertyChange = new[] { "IsASOShown" },
                    ReannounceRestartsScreen = true,
                    // Round 129, from a session's log and the game's code (v1.5.7,
                    // SandBoxViewSubModule.OnBeforeInitialModuleScreenSetAsRoot): when a
                    // campaign that was started with changed advanced options is left on
                    // the way back to the main menu, the game puts this screen up again
                    // BEFORE the menu, in front of it and with the keyboard. The menu,
                    // which loads later, yields to it.
                    StackPriority = 10,
                });

            // GauntletFullScreenNoticeView (a GlobalLayer over the main menu): the one-time
            // War Sails / in-game-purchases notice, shown until confirmed once
            // (BannerlordConfig.IAPNoticeConfirmed). Its layer tears down without ReleaseMovie,
            // hence PopContextOnActivate. ExecuteCloseNotice persists the confirmation.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.FullScreenNoticeVM",
                new ScreenDescriptor("Notice")
                {
                    AnnounceProperties = new[] { "NoticeContentText" },
                    AttachHint = "Press Enter to confirm.",
                    ActivateMethod = "ExecuteCloseNotice",
                    PopContextOnActivate = true,
                });

            // First-run display calibration chain at the main menu, shown while
            // engine_config brightness_calibrated < 4: brightness popup, then exposure popup
            // (GauntletInitialScreen.OnCloseBrightness -> OpenExposureControl). Announce-only:
            // the initial screen's own tick already maps Enter->ExecuteConfirm and
            // Escape->ExecuteCancel for these, and both close paths call ReleaseMovie, which
            // pops our context. Accepting persists brightness_calibrated = 4.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.GameOptions.BrightnessOptionVM",
                new ScreenDescriptor("Brightness calibration")
                {
                    AnnounceProperties = new[] { "ExplanationText" },
                    AttachHint = "Press Enter to accept, or Escape to cancel.",
                });
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.GameOptions.ExposureOptionVM",
                new ScreenDescriptor("Exposure adjustment")
                {
                    AnnounceProperties = new[] { "ExplanationText" },
                    AttachHint = "Press Enter to accept, or Escape to cancel.",
                });

            // In-game pause menu (ESC in campaign/mission). Same list shape as the main menu;
            // items have no hidden concept. Title is often empty and skipped automatically.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.EscapeMenu.EscapeMenuVM",
                new ScreenDescriptor("Pause menu")
                {
                    AnnounceProperties = new[] { "Title" },
                    ListPropertyName = "MenuItems",
                    ItemTextProperty = "ActionText",
                    ItemDisabledProperty = "IsDisabled",
                    ItemActivateMethod = "ExecuteAction",
                });

            // Options screen (movie 'Options'). Tabbed host: Tab/Shift+Tab drive the game's
            // own SelectNext/PreviousCategory (availability + wrap handled by the game);
            // grouped categories (Gameplay/Audio/Video/Performance) narrate as adjustable
            // option lists; GameKeys/Gamepad tabs announce as not narrated yet. Enter and
            // Escape stay native — the screen's tick maps them to save-and-close and
            // discard-and-close (verified) — so item activation lives on Space.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.GameOptions.OptionsVM",
                new ScreenDescriptor("Options")
                {
                    AttachHint = "Tab switches categories. Up and down move, left and right adjust, "
                        + "Space presses buttons. Enter saves and closes, Escape discards changes.",
                    AnnounceCurrentAfterActivate = true,
                    TabbedOptions = new TabbedOptionsDescriptor(),
                });

            // Campaign options (escape menu -> Campaign options; movie 'CampaignOptions').
            // The list lives on a nested controller — dotted path. Values are read-only for
            // now (difficulty selectors etc. announce as "Name: value"); adjustment later.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.CampaignOptionsVM",
                new ScreenDescriptor("Campaign options")
                {
                    AttachHint = "Up and down browse. Values are read-only for now. Escape closes.",
                    ListPropertyName = "OptionsController.Options",
                    ItemTextProperty = "Name",
                    ItemTextSecondaryProperty = "ValueAsString",
                    ItemDisabledProperty = "IsDisabled",
                    SuppressEnterActivation = true,
                });

            // Multi-selection dialogs ("Save and Exit / Exit to Main Menu" and friends):
            // registered at the derived type, so it wins over the PopUpBaseVM base
            // registration. Elements toggle via the IsSelected setter (no execute method —
            // the setter fires the game's own selection callback); Enter confirms natively.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries.MultiSelectionQueryPopUpVM",
                new ScreenDescriptor("Dialog")
                {
                    AnnounceProperties = new[] { "TitleText", "PopUpLabel" },
                    AttachHint = "Up and down browse choices, Space toggles selection, "
                        + "Enter confirms, Escape cancels.",
                    ListPropertyName = "InquiryElements",
                    ItemTextProperty = "Text",
                    ItemSelectedProperty = "IsSelected",
                    ItemEnabledProperty = "IsEnabled",
                    ItemHiddenProperty = "IsFilteredOut",
                    ItemActivateToggleProperty = "IsSelected",
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                });

            // Text-input inquiries (family name after the hideout, save names): registered
            // at the derived type, so it wins over the PopUpBaseVM base registration.
            // The game's field receives typing natively and rewrites InputText per
            // keystroke (verified: the setter fires the string-typed change event and
            // runs the validator) — the echo mechanics speak each keystroke, deletions,
            // and the validator's reason when the name is not allowed. Enter/Escape stay
            // native (the query manager maps Confirm/Exit; Confirm only while the input
            // is valid). Obfuscated fields are never echoed.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries.TextQueryPopUpVM",
                new ScreenDescriptor("Dialog")
                {
                    AnnounceProperties = new[] { "TitleText", "PopUpLabel", "InputText" },
                    TextEchoProperty = "InputText",
                    TextEchoObfuscatedProperty = "IsInputObfuscated",
                    TextEchoValidationProperty = "DoneButtonDisabledReasonHint.HintText",
                    DynamicAttachHint = (viewModel, log) =>
                    {
                        const string typing = "Type to edit; typing is echoed. Up arrow re-reads the text.";
                        string? buttons = BuildPopUpButtonsHint(viewModel, log);
                        return buttons == null ? typing : $"{typing} {buttons}";
                    },
                });

            // The banner editor (movie 'BannerEditor'): pushed after naming the clan in
            // the tutorial's post-hideout flow, and openable from clan management later.
            // Announce-only: the view maps Confirm->ExecuteDone and Exit->ExecuteCancel
            // (decompile-verified), so Enter accepts the default banner and moves on.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.BannerEditorVM",
                new ScreenDescriptor("Banner editor")
                {
                    AnnounceProperties = new[] { "Title", "Description" },
                    AttachHint = "Visual banner design, not narrated yet. "
                        + "Press Enter to accept the banner and continue, Escape to cancel.",
                });

            // Standard inquiry dialogs (InformationManager.ShowInquiry et al.), movie
            // 'SingleQueryPopup' and friends via GauntletQueryManager. Registered at the BASE
            // type so Single/Text/MultiSelection queries all resolve through the base-type
            // walk. Announce-only: the query manager's own tick maps Confirm->OK and
            // Exit->Cancel on its focused layer, and CloseQuery calls ReleaseMovie (verified),
            // which pops our context.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries.PopUpBaseVM",
                new ScreenDescriptor("Dialog")
                {
                    AnnounceProperties = new[] { "TitleText", "PopUpLabel" },
                    DynamicAttachHint = BuildPopUpButtonsHint,
                });
        }
    }
}
