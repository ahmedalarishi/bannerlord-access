using System;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// A typed option row of the game's: a toggle, a slider or a selector, read and changed
    /// through the row's own members (round 133, taken out of the campaign start screen for
    /// the campaign options). Read from the game's code, v1.5.7: the campaign start screen's
    /// StartingOptionVM and the campaign options' CampaignOptionItemVM number the three alike,
    /// 0 a toggle, 1 a slider, 2 a selector, and share the toggle's and the slider's other
    /// members. Each names the slider's value and the selector its own way, so a screen names
    /// those two. The row's setters commit as the game's widgets do, and everything is read
    /// anew on every call.
    /// </summary>
    internal sealed class TypedOptionRow
    {
        internal const int Toggle = 0;

        internal const int Slider = 1;

        internal const int Selector = 2;

        private readonly string _sliderValue;

        private readonly string _selector;

        private readonly Func<object, string?>? _choiceDescription;

        private readonly LogService _log;

        // Left and Right through a selector's choices, the closed ones too (round 129).
        private readonly SelectorWalk _walk;

        /// <param name="sliderValueProperty">The slider's value as a number, read and written.</param>
        /// <param name="selectorProperty">The row's selector.</param>
        /// <param name="log">Where a failed read is told.</param>
        /// <param name="choiceDescription">What a selector says after a new choice, where its screen shows one.</param>
        public TypedOptionRow(
            string sliderValueProperty,
            string selectorProperty,
            LogService log,
            Func<object, string?>? choiceDescription = null)
        {
            _sliderValue = sliderValueProperty;
            _selector = selectorProperty;
            _log = log;
            _choiceDescription = choiceDescription;
            _walk = new SelectorWalk(log);
        }

        /// <summary>The game's number for what kind of row it is.</summary>
        public int KindOf(object? option) => ReflectionAccess.ReadProperty<int>(option, "OptionType", _log);

        /// <summary>A slider goes on while Left or Right is held. A switch would flicker, and the choices of a selector go round.</summary>
        public RowMarks MarksOf(object? option) =>
            option != null && KindOf(option) == Slider ? RowMarks.Scale : RowMarks.None;

        /// <summary>Why Space does nothing on a slider or a selector; null on every other row.</summary>
        public string? WhyNothingIsPressed(object? option)
        {
            int kind = option == null ? Toggle : KindOf(option);
            return kind == Slider || kind == Selector ? ListNavigator.ArrowsChangeIt : null;
        }

        /// <summary>The value as the screen shows it: "on", "1.5", "Realistic". Null for a kind this does not read.</summary>
        public string? Value(object option)
        {
            switch (KindOf(option))
            {
                case Toggle:
                    return OptionWords.OnOrOff(IsOn(option));
                case Slider:
                    return Text(option, "ValueAsString");
                case Selector:
                    return Text(ReflectionAccess.ReadProperty<object>(SelectorOf(option), "SelectedItem", _log), "StringItem");
                default:
                    return null;
            }
        }

        /// <summary>What kind of option it is and its value, as a row says them: "selector, Realistic, 3 of 3". Null for a kind this does not read.</summary>
        public string? KindAndValue(object option)
        {
            switch (KindOf(option))
            {
                case Toggle:
                    return $"{OptionWords.Toggle()}, {Value(option)}";
                case Slider:
                    return $"{OptionWords.Slider()}, {Value(option)}";
                case Selector:
                    return $"{OptionWords.Selector()}, {Choice(option)}";
                default:
                    return null;
            }
        }

        /// <summary>
        /// One press of Left or Right: a toggle flips, a slider moves a tenth of its range, or
        /// one when it is discrete, and a selector moves one choice. What the row then says, or
        /// null for a kind this does not change.
        /// </summary>
        public string? Step(object option, int direction)
        {
            switch (KindOf(option))
            {
                case Toggle:
                {
                    bool on = !IsOn(option);
                    ReflectionAccess.WriteProperty(option, "ValueAsBoolean", on, _log);
                    return OptionWords.OnOrOff(on);
                }

                case Slider:
                {
                    float value = ReflectionAccess.ReadProperty<float>(option, _sliderValue, _log);
                    float min = ReflectionAccess.ReadProperty<float>(option, "MinRange", _log);
                    float max = ReflectionAccess.ReadProperty<float>(option, "MaxRange", _log);
                    bool discrete = ReflectionAccess.ReadProperty<bool>(option, "IsDiscrete", _log);
                    float target = value + direction * (discrete ? 1f : (max - min) / 10f);
                    if (discrete)
                    {
                        target = (float)Math.Round(target);
                    }

                    target = Math.Max(min, Math.Min(max, target));
                    ReflectionAccess.WriteProperty(option, _sliderValue, target, _log);
                    return Text(option, "ValueAsString");
                }

                case Selector:
                {
                    // One choice a press. A choice that cannot be chosen is stopped on
                    // and said with the game's reason, and the game keeps its choice
                    // (the owner's ruling, round 129: the game's own arrows step over it).
                    string? closedChoice = _walk.Step(SelectorOf(option), direction);
                    if (closedChoice != null)
                    {
                        return closedChoice;
                    }

                    string choice = Choice(option);
                    string? description = _choiceDescription?.Invoke(option);
                    return string.IsNullOrWhiteSpace(description) ? choice : $"{choice}. {description}";
                }

                default:
                    return null;
            }
        }

        /// <summary>The cursor landed on a row, or a row was read again: a walk through a selector starts from the game's choice.</summary>
        public void StartOver() => _walk.StartOver();

        private bool IsOn(object option) => ReflectionAccess.ReadProperty<bool>(option, "ValueAsBoolean", _log);

        private object? SelectorOf(object option) => ReflectionAccess.ReadProperty<object>(option, _selector, _log);

        // The selector's choice and its place among the choices: "Realistic, 3 of 3".
        private string Choice(object option)
        {
            object? selector = SelectorOf(option);
            string chosen = Text(ReflectionAccess.ReadProperty<object>(selector, "SelectedItem", _log), "StringItem");
            int index = ReflectionAccess.ReadProperty<int>(selector, "SelectedIndex", _log);
            int count = ReflectionAccess.ReadList(selector, "ItemList", _log).Count;
            return count > 0 ? $"{chosen}, {RowWords.Position(index + 1, count)}" : chosen;
        }

        private string Text(object? target, string property) =>
            (ReflectionAccess.ReadProperty<string>(target, property, _log) ?? string.Empty).Trim();
    }
}
