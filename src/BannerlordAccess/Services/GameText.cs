namespace BannerlordAccess.Services
{
    /// <summary>
    /// A text of the game's own, as the game's code writes it: its id and its English (round
    /// 152). The game's engine gives it in the language of the game's texts, from the game's
    /// own language files, so the mod says it in every language the game has.
    /// </summary>
    public sealed class GameText
    {
        public GameText(string id, string english)
        {
            Id = id;
            English = english;
        }

        /// <summary>The game's id of the text, as it stands in the game's code and language files.</summary>
        public string Id { get; }

        public string English { get; }

        /// <summary>The form the game's text engine takes: the id in braces, then the English.</summary>
        public string Template => "{=" + Id + "}" + English;

        public override string ToString() => Id;
    }
}
