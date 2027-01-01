using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The settings file as a whole, for every setting the mod has: the file explains each of
    /// them, and a file that holds all of them is read as it was written and written as it was
    /// read. The settings are the keys that <see cref="ModSettings"/> names, so a new one joins
    /// these tests by being added there.
    /// </summary>
    public class SettingsFileTests
    {
        /// <summary>A comment line that explains settings: their keys, then a colon, then the words.</summary>
        private static readonly Regex Explains = new Regex(@"^# (?<keys>[A-Za-z]+(?:, [A-Za-z]+)*): \S", RegexOptions.CultureInvariant);

        /// <summary>
        /// The settings that no row of the options screen has: the file's own. Each with the
        /// value it has when its line is left out.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, bool> OfTheFileAlone = new Dictionary<string, bool>
        {
            [ModSettings.EnableAchievementsKey] = false,
            [ModSettings.StartWithWarSailsKey] = false,
            [ModSettings.CombatModeKey] = true,
            [ModSettings.SoundOutputAtMainMenuKey] = false,
            [ModSettings.AnimalSlaughterKey] = false,
        };

        /// <summary>
        /// Built and left switched off on the owner's word: the file says nothing of them, so
        /// that only a hand edit by someone who knows of them switches them on.
        /// </summary>
        private static readonly string[] NotExplainedOnPurpose =
        {
            ModSettings.SoundOutputAtMainMenuKey,
            ModSettings.AnimalSlaughterKey,
        };

        /// <summary>Every key that <see cref="ModSettings"/> names, in its order.</summary>
        private static string[] EveryKey()
        {
            return typeof(ModSettings)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(field => field.IsLiteral && field.Name.EndsWith("Key", StringComparison.Ordinal))
                .OrderBy(field => field.MetadataToken)
                .Select(field => (string)field.GetRawConstantValue())
                .ToArray();
        }

        [Fact]
        public void EverySettingIsARowOfTheOptionsScreen_OrOneOfTheFilesOwn()
        {
            string[] keys = EveryKey();

            Assert.True(keys.Length >= 32, $"Only {keys.Length} keys were found in the settings class.");
            Assert.Equal(keys.Length, keys.Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.Equal(
                keys.OrderBy(key => key, StringComparer.Ordinal),
                ModOptions.All.Select(option => option.Key).Concat(OfTheFileAlone.Keys).OrderBy(key => key, StringComparer.Ordinal));
        }

        /// <summary>
        /// A player may change the file by hand, so it says what each line does: every setting's
        /// key stands in front of the colon of exactly one comment line, and no comment line
        /// explains a key that is none. The two that are left out are left out on purpose.
        /// </summary>
        [Fact]
        public void TheFileExplainsEverySettingOnce_ButTheTwoThatOnlyAHandEditSwitchesOn()
        {
            string[] explained = new ModSettings().Serialize()
                .Split('\n')
                .Select(line => Explains.Match(line.TrimEnd('\r')))
                .Where(match => match.Success)
                .SelectMany(match => match.Groups["keys"].Value.Split(new[] { ", " }, StringSplitOptions.None))
                .ToArray();

            Assert.Equal(
                EveryKey().Except(NotExplainedOnPurpose).OrderBy(key => key, StringComparer.Ordinal),
                explained.OrderBy(key => key, StringComparer.Ordinal));
        }

        /// <summary>
        /// Every setting away from what it is when its line is left out. The file is the
        /// comments and then one line for each, key=value, in the order they were set. Read
        /// again, each setting has that value: an option through the store, as the mod reads it,
        /// and one of the file's own by its switch. And nothing is lost or moved on the way
        /// back: what was read is written letter for letter, by a plain write and by the
        /// store's write after a change that is taken back.
        /// </summary>
        [Fact]
        public void AFileWithEverySettingAwayFromItsDefault_ReadsAsItWasWritten_AndIsWrittenBackLetterForLetter()
        {
            var away = new List<KeyValuePair<string, string>>();
            foreach (string key in EveryKey())
            {
                ModOption? option = ModOptions.All.SingleOrDefault(candidate => candidate.Key == key);
                string value = option != null
                    ? option.Choices.First(choice => choice.Value != option.DefaultValue).Value
                    : OfTheFileAlone[key] ? "false" : "true";
                away.Add(new KeyValuePair<string, string>(key, value));
            }

            var written = new ModSettings();
            foreach (KeyValuePair<string, string> setting in away)
            {
                written.Set(setting.Key, setting.Value);
            }

            string file = written.Serialize();
            string[] lines = file.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
            string[] comments = lines.TakeWhile(line => line.StartsWith("#", StringComparison.Ordinal)).ToArray();

            Assert.NotEmpty(comments);
            Assert.Equal(
                away.Select(setting => setting.Key + "=" + setting.Value).Concat(new[] { string.Empty }),
                lines.Skip(comments.Length));

            ModSettings read = ModSettings.Parse(file);
            string onDisk = file;
            var store = new SettingsStore(
                ModOptions.All, () => ModSettings.Parse(onDisk), settings => onDisk = settings.Serialize(), new LogService(new FakeLogSink()));

            Assert.All(away, setting => Assert.Equal(setting.Value, read.Get(setting.Key)));
            Assert.All(ModOptions.All, option => Assert.Equal(away.Single(setting => setting.Key == option.Key).Value, store.Get(option)));
            Assert.True(read.EnableAchievements);
            Assert.True(read.StartWithWarSails);
            Assert.False(read.CombatMode);
            Assert.True(read.SoundOutputAtMainMenu);
            Assert.True(read.AnimalSlaughter);
            Assert.True(read.BoardGameRepeatsMoves);

            Assert.Equal(file, read.Serialize());

            ModOption timing = ModOptions.AttackTimingLog;
            Assert.Equal("true", store.Get(timing));
            Assert.Equal(SettingChange.Saved, store.Set(timing, "false"));
            Assert.NotEqual(file, onDisk);
            Assert.Equal(SettingChange.Saved, store.Set(timing, "true"));
            Assert.Equal(file, onDisk);
        }
    }
}
