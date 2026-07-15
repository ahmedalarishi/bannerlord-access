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
                    string? text = ReadItemProperty<string>(ItemAt(index), descriptor.ItemTextProperty, log);
                    return string.IsNullOrEmpty(text) ? UnnamedItemText : text!;
                }),
                isDisabledAt: index => Guard(log, "disabled flag", false,
                    () => ReadItemProperty<bool>(ItemAt(index), descriptor.ItemDisabledProperty, log)),
                isHiddenAt: index => Guard(log, "hidden flag", false,
                    () => ReadItemProperty<bool>(ItemAt(index), descriptor.ItemHiddenProperty, log)),
                activateAt: index => Guard<object?>(log, "activation", null, () =>
                {
                    InvokeItemMethod(ItemAt(index), descriptor.ItemActivateMethod, log);
                    return null;
                }));
        }

        private static T ReadItemProperty<T>(object? item, string? propertyName, LogService log)
        {
            if (item == null || propertyName == null)
            {
                return default!;
            }

            PropertyInfo? property = item.GetType().GetProperty(propertyName, InstanceMembers);
            if (property == null)
            {
                log.Warn($"Item type {item.GetType().FullName} has no property '{propertyName}'; using default.");
                return default!;
            }

            object? value = property.GetValue(item);
            return value is T typed ? typed : default!;
        }

        private static void InvokeItemMethod(object? item, string? methodName, LogService log)
        {
            if (item == null || methodName == null)
            {
                return;
            }

            MethodInfo? method = item.GetType().GetMethod(methodName, InstanceMembers, null, Type.EmptyTypes, null);
            if (method == null)
            {
                log.Error($"Item type {item.GetType().FullName} has no parameterless method '{methodName}'.");
                return;
            }

            method.Invoke(item, null);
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
