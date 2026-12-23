using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>What the mod says by itself while a siege of the player's goes on (round 158, the owner's word).</summary>
    public class SiegeWatchTests
    {
        private readonly FakePlayerSiege _siege = new FakePlayerSiege();
        private readonly FakeGameLocation _location = new FakeGameLocation { IsOnCampaignMap = true };
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly SiegeWatch _watch;

        public SiegeWatchTests()
        {
            _watch = new SiegeWatch(_siege, _location, _speech, new LogService(_sink));
        }

        /// <summary>What is said as the watch looks the next time.</summary>
        private List<string> SaidAtTheNextLook()
        {
            int before = _speech.Announced.Count;
            _watch.Tick(SiegeWatch.LookEverySeconds);
            return _speech.Announced.Skip(before).Select(line => line.Text).ToList();
        }

        [Fact]
        public void TheCamp_IsSaidOnce_AsItIsReady()
        {
            _siege.CampIsAt(0.4f);
            Assert.Empty(SaidAtTheNextLook());
            _siege.CampIsAt(0.99f);
            Assert.Empty(SaidAtTheNextLook());

            _siege.CampIsAt(1f);
            Assert.Equal(new[] { "Siege camp ready." }, SaidAtTheNextLook());
            Assert.Empty(SaidAtTheNextLook());
        }

        /// <summary>
        /// Round 163, the owner's word: the map shows pulsing circles to the one who commands, and
        /// nothing builds an engine for them. They hear once, with the camp, that none is chosen.
        /// </summary>
        [Fact]
        public void TheCommanderWithoutAnEngine_HearsThatNoneIsChosen_OnceAndWithTheCamp()
        {
            _siege.PlayerCommands = true;
            _siege.CampIsAt(0.4f);
            Assert.Empty(SaidAtTheNextLook());

            _siege.CampIsAt(1f);
            Assert.Equal(new[] { "Siege camp ready. No siege engine chosen." }, SaidAtTheNextLook());
            Assert.Empty(SaidAtTheNextLook());
        }

        /// <summary>Another lord chooses for the siege they lead, and one engine on its place is a choice.</summary>
        [Theory]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, true)]
        public void WhereAnotherCommands_OrAnEngineIsChosen_TheCampIsAllThatIsSaid(bool playerCommands, bool hasAnEngine)
        {
            _siege.PlayerCommands = playerCommands;
            _siege.HasAnEngineOnAPlace = hasAnEngine;
            _siege.CampIsAt(0.4f);
            SaidAtTheNextLook();

            _siege.CampIsAt(1f);
            Assert.Equal(new[] { "Siege camp ready." }, SaidAtTheNextLook());
        }

        /// <summary>The troops sent in without a decision cost the camp (SiegeAssaultEventComponent, v1.5.7): it is built again, and ready again.</summary>
        [Fact]
        public void ACampThatWasLost_IsSaidAgain_AsItIsReadyAgain()
        {
            _siege.CampIsAt(0.9f);
            SaidAtTheNextLook();
            _siege.CampIsAt(1f);
            SaidAtTheNextLook();

            _siege.CampIsAt(0f);
            Assert.Empty(SaidAtTheNextLook());
            _siege.CampIsAt(1f);
            Assert.Equal(new[] { "Siege camp ready." }, SaidAtTheNextLook());
        }

        [Fact]
        public void EachEngine_IsSaidOnce_ByTheGamesName()
        {
            _siege.CampIsAt(1f);
            SaidAtTheNextLook();

            _siege.Finish("Battering Ram");
            Assert.Equal(new[] { "Battering Ram ready." }, SaidAtTheNextLook());
            Assert.Empty(SaidAtTheNextLook());

            _siege.Finish("Trebuchet");
            Assert.Equal(new[] { "Trebuchet ready." }, SaidAtTheNextLook());
        }

        /// <summary>A second engine of a kind is news like the first.</summary>
        [Fact]
        public void TwoEnginesOfAKind_AreSaidOneByOne()
        {
            _siege.CampIsAt(1f);
            SaidAtTheNextLook();

            _siege.Finish("Siege Tower");
            Assert.Equal(new[] { "Siege Tower ready." }, SaidAtTheNextLook());
            _siege.Finish("Siege Tower");
            Assert.Equal(new[] { "Siege Tower ready." }, SaidAtTheNextLook());
        }

        /// <summary>An engine that is not to be seen for a moment is the same one as it comes back.</summary>
        [Fact]
        public void AnEngineThatComesBack_IsNoNews()
        {
            _siege.CampIsAt(1f);
            SaidAtTheNextLook();
            object ram = _siege.Finish("Battering Ram");
            SaidAtTheNextLook();

            _siege.TakeAway(ram);
            Assert.Empty(SaidAtTheNextLook());
            _siege.Put(ram, "Battering Ram");
            Assert.Empty(SaidAtTheNextLook());
        }

        /// <summary>After a load, or as the player joins an army's siege: what is ready there was ready before.</summary>
        [Fact]
        public void WhatIsReadyAsTheSiegeIsFirstSeen_IsNoNews()
        {
            _siege.CampIsAt(1f);
            _siege.Finish("Ballista");
            Assert.Empty(SaidAtTheNextLook());

            _siege.Finish("Battering Ram");
            Assert.Equal(new[] { "Battering Ram ready." }, SaidAtTheNextLook());
        }

        /// <summary>What is kept quiet stands in the log, once for each siege: there its silence can be told from a fault.</summary>
        [Fact]
        public void WhatWasReadyBefore_StandsInTheLog()
        {
            _siege.CampIsAt(0.4f);
            SaidAtTheNextLook();
            SaidAtTheNextLook();
            _siege.AnotherBegins();
            _siege.CampIsAt(1f);
            _siege.Finish("Ballista");
            _siege.Finish("Battering Ram");
            SaidAtTheNextLook();
            _siege.IsBesieged();
            SaidAtTheNextLook();

            Assert.Equal(
                new[]
                {
                    "The siege is watched from here on. The camp: being built. Engines ready before: none.",
                    "The siege is watched from here on. The camp: ready. Engines ready before: Ballista, Battering Ram.",
                },
                _sink.Entries.Select(entry => entry.Message));
        }

        /// <summary>Another siege, or the same one after the player left it, is looked at anew.</summary>
        [Theory]
        [InlineData("the next siege")]
        [InlineData("away and back")]
        public void ASiegeThatIsNotTheOneBefore_BeginsWithoutAWord(string how)
        {
            _siege.CampIsAt(0.5f);
            SaidAtTheNextLook();

            if (how == "the next siege")
            {
                _siege.AnotherBegins();
            }
            else
            {
                PlayerSiegeState? here = _siege.Now;
                _siege.Now = null;
                Assert.Empty(SaidAtTheNextLook());
                _siege.Now = here;
            }

            _siege.Finish("Ballista");
            _siege.CampIsAt(1f);
            Assert.Empty(SaidAtTheNextLook());

            _siege.Finish("Trebuchet");
            Assert.Equal(new[] { "Trebuchet ready." }, SaidAtTheNextLook());
        }

        /// <summary>The besieged have engines on their walls, and no camp.</summary>
        [Fact]
        public void TheBesieged_HearOfTheirEngines()
        {
            _siege.IsBesieged();
            Assert.Empty(SaidAtTheNextLook());

            _siege.Finish("Catapult");
            Assert.Equal(new[] { "Catapult ready." }, SaidAtTheNextLook());
        }

        /// <summary>It waits for what is being said: it is no answer to a key.</summary>
        [Fact]
        public void WhatItSays_CutsNothingOff()
        {
            _siege.CampIsAt(0.5f);
            SaidAtTheNextLook();
            _siege.CampIsAt(1f);
            _siege.Finish("Ballista");

            Assert.Equal(new[] { "Siege camp ready.", "Ballista ready." }, SaidAtTheNextLook());
            Assert.All(_speech.Announced, line => Assert.Equal(AnnouncementPriority.High, line.Priority));
        }

        /// <summary>Time runs on the campaign map alone, so nothing becomes ready elsewhere. What did in the meantime is said there.</summary>
        [Fact]
        public void ItLooks_OnTheCampaignMapAlone()
        {
            _siege.CampIsAt(0.5f);
            SaidAtTheNextLook();
            int reads = _siege.Reads;

            _location.IsOnCampaignMap = false;
            _siege.CampIsAt(1f);
            Assert.Empty(SaidAtTheNextLook());
            Assert.Equal(reads, _siege.Reads);

            _location.IsOnCampaignMap = true;
            Assert.Equal(new[] { "Siege camp ready." }, SaidAtTheNextLook());
        }

        [Fact]
        public void ItLooks_AFewTimesASecond_AndNotInEveryFrame()
        {
            const float Frame = 0.01f;
            for (int frame = 0; frame < 100; frame++)
            {
                _watch.Tick(Frame);
            }

            Assert.InRange(_siege.Reads, 3, 4);
        }
    }
}
