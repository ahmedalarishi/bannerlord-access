using System;
using System.Reflection;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The mark by which the mod knows a tooltip's title row is a number of the game's.
    /// The mod's own fake carries the same number, and two things of the mod's that agree
    /// prove nothing: so it is read from the game's own files, as metadata.
    /// </summary>
    public sealed class TooltipTitleMarkTests : IDisposable
    {
        private const string Flags = "TaleWorlds.Core.ViewModelCollection.Information.TooltipProperty+TooltipPropertyFlags";

        private readonly GameMetadata _game = new GameMetadata();

        [Fact]
        public void TheTitleMark_IsTheGamesOwn()
        {
            Type? flags = null;
            foreach (Assembly assembly in _game.Assemblies)
            {
                flags ??= assembly.GetType(Flags, throwOnError: false);
            }

            Assert.True(flags != null, $"The game has no type {Flags} any more.");
            FieldInfo? title = flags!.GetField("Title");
            Assert.True(title != null, "The game's tooltip flags have no Title any more.");
            int mark = Convert.ToInt32(title!.GetRawConstantValue());

            Assert.Equal(TooltipReader.TitleFlag, mark);
            Assert.Equal(FakeTooltipRow.TitleFlag, mark);
        }

        public void Dispose() => _game.Dispose();
    }
}
