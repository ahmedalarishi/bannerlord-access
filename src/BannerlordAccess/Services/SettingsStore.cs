using System;
using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>What became of a change to a setting.</summary>
    internal enum SettingChange
    {
        /// <summary>It holds, and the settings file has it.</summary>
        Saved,

        /// <summary>It holds until the game closes: the settings file could not be read or written. The log says why.</summary>
        HeldForThisSession,

        /// <summary>The value is none of the option's choices. Nothing changed.</summary>
        Refused,
    }

    /// <summary>
    /// The mod's settings while the game runs (round 110). Until this round the settings
    /// file was read once at the start and each piece of the mod kept the value it was
    /// handed; with an options screen a change has to take hold while the game runs.
    ///
    /// A value is read through the options table: a stored text that is none of an
    /// option's choices (a hand edit gone wrong, a later version's value) reads as the
    /// option's default, and the log says so once.
    ///
    /// A change is written to the settings file at once. The file is read afresh first:
    /// the setup program writes the same file, and what it wrote while the game ran
    /// must not be overwritten by what the mod remembered from the start. A file that
    /// cannot be read at that moment is not written either; the change then holds for
    /// the session and the log says why.
    ///
    /// The file is the truth. Whatever else it says differently at such a read (an edit
    /// by hand while the game runs) is taken up too, and every option whose value
    /// changed is announced, so that the options screen and the pieces of the mod
    /// never disagree. <see cref="Refresh"/> is that read by itself. The one thing a
    /// read never takes back is a change that could not be written: it holds until the
    /// game closes, and it is written with the next change that can be.
    /// </summary>
    internal sealed class SettingsStore
    {
        private readonly IReadOnlyList<ModOption> _options;
        private readonly Func<ModSettings> _load;
        private readonly Action<ModSettings> _save;
        private readonly LogService _log;

        /// <summary>Changes the file does not have yet, because it could not be read or written when they were made.</summary>
        private readonly Dictionary<string, string> _held = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private ModSettings _current;

        /// <param name="options">The options it tells of when the file says something new, in their order: the options table.</param>
        /// <param name="load">Reads the settings file as it is now. It may throw.</param>
        /// <param name="save">Writes the settings file. It may throw.</param>
        public SettingsStore(IReadOnlyList<ModOption> options, Func<ModSettings> load, Action<ModSettings> save, LogService log)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _load = load ?? throw new ArgumentNullException(nameof(load));
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _current = LoadOrEmpty();
        }

        /// <summary>Told after an option's value has changed.</summary>
        public event Action<ModOption>? Changed;

        /// <summary>An option's value: one of its choices, always.</summary>
        public string Get(ModOption option)
        {
            string? stored = _current.Get(option.Key);
            if (stored == null)
            {
                return option.DefaultValue;
            }

            if (option.IsSwitch && ModSettings.TryParseSwitch(stored, out bool on))
            {
                return on ? "true" : "false";
            }

            int index = option.IndexOf(stored);
            if (index >= 0)
            {
                return option.Choices[index].Value;
            }

            _log.WarnOnce($"settings.txt has {option.Key}={stored}, which is none of its choices; {option.DefaultValue} is used.");

            return option.DefaultValue;
        }

        public bool IsOn(ModOption option) => Get(option) == "true";

        public SettingChange Set(ModOption option, string value)
        {
            int index = option.IndexOf(value);
            if (index < 0)
            {
                _log.Warn($"A change of {option.Key} to '{value}' was refused: it is none of its choices.");
                return SettingChange.Refused;
            }

            string chosen = option.Choices[index].Value;
            if (chosen == Get(option))
            {
                return SettingChange.Saved;
            }

            string[] before = Values();
            SettingChange result = SettingChange.Saved;
            ModSettings? fresh = null;
            try
            {
                fresh = _load();
            }
            catch (Exception exception)
            {
                _log.Error($"settings.txt could not be read before changing {option.Key}; the change holds until the game closes and the file is left as it is.", exception);
                result = SettingChange.HeldForThisSession;
            }

            if (fresh != null)
            {
                Overlay(fresh);
                fresh.Set(option.Key, chosen);
                _current = fresh;
                try
                {
                    _save(fresh);
                    _held.Clear();
                }
                catch (Exception exception)
                {
                    _log.Error($"The change of {option.Key} could not be written to settings.txt; it holds until the game closes.", exception);
                    result = SettingChange.HeldForThisSession;
                }
            }
            else
            {
                _current.Set(option.Key, chosen);
            }

            if (result == SettingChange.HeldForThisSession)
            {
                _held[option.Key] = chosen;
            }

            Announce(before);
            return result;
        }

        /// <summary>
        /// Reads the settings file again: the store then has what the file says now, and
        /// every option whose value changed is announced. Nothing is written. A file
        /// that cannot be read leaves everything as it was.
        /// </summary>
        public void Refresh()
        {
            ModSettings fresh;
            try
            {
                fresh = _load();
            }
            catch (Exception exception)
            {
                _log.Error("settings.txt could not be read again; the options keep what they had.", exception);
                return;
            }

            string[] before = Values();
            Overlay(fresh);
            _current = fresh;
            Announce(before);
        }

        /// <summary>The changes the file does not have yet, laid over what was read from it.</summary>
        private void Overlay(ModSettings fresh)
        {
            foreach (KeyValuePair<string, string> held in _held)
            {
                fresh.Set(held.Key, held.Value);
            }
        }

        /// <summary>Every option's value, in the table's order.</summary>
        private string[] Values()
        {
            var values = new string[_options.Count];
            for (int index = 0; index < values.Length; index++)
            {
                values[index] = Get(_options[index]);
            }

            return values;
        }

        /// <summary>Tells the listeners of every option whose value is no longer what it was, in the table's order.</summary>
        private void Announce(string[] before)
        {
            for (int index = 0; index < before.Length; index++)
            {
                ModOption option = _options[index];
                if (Get(option) == before[index])
                {
                    continue;
                }

                try
                {
                    Changed?.Invoke(option);
                }
                catch (Exception exception)
                {
                    _log.Error($"Taking up the change of {option.Key} failed somewhere in the mod.", exception);
                }
            }
        }

        private ModSettings LoadOrEmpty()
        {
            try
            {
                return _load();
            }
            catch (Exception exception)
            {
                _log.Error("settings.txt could not be read; every option has its default.", exception);
                return new ModSettings();
            }
        }
    }
}
