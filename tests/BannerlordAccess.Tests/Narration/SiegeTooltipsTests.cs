using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What the mouse shows over a siege on the map (round 163), from the game's one helper for it,
    /// which the mod is not built against.
    /// </summary>
    public sealed class SiegeTooltipsTests : IDisposable
    {
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly GameMetadata _game = new GameMetadata();
        private readonly LogService _log;
        private readonly SiegeTooltips _tooltips;

        public SiegeTooltipsTests()
        {
            _log = new LogService(_sink);
            _tooltips = new SiegeTooltips(typeof(FakeSiegeTooltipHelper), _log);
        }

        public void Dispose() => _game.Dispose();

        private IEnumerable<string> Errors() => _sink.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Message);

        [Fact]
        public void AKind_ReadsWhatTheMouseShowsOverItsButton()
        {
            Assert.Equal(
                "Ballista. It shoots bolts. Build Cost: 8.0. Hit Points: 500. Daily Rate of Fire: 12.0. Projectile Damage: 120.0",
                _tooltips.OfAKind(FakeSiegeEngineType.Ballista));
        }

        [Fact]
        public void AnEngine_ReadsItsKind_ThenHowItStands()
        {
            Assert.Equal(
                "Battering Ram. A heavy log on wheels, for breaking a gate. Build Cost: 12.0. Hit Points: 4000. "
                + "In Progress: 40%. Currently Building",
                _tooltips.OfAnEngine(new FakeSiegeEngine(FakeSiegeEngineType.Ram, progress: 0.4f) { InQueue = 0 }));
        }

        [Fact]
        public void AWall_ReadsWhatTheMouseShowsOverIt()
        {
            var settlement = new FakeBesiegedSettlement();

            Assert.Equal("Wall. Hit Points: 85% (425 / 500)", _tooltips.OfAWall(settlement, 0));
            Assert.Equal("Wall. Breached", _tooltips.OfAWall(settlement, 1));
        }

        /// <summary>
        /// The row of a place says how its engine stands and not what every one of its kind costs:
        /// the game's lines for the engine without those it has for the kind.
        /// </summary>
        [Theory]
        [InlineData(0f, 1f, 1, "In Progress: 0%|In Queue: 1")]
        [InlineData(0.4f, 1f, 0, "In Progress: 40%|Currently Building")]
        [InlineData(0.4f, 1f, -1, "In Progress: 40%")]
        [InlineData(1f, 0.5f, 2, "Redeploying: 50%|In Queue: 2")]
        [InlineData(1f, 1f, -1, "Hit Points: 100% (3200 / 3200)")]
        public void HowAnEngineStands_IsTheGamesLinesForIt_WithoutThoseOfItsKind(float progress, float redeployed, int queue, string lines)
        {
            var engine = new FakeSiegeEngine(FakeSiegeEngineType.Trebuchet, progress, redeployed) { InQueue = queue };

            Assert.Equal(lines.Split('|'), _tooltips.HowItStands(engine));
        }

        [Fact]
        public void HowAWallStands_IsTheGamesLinesForIt_WithoutItsTitle()
        {
            var settlement = new FakeBesiegedSettlement();

            Assert.Equal(new[] { "Hit Points: 85% (425 / 500)" }, _tooltips.HowAWallStands(settlement, 0));
            Assert.Equal(new[] { "Breached" }, _tooltips.HowAWallStands(settlement, 1));
        }

        /// <summary>The game's helper gives an empty tooltip where it has nothing to say, as for a place without an engine.</summary>
        [Fact]
        public void WhereTheGameHasNothingToSay_ThereIsNothing()
        {
            Assert.Null(_tooltips.OfAWall(new FakeBesiegedSettlement { IsFortification = false }, 0));
            Assert.Null(_tooltips.OfAnEngine(null));
            Assert.Empty(_tooltips.HowItStands(null));
            Assert.Null(_tooltips.OfAKind(null));
            Assert.Empty(Errors());
        }

        /// <summary>A game update that moves the helper takes these words away, and not the list: the log says so once.</summary>
        [Fact]
        public void WithoutTheGamesHelper_NothingIsRead_AndTheLogSaysSoOnce()
        {
            var tooltips = new SiegeTooltips(null, _log);

            Assert.Null(tooltips.OfAKind(FakeSiegeEngineType.Ram));
            Assert.Empty(tooltips.HowItStands(new FakeSiegeEngine(FakeSiegeEngineType.Ram)));
            Assert.Null(tooltips.OfAWall(new FakeBesiegedSettlement(), 0));

            string error = Assert.Single(Errors());
            Assert.Contains(SiegeTooltips.GamesHelper, error);
        }

        /// <summary>The helper is looked for in the library that the game's view of a siege is from, and there it lies.</summary>
        [Fact]
        public void TheHelper_LiesBesideTheViewOfASiege()
        {
            Assert.Null(SiegeTooltips.HelperBeside(new FakeMapSiege(new FakeSiegeInTheCampaign(playerDefends: false))));

            Assert.Equal(
                _game.Find("SandBox.ViewModelCollection.MapSiege.MapSiegeVM").Assembly.FullName,
                _game.Find(SiegeTooltips.GamesHelper).Assembly.FullName);
        }

        /// <summary>
        /// The helper's three functions take what the mod hands them, read from the game's own
        /// files: the engine on its place, a kind of engine, and a settlement with a wall's number.
        /// </summary>
        [Theory]
        [InlineData("GetSiegeEngineInProgressTooltip", "SiegeEngineConstructionProgress")]
        [InlineData("GetSiegeEngineTooltip", "SiegeEngineType")]
        [InlineData("GetWallSectionTooltip", "Settlement,Int32")]
        public void TheGamesFunctions_TakeWhatTheModHandsThem(string function, string takes)
        {
            Type? helper = _game.Find(SiegeTooltips.GamesHelper);

            MethodInfo[] found = helper!.GetMethods(BindingFlags.Public | BindingFlags.Static).Where(method => method.Name == function).ToArray();

            Assert.Equal(takes, string.Join(",", Assert.Single(found).GetParameters().Select(parameter => parameter.ParameterType.Name)));
        }
    }
}
