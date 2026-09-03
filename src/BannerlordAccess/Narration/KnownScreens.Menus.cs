using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Main menu, notices, the options screen, the pause menu, campaign options, the banner editor, and the standard dialogs.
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

        /// <summary>Main menu, notices, the options screen, the pause menu, campaign options, the banner editor, and the standard dialogs.</summary>
        private static void RegisterMenus(ScreenDescriptorRegistry registry)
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
