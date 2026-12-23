using System;
using System.Collections;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Typed reading, adjusting, and activating of the game's option item ViewModels.
    /// Dispatches on the short type name (verified against decompiled v1.4.7:
    /// BooleanOptionDataVM, NumericOptionDataVM, StringOptionDataVM, ActionOptionDataVM)
    /// and reaches members via reflection, so tests use identically-named fakes.
    /// Setting an option VM's value property commits the change through the game's own path.
    /// </summary>
    public static class OptionItemReader
    {
        private const string BooleanTypeName = "BooleanOptionDataVM";
        private const string NumericTypeName = "NumericOptionDataVM";
        private const string SelectorTypeName = "StringOptionDataVM";
        private const string ActionTypeName = "ActionOptionDataVM";

        public static string DescribeType(object item, LogService log)
        {
            switch (item.GetType().Name)
            {
                case BooleanTypeName: return OptionWords.Toggle();
                case NumericTypeName: return OptionWords.Slider();
                case SelectorTypeName: return OptionWords.Selector();
                case ActionTypeName: return OptionWords.Button();
                default: return string.Empty;
            }
        }

        /// <summary>A slider goes on while Left or Right is held. A switch would flicker, and the game's own selector goes round its choices.</summary>
        public static RowMarks MarksOf(object item) =>
            item.GetType().Name == NumericTypeName ? RowMarks.Scale : RowMarks.None;

        public static string DescribeValue(object item, LogService log)
        {
            switch (item.GetType().Name)
            {
                case BooleanTypeName:
                    return OptionWords.OnOrOff(ReflectionAccess.ReadProperty<bool>(item, "OptionValueAsBoolean", log));
                case NumericTypeName:
                    return ReflectionAccess.ReadProperty<string>(item, "OptionValueAsString", log) ?? string.Empty;
                case SelectorTypeName:
                    return DescribeSelector(ReflectionAccess.ReadProperty<object>(item, "Selector", log), log);
                case ActionTypeName:
                    return ReflectionAccess.ReadProperty<string>(item, "ActionName", log) ?? string.Empty;
                default:
                    return string.Empty;
            }
        }

        /// <summary>Adjusts the item one step; returns the new value text to announce, or null when not adjustable.</summary>
        public static string? Adjust(object item, int direction, LogService log)
        {
            switch (item.GetType().Name)
            {
                case BooleanTypeName:
                {
                    bool newValue = !ReflectionAccess.ReadProperty<bool>(item, "OptionValueAsBoolean", log);
                    ReflectionAccess.WriteProperty(item, "OptionValueAsBoolean", newValue, log);
                    return OptionWords.OnOrOff(newValue);
                }

                case NumericTypeName:
                {
                    float value = ReflectionAccess.ReadProperty<float>(item, "OptionValue", log);
                    float min = ReflectionAccess.ReadProperty<float>(item, "Min", log);
                    float max = ReflectionAccess.ReadProperty<float>(item, "Max", log);
                    bool isDiscrete = ReflectionAccess.ReadProperty<bool>(item, "IsDiscrete", log);
                    float step = isDiscrete
                        ? Math.Max(ReflectionAccess.ReadProperty<int>(item, "DiscreteIncrementInterval", log), 1)
                        : (max - min) / 10f;
                    float target = value + direction * step;
                    if (isDiscrete)
                    {
                        target = (float)Math.Round(target);
                    }

                    target = Math.Max(min, Math.Min(max, target));
                    ReflectionAccess.WriteProperty(item, "OptionValue", target, log);
                    return DescribeValue(item, log);
                }

                case SelectorTypeName:
                {
                    return StepSelector(ReflectionAccess.ReadProperty<object>(item, "Selector", log), direction, log);
                }

                default:
                    return null;
            }
        }

        /// <summary>Why Space does nothing on an option; null where it switches the option or presses its button.</summary>
        internal static string? WhyNothingIsPressed(object item)
        {
            switch (item.GetType().Name)
            {
                case BooleanTypeName:
                case ActionTypeName:
                    return null;
                case NumericTypeName:
                case SelectorTypeName:
                    return ListNavigator.ArrowsChangeIt;
                default:
                    return ListNavigator.NoActionHere;
            }
        }

        /// <summary>Enter on an option: toggles booleans, runs action buttons. False when the type has no activation.</summary>
        public static bool Activate(object item, LogService log)
        {
            switch (item.GetType().Name)
            {
                case BooleanTypeName:
                    return Adjust(item, +1, log) != null;
                case ActionTypeName:
                    return ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteAction", log);
                default:
                    return false;
            }
        }

        /// <summary>One press of Right, or of Left, on one of the game's selectors, through its own arrow method, and what it then stands on.</summary>
        internal static string StepSelector(object? selector, int direction, LogService log)
        {
            string method = direction > 0 ? "ExecuteSelectNextItem" : "ExecuteSelectPreviousItem";
            ReflectionAccess.InvokeParameterlessMethod(selector, method, log);
            return DescribeSelector(selector, log);
        }

        /// <summary>What one of the game's selectors stands on, with its place in the list: "Medium, 2 of 3".</summary>
        internal static string DescribeSelector(object? selector, LogService log)
        {
            if (selector == null)
            {
                return string.Empty;
            }

            object? selectedItem = ReflectionAccess.ReadProperty<object>(selector, "SelectedItem", log);
            string text = ReflectionAccess.ReadProperty<string>(selectedItem, "StringItem", log) ?? string.Empty;
            int index = ReflectionAccess.ReadProperty<int>(selector, "SelectedIndex", log);
            int count = (ReflectionAccess.ReadProperty<object>(selector, "ItemList", log) as IList)?.Count ?? 0;
            return count > 0 ? $"{text}, {RowWords.Position(index + 1, count)}" : text;
        }
    }
}
