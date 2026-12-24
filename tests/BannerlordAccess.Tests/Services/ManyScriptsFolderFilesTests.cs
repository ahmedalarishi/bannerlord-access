using System.IO;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The mod's own files in a folder whose name mixes letters of several scripts
    /// (round 113): the settings file and the log. Both go through .NET's file calls, which
    /// are Unicode throughout, so no small change to the mod is known that would make these
    /// tests fail. They are guards: they would catch a file call that is replaced by a
    /// native one some day.
    /// </summary>
    public class ManyScriptsFolderFilesTests
    {
        [Fact]
        public void The_settings_are_saved_and_read_back()
        {
            using (var folder = new ManyScriptsFolder("settings"))
            {
                string path = folder.File("Modules", "BannerlordAccess", "settings.txt");

                ModSettings settings = ModSettings.Load(path);
                Assert.False(settings.EnableAchievements);

                settings.EnableAchievements = true;
                settings.Save(path);

                Assert.True(File.Exists(path));
                Assert.True(ModSettings.Load(path).EnableAchievements);
            }
        }

        [Fact]
        public void The_log_is_written_and_the_session_before_it_is_kept()
        {
            using (var folder = new ManyScriptsFolder("log"))
            {
                string logs = Path.Combine(folder.Path, "Logs");

                using (FileLogSink? first = FileLogSink.TryCreate(logs))
                {
                    Assert.NotNull(first);
                    first!.Write(LogLevel.Info, "the first session");
                }

                using (FileLogSink? second = FileLogSink.TryCreate(logs))
                {
                    Assert.NotNull(second);
                    second!.Write(LogLevel.Info, "the second session");
                }

                Assert.Contains("the first session", File.ReadAllText(Path.Combine(logs, "BannerlordAccess.prev.log")));
                Assert.Contains("the second session", File.ReadAllText(Path.Combine(logs, "BannerlordAccess.log")));
            }
        }
    }
}
