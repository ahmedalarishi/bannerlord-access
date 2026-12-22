using System;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Hooks;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Hooks
{
    /// <summary>
    /// The way to a movie's buttons (round 159, Hooks/MovieButtons.cs) needs the running game and
    /// cannot run here. The one member of the game's that it reaches by name is held to the game,
    /// read as metadata; the compiler checks the rest, and ClickReachTests the rule for a click.
    /// </summary>
    public sealed class MovieButtonsTests : IDisposable
    {
        private readonly GameMetadata _game = new GameMetadata();

        public void Dispose() => _game.Dispose();

        /// <summary>
        /// What a button of the game's does at a click of the mouse: its own handlers first, then
        /// the event its movie ties to the view model (ButtonWidget.HandleClick, read from the
        /// game's code, v1.5.7). The button keeps it to itself and takes nothing for it.
        /// </summary>
        [Fact]
        public void A_buttons_own_click_is_a_method_without_parameters_that_it_keeps_to_itself()
        {
            MethodInfo click = _game.Find("TaleWorlds.GauntletUI.BaseTypes.ButtonWidget")
                .GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Single(method => method.Name == MovieButtons.ItsOwnClick);

            Assert.Empty(click.GetParameters());
            Assert.Equal("System.Void", click.ReturnType.FullName);
        }
    }
}
