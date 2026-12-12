using System.IO;
using System.Text;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The files the mod lays out for the sound library before the library's first use:
    /// its settings, and the mod's own ear data in a folder of its own, which the settings
    /// name as the only place the library looks for ear data files.
    /// <c>Adapters/OpenAlDevice</c> names the settings to the library afterwards.
    ///
    /// Both files are the same at every start, so one that is already there as it should
    /// be is left alone (round 144). Until then both were written anew at every opening.
    /// In two sessions the log's own line named this step with 2.6 and 10.8 seconds of an
    /// opening, where another session took 25 ms for it; measured on the development
    /// machine, making the ear data takes 1 to 5 ms and writing its 80 thousand bytes
    /// under 1 ms. So the time went into the writes, not into making the content.
    /// </summary>
    internal static class LibraryFiles
    {
        /// <summary>Lays both files out in a folder the mod may write into; the folder is made where it is missing.</summary>
        public static LaidOutFiles LayOut(string folder)
        {
            Directory.CreateDirectory(folder);
            string earDataFolder = Path.Combine(folder, EarDataFile.FolderName);
            Directory.CreateDirectory(earDataFolder);
            bool earDataWritten = WriteUnlessThere(
                Path.Combine(earDataFolder, EarDataFile.FileName),
                EarDataFile.Compose(new HeadModel()));

            // No byte-order mark: the library would read it as part of the first line.
            string settings = Path.Combine(folder, LibrarySettings.FileName);
            bool settingsWritten = WriteUnlessThere(
                settings,
                new UTF8Encoding(false).GetBytes(LibrarySettings.Compose(earDataFolder)));
            return new LaidOutFiles(settings, earDataFolder, settingsWritten, earDataWritten);
        }

        /// <summary>
        /// Writes the file unless it already holds exactly this content. True when it was
        /// written. A file of the right length is read and compared: the length alone does
        /// not say that it is the right file.
        /// </summary>
        private static bool WriteUnlessThere(string path, byte[] content)
        {
            var file = new FileInfo(path);
            if (file.Exists && file.Length == content.Length && Same(File.ReadAllBytes(path), content))
            {
                return false;
            }

            File.WriteAllBytes(path, content);
            return true;
        }

        private static bool Same(byte[] one, byte[] other)
        {
            if (one.Length != other.Length)
            {
                return false;
            }

            for (int i = 0; i < one.Length; i++)
            {
                if (one[i] != other[i])
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>Where the library's files lie, and which of them had to be written.</summary>
    internal readonly struct LaidOutFiles
    {
        public LaidOutFiles(string settingsPath, string earDataFolder, bool settingsWritten, bool earDataWritten)
        {
            SettingsPath = settingsPath;
            EarDataFolder = earDataFolder;
            SettingsWritten = settingsWritten;
            EarDataWritten = earDataWritten;
        }

        /// <summary>The settings file, which is named to the library.</summary>
        public string SettingsPath { get; }

        /// <summary>The folder of the mod's own ear data.</summary>
        public string EarDataFolder { get; }

        public bool SettingsWritten { get; }

        public bool EarDataWritten { get; }

        /// <summary>One sentence for the log: a slow opening is then read with what was written in it.</summary>
        public string WhatWasWritten
        {
            get
            {
                if (SettingsWritten && EarDataWritten)
                {
                    return "Its settings and its ear data were written.";
                }

                if (SettingsWritten)
                {
                    return "Its settings were written; its ear data was there already.";
                }

                return EarDataWritten
                    ? "Its ear data was written; its settings were there already."
                    : "Its settings and its ear data were there already, and were left as they are.";
            }
        }
    }
}
