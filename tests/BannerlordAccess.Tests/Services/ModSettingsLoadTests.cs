using System;
using System.IO;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Reading the settings file (round 115). A missing file means the defaults. A file that
    /// is there and cannot be read is no longer taken for the defaults in silence: the setup
    /// program reads the file, changes one switch and writes it back, and would have written
    /// the defaults over every setting the player had made.
    /// </summary>
    public sealed class ModSettingsLoadTests : IDisposable
    {
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "bannerlord-access-settings-" + Guid.NewGuid().ToString("N"));

        public ModSettingsLoadTests()
        {
            Directory.CreateDirectory(_folder);
        }

        public void Dispose()
        {
            Directory.Delete(_folder, recursive: true);
        }

        private string SettingsPath => Path.Combine(_folder, ModSettings.FileName);

        [Fact]
        public void A_missing_file_gives_the_defaults()
        {
            Assert.False(ModSettings.Load(SettingsPath).EnableAchievements);
        }

        [Fact]
        public void A_file_that_is_there_is_read()
        {
            var written = new ModSettings { EnableAchievements = true };
            written.Save(SettingsPath);

            Assert.True(ModSettings.Load(SettingsPath).EnableAchievements);
        }

        [Fact]
        public void A_file_that_is_there_and_cannot_be_read_is_not_taken_for_the_defaults()
        {
            new ModSettings { EnableAchievements = true }.Save(SettingsPath);

            // Another program holds the file and lets nobody else in, as an antivirus or a
            // cloud client can for a moment.
            using (new FileStream(SettingsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Assert.ThrowsAny<IOException>(() => ModSettings.Load(SettingsPath));
            }
        }
    }
}
