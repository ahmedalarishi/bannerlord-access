using System;
using BannerlordAccess.Services;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// Gives the encyclopedia's REAL search box keyboard focus for our search sessions.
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
            return ReferenceEquals(context.EventManager.FocusedWidget, field);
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
