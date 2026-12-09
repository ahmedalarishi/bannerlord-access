namespace BannerlordAccess.Services
{
    /// <summary>
    /// A text of the mod's own that can be translated (round 129, docs/TRANSLATION.md): its
    /// id, which never changes once a release or a translation has carried it, and its
    /// English, which names its values in capitals between braces and holds nothing else.
    /// What depends on a number is chosen in the code, between two texts.
    /// </summary>
    public sealed class ModText
    {
        /// <summary>The start of every id: the mod's name, so that no other module's text takes its place.</summary>
        public const string IdPrefix = "BannerlordAccess.";

        public ModText(string id, string english)
        {
            Id = id;
            English = english;
        }

        public string Id { get; }

        public string English { get; }

        /// <summary>The form the game's text engine takes: the id in braces, then the English.</summary>
        public string Template => "{=" + Id + "}" + English;

        public override string ToString() => Id;
    }
}
