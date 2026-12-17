using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The game's reference assemblies, opened as metadata through MetadataLoadContext:
    /// nothing of the game is run. They are pinned to the mod's GameVersion, copied beside
    /// the tests, and hold the private members too. The contract test and the check of the
    /// names the mod reads by reflection both look into them.
    /// </summary>
    internal sealed class GameMetadata : IDisposable
    {
        private readonly MetadataLoadContext _context;
        private readonly List<Assembly> _assemblies = new List<Assembly>();
        private Assembly? _mod;

        public GameMetadata()
        {
            string directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "GameReferenceAssemblies");
            Assert.True(Directory.Exists(directory), $"Reference assemblies were not copied beside the tests: {directory}");

            // One path per simple assembly name: the game's set first, then the framework's
            // (mscorlib and friends) for the base types the ViewModels derive from.
            var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string path in Directory.GetFiles(directory, "*.dll"))
            {
                paths[Path.GetFileName(path)] = path;
            }

            foreach (string path in Directory.GetFiles(RuntimeEnvironment.GetRuntimeDirectory(), "*.dll"))
            {
                if (!paths.ContainsKey(Path.GetFileName(path)))
                {
                    paths[Path.GetFileName(path)] = path;
                }
            }

            _context = new MetadataLoadContext(new PathAssemblyResolver(paths.Values), "mscorlib");
            foreach (string path in Directory.GetFiles(directory, "*.dll"))
            {
                try
                {
                    _assemblies.Add(_context.LoadFromAssemblyPath(path));
                }
                catch (BadImageFormatException)
                {
                    // Not a managed assembly; nothing to inspect.
                }
            }
        }

        /// <summary>The game's assemblies, not the framework's.</summary>
        public IReadOnlyList<Assembly> Assemblies => _assemblies;

        /// <summary>The mod's own library, opened the same way: a type of the mod's that is built on one of the game's cannot be run here, and can be read.</summary>
        public Assembly Mod => _mod ??= _context.LoadFromAssemblyPath(typeof(ModRoot).Assembly.Location);

        /// <summary>A type of the game's by its full name; the test fails where the game has none.</summary>
        public Type Find(string fullName) =>
            _assemblies.Select(assembly => assembly.GetType(fullName)).FirstOrDefault(type => type != null)
            ?? throw new Xunit.Sdk.XunitException($"The game has no type {fullName}.");

        public void Dispose() => _context.Dispose();
    }
}
