using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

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
    ///
    /// No word that leaves this class names a sound device (round 127, the owner's word).
    /// The library lists every sound device of the machine by name in its log, and it names
    /// a device in several of its warnings. The mod writes those warnings into its own log,
    /// which a player may send, and a headset's name can hold a person's. So the names are
    /// gathered from the lines that list them, and taken out of every word that is kept.
    /// The library's own log stays as the library wrote it.
    /// </summary>
    internal sealed class LibraryLog
    {
        /// <summary>What stands in the library's words where it named a sound device.</summary>
        public const string SoundDevice = "<sound device>";

        private const string LoadingFile = "Loading config ";
        private const string Setting = " setting '";

        /// <summary>
        /// How the lines begin in which the library names a device first, in quotation
        /// marks, with numbers of the system's own after it. These and the three kinds
        /// below are read from the texts in the library's own file, v1.25.2.
        /// </summary>
        private static readonly string[] NamesADeviceFirst = { "Got device \"", "Removing device \"" };

        /// <summary>How the lines begin that end with the device's name, in quotation marks.</summary>
        private static readonly string[] NamesADeviceAlone = { "Opening playback device \"", "Opening capture device \"" };

        /// <summary>How the lines begin in which the device's name comes last, after a number of the library's own.</summary>
        private static readonly string[] NamesADeviceLast = { "Created device ", "Created capture device ", "Reopened device " };

        /// <summary>
        /// How the lines begin in which the name stands without marks, before an equals
        /// sign and what the name stands for. They are the lines of a way of sound that
        /// is used on Windows only where a player has set it up.
        /// </summary>
        private static readonly string[] NamesADeviceBeforeAnEqualsSign = { "Got device: ", "Got custom device: ", "Customized device name: " };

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
            return Parse(text, null);
        }

        /// <summary>
        /// The library's log of this process as it stands when a device has opened.
        /// <paramref name="earlier"/> is what the openings before this one have read, and
        /// <paramref name="latest"/> what the library wrote since.
        ///
        /// Two things come from the whole log. The start: the library names its settings
        /// files once in a process, so only the first opening has them in its own lines.
        /// And the names of the sound devices: the library lists them when the first
        /// device opens, and a warning at a later opening can name one. Both hang on the
        /// one text that is handed in, so the one cannot be right and the other forgotten.
        /// What went wrong and how the device renders come from the latest part alone.
        /// </summary>
        /// <param name="start">The log with the settings files in it, or null when the library named none.</param>
        /// <param name="opening">The latest part.</param>
        public static void ReadAtOpening(string earlier, string latest, out LibraryLog? start, out LibraryLog opening)
        {
            var deviceNames = new HashSet<string>(StringComparer.Ordinal);
            LibraryLog whole = Parse((earlier ?? string.Empty) + latest, deviceNames);
            start = whole.SettingsFiles.Count > 0 ? whole : null;
            opening = Parse(latest, deviceNames);
        }

        /// <summary>
        /// The same for the library's log file as it stands, with the number of its bytes
        /// that the openings before this one have read. This is what the sound device's
        /// adapter calls. It keeps the answer for the next opening, and that is all it
        /// has to remember of the library's log.
        /// </summary>
        /// <returns>How many bytes are read now.</returns>
        public static long ReadAtOpening(byte[] file, long readBefore, out LibraryLog? start, out LibraryLog opening)
        {
            // The library only writes on in a process. Should the file ever be shorter
            // than what was read, nothing in it counts as new.
            int before = (int)Math.Max(0, Math.Min(readBefore, file.Length));
            ReadAtOpening(
                Encoding.UTF8.GetString(file, 0, before),
                Encoding.UTF8.GetString(file, before, file.Length - before),
                out start,
                out opening);
            return file.Length;
        }

        /// <summary>
        /// Reads a stretch of the log. <paramref name="deviceNames"/> holds the sound
        /// devices that are known already, and takes those that this stretch names.
        /// </summary>
        private static LibraryLog Parse(string text, ICollection<string>? deviceNames)
        {
            var lines = new List<KeyValuePair<string, string>>();
            foreach (string raw in (text ?? string.Empty).Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                int marker = line.IndexOf("] (", StringComparison.Ordinal);
                if (marker >= 0 && line.Length >= marker + 7 && line[marker + 5] == ')')
                {
                    lines.Add(new KeyValuePair<string, string>(line.Substring(marker + 3, 2), line.Substring(marker + 7)));
                }
            }

            // The names first, from the whole stretch: a warning can stand before the
            // line that lists the device it names.
            ICollection<string> names = deviceNames ?? new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> line in lines)
            {
                string? name = DeviceNamedIn(line.Value);
                if (!string.IsNullOrWhiteSpace(name) && !names.Contains(name!))
                {
                    names.Add(name!);
                }
            }

            // The longest first: the library also names a device with its own name before it.
            string[] longestFirst = names.OrderByDescending(name => name.Length).ToArray();
            string Unnamed(string words)
            {
                foreach (string name in longestFirst)
                {
                    words = words.Replace(name, SoundDevice);
                }

                return words;
            }

            var log = new LibraryLog();
            LibrarySettingsFile? file = null;
            foreach (KeyValuePair<string, string> line in lines)
            {
                string level = line.Key;
                string message = Unnamed(line.Value);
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
        /// The sound device that a line of the library names, or null for a line that names
        /// none. The library writes the name between quotation marks and does not change a
        /// mark inside it, so the name is cut where the line's own parts say it ends.
        /// </summary>
        private static string? DeviceNamedIn(string message)
        {
            foreach (string start in NamesADeviceFirst)
            {
                if (!message.StartsWith(start, StringComparison.Ordinal))
                {
                    continue;
                }

                // The name ends where the rest of the line begins. The library's three usual
                // ways of sound on Windows write that rest differently: a number of the
                // system's after the word GUID; one after the word ID; or two, each in
                // quotation marks. A line in another form names no device here: a guess at
                // where its name ends would have no line of the library behind it.
                const string between = "\", \"";
                const string beforeId = "\", ID ";
                string rest = message.Substring(start.Length);
                int end = rest.LastIndexOf("\", GUID \"", StringComparison.Ordinal);
                if (end < 0)
                {
                    int id = rest.LastIndexOf(beforeId, StringComparison.Ordinal);
                    if (id >= 0 && rest.Length > id + beforeId.Length && rest.Skip(id + beforeId.Length).All(char.IsDigit))
                    {
                        end = id;
                    }
                }

                if (end < 0)
                {
                    int last = rest.LastIndexOf(between, StringComparison.Ordinal);
                    end = last > 0 ? rest.LastIndexOf(between, last - 1, StringComparison.Ordinal) : -1;
                }

                return end > 0 ? rest.Substring(0, end) : null;
            }

            foreach (string start in NamesADeviceAlone)
            {
                if (message.StartsWith(start, StringComparison.Ordinal))
                {
                    int end = message.LastIndexOf('"');
                    return end > start.Length ? message.Substring(start.Length, end - start.Length) : null;
                }
            }

            foreach (string start in NamesADeviceLast)
            {
                if (!message.StartsWith(start, StringComparison.Ordinal))
                {
                    continue;
                }

                int begin = message.IndexOf(", \"", start.Length, StringComparison.Ordinal);
                int end = message.LastIndexOf('"');
                return begin >= 0 && end > begin + 3 ? message.Substring(begin + 3, end - begin - 3) : null;
            }

            foreach (string start in NamesADeviceBeforeAnEqualsSign)
            {
                if (message.StartsWith(start, StringComparison.Ordinal))
                {
                    int end = message.LastIndexOf(" = ", StringComparison.Ordinal);
                    return end > start.Length ? message.Substring(start.Length, end - start.Length) : null;
                }
            }

            return null;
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
