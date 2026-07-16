namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Every screen the mod narrates, as data. Adding a screen means adding a registration
    /// here — no new hook code. Type names are strings so nothing here loads game assemblies.
    /// All names below are verified against decompiled v1.4.7 binaries.
    /// </summary>
    public static class KnownScreens
    {
        public static void RegisterAll(ScreenDescriptorRegistry registry)
        {
            // GauntletInitialScreen.OnInitialize: LoadMovie("InitialScreen", new InitialMenuVM(...))
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.InitialMenu.InitialMenuVM",
                new ScreenDescriptor("Main menu")
                {
                    ListPropertyName = "MenuOptions",
                    ItemTextProperty = "NameText",
                    ItemDisabledProperty = "IsDisabled",
                    ItemHiddenProperty = "IsHidden",
                    ItemActivateMethod = "ExecuteAction",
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
                    ItemActivateAnnounceProperty = "DescriptionText",
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                });

            // Standard inquiry dialogs (InformationManager.ShowInquiry et al.), movie
            // 'SingleQueryPopup' and friends via GauntletQueryManager. Registered at the BASE
            // type so Single/Text/MultiSelection queries all resolve through the base-type
            // walk. Announce-only: the query manager's own tick maps Confirm->OK and
            // Exit->Cancel on its focused layer, and CloseQuery calls ReleaseMovie (verified),
            // which pops our context. Text-input and multi-selection contents are future work.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries.PopUpBaseVM",
                new ScreenDescriptor("Dialog")
                {
                    AnnounceProperties = new[] { "TitleText", "PopUpLabel" },
                    // The hint reflects the dialog's actual buttons: confirm-only dialogs
                    // (e.g. "requires restart") must not promise an Escape that does nothing.
                    DynamicAttachHint = (viewModel, log) =>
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
                    },
                });
        }
    }
}
