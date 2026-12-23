namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A line of text in a game list, such as a quest a person holds or an effect of a policy; or a
    /// small picture, its file as the text and the words that the mouse shows over it as the hint.
    /// Shared by the settlement panel's, the kingdom screen's and the encyclopedia's tests.
    /// </summary>
    [StandsFor("TaleWorlds.Core.ViewModelCollection.Generic.StringItemWithHintVM")]
    public sealed class FakeStringItemWithHint
    {
        public FakeStringItemWithHint(string text, string? hint = null)
        {
            Text = text;
            Hint = new FakeHint(hint);
        }

        public string Text { get; }

        public FakeHint Hint { get; }
    }
}
