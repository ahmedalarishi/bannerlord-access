using System;
using System.IO;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A scratch folder whose name mixes letters of several scripts (round 113). A player's
    /// game, Steam library or Documents folder may be named in any script. A call that is not
    /// Unicode-safe turns the letters outside the machine's own code page into question
    /// marks. Letters of one script prove nothing on a machine whose code page holds that
    /// script; no Windows code page holds all of these, so a test over this folder can fail
    /// on every machine.
    /// </summary>
    internal sealed class ManyScriptsFolder : IDisposable
    {
        /// <summary>Cyrillic, Greek, Han, Arabic, Hebrew, and a Latin letter with a mark.</summary>
        public const string Letters = "Жλ日بאé";

        private readonly string _parent;

        public ManyScriptsFolder(string purpose)
        {
            _parent = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "bannerlord-access-" + purpose + "-" + Guid.NewGuid().ToString("N"));
            Path = System.IO.Path.Combine(_parent, "mix " + Letters);
            Directory.CreateDirectory(Path);
        }

        /// <summary>The folder's full path. Its last part holds the letters.</summary>
        public string Path { get; }

        /// <summary>A path below the folder; the folders on the way are made.</summary>
        public string File(params string[] parts)
        {
            string path = Path;
            foreach (string part in parts)
            {
                path = System.IO.Path.Combine(path, part);
            }

            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            return path;
        }

        public void Dispose()
        {
            if (!Directory.Exists(_parent))
            {
                return;
            }

            // Git marks its object files read-only; Windows will not delete those as they are.
            foreach (string file in Directory.EnumerateFiles(_parent, "*", SearchOption.AllDirectories))
            {
                System.IO.File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(_parent, recursive: true);
        }
    }
}
