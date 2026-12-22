using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Maps ViewModel types to their narration descriptors. Keys are type full names, not Type
    /// references, so registrations never force-load game assemblies and tests use plain classes.
    /// Resolution walks base types: a mod subclassing a vanilla ViewModel still narrates.
    /// </summary>
    public sealed class ScreenDescriptorRegistry
    {
        private readonly Dictionary<string, ScreenDescriptor> _descriptorsByTypeFullName =
            new Dictionary<string, ScreenDescriptor>(StringComparer.Ordinal);

        public void Register(string viewModelTypeFullName, ScreenDescriptor descriptor, bool overwrite = false)
        {
            // Half-configured descriptors used to register fine and stay inert in the game;
            // now they fail here — and the catalog test registers every screen per build.
            IReadOnlyList<string> problems = descriptor.Validate();
            if (problems.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Descriptor '{descriptor.ScreenName}' for '{viewModelTypeFullName}' is invalid: "
                    + string.Join(" ", problems));
            }

            if (!overwrite && _descriptorsByTypeFullName.ContainsKey(viewModelTypeFullName))
            {
                throw new InvalidOperationException(
                    $"A descriptor is already registered for '{viewModelTypeFullName}'. " +
                    "Pass overwrite: true to replace it deliberately.");
            }

            _descriptorsByTypeFullName[viewModelTypeFullName] = descriptor;
        }

        /// <summary>Every registered ViewModel type name — for tests that guard the catalog.</summary>
        internal IReadOnlyCollection<string> RegisteredTypeNames => _descriptorsByTypeFullName.Keys;

        /// <summary>Every method that a registered screen declares as a bulk move, with the view model it is on.</summary>
        internal IEnumerable<(string ViewModel, string Method)> BulkMoves =>
            _descriptorsByTypeFullName.SelectMany(screen => screen.Value.BulkMoves.Select(move => (screen.Key, move.Method)));

        /// <summary>Every method of the game's, with its type, that hears Escape on a registered screen with an Escape of the mod's.</summary>
        internal IEnumerable<(string Type, string Method)> OwnEscapes =>
            _descriptorsByTypeFullName.Values.SelectMany(screen => screen.Escape?.HeardIn ?? Array.Empty<(string, string)>());

        /// <summary>The descriptor registered under exactly this type name, or null (no base-type walk).</summary>
        internal ScreenDescriptor? Find(string viewModelTypeFullName)
        {
            return _descriptorsByTypeFullName.TryGetValue(viewModelTypeFullName, out ScreenDescriptor descriptor)
                ? descriptor
                : null;
        }

        public ScreenDescriptor? Resolve(Type viewModelType)
        {
            for (Type? type = viewModelType; type != null; type = type.BaseType)
            {
                if (type.FullName != null
                    && _descriptorsByTypeFullName.TryGetValue(type.FullName, out ScreenDescriptor descriptor))
                {
                    return descriptor;
                }
            }

            return null;
        }
    }
}
