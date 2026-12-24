using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The base of the clan screen's tests that press keys (round 166): the screen as a player meets
    /// it, with an entry in every part of the list, and the way into an entry's panel.
    /// </summary>
    public abstract class ClanScreenTests : ScreenBuilderTests
    {
        private protected FakeClan Clan { get; } = ClanEntries.Everything();

        private protected FakeGameTooltips Tooltips { get; } = new FakeGameTooltips();

        /// <summary>A question of the game's, as it asks one over the cards before it does what they say.</summary>
        private protected sealed class AQuestion
        {
        }

        private protected ScreenInPlay InPlay()
        {
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(registry, new ModSettings(), noGame, noGame, noGame, noGame, tooltips: Tooltips);
            var others = new ScreenDescriptorRegistry();
            others.Register(typeof(AQuestion).FullName!, new ScreenDescriptor("Question"));
            return new ScreenInPlay(registry.Find(ClanTypes.Management + "ClanManagementVM")!, Clan, Log, others);
        }

        /// <summary>The screen, with the cursor on the row that begins so in the panel of that entry.</summary>
        private protected ScreenInPlay InThePanelOf(string entry, string row)
        {
            ScreenInPlay play = InPlay();
            play.GoToTheRow(entry);
            Assert.Equal(entry + ". Left goes back.", Assert.Single(play.SaidAt(Key.Right)));
            play.GoToTheRow(row);
            return play;
        }
    }
}
