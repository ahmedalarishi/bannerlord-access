namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A hover hint as the game keeps it: one text, empty while there is nothing to say. A
    /// disabled button's hint carries the game's reason. Shared by every screen test whose rows
    /// read a hint.
    /// </summary>
    [StandsFor("TaleWorlds.Core.ViewModelCollection.Information.HintViewModel")]
    public sealed class FakeHint
    {
        public FakeHint()
        {
        }

        public FakeHint(string? text)
        {
            HintText = text;
        }

        public string? HintText { get; set; }
    }
}
