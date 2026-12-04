namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A line of text in a game list, such as a quest a person holds or an effect of a policy.
    /// Shared by the settlement panel's and the kingdom screen's tests.
    /// </summary>
    [StandsFor("TaleWorlds.Core.ViewModelCollection.Generic.StringItemWithHintVM")]
    public sealed class FakeStringItemWithHint
    {
        public FakeStringItemWithHint(string text)
        {
            Text = text;
        }

        public string Text { get; }
    }
}
