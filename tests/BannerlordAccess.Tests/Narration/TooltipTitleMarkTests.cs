using System;
using System.Reflection;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The marks by which the mod knows a tooltip's title row, and where the two sides of a
    /// battle begin and end (round 158), are numbers of the game's. The mod's own fake carries
    /// the same numbers, and two things of the mod's that agree prove nothing: so they are read
    /// from the game's own files, as metadata.
    /// </summary>
    public sealed class TooltipTitleMarkTests : IDisposable
    {
        private const string Flags = "TaleWorlds.Core.ViewModelCollection.Information.TooltipProperty+TooltipPropertyFlags";

        private readonly GameMetadata _game = new GameMetadata();

        [Fact]
        public void TheTitleMark_IsTheGamesOwn() => AssertTheGamesOwn("Title", TooltipReader.TitleFlag, FakeTooltipRow.TitleFlag);

        [Fact]
        public void TheMarksAroundABattlesSides_AreTheGamesOwn()
        {
            AssertTheGamesOwn("BattleMode", TooltipReader.SidesFlag, FakeTooltipRow.SidesFlag);
            AssertTheGamesOwn("BattleModeOver", TooltipReader.SidesOverFlag, FakeTooltipRow.SidesOverFlag);
        }

        private void AssertTheGamesOwn(string name, int readers, int fakes)
        {
            Type? flags = null;
            foreach (Assembly assembly in _game.Assemblies)
            {
                flags ??= assembly.GetType(Flags, throwOnError: false);
            }

            Assert.True(flags != null, $"The game has no type {Flags} any more.");
            FieldInfo? flag = flags!.GetField(name);
            Assert.True(flag != null, $"The game's tooltip flags have no {name} any more.");
            int mark = Convert.ToInt32(flag!.GetRawConstantValue());

            Assert.Equal(readers, mark);
            Assert.Equal(fakes, mark);
        }

        public void Dispose() => _game.Dispose();
    }
}
