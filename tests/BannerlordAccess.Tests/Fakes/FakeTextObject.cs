namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The game's own kind of text, TextObject, which is not a string (round 117). A read that
    /// wants a string finds nothing in it, as in the game; only a read that speaks the text
    /// finds its words. Hints, titles and composed descriptions hold one.
    /// </summary>
    [StandsFor("TaleWorlds.Localization.TextObject")]
    public sealed class FakeTextObject
    {
        [OnlyInTheFake]
        private readonly string _words;

        public FakeTextObject(string words)
        {
            _words = words;
        }

        public override string ToString() => _words;
    }
}
