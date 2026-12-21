using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Hooks.HarmonyPatches;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Input;
using Xunit;

namespace BannerlordAccess.Tests.Hooks
{
    /// <summary>
    /// When the scene's own Escape goes on to the game (round 155). Only the keyboard's Escape
    /// is held back, and only while a screen that has its own is open. The pause button of a
    /// controller comes the same way, and stays the game's.
    /// </summary>
    [Collection(PatchContextCollection.Name)]
    public sealed class SceneEscapePatchTests : IDisposable
    {
        private sealed class FakeTable
        {
        }

        private readonly FakeInputSource _keyboard = new FakeInputSource();
        private readonly NarrationCoordinator _coordinator;

        public SceneEscapePatchTests()
        {
            var log = new LogService(new FakeLogSink());
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeTable).FullName!, new ScreenDescriptor("Barter") { KeepsEscapeFromTheScene = true });
            _coordinator = new NarrationCoordinator(new FakeScreenReader(), registry, log);
            PatchContext.Open(log, _coordinator, null, null, KeyTables.ForThePatches(_keyboard));
        }

        public void Dispose() => PatchContext.Close();

        /// <summary>The frame in which Escape comes up: that is when the game acts on it.</summary>
        private void TapEscape()
        {
            _keyboard.Press(Key.Escape);
            _keyboard.Press();
        }

        [Fact]
        public void The_scene_does_not_get_the_Escape_of_a_barter()
        {
            _coordinator.OnMovieLoaded("Barter", new FakeTable());
            TapEscape();

            Assert.False(SceneEscapePatch.GoesOnToTheScene());
        }

        [Fact]
        public void It_gets_every_other_Escape()
        {
            TapEscape();

            Assert.True(SceneEscapePatch.GoesOnToTheScene());
        }

        [Fact]
        public void A_controllers_pause_button_opens_the_pause_menu_over_a_barter_as_before()
        {
            _coordinator.OnMovieLoaded("Barter", new FakeTable());

            Assert.True(SceneEscapePatch.GoesOnToTheScene());
        }

        [Fact]
        public void The_game_goes_on_as_before_once_the_mod_is_unloaded()
        {
            _coordinator.OnMovieLoaded("Barter", new FakeTable());
            TapEscape();
            PatchContext.Close();

            Assert.True(SceneEscapePatch.GoesOnToTheScene());
        }
    }
}
