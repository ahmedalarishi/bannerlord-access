using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The language of the game's texts and its engine (round 129, docs/TRANSLATION.md): the
    /// seam between the mod's own words and the game's translation. In the game it is the
    /// game's text engine; the tests have none, and the mod speaks its English there.
    /// </summary>
    public interface ITextLanguage
    {
        /// <summary>The id of the language the game's texts are in at this moment: "English", "Deutsch".</summary>
        string ActiveLanguage { get; }

        /// <summary>
        /// The engine's line for a template in the game's form, "{=id}English", with its
        /// values set by name: a number as a number, a text as the text given.
        /// </summary>
        string Resolve(string template, IReadOnlyList<KeyValuePair<string, object>> values);
    }
}
