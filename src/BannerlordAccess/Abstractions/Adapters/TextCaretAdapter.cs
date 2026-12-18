using System;
using System.Collections.Generic;
using System.Reflection;
using BannerlordAccess.Services;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.ScreenSystem;
using TaleWorlds.TwoDimension;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Reads the game's text field that has the keyboard (round 150), afresh on every call. Each
    /// active layer of the screen in front hands the typed keys to its focused widget
    /// (ScreenBase.Update and GauntletLayer.Update, read from the game's code, v1.5.7), so the
    /// field is the focused widget of the highest layer that has one; the game sorts its layers
    /// from the lowest up (ScreenManager.SortedLayers). The cursor and the selection stand in
    /// the field's text, a protected field of the widget's.
    /// </summary>
    internal sealed class TextCaretAdapter : ITextCaret
    {
        private static readonly FieldInfo? TextOfTheField =
            typeof(EditableTextWidget).GetField("_editableText", BindingFlags.Instance | BindingFlags.NonPublic);

        private readonly LogService _log;

        internal TextCaretAdapter(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
            if (TextOfTheField == null)
            {
                _log.Warn("EditableTextWidget._editableText was not found: the cursor of a text field is not said.");
            }
        }

        public CaretState? Read()
        {
            if (TextOfTheField == null)
            {
                return null;
            }

            try
            {
                List<ScreenLayer> layers = ScreenManager.SortedLayers;
                for (int index = layers.Count - 1; index >= 0; index--)
                {
                    if (layers[index] is GauntletLayer layer && layer.IsActive
                        && layer.UIContext?.EventManager?.FocusedWidget is EditableTextWidget field)
                    {
                        return TextOfTheField.GetValue(field) is EditableText text
                            ? new CaretState(text.VisibleText, text.CursorPosition, text.SelectedTextBegin, text.SelectedTextEnd)
                            : null;
                    }
                }
            }
            catch (Exception exception)
            {
                _log.ErrorOnce("The text field that has the keyboard could not be read (TextCaretAdapter.Read); its cursor is not said.", exception);
            }

            return null;
        }
    }
}
