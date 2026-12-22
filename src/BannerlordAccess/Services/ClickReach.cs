using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Whether a click of the mouse would reach a widget of the game's (round 159). Its rule is
    /// that of the search for the widget under the pointer (EventManager.CollectEnableWidgetsAt,
    /// read from the game's code, v1.5.7): the widget and each of its parents are on and show, the
    /// widget takes a click, and every parent lets its children have theirs.
    /// </summary>
    internal static class ClickReach
    {
        /// <param name="fromTheWidgetUp">The widget first, then its parents up to the root. None is a widget that is not there.</param>
        internal static bool Reaches(IEnumerable<ClickGate> fromTheWidgetUp)
        {
            bool isTheWidget = true;
            foreach (ClickGate gate in fromTheWidgetUp)
            {
                if (!gate.IsEnabled || !gate.IsVisible || !(isTheWidget ? gate.TakesClicks : gate.PassesClicksOn))
                {
                    return false;
                }

                isTheWidget = false;
            }

            return !isTheWidget;
        }
    }

    /// <summary>What a widget does with a click that comes to it.</summary>
    internal readonly struct ClickGate
    {
        internal ClickGate(bool isEnabled, bool isVisible, bool takesClicks, bool passesClicksOn)
        {
            IsEnabled = isEnabled;
            IsVisible = isVisible;
            TakesClicks = takesClicks;
            PassesClicksOn = passesClicksOn;
        }

        internal bool IsEnabled { get; }

        internal bool IsVisible { get; }

        internal bool TakesClicks { get; }

        internal bool PassesClicksOn { get; }
    }
}
