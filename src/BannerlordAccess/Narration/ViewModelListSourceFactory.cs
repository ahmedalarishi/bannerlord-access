using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Builds live ListSource accessors over any ViewModel from a descriptor's property names,
    /// via reflection — no reference to game types, so any object shape narrates and tests use
    /// plain fakes. Every delegate re-reads the ViewModel at call time (list property included):
    /// game state is never cached. Item property lookup happens per item instance, so
    /// heterogeneous item subclasses each resolve their own members.
    /// </summary>
    public static class ViewModelListSourceFactory
    {
        private const BindingFlags InstanceMembers =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        public static ListSource? TryCreate(object viewModel, ScreenDescriptor descriptor, LogService log)
        {
            if (descriptor.ListPropertyName == null)
            {
                return null; // Screen narrates without list navigation.
            }

            // Dotted paths reach nested lists (e.g. a conversation's "DialogController.AnswerList").
            string[] listPath = descriptor.ListPropertyName.Split('.');
            if (viewModel.GetType().GetProperty(listPath[0], InstanceMembers) == null)
            {
                log.Error(
                    $"Descriptor '{descriptor.ScreenName}' names list property '{descriptor.ListPropertyName}' " +
                    $"but {viewModel.GetType().FullName} has no property '{listPath[0]}'.");
                return null;
            }

            IList? ReadList()
            {
                object? current = viewModel;
                for (int i = 0; i < listPath.Length - 1 && current != null; i++)
                {
                    current = ReflectionAccess.ReadProperty<object>(current, listPath[i], log);
                }

                object? value = current == null
                    ? null
                    : ReflectionAccess.ReadProperty<object>(current, listPath[listPath.Length - 1], log);
                if (value == null)
                {
                    return null;
                }

                if (value is IList list)
                {
                    return list;
                }

                log.Warn(
                    $"List property '{descriptor.ListPropertyName}' on {viewModel.GetType().Name} " +
                    $"is a {value.GetType().Name}, which does not implement IList; treating as empty.");
                return null;
            }

            object? ItemAt(int index)
            {
                IList? list = ReadList();
                return list != null && index >= 0 && index < list.Count ? list[index] : null;
            }

            return new ListSource(
                count: () => Guard(log, "count", 0, () => ReadList()?.Count ?? 0),
                textAt: index => Guard(log, "text", ShortWords.Unnamed(), () =>
                {
                    object? item = ItemAt(index);
                    string? text = ReflectionAccess.ReadProperty<string>(item, descriptor.ItemTextProperty, log);
                    string named = string.IsNullOrEmpty(text) ? ShortWords.Unnamed() : text!;
                    if (descriptor.ItemTextSecondaryProperty != null)
                    {
                        named = LabelValue.Join(
                            named, ReflectionAccess.ReadProperty<string>(item, descriptor.ItemTextSecondaryProperty, log));
                    }

                    string rest = string.Empty;
                    if (descriptor.ItemTextExtraParts != null)
                    {
                        foreach ((string label, string property, bool skipWhenZero) in descriptor.ItemTextExtraParts)
                        {
                            string? value = ReflectionAccess.ReadProperty<object>(item, property, log)?.ToString();
                            if (string.IsNullOrEmpty(value) || (skipWhenZero && value == "0"))
                            {
                                continue;
                            }

                            rest += string.IsNullOrEmpty(label) ? $", {value}" : $", {label} {value}";
                        }
                    }

                    if (descriptor.ItemKindWord is (string kindProperty, Func<string, string?> kindWord))
                    {
                        string? kind = ReflectionAccess.ReadProperty<object>(item, kindProperty, log)?.ToString();
                        if (!string.IsNullOrEmpty(kind))
                        {
                            string? word = kindWord(kind!);
                            if (word == null)
                            {
                                log.DebugOnce($"'{descriptor.ScreenName}': the kind '{kind}' in {kindProperty} has no word; the row leaves it out.");
                            }
                            else
                            {
                                rest += $", {word}";
                            }
                        }
                    }

                    if (descriptor.ItemSelectedProperty != null
                        && ReflectionAccess.ReadProperty<bool>(item, descriptor.ItemSelectedProperty, log))
                    {
                        rest += ", " + RowWords.Selected();
                    }

                    if (descriptor.ItemFlagSuffixes != null)
                    {
                        foreach ((string property, string word) in descriptor.ItemFlagSuffixes)
                        {
                            if (ReflectionAccess.ReadProperty<bool>(item, property, log))
                            {
                                rest += $", {word}";
                            }
                        }
                    }

                    if (item != null && descriptor.ItemPictures != null)
                    {
                        foreach (string picture in descriptor.ItemPictures(item, log))
                        {
                            rest += $", {picture}";
                        }
                    }

                    return Sentences.GoOn(named, rest);
                }),
                isDisabledAt: index => Guard(log, "disabled flag", false, () =>
                {
                    object? item = ItemAt(index);
                    if (descriptor.ItemDisabledProperty != null
                        && ReflectionAccess.ReadProperty<bool>(item, descriptor.ItemDisabledProperty, log))
                    {
                        return true;
                    }

                    return descriptor.ItemEnabledProperty != null
                        && !ReflectionAccess.ReadProperty<bool>(item, descriptor.ItemEnabledProperty, log);
                }),
                isHiddenAt: index => Guard(log, "hidden flag", false,
                    () => ReflectionAccess.ReadProperty<bool>(ItemAt(index), descriptor.ItemHiddenProperty, log)),
                activateAt: index => Guard<object?>(log, "activation", null, () =>
                {
                    object? item = ItemAt(index);
                    if (descriptor.ItemActivateToggleProperty != null)
                    {
                        bool current = ReflectionAccess.ReadProperty<bool>(
                            item, descriptor.ItemActivateToggleProperty, log);
                        ReflectionAccess.WriteProperty(item, descriptor.ItemActivateToggleProperty, !current, log);
                    }
                    else
                    {
                        ReflectionAccess.InvokeParameterlessMethod(item, descriptor.ItemActivateMethod, log);
                    }

                    // Activations are logged once for every source by the coordinator
                    // (round 69: "Activated '{screen}' row: {text}"); a reflection failure
                    // above is logged by the Guard.
                    return null;
                }),
                itemAt: index => Guard<object?>(log, "item access", null, () => ItemAt(index)),
                adjustAt: null,
                disabledReasonAt: descriptor.ItemDisabledDetailProperty == null
                    ? null
                    : index => Guard<string?>(log, "disabled reason", null, () =>
                        TooltipReader.ReadHint(ItemAt(index), descriptor.ItemDisabledDetailProperty, log)),
                activationRefusalAt: _ => WhyNothingIsPressed(descriptor),
                identities: descriptor.ItemIdentity == null
                    ? null
                    : () => Guard<IReadOnlyList<object?>?>(log, "identities", null, () =>
                        ReadList()?.Cast<object>().Select(item => descriptor.ItemIdentity(item, log)).ToList()),
                whichList: descriptor.Shows == null
                    ? null
                    : () => Guard<object?>(log, "name of what the screen shows", null, () => descriptor.Shows(viewModel, log)));
        }

        /// <summary>
        /// What Space says where the list has nothing for it to do (round 162): that nothing is
        /// there, or, where the game chooses a row as the cursor comes to it, that it is chosen.
        /// </summary>
        private static string? WhyNothingIsPressed(ScreenDescriptor descriptor)
        {
            if (descriptor.ItemActivateMethod != null || descriptor.ItemActivateToggleProperty != null)
            {
                return null;
            }

            return descriptor.ItemFocusMethod != null ? RowWords.Selected() : ListNavigator.NoActionHere;
        }

        /// <summary>Narration reads must never take the game down; failures are logged, defaults returned.</summary>
        private static T Guard<T>(LogService log, string what, T fallback, Func<T> read)
        {
            try
            {
                return read();
            }
            catch (Exception exception)
            {
                log.Error($"Live {what} read failed during narration.", exception);
                return fallback;
            }
        }
    }
}
