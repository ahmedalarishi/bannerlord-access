using System;
using System.Collections;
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
        private const string UnnamedItemText = "Unnamed";
        private const BindingFlags InstanceMembers =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        public static ListSource? TryCreate(object viewModel, ScreenDescriptor descriptor, LogService log)
        {
            if (descriptor.ListPropertyName == null)
            {
                return null; // Screen narrates without list navigation.
            }

            PropertyInfo? listProperty = viewModel.GetType().GetProperty(descriptor.ListPropertyName, InstanceMembers);
            if (listProperty == null)
            {
                log.Error(
                    $"Descriptor '{descriptor.ScreenName}' names list property '{descriptor.ListPropertyName}' " +
                    $"but {viewModel.GetType().FullName} has no such property.");
                return null;
            }

            IList? ReadList()
            {
                object? value = listProperty.GetValue(viewModel);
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
                textAt: index => Guard(log, "text", UnnamedItemText, () =>
                {
                    object? item = ItemAt(index);
                    string? text = ReflectionAccess.ReadProperty<string>(item, descriptor.ItemTextProperty, log);
                    string composed = string.IsNullOrEmpty(text) ? UnnamedItemText : text!;
                    if (descriptor.ItemTextSecondaryProperty != null)
                    {
                        string? secondary = ReflectionAccess.ReadProperty<string>(
                            item, descriptor.ItemTextSecondaryProperty, log);
                        if (!string.IsNullOrEmpty(secondary))
                        {
                            composed += $": {secondary}";
                        }
                    }

                    if (descriptor.ItemSelectedProperty != null
                        && ReflectionAccess.ReadProperty<bool>(item, descriptor.ItemSelectedProperty, log))
                    {
                        composed += ", selected";
                    }

                    return composed;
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
                    ReflectionAccess.InvokeParameterlessMethod(ItemAt(index), descriptor.ItemActivateMethod, log);
                    return null;
                }),
                itemAt: index => Guard<object?>(log, "item access", null, () => ItemAt(index)));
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
