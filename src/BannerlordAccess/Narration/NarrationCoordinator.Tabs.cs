using System;
using System.Collections.Generic;
using System.Text;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Tab switching: the options host's category methods and the method-driven tabs of other screens, with the navigable list rebuilt per switch.
    /// </summary>
    public sealed partial class NarrationCoordinator
    {
        public void NextTab() => SwitchTab(tabs => tabs.NextTabMethod, +1);

        public void PreviousTab() => SwitchTab(tabs => tabs.PreviousTabMethod, -1);

        private void SwitchTab(Func<TabbedOptionsDescriptor, string> methodSelector, int focusDirection)
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            TabbedOptionsDescriptor? tabs = context?.Descriptor.TabbedOptions;
            if (context == null)
            {
                return;
            }

            if (tabs == null)
            {
                // Non-Options tabbed screens (the appearance screen) declare the game's
                // own tab methods directly; the live source shows the new tab's rows.
                if (context.Descriptor.TabNextMethod != null && context.Descriptor.TabPreviousMethod != null)
                {
                    string method = focusDirection > 0
                        ? context.Descriptor.TabNextMethod
                        : context.Descriptor.TabPreviousMethod;
                    if (ReflectionAccess.InvokeParameterlessMethod(context.ViewModel, method, _log))
                    {
                        _playActivationSound?.Invoke();
                        string? announcement = context.Descriptor.TabAnnounce == null
                            ? null
                            : ReflectionAccess.Guard<string?>(_log, "tab announce", null,
                                () => context.Descriptor.TabAnnounce(context.ViewModel, _log));
                        if (!string.IsNullOrEmpty(announcement))
                        {
                            _screenReader.Announce(announcement!, AnnouncementPriority.Interrupt);
                        }
                    }

                    return;
                }

                // Game menus bind Tab as the universal LEAVE key (pressing it departs
                // the settlement) — such screens yield Tab to the game entirely and
                // panel focus rides its own key via CyclePanelFocus.
                if (context.Descriptor.SuppressTabFocusCycle)
                {
                    return;
                }

                // No tab host focused: Tab cycles focus across stacked contexts instead
                // (settlement menu and its people panel coexist on the same screen).
                CycleContextFocus(focusDirection);
                return;
            }

            ReflectionAccess.InvokeParameterlessMethod(context.ViewModel, methodSelector(tabs), _log);
            RefreshTabView(context);
            _screenReader.Announce(ComposeParts(context.TabParts), AnnouncementPriority.Interrupt);
        }

        /// <summary>Reads the host's active category and rebuilds navigator/adjuster/announcement parts.</summary>
        private void RefreshTabView(NarrationContext context)
        {
            TabbedOptionsDescriptor tabs = context.Descriptor.TabbedOptions!;
            object? activeCategory = ReflectionAccess.InvokeParameterlessFunction(
                context.ViewModel, tabs.ActiveCategoryMethod, _log);
            string tabName = activeCategory == null
                ? "Unknown"
                : ReflectionAccess.ReadProperty<string>(activeCategory, tabs.CategoryNameProperty, _log) ?? "Unnamed";

            OptionListSource? source = activeCategory == null
                ? null
                : OptionCategorySourceFactory.TryCreate(activeCategory, _log);

            context.TabParts.Clear();
            context.TabParts.Add($"{tabName} tab");
            if (source == null)
            {
                context.TabParts.Add("Not narrated yet");
                context.Navigator = null;
                context.Source = null;
                context.AdjustAt = null;
                _log.Info($"Tab '{tabName}' has no narratable option shape.");
            }
            else
            {
                context.Navigator = new ListNavigator(source.List);
                context.Source = source.List;
                context.AdjustAt = source.AdjustAt;
                _log.Info($"Tab '{tabName}' attached with adjustable option list.");
            }
        }
    }
}
