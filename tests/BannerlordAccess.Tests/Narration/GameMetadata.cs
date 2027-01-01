using System;
using System.Collections.Concurrent;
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
    /// the tests, and hold the private members too. The contract test looks into them, and so
    /// does every test that holds a name or a type of the game's in the mod to the game.
    ///
    /// To open them takes longer than most tests do, so the tests hand them on: what one is done
    /// with, the next that asks has. No two tests have the same ones at one time, because
    /// MetadataLoadContext does not promise that two threads may read through it together. For the
    /// same reason a test keeps no type of the game's for later: it would still answer, while
    /// another test reads.
    /// </summary>
    internal sealed class GameMetadata : IDisposable
    {
        private static readonly ConcurrentBag<Opened> DoneWith = new ConcurrentBag<Opened>();

        private readonly ConcurrentBag<Opened> _doneWith;
        private Opened? _opened;

        public GameMetadata()
            : this(DoneWith)
        {
        }

        /// <param name="doneWith">Where the opened assemblies come from, if there are any, and where they go as this is disposed.</param>
        internal GameMetadata(ConcurrentBag<Opened> doneWith)
        {
            _doneWith = doneWith;
            _opened = doneWith.TryTake(out Opened? opened) ? opened : new Opened();
        }

        /// <summary>The files of the game's reference assemblies.</summary>
        public static IReadOnlyList<string> Files
        {
            get
            {
                string directory = Path.Combine(AppContext.BaseDirectory, "GameReferenceAssemblies");
                Assert.True(Directory.Exists(directory), $"Reference assemblies were not copied beside the tests: {directory}");
                return Directory.GetFiles(directory, "*.dll");
            }
        }

        /// <summary>The game's assemblies, not the framework's.</summary>
        public IReadOnlyList<Assembly> Assemblies => Mine.Assemblies;

        /// <summary>The mod's own library, opened the same way: a type of the mod's that is built on one of the game's cannot be run here, and can be read.</summary>
        public Assembly Mod => Mine.Mod;

        private Opened Mine => _opened ?? throw new ObjectDisposedException(nameof(GameMetadata));

        /// <summary>A type of the game's by its full name; the test fails where the game has none.</summary>
        public Type Find(string fullName) =>
            Assemblies.Select(assembly => assembly.GetType(fullName)).FirstOrDefault(type => type != null)
            ?? throw new Xunit.Sdk.XunitException($"The game has no type {fullName}.");

        /// <summary>Hands the opened assemblies on, and only once: handed on twice, two tests would have them at the same time.</summary>
        public void Dispose()
        {
            if (_opened != null)
            {
                _doneWith.Add(_opened);
                _opened = null;
            }
        }

        /// <summary>The assemblies, opened once. They stay open until the program of the tests ends.</summary>
        internal sealed class Opened
        {
            private readonly MetadataLoadContext _context;
            private readonly List<Assembly> _assemblies = new List<Assembly>();
            private Assembly? _mod;

            public Opened()
            {
                // One path per simple assembly name: the game's set first, then the framework's
                // (mscorlib and friends) for the base types the ViewModels derive from.
                var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (string path in Files)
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
                foreach (string path in Files)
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

            public IReadOnlyList<Assembly> Assemblies => _assemblies;

            public Assembly Mod => _mod ??= _context.LoadFromAssemblyPath(typeof(ModRoot).Assembly.Location);
        }
    }
}
