using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Audio
{
    /// <summary>One settings file the library says it read, with what it set, in the file's order.</summary>
    internal sealed class LibrarySettingsFile
    {
        public LibrarySettingsFile(string path)
        {
            Path = path;
        }

        public string Path { get; }

        /// <summary>Keys as the library names them: a key outside the general block carries its block ("decoder/hq-mode").</summary>
        public List<KeyValuePair<string, string>> Settings { get; } = new List<KeyValuePair<string, string>>();
    }

    /// <summary>What the library's log means for the mod: things worth a line in the log, and things worth a spoken warning.</summary>
    internal sealed class LibraryVerdict
    {
        /// <summary>Worth knowing, each fit to stand in the device's line in the log.</summary>
        public List<string> Notes { get; } = new List<string>();

        /// <summary>The sound may not be what the mod asked for. Each is fit to be spoken after "Warning: ".</summary>
        public List<string> Warnings { get; } = new List<string>();
    }

    /// <summary>
    /// What the sound library says about itself in its own log (round 102, step 1b of the
    /// sound engine). Pure: this only reads the text; <c>Adapters/OpenAlDevice</c> asks the
    /// library to write the log and hands the text over.
    ///
    /// The library's interface cannot tell which settings files were read, or which kind
    /// of binaural rendering is in use. Its log can: it names each settings file as it
    /// reads it, each setting the file makes, and the rendering it ends up with. That is
    /// the read-back the plan asks for: the mod does not assume its settings held, it reads
    /// what the library did.
    /// </summary>
    internal sealed class LibraryLog
    {
        private const string LoadingFile = "Loading config ";
        private const string Setting = " setting '";

        private LibraryLog()
        {
        }

        /// <summary>The library's version as it states it, or null.</summary>
        public string? Version { get; private set; }

        /// <summary>The settings files in the order the library read them. A file that does not exist is listed too, with no settings.</summary>
        public List<LibrarySettingsFile> SettingsFiles { get; } = new List<LibrarySettingsFile>();

        /// <summary>The last rendering the library reports: "Stereo rendering", or "... Full HRTF rendering enabled, using ...". Null when it reported none.</summary>
        public string? Rendering { get; private set; }

        /// <summary>The library's warnings and errors, in order.</summary>
        public List<string> Problems { get; } = new List<string>();

        /// <summary>
        /// Reads a stretch of the library's log. Each line looks like
        /// <c>[ALSOFT] (II) text</c>, with (WW) for a warning and (EE) for an error.
        /// Lines of any other shape are passed over.
        /// </summary>
        public static LibraryLog Parse(string text)
        {
            var log = new LibraryLog();
            LibrarySettingsFile? file = null;
            foreach (string raw in (text ?? string.Empty).Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                int marker = line.IndexOf("] (", StringComparison.Ordinal);
                if (marker < 0 || line.Length < marker + 7 || line[marker + 5] != ')')
                {
                    continue;
                }

                string level = line.Substring(marker + 3, 2);
                string message = line.Substring(marker + 7);
                if (level == "WW" || level == "EE")
                {
                    log.Problems.Add(message.Trim());
                    continue;
                }

                if (message.StartsWith(LoadingFile, StringComparison.Ordinal))
                {
                    string path = message.Substring(LoadingFile.Length);
                    file = new LibrarySettingsFile(path.EndsWith("...", StringComparison.Ordinal) ? path.Substring(0, path.Length - 3) : path);
                    log.SettingsFiles.Add(file);
                }
                else if (message.StartsWith(Setting, StringComparison.Ordinal) && file != null)
                {
                    // setting 'key' = 'value'
                    int keyEnd = message.IndexOf("' = '", Setting.Length, StringComparison.Ordinal);
                    if (keyEnd > 0 && message.EndsWith("'", StringComparison.Ordinal))
                    {
                        string key = message.Substring(Setting.Length, keyEnd - Setting.Length);
                        string value = message.Substring(keyEnd + 5, message.Length - keyEnd - 6);
                        file.Settings.Add(new KeyValuePair<string, string>(key, value));
                    }
                }
                else
                {
                    // Settings follow their file's line at once; anything else ends the file's stretch.
                    file = null;
                    if (message.StartsWith("Initializing library ", StringComparison.Ordinal))
                    {
                        log.Version = message.Substring("Initializing library ".Length).Trim();
                    }
                    else if (message.StartsWith("Stereo rendering", StringComparison.Ordinal)
                        || message.IndexOf(" rendering enabled", StringComparison.Ordinal) >= 0)
                    {
                        log.Rendering = message.Trim();
                    }
                }
            }

            return log;
        }

        /// <summary>
        /// Holds what the library did against what the mod asked for.
        /// </summary>
        /// <param name="start">The log of the library's start in this process, where the settings files are named. Null when it could not be read.</param>
        /// <param name="opening">The log of this device's opening.</param>
        /// <param name="fullBinauralAsked">True for a device that was asked to render binaurally.</param>
        public static LibraryVerdict Judge(LibraryLog? start, LibraryLog opening, bool fullBinauralAsked)
        {
            var verdict = new LibraryVerdict();
            if (start == null || start.SettingsFiles.Count == 0)
            {
                verdict.Warnings.Add("the sound library's log does not say which settings it read");
            }
            else
            {
                // The file read last wins, key by key. So the mod's file must be the last,
                // and must have made every setting the mod pins.
                LibrarySettingsFile last = start.SettingsFiles[start.SettingsFiles.Count - 1];
                bool modsFileHolds = IsTheModsFile(last.Path)
                    && LibrarySettings.Pinned.All(pin => last.Settings.Any(made => made.Key == pin.Key && made.Value == pin.Value));
                if (!modsFileHolds)
                {
                    verdict.Warnings.Add("the sound library did not read the mod's own settings last, so a settings file elsewhere on this machine may change the sound");
                }

                foreach (LibrarySettingsFile file in start.SettingsFiles)
                {
                    if (!IsTheModsFile(file.Path) && file.Settings.Count > 0)
                    {
                        verdict.Notes.Add(
                            "another OpenAL settings file on this machine sets "
                            + string.Join(", ", file.Settings.Select(made => made.Key + " = " + made.Value))
                            + (modsFileHolds ? "; the mod's own settings are read after it" : string.Empty));
                    }
                }
            }

            if (fullBinauralAsked && !opening.RendersFullBinaural)
            {
                verdict.Warnings.Add(
                    "the binaural rendering is not the precise kind"
                    + (opening.Rendering == null ? string.Empty : ": the library says \"" + opening.Rendering + "\""));
            }

            if (opening.Problems.Count > 0)
            {
                verdict.Notes.Add(opening.Problems.Count == 1
                    ? "one warning from the sound library while opening"
                    : opening.Problems.Count + " warnings from the sound library while opening");
            }

            return verdict;
        }

        /// <summary>True for the settings file the mod writes, wherever it lies: the library may write its folder in letters that do not read back.</summary>
        internal static bool IsTheModsFile(string path)
        {
            int cut = Math.Max(path.LastIndexOf('\\'), path.LastIndexOf('/'));
            return string.Equals(path.Substring(cut + 1), LibrarySettings.FileName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>True when the last rendering reported gives each sound the ear filters of its own direction.</summary>
        public bool RendersFullBinaural => Rendering != null && Rendering.IndexOf("Full HRTF rendering enabled", StringComparison.Ordinal) >= 0;
    }
}
