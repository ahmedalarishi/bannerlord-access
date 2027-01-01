using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Words of the mod's that name a key by its place, said with the word of that key. The word
    /// that each key has is held in <see cref="LayoutKeyNamesTests"/>.
    /// </summary>
    public class KeyNamesTests
    {
        /// <summary>The word has a capital where it begins a sentence.</summary>
        [Theory]
        [InlineData("Up and down browse. {Period} reads details, {U} does it.", "Up and down browse. Period reads details, U does it.")]
        [InlineData("{OpenBraces} goes back, {CloseBraces} on. {OpenBraces} again: {OpenBraces}.", "Left bracket goes back, right bracket on. Left bracket again: left bracket.")]
        [InlineData("Ready? {CloseBraces} goes on.", "Ready? Right bracket goes on.")]
        [InlineData("Ctrl and {D7}", "Ctrl and 7")]
        [InlineData("No key: {0}, {TOTAL}, {period}, {}, { U }.", "No key: {0}, {TOTAL}, {period}, {}, { U }.")]
        [InlineData("", "")]
        public void Words_name_a_key_by_its_place(string words, string said)
        {
            Assert.Equal(said, KeyNames.In(words));
        }
    }
}
