using System;
using System.Collections.Generic;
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

        private const BindingFlags StaticMembers =
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>
        /// Reads a property, warning and returning default when it is absent. Dotted paths
        /// walk nested ViewModels ("DialogController.DialogText"); a null value anywhere
        /// along the chain returns default silently (an absent inner VM is a legitimate
        /// state, a missing property name is a bug worth a warning).
        /// </summary>
        internal static T ReadProperty<T>(object? target, string? propertyName, LogService log)
        {
            if (target == null || propertyName == null)
            {
                return default!;
            }

            int lastDot = propertyName.LastIndexOf('.');
            if (lastDot >= 0)
            {
                foreach (string segment in propertyName.Substring(0, lastDot).Split('.'))
                {
                    target = ReadProperty<object>(target, segment, log);
                    if (target == null)
                    {
                        return default!;
                    }
                }

                propertyName = propertyName.Substring(lastDot + 1);
            }

            object? value;
            PropertyInfo? property = target.GetType().GetProperty(propertyName, InstanceMembers);
            if (property != null)
            {
                value = property.GetValue(target);
            }
            else
            {
                // The game exposes some narration-relevant members as public fields
                // (HintViewModel.HintText) — fall back before declaring a miss.
                FieldInfo? field = target.GetType().GetField(propertyName, InstanceMembers);
                if (field == null)
                {
                    log.WarnOnce($"Type {target.GetType().FullName} has no property or field '{propertyName}'; using default.");
                    return default!;
                }

                value = field.GetValue(target);
            }

            return value is T typed ? typed : default!;
        }

        /// <summary>
        /// Reads a property or field and speaks its ToString — for values that are
        /// TextObjects rather than strings (hints, tooltips). Null or empty becomes null.
        /// </summary>
        internal static string? ReadPropertyAsText(object? target, string? propertyName, LogService log)
        {
            object? value = ReadProperty<object>(target, propertyName, log);
            string? text = value?.ToString();
            return string.IsNullOrEmpty(text) ? null : text;
        }

        /// <summary>Writes a property value; logs and returns false when absent, read-only, or throwing.</summary>
        internal static bool WriteProperty(object? target, string? propertyName, object? value, LogService log)
        {
            if (target == null || propertyName == null)
            {
                return false;
            }

            PropertyInfo? property = target.GetType().GetProperty(propertyName, InstanceMembers);
            if (property == null || property.GetSetMethod(nonPublic: true) == null)
            {
                log.Warn($"Type {target.GetType().FullName} has no writable property '{propertyName}'.");
                return false;
            }

            try
            {
                property.SetValue(target, value);
                return true;
            }
            catch (Exception exception)
            {
                log.Error($"Writing '{propertyName}' on {target.GetType().Name} failed.", exception);
                return false;
            }
        }

        /// <summary>Invokes a parameterless method and returns its result; null when absent or throwing.</summary>
        internal static object? InvokeParameterlessFunction(object? target, string? methodName, LogService log)
        {
            if (target == null || methodName == null)
            {
                return null;
            }

            MethodInfo? method = target.GetType().GetMethod(methodName, InstanceMembers, null, Type.EmptyTypes, null);
            if (method == null)
            {
                log.Error($"Type {target.GetType().FullName} has no parameterless method '{methodName}'.");
                return null;
            }

            try
            {
                return method.Invoke(target, null);
            }
            catch (Exception exception)
            {
                log.Error($"Invoking '{methodName}' on {target.GetType().Name} failed.", exception);
                return null;
            }
        }

        /// <summary>
        /// Reads a field declared anywhere up the type's hierarchy, private ones included
        /// (Type.GetField never returns a base class's private field for a derived
        /// instance: a ChairUsePoint's pair state is declared on AnimationPoint). False
        /// when no such field exists; nothing is logged, the caller decides what a miss
        /// means.
        /// </summary>
        internal static bool TryReadInheritedField(object? target, string fieldName, out object? value)
        {
            value = null;
            for (Type? type = target?.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo? field = type.GetField(fieldName, InstanceMembers | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    value = field.GetValue(target);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Invokes a parameterless method declared anywhere up the type's hierarchy,
        /// private ones included. False when no such method exists or it throws (the
        /// throw is logged); a miss itself is not logged, the caller decides.
        /// </summary>
        internal static bool TryInvokeInheritedFunction(object? target, string methodName, LogService log, out object? result)
        {
            result = null;
            for (Type? type = target?.GetType(); type != null; type = type.BaseType)
            {
                MethodInfo? method = type.GetMethod(
                    methodName, InstanceMembers | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                if (method == null)
                {
                    continue;
                }

                try
                {
                    result = method.Invoke(target, null);
                    return true;
                }
                catch (Exception exception)
                {
                    log.Error($"Invoking '{methodName}' on {target!.GetType().Name} failed.", exception);
                    return false;
                }
            }

            return false;
        }

        /// <summary>Narration reads must never take the game down; failures are logged, defaults returned.</summary>
        internal static T Guard<T>(LogService log, string what, T fallback, Func<T> read)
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

        /// <summary>Invokes a parameterless method; logs an error and returns false when absent or throwing.</summary>
        /// <summary>
        /// Like InvokeParameterlessMethod, but a missing method is a quiet no-op — for
        /// per-item hooks over mixed lists where only some item types have the method
        /// (a save's ExecuteSelection; group headers have none).
        /// </summary>
        internal static bool TryInvokeParameterlessMethod(object? target, string? methodName, LogService log)
        {
            if (target == null || methodName == null)
            {
                return false;
            }

            MethodInfo? method = target.GetType().GetMethod(methodName, InstanceMembers, null, Type.EmptyTypes, null);
            if (method == null)
            {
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

        /// <summary>
        /// Invokes a method that takes arguments — some game commands bind with a
        /// parameter (the kingdom decision's support-strength buttons call
        /// OnSupportStrengthChange(int)). Argument types must match the method's
        /// signature; absence or a throw is logged and returns false.
        /// </summary>
        internal static bool InvokeMethodWithArgs(object? target, string? methodName, object[] args, LogService log)
        {
            if (target == null || methodName == null)
            {
                return false;
            }

            var argumentTypes = new Type[args.Length];
            for (int i = 0; i < args.Length; i++)
            {
                argumentTypes[i] = args[i]?.GetType() ?? typeof(object);
            }

            MethodInfo? method = target.GetType().GetMethod(methodName, InstanceMembers, null, argumentTypes, null);
            if (method == null)
            {
                log.Error($"Type {target.GetType().FullName} has no method '{methodName}' taking ({string.Join(", ", Array.ConvertAll(argumentTypes, t => t.Name))}).");
                return false;
            }

            try
            {
                method.Invoke(target, args);
                return true;
            }
            catch (Exception exception)
            {
                log.Error($"Invoking '{methodName}' on {target.GetType().Name} failed.", exception);
                return false;
            }
        }

        /// <summary>
        /// Invokes a method matched by parameter count and assignability rather than
        /// exact runtime types — for game methods declared against base classes of the
        /// values at hand (the board game's MovePawnToTile(PawnBase, TileBase, bool,
        /// bool) receives a PawnTablut and a Tile2D). Walks the type hierarchy so
        /// inherited protected and private methods are reachable; a null argument
        /// matches any reference-type parameter. Absence or a throw is logged; the
        /// return value is null then and for void methods.
        /// </summary>
        internal static bool TryInvokeCompatibleMethod(
            object? target, string? methodName, object?[] args, LogService log, out object? result)
        {
            result = null;
            if (target == null || methodName == null)
            {
                return false;
            }

            MethodInfo? method = FindCompatibleMethod(target.GetType(), methodName, args);
            if (method == null)
            {
                log.Error($"Type {target.GetType().FullName} has no method '{methodName}' accepting "
                    + $"({string.Join(", ", Array.ConvertAll(args, a => a?.GetType().Name ?? "null"))}).");
                return false;
            }

            try
            {
                result = method.Invoke(target, args);
                return true;
            }
            catch (Exception exception)
            {
                log.Error($"Invoking '{methodName}' on {target.GetType().Name} failed.", exception);
                return false;
            }
        }

        /// <summary>
        /// Calls a static function of a helper of the game's (round 163), found as
        /// <see cref="TryInvokeCompatibleMethod"/> finds a method, and gives back what it gives.
        /// Null where it is not there or throws, which is logged once: a row asks at every key.
        /// </summary>
        internal static object? InvokeStaticFunction(Type helper, string methodName, object?[] args, LogService log)
        {
            MethodInfo? method = FindCompatibleMethod(helper, methodName, args, StaticMembers);
            if (method == null)
            {
                log.ErrorOnce($"Type {helper.FullName} has no static method '{methodName}' accepting "
                    + $"({string.Join(", ", Array.ConvertAll(args, a => a?.GetType().Name ?? "null"))}).");
                return null;
            }

            try
            {
                return method.Invoke(null, args);
            }
            catch (Exception exception)
            {
                log.ErrorOnce($"Calling '{methodName}' on {helper.Name} failed.", exception);
                return null;
            }
        }

        private static MethodInfo? FindCompatibleMethod(
            Type declaringType, string methodName, object?[] args, BindingFlags members = InstanceMembers)
        {
            for (Type? type = declaringType; type != null; type = type.BaseType)
            {
                foreach (MethodInfo candidate in type.GetMethods(members | BindingFlags.DeclaredOnly))
                {
                    if (candidate.Name != methodName)
                    {
                        continue;
                    }

                    ParameterInfo[] parameters = candidate.GetParameters();
                    if (parameters.Length != args.Length)
                    {
                        continue;
                    }

                    bool compatible = true;
                    for (int i = 0; i < parameters.Length && compatible; i++)
                    {
                        Type parameterType = parameters[i].ParameterType;
                        compatible = args[i] == null
                            ? !parameterType.IsValueType
                            : parameterType.IsInstanceOfType(args[i]);
                    }

                    if (compatible)
                    {
                        return candidate;
                    }
                }
            }

            return null;
        }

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

        /// <summary>
        /// Reads a list-valued property (dotted paths supported) as the non-null items it
        /// holds right now — the live re-query behind every flattened screen list. A
        /// missing or non-list member reads as empty (the miss is logged by ReadProperty).
        /// </summary>
        internal static List<object> ReadList(object? host, string listPath, LogService log)
        {
            var items = new List<object>();
            if (ReadProperty<object>(host, listPath, log) is System.Collections.IList list)
            {
                foreach (object? item in list)
                {
                    if (item != null)
                    {
                        items.Add(item);
                    }
                }
            }

            return items;
        }
    }
}
