using System;
using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// One option of the mod: a thing a player can switch or choose. Everything that
    /// handles options goes by this: the options screen builds its rows from it, the
    /// settings store reads and checks stored values by it.
    /// </summary>
    internal sealed class ModOption
    {
        private readonly string _explanation;

        public ModOption(
            string key, string tab, string label, string explanation,
            IReadOnlyList<ModOptionChoice> choices, string defaultValue,
            bool isSwitch = false, string? takesEffect = null, bool previewsSound = false, string? heading = null,
            KeySentence? keys = null)
        {
            Keys = keys;
            Key = key;
            Tab = tab;
            Heading = heading;
            Label = label;
            _explanation = explanation;
            Choices = choices;
            DefaultValue = defaultValue;
            IsSwitch = isSwitch;
            TakesEffect = takesEffect;
            PreviewsSound = previewsSound;
        }

        /// <summary>The key in the settings file.</summary>
        public string Key { get; }

        /// <summary>The tab it stands on, on the options screen.</summary>
        public string Tab { get; }

        /// <summary>The heading it stands under inside its tab. Null on a tab without headings.</summary>
        public string? Heading { get; }

        public string Label { get; }

        /// <summary>What it does, in a sentence or two: read on demand, with each key it names by its place said as the player's keyboard has it.</summary>
        public string Explanation => KeyNames.In(_explanation);

        /// <summary>Words after the explanation that name a key a player can change, said with the player's (round 153). Null for none.</summary>
        internal KeySentence? Keys { get; }

        public IReadOnlyList<ModOptionChoice> Choices { get; }

        public string DefaultValue { get; }

        /// <summary>On or off: the settings file's "true" and "false".</summary>
        public bool IsSwitch { get; }

        /// <summary>When a change takes hold, for an option that is read at a start: "in the next scene". Null: at once.</summary>
        public string? TakesEffect { get; }

        /// <summary>The choices are cue sounds: a change is answered with the sound itself.</summary>
        public bool PreviewsSound { get; }

        /// <summary>Which choice a stored text is, whatever its case; -1 when it is none of them.</summary>
        public int IndexOf(string? value)
        {
            for (int i = 0; i < Choices.Count; i++)
            {
                if (string.Equals(Choices[i].Value, value, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        public string WordsFor(string value)
        {
            int index = IndexOf(value);
            return index < 0 ? value : Choices[index].Words;
        }
    }
}
