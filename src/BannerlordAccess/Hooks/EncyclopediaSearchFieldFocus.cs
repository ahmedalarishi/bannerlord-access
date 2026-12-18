using System;
using System.Reflection;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// Gives the encyclopedia's REAL search box keyboard focus for our search sessions, as a
    /// click on it does (round 150: with what the click leaves besides the focus).
    /// Widget focus is the game's own typing mechanism: every hazardous encyclopedia
    /// handler (Q/E page keys, Backspace-back, N-close) is gated on
    /// !IsFocusedOnInput() (decompile-verified, EncyclopediaData) — exactly how sighted
    /// typing survives. The LoadMovie postfix hands over the bar layer when the
    /// 'EncyclopediaBar' movie binds, and finds this helper through the patches' way in
    /// (round 132: one object, made by the start; static before). The search box is the
    /// only editable text widget under that layer's root.
    /// </summary>
    internal sealed class EncyclopediaSearchFieldFocus
    {
        private readonly LogService _log;
        private WeakReference<GauntletLayer>? _barLayer;

        public EncyclopediaSearchFieldFocus(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        internal void SetBarLayer(GauntletLayer layer)
        {
            _barLayer = new WeakReference<GauntletLayer>(layer);
        }

        internal bool TryFocus()
        {
            GauntletLayer? layer = AliveLayer();
            UIContext? context = layer?.UIContext;
            if (context == null)
            {
                return false;
            }

            Widget? field = FindEditableText(context.Root);
            if (field == null)
            {
                _log.Warn("Encyclopedia search box widget not found under the bar layer.");
                return false;
            }

            context.EventManager.FocusedWidget = field;
            Press(context.EventManager, field);
            return ReferenceEquals(context.EventManager.FocusedWidget, field);
        }

        /// <summary>
        /// What a sighted player's click on the box leaves besides the focus, without the mouse's
        /// own place (EventManager.DispatchEvent on MousePressed, and Widget.OnMousePressed,
        /// decompile-verified v1.5.7). The box is the widget the mouse last went down on: the
        /// search bar shows its results only after such a press
        /// (EncyclopediaSearchBarBrushWidget.OnLateUpdate), and the encyclopedia's Escape clears
        /// shown results before it closes anything (EncyclopediaData.OnTick). Without it one
        /// Escape closed the whole encyclopedia (round 150). The box's "MouseDown" goes to the
        /// bar, which hands it on as the search's activation (ExecuteOnSearchActivated); the
        /// story's tutorial of the search waits for that.
        /// </summary>
        private void Press(EventManager events, Widget field)
        {
            if (!ReflectionAccess.WriteProperty(events, "LatestMouseDownWidget", field, _log) || !ReferenceEquals(events.LatestMouseDownWidget, field))
            {
                _log.WarnOnce("The encyclopedia's search box could not be marked as pressed: the game shows no results, and its Escape closes the encyclopedia.");
            }

            MethodInfo? fired = typeof(Widget).GetMethod("EventFired", BindingFlags.Instance | BindingFlags.NonPublic);
            if (fired == null)
            {
                _log.WarnOnce("Widget.EventFired was not found: the search box's press does not reach the search bar.");
                return;
            }

            try
            {
                fired.Invoke(field, new object[] { "MouseDown", new object[0] });
            }
            catch (Exception exception)
            {
                _log.ErrorOnce("The search box's press failed on its way to the search bar.", exception);
            }
        }

        internal void Release()
        {
            GauntletLayer? layer = AliveLayer();
            UIContext? context = layer?.UIContext;
            if (context != null && context.EventManager.FocusedWidget is EditableTextWidget)
            {
                context.EventManager.ClearFocus();
            }
        }

        private GauntletLayer? AliveLayer()
        {
            return _barLayer != null && _barLayer.TryGetTarget(out GauntletLayer layer) ? layer : null;
        }

        private static Widget? FindEditableText(Widget? root)
        {
            if (root == null)
            {
                return null;
            }

            if (root is EditableTextWidget)
            {
                return root;
            }

            for (int i = 0; i < root.ChildCount; i++)
            {
                Widget? match = FindEditableText(root.Children[i]);
                if (match != null)
                {
                    return match;
                }
            }

            return null;
        }
    }
}
