using System;
using System.Collections.Generic;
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
                // own tab methods directly, or a function; the live source shows the new
                // tab's rows.
                ScreenDescriptor descriptor = context.Descriptor;
                if (descriptor.TabSwitch != null
                    || (descriptor.TabNextMethod != null && descriptor.TabPreviousMethod != null))
                {
                    if (TurnTab(context, focusDirection))
                    {
                        PlayPressSound(descriptor.TabSound == null
                            ? null
                            : ReflectionAccess.Guard<string?>(
                                _log, "tab sound", null, () => descriptor.TabSound(context.ViewModel, _log)));
                        if (descriptor.TabChangeProperty == null)
                        {
                            AnnounceTab(context);
                        }
                        else
                        {
                            SayTurnedTab(context);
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
            _screenReader.Announce(Sentences.Join(context.TabParts), AnnouncementPriority.Interrupt);
        }

        private bool TurnTab(NarrationContext context, int direction)
        {
            ScreenDescriptor descriptor = context.Descriptor;
            return descriptor.TabSwitch != null
                ? ReflectionAccess.Guard(
                    _log, "tab switch", false, () => descriptor.TabSwitch(context.ViewModel, _log, direction))
                : ReflectionAccess.InvokeParameterlessMethod(
                    context.ViewModel, direction > 0 ? descriptor.TabNextMethod : descriptor.TabPreviousMethod, _log);
        }

        private void AnnounceTab(NarrationContext context)
        {
            string? announcement = context.Descriptor.TabAnnounce == null
                ? null
                : ReflectionAccess.Guard<string?>(
                    _log, "tab announce", null, () => context.Descriptor.TabAnnounce(context.ViewModel, _log));
            if (!string.IsNullOrEmpty(announcement))
            {
                _screenReader.Announce(announcement!, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>A screen's tab turned, on a key of the mod's or of the game's (TabChangeProperty). Said once the switch is done.</summary>
        private void NoteTurnedTab(object viewModel, string propertyName)
        {
            foreach (NarrationContext context in _contexts)
            {
                if (ReferenceEquals(context.ViewModel, viewModel)
                    && string.Equals(context.Descriptor.TabChangeProperty, propertyName, StringComparison.Ordinal))
                {
                    context.TabTurned = true;
                }
            }
        }

        private void SayTurnedTabs()
        {
            foreach (NarrationContext context in _contexts)
            {
                if (context.TabTurned)
                {
                    SayTurnedTab(context);
                }
            }
        }

        /// <summary>
        /// The rows are another tab's now: the cursor goes to the first one, the tab row.
        /// The tab is said while the screen is in front, its own popups aside.
        /// </summary>
        private void SayTurnedTab(NarrationContext context)
        {
            context.TabTurned = false;
            ReflectionAccess.Guard(
                _log, "focus on the tab row", false, () => context.Navigator?.TryFocusVisiblePosition(0) == true);
            if (IsInFront(context))
            {
                AnnounceTab(context);
            }
        }

        /// <summary>True while the screen takes input and nothing but its own popups stands over it.</summary>
        private bool IsInFront(NarrationContext context)
        {
            for (int i = _contexts.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_contexts[i], context))
                {
                    return context.IsAvailable();
                }

                if (!ReferenceEquals(_contexts[i].Opener, context))
                {
                    return false;
                }
            }

            return false;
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
