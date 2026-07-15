using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Declarative description of how one screen narrates. Registering a descriptor is all it
    /// takes to make a new screen speak — no per-screen hook code. Property names are resolved
    /// by reflection against the live ViewModel so this type stays free of game references.
    /// Two shapes are supported: list screens (menus) and popup screens (body text + one action).
    /// </summary>
    public sealed class ScreenDescriptor
    {
        public ScreenDescriptor(string screenName)
        {
            ScreenName = screenName;
        }

        /// <summary>Spoken name announced when the screen appears, e.g. "Main menu".</summary>
        public string ScreenName { get; }

        /// <summary>Name of the ViewModel property holding the navigable item list, e.g. "MenuOptions".</summary>
        public string? ListPropertyName { get; set; }

        /// <summary>Property on a list item that yields its spoken text, e.g. "NameText".</summary>
        public string? ItemTextProperty { get; set; }

        /// <summary>Optional bool property marking an item disabled, e.g. "IsDisabled".</summary>
        public string? ItemDisabledProperty { get; set; }

        /// <summary>Optional bool property marking an item hidden (skipped in navigation), e.g. "IsHidden".</summary>
        public string? ItemHiddenProperty { get; set; }

        /// <summary>Parameterless method on a list item that activates it, e.g. "ExecuteAction".</summary>
        public string? ItemActivateMethod { get; set; }

        /// <summary>
        /// String properties on the ViewModel itself, spoken (in order) right after the screen
        /// name when the screen attaches — the body of a popup/notice. Read live on every use.
        /// </summary>
        public IReadOnlyList<string> AnnounceProperties { get; set; } = Array.Empty<string>();

        /// <summary>Fixed usage hint spoken last on attach, e.g. "Press Enter to confirm."</summary>
        public string? AttachHint { get; set; }

        /// <summary>
        /// Parameterless method on the ViewModel itself, invoked by Enter when the screen has
        /// no item list — a popup's confirm/close action, e.g. "ExecuteCloseNotice".
        /// </summary>
        public string? ActivateMethod { get; set; }

        /// <summary>
        /// Drop this screen's narration context immediately after a successful ActivateMethod
        /// call. Needed when the screen's teardown never calls ReleaseMovie (e.g. GlobalLayer
        /// popups), so no release event would ever free the context.
        /// </summary>
        public bool PopContextOnActivate { get; set; }
    }
}
