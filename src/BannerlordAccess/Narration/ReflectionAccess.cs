using System;
using System.Reflection;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Shared reflection reads/invokes over live game objects. All narration reflection goes
    /// through here: failures are logged (never silent) and never propagate into the game.
    /// </summary>
    internal static class ReflectionAccess
    {
        private const BindingFlags InstanceMembers =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>Reads a property, warning and returning default when it is absent.</summary>
        internal static T ReadProperty<T>(object? target, string? propertyName, LogService log)
        {
            if (target == null || propertyName == null)
            {
                return default!;
            }

            PropertyInfo? property = target.GetType().GetProperty(propertyName, InstanceMembers);
            if (property == null)
            {
                log.Warn($"Type {target.GetType().FullName} has no property '{propertyName}'; using default.");
                return default!;
            }

            object? value = property.GetValue(target);
            return value is T typed ? typed : default!;
        }

        /// <summary>Invokes a parameterless method; logs an error and returns false when absent or throwing.</summary>
        internal static bool InvokeParameterlessMethod(object? target, string? methodName, LogService log)
        {
            if (target == null || methodName == null)
            {
                return false;
            }

            MethodInfo? method = target.GetType().GetMethod(methodName, InstanceMembers, null, Type.EmptyTypes, null);
            if (method == null)
            {
                log.Error($"Type {target.GetType().FullName} has no parameterless method '{methodName}'.");
                return false;
            }

            try
            {
                method.Invoke(target, null);
                return true;
            }
            catch (Exception exception)
            {
                log.Error($"Invoking '{methodName}' on {target.GetType().Name} failed.", exception);
                return false;
            }
        }
    }
}
