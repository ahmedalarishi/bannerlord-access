using System;
using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The game's campaign options as a list (round 133): the pause menu's Campaign Options
    /// screen and the last stage of character creation show the same rows, on the screen's
    /// OptionsController.Options. Read from the game's code and the screen's prefab, v1.5.7:
    /// each row is a CampaignOptionItemVM, a toggle, a slider, a selector, or a button that
    /// shows the row's name. A change commits at once, and a change can move other rows: the
    /// difficulty preset sets the difficulty rows, and a difficulty row that no longer fits
    /// the preset turns it to Custom. The owner's ruling: after the new value, one other row
    /// that moved is named with its new value, more are counted.
    /// </summary>
    internal static class CampaignOptionsList
    {
        /// <summary>The keys of both screens; each adds how it is left.</summary>
        internal const string Keys = "Up and down browse. Left and Right change the focused option, "
            + "Space switches a toggle or presses a button, Period reads its description.";

        // CampaignOptionItemVM.OptionType of a button, an ActionCampaignOptionData.
        private const int Button = 3;

        internal static ListSource Create(object viewModel, LogService log)
        {
            var typed = new TypedOptionRow("ValueAsRange", "SelectionSelector", log);

            List<object> Options() => ReflectionAccess.ReadList(viewModel, "OptionsController.Options", log);

            object? OptionAt(int index)
            {
                List<object> options = Options();
                return index >= 0 && index < options.Count ? options[index] : null;
            }

            string Name(object option) => (ReflectionAccess.ReadProperty<string>(option, "Name", log) ?? string.Empty).Trim();

            // The prefab hides a button's name label and writes the name on the button.
            string TextOf(object option)
            {
                string name = Name(option);
                string? kindAndValue = typed.KindOf(option) == Button ? OptionWords.Button() : typed.KindAndValue(option);
                return kindAndValue == null ? name : $"{name}, {kindAndValue}";
            }

            bool IsDisabled(object? option) => ReflectionAccess.ReadProperty<bool>(option, "IsDisabled", log);

            // The game's reason, from the check its row is greyed by (RefreshDisabledStatus).
            string? Reason(object? option)
            {
                object? data = ReflectionAccess.ReadProperty<object>(option, "OptionData", log);
                object? status = ReflectionAccess.InvokeParameterlessFunction(data, "GetIsDisabledWithReason", log);
                string reason = OneLine(ReflectionAccess.ReadProperty<string>(status, "DisabledReason", log));
                return reason.Length == 0 ? null : reason;
            }

            // A change through the row's own setters: what it says, then what else moved.
            // Every row is read just before and just after, within the one key press.
            string? Change(int index, Func<object, string?> change)
            {
                object? option = OptionAt(index);
                if (option == null)
                {
                    return null;
                }

                if (IsDisabled(option))
                {
                    return RowWords.Disabled(Reason(option));
                }

                List<object> options = Options();
                var before = new List<string>();
                foreach (object row in options)
                {
                    before.Add(TextOf(row));
                }

                string? said = change(option);
                if (said == null)
                {
                    return null;
                }

                var moved = new List<object>();
                for (int i = 0; i < options.Count; i++)
                {
                    if (!ReferenceEquals(options[i], option) && !string.Equals(TextOf(options[i]), before[i], StringComparison.Ordinal))
                    {
                        moved.Add(options[i]);
                    }
                }

                switch (moved.Count)
                {
                    case 0:
                        return said;
                    case 1:
                        return Sentences.Join(new[] { said, LabelValue.Join(Name(moved[0]), typed.Value(moved[0])) });
                    default:
                        return Sentences.Join(new[] { said, $"{moved.Count} other options changed" });
                }
            }

            bool Is(object? option, int kind) => option != null && typed.KindOf(option) == kind;

            return new ListSource(
                count: () => Options().Count,
                textAt: index => OptionAt(index) is object option ? TextOf(option) : string.Empty,
                isDisabledAt: index => IsDisabled(OptionAt(index)),
                isHiddenAt: _ => false,
                marksAt: index => typed.MarksOf(OptionAt(index)),
                activateAt: index =>
                {
                    object? option = OptionAt(index);
                    if (Is(option, Button))
                    {
                        ReflectionAccess.InvokeParameterlessMethod(option, "ExecuteAction", log);
                    }
                },
                itemAt: OptionAt,
                adjustAt: (index, direction) => Change(index, option => typed.Step(option, direction)),
                disabledReasonAt: index => Reason(OptionAt(index)),
                // Space switches a toggle as Right does; a button is pressed by activateAt.
                activateForResultAt: index => Is(OptionAt(index), TypedOptionRow.Toggle)
                    ? Change(index, option => typed.Step(option, 1))
                    : null,
                activationRefusalAt: index =>
                    Is(OptionAt(index), TypedOptionRow.Slider) || Is(OptionAt(index), TypedOptionRow.Selector)
                        ? ListNavigator.ArrowsChangeIt
                        : null,
                // A row reads the game's choice, so a walk through a selector's choices
                // starts from it wherever the cursor lands.
                focusAt: _ => typed.StartOver());
        }

        /// <summary>Period: the row's description, and the game's reason after it where the row has one (its hover hint).</summary>
        internal static string? Inspect(object item, LogService log)
        {
            string text = OneLine(ReflectionAccess.ReadPropertyAsText(item, "Hint.HintText", log));
            return text.Length == 0 ? null : text;
        }

        // The game's texts here put a reason on a line of its own, after an empty one.
        private static string OneLine(string? text)
        {
            var lines = new List<string>();
            foreach (string line in (text ?? string.Empty).Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.Length > 0)
                {
                    lines.Add(trimmed);
                }
            }

            return Sentences.Join(lines);
        }
    }
}
