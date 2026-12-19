using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The game's record of the last click, left on a widget as a real click leaves it (round
    /// 154; round 150 for the encyclopedia's search box). Each layer's event manager keeps the
    /// widget the mouse last went down on and the one it last came up on, with setters it keeps
    /// to itself (EventManager.DispatchEvent and MouseUp, read from the game's code, v1.5.7).
    /// Some of the game's widgets act on those records: the encyclopedia's search bar shows its
    /// results only after a press on its box, and the town's governor list shuts itself unless
    /// the last click was on its own button (AutoClosePopupWidget). A keyboard player clicks
    /// nothing, so the mod leaves the records where a click would, and only the records: the
    /// widget's own handling of a press is not run, and the focus stays where it is. A button
    /// then does nothing on a later release, as it acts only on a press it saw itself
    /// (ButtonWidget.OnMouseReleased), and a real click elsewhere writes both records anew.
    /// </summary>
    internal static class ClickRecord
    {
        /// <summary>The widget the mouse last went down on (EventManager, v1.5.7).</summary>
        internal const string PressedOn = "LatestMouseDownWidget";

        /// <summary>The widget the mouse last came up on (EventManager, v1.5.7).</summary>
        internal const string ReleasedOn = "LatestMouseUpWidget";

        /// <summary>
        /// Leaves both records on the widget, as a click that went down and came up on it. The
        /// game keeps a record only of a widget that hangs in its tree. False where either was
        /// not left: the caller warns, once, with what failed, where, and what follows.
        /// </summary>
        internal static bool Leave(EventManager events, Widget widget, LogService log) =>
            ReflectionAccess.WriteProperty(events, PressedOn, widget, log)
            && ReflectionAccess.WriteProperty(events, ReleasedOn, widget, log)
            && ReferenceEquals(events.LatestMouseDownWidget, widget)
            && ReferenceEquals(events.LatestMouseUpWidget, widget);

        /// <summary>
        /// Leaves a click's records on a button of the movie, found by its Id among all its
        /// widgets, anew on every call: a popup that names its button opens on this
        /// (ScreenDescriptor.PopupButton). False, with a warning once, where the movie has no
        /// such button or the records were not left: the game may then shut the popup at once.
        /// </summary>
        internal static bool LeaveOnButton(GauntletMovieIdentifier movie, string buttonId, LogService log)
        {
            Widget? button = movie.Movie?.RootWidget?.FindChild(buttonId, includeAllChildren: true);
            if (button == null)
            {
                log.WarnOnce($"The movie '{movie.MovieName}' has no widget '{buttonId}': the game may shut the popup that opens on it at once.");
                return false;
            }

            if (!Leave(button.EventManager, button, log))
            {
                log.WarnOnce($"The record of a click could not be left on '{buttonId}' in the movie '{movie.MovieName}': the game may shut the popup that opens on it at once.");
                return false;
            }

            return true;
        }
    }
}
