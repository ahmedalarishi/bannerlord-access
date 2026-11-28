using System;
using System.IO;
using System.Reflection;

namespace BannerlordAccess.Setup
{
    /// <summary>
    /// The speech libraries carried inside the program itself (round 95, the user's
    /// ask: the setup program is one file to download, with nothing beside it). Tolk
    /// and the NVDA client library are embedded resources (the System Access client was
    /// carried too until round 104: the bundled build had no license text); before speech
    /// starts they are written once to a folder of this program's own under the user's
    /// local application data, and loaded from there. A copy already there with the same
    /// size is left alone, so a second start writes nothing. Public for the offline
    /// tests (the program shares source files with the mod, so opening its internals
    /// to the tests would make those shared types ambiguous there).
    /// </summary>
    public static class EmbeddedNatives
    {
        /// <summary>The libraries, in the order they must be loaded: the screen-reader client, then Tolk.</summary>
        public static readonly string[] FileNames = { "nvdaControllerClient64.dll", "Tolk.dll" };

        private const string ResourcePrefix = "tolk.";

        /// <summary>The folder the libraries are unpacked to: one per program version, under the user's own profile.</summary>
        public static string DefaultDirectory(string version)
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BannerlordAccess", "Setup", "tolk-" + version);
        }

        /// <summary>
        /// Writes every embedded library into the folder and returns it; null with the
        /// reason when one is missing from the program or cannot be written.
        /// </summary>
        public static string? ExtractTo(string directory, out string? error)
        {
            error = null;
            try
            {
                Directory.CreateDirectory(directory);
                Assembly assembly = typeof(EmbeddedNatives).Assembly;
                foreach (string fileName in FileNames)
                {
                    using (Stream? resource = assembly.GetManifestResourceStream(ResourcePrefix + fileName))
                    {
                        if (resource == null)
                        {
                            error = "The program carries no " + fileName + ".";
                            return null;
                        }

                        string target = Path.Combine(directory, fileName);
                        if (File.Exists(target) && new FileInfo(target).Length == resource.Length)
                        {
                            continue;
                        }

                        using (FileStream file = File.Create(target))
                        {
                            resource.CopyTo(file);
                        }
                    }
                }

                return directory;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return null;
            }
        }
    }
}
