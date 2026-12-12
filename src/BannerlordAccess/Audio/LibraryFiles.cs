using System;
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
    /// be is left alone (round 144): nothing is written that need not be.
    ///
    /// That did not make a slow opening fast, as round 144 took it to. In the log of the
    /// session after it this step took 6.9 seconds of an opening with both files left
    /// alone, where it had taken 10.8 and 2.6 seconds with both written, and 25 ms in yet
    /// another session. So a write is not what the time went into, and what it did go into
    /// is not known (round 145). The step therefore names each of its parts as it ends,
    /// and the log says what each took: composing touches no file, so there a slow part
    /// is the processor's, and the other two touch the folder.
    /// </summary>
    internal static class LibraryFiles
    {
        public const string MakingTheFolders = "making the folders";
        public const string Composing = "composing what the two files hold";
        public const string OnTheFiles = "comparing or writing the two files";

        /// <summary>Lays both files out in a folder the mod may write into; the folder is made where it is missing.</summary>
        /// <param name="partDone">Told the name of each part as that part ends, in their order. May be left out.</param>
        public static LaidOutFiles LayOut(string folder, Action<string>? partDone = null)
        {
            Directory.CreateDirectory(folder);
            string earDataFolder = Path.Combine(folder, EarDataFile.FolderName);
            Directory.CreateDirectory(earDataFolder);
            partDone?.Invoke(MakingTheFolders);

            // No byte-order mark in the settings: the library would read it as part of
            // the first line.
            byte[] earData = EarDataFile.Compose(new HeadModel());
            byte[] settingsContent = new UTF8Encoding(false).GetBytes(LibrarySettings.Compose(earDataFolder));
            partDone?.Invoke(Composing);

            bool earDataWritten = WriteUnlessThere(Path.Combine(earDataFolder, EarDataFile.FileName), earData);
            string settings = Path.Combine(folder, LibrarySettings.FileName);
            bool settingsWritten = WriteUnlessThere(settings, settingsContent);
            partDone?.Invoke(OnTheFiles);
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
