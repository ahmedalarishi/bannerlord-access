using System.Collections.Generic;
using TaleWorlds.Localization;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The game's text language and its engine (round 129), behind ITextLanguage. The game
    /// reads every module's language files at its start, the mod's among them, and sets its
    /// language from the options; the engine finds a text's translation by its id, puts the
    /// values in, and gives the English where the language has none. Read from the game's
    /// code, v1.5.7: MBTextManager.ActiveTextLanguage, TextObject.
    /// </summary>
    public sealed class GameTextLanguage : ITextLanguage
    {
        public string ActiveLanguage => MBTextManager.ActiveTextLanguage;

        public string Resolve(string template, IReadOnlyList<KeyValuePair<string, object>> values)
        {
            var text = new TextObject(template);
            foreach (KeyValuePair<string, object> value in values)
            {
                if (value.Value is int number)
                {
                    text.SetTextVariable(value.Key, number);
                }
                else
                {
                    text.SetTextVariable(value.Key, value.Value as string ?? string.Empty);
                }
            }

            return text.ToString();
        }
    }
}
